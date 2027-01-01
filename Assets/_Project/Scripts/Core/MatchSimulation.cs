using System;
using System.Collections.Generic;
using UnityEngine;

namespace YourMoveStranger.Core
{
    public enum MatchPhase
    {
        Build,
        Wave,
        Won,
        Lost
    }

    public enum EnemyExit
    {
        Shot,
        CapturedByPlayer,
        /// <summary>It reached the king, and he took it himself.</summary>
        StruckByKing
    }

    /// <summary>
    /// The complete rules of a match without any visuals. Views listen to its events,
    /// tests run it directly at any speed.
    /// </summary>
    public sealed partial class MatchSimulation
    {
        public const float BeatLength = 0.5f;
        private const int StepsPerBeat = 10;
        private const float StepLength = BeatLength / StepsPerBeat;
        /// <summary>A wave never ends sooner after a strike, so the player sees the king out on the board.</summary>
        private const float PauseAfterStrike = 1.5f;
        private static readonly int[] SoldierSides = { 0, 1, -1 };

        private readonly System.Random random;
        private readonly EnemyPlanner planner;
        private readonly List<Tower> towers = new List<Tower>();
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<PlannedSpawn> spawns = new List<PlannedSpawn>();
        private readonly List<Enemy> turnOrder = new List<Enemy>();
        private readonly List<Enemy> targets = new List<Enemy>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private readonly List<int> rows = new List<int>();
        private float unprocessedTime;
        private float untilWaveMayEnd;
        private int step;
        private int beat;
        private int nextSpawn;

        public TableData Table { get; }
        public Board Board { get; }
        public MatchPhase Phase { get; private set; }
        public int Material { get; private set; }
        /// <summary>How often the king can still take an enemy that reached him.</summary>
        public int KingStrikes { get; private set; }

        /// <summary>Counted from 0. During the build phase this is the wave that comes next.</summary>
        public int WaveIndex { get; private set; }

        public float OwnMoveCooldown { get; private set; }
        public bool CanMakeOwnMove => Phase == MatchPhase.Wave && OwnMoveCooldown <= 0f;
        public bool IsOver => Phase == MatchPhase.Won || Phase == MatchPhase.Lost;
        public Tower King => towers[0];

        /// <summary>How much more the enemies of the next or current wave can take, in percent.</summary>
        public int ExtraHealth => Mathf.RoundToInt((Table.waves[WaveIndex].toughness - 1f) * 100f);

        public IReadOnlyList<Tower> Towers => towers;
        public IReadOnlyList<Enemy> Enemies => enemies;

        /// <summary>The enemies of the current or next wave with the columns they appear on.</summary>
        public IReadOnlyList<PlannedSpawn> Spawns => spawns;

        public event Action<Tower> TowerPlaced;
        public event Action<Tower, bool> TowerRemoved;
        public event Action<Tower> TowerMoved;
        /// <summary>The player has made their own move. Comes after the piece has moved.</summary>
        public event Action<Tower> OwnMoveMade;
        /// <summary>The first enemy is the one the piece aimed at.</summary>
        public event Action<Tower, IReadOnlyList<Enemy>> TowerFired;
        /// <summary>An enemy tried to capture a tough piece, which still stands.</summary>
        public event Action<Tower> TowerHit;
        /// <summary>A boss paralysed all of the player's pieces on this row.</summary>
        public event Action<int> RowStunned;
        /// <summary>A pawn got far enough and was replaced by the second enemy.</summary>
        public event Action<Enemy, Enemy> EnemyPromoted;
        public event Action<Enemy> EnemySpawned;
        public event Action<Enemy> EnemyMoved;
        public event Action<Enemy> EnemyDamaged;
        public event Action<Enemy, EnemyExit> EnemyRemoved;
        public event Action<MatchPhase> PhaseChanged;

        public MatchSimulation(TableData table, int seed)
        {
            Table = table;
            random = new System.Random(seed);
            Board = new Board(table.columns, table.rows, table.buildRows, table.spawnRows, table.kingCell);
            planner = new EnemyPlanner(Board, table.pawnWaitTurns);
            Material = table.startMaterial;
            KingStrikes = table.kingStrikes;

            Tower king = new Tower(table.king);
            towers.Add(king);
            Board.Place(king, table.kingCell);
            PlanWave();
        }

        public bool CanBuyAt(TowerData data, Vector2Int cell)
        {
            return Phase == MatchPhase.Build && Material >= data.cost && Board.IsBuildZone(cell) && Board[cell] == null;
        }

        public bool TryBuy(TowerData data, Vector2Int cell)
        {
            if (!CanBuyAt(data, cell))
            {
                return false;
            }

            Material -= data.cost;
            Tower tower = new Tower(data);
            towers.Add(tower);
            Board.Place(tower, cell);
            TowerPlaced?.Invoke(tower);
            return true;
        }

        /// <summary>True for a square on which an enemy of the next wave will start.</summary>
        public bool IsSpawnMarked(Vector2Int cell)
        {
            return Phase == MatchPhase.Build && cell.y == Board.Rows - 1 && spawns.Exists(spawn => spawn.Column == cell.x);
        }

        public int GetRefund(Tower tower) => Mathf.FloorToInt(tower.Data.cost * Table.sellRefund);

        public bool TrySell(Tower tower)
        {
            if (Phase != MatchPhase.Build || tower.IsKing || tower.Owner != null || !towers.Contains(tower))
            {
                return false;
            }

            Material += GetRefund(tower);
            RemoveTower(tower, false);
            return true;
        }

        public bool StartWave()
        {
            if (Phase != MatchPhase.Build)
            {
                return false;
            }

            step = 0;
            beat = 0;
            nextSpawn = 0;
            unprocessedTime = 0f;
            OwnMoveCooldown = 0f;
            SetPhase(MatchPhase.Wave);
            return true;
        }

        public bool TryOwnMove(Tower tower, Vector2Int target)
        {
            if (!CanMakeOwnMove || tower.IsStunned || !towers.Contains(tower))
            {
                return false;
            }

            Board.CollectOwnMoves(tower, cells);

            if (!cells.Contains(target))
            {
                return false;
            }

            if (Board[target] is Enemy captured)
            {
                RemoveEnemy(captured, EnemyExit.CapturedByPlayer);
            }

            Board.Move(tower, target);
            OwnMoveCooldown = Table.ownMoveCooldown;
            TowerMoved?.Invoke(tower);
            OwnMoveMade?.Invoke(tower);
            UpdatePlans();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (Phase != MatchPhase.Wave)
            {
                return;
            }

            unprocessedTime += deltaTime;

            while (unprocessedTime >= StepLength && Phase == MatchPhase.Wave)
            {
                unprocessedTime -= StepLength;
                Step();
            }
        }

        private void Step()
        {
            OwnMoveCooldown = Mathf.Max(0f, OwnMoveCooldown - StepLength);
            untilWaveMayEnd = Mathf.Max(0f, untilWaveMayEnd - StepLength);

            if (step++ % StepsPerBeat == 0)
            {
                PlayBeat();
            }

            if (Phase != MatchPhase.Wave)
            {
                return;
            }

            ActTowers();

            if (nextSpawn >= spawns.Count && enemies.Count == 0 && untilWaveMayEnd <= 0f)
            {
                FinishWave();
            }
        }

        private void PlayBeat()
        {
            turnOrder.Clear();
            turnOrder.AddRange(enemies);
            turnOrder.Sort((a, b) => a.Cell.y != b.Cell.y ? a.Cell.y.CompareTo(b.Cell.y) : a.Cell.x.CompareTo(b.Cell.x));

            foreach (Enemy enemy in turnOrder)
            {
                if (--enemy.BeatsUntilMove <= 0)
                {
                    enemy.BeatsUntilMove = ToBeats(enemy.Data.secondsPerMove);
                    TakeTurn(enemy);
                }

                if (Phase != MatchPhase.Wave)
                {
                    return;
                }

                if (enemy.IsAlive)
                {
                    UseBossPowers(enemy);
                }
            }

            while (nextSpawn < spawns.Count && spawns[nextSpawn].Beat <= beat &&
                   TrySpawn(spawns[nextSpawn].Enemy, spawns[nextSpawn].Column))
            {
                nextSpawn++;
            }

            beat++;
        }

        private void UseBossPowers(Enemy enemy)
        {
            EnemyData data = enemy.Data;

            if (data.summons.Length > 0 && --enemy.BeatsUntilSummon <= 0)
            {
                enemy.BeatsUntilSummon = ToBeats(data.summonInterval);

                for (int i = 0; i < data.summonCount; i++)
                {
                    TrySpawn(data.summons[random.Next(data.summons.Length)], random.Next(Board.Columns));
                }
            }

            if (data.stunInterval > 0f && --enemy.BeatsUntilStun <= 0)
            {
                enemy.BeatsUntilStun = ToBeats(data.stunInterval);
                StunRow(data.stunLength);
            }
        }

        private void StunRow(float length)
        {
            rows.Clear();

            foreach (Tower tower in towers)
            {
                if (!tower.IsKing && !rows.Contains(tower.Cell.y))
                {
                    rows.Add(tower.Cell.y);
                }
            }

            if (rows.Count == 0)
            {
                return;
            }

            int row = rows[random.Next(rows.Count)];

            foreach (Tower tower in towers)
            {
                if (!tower.IsKing && tower.Cell.y == row)
                {
                    tower.StunnedFor = length;
                }
            }

            RowStunned?.Invoke(row);
        }

        private void TakeTurn(Enemy enemy)
        {
            enemy.Plan = planner.Plan(enemy);
            EnemyPlan plan = enemy.Plan;

            switch (plan.Intent)
            {
                case EnemyIntent.Wait:
                case EnemyIntent.Blocked:
                    enemy.WaitedTurns++;
                    break;
                case EnemyIntent.Check:
                    GiveCheck(enemy);
                    break;
                case EnemyIntent.Move:
                case EnemyIntent.Capture:
                    if (Board[plan.Cell] is Tower captured)
                    {
                        if (++captured.TimesHit < captured.Data.toughness)
                        {
                            TowerHit?.Invoke(captured);
                            break;
                        }

                        RemoveTower(captured, true);
                    }

                    Board.Move(enemy, plan.Cell);
                    enemy.WaitedTurns = 0;
                    EnemyMoved?.Invoke(enemy);

                    if (enemy.Data.promotesTo != null && enemy.Cell.y <= enemy.Data.promotionRow)
                    {
                        Promote(enemy);
                    }
                    else if (enemy.Data.behaviour == EnemyBehaviour.MarchForward && enemy.Cell.y == 0)
                    {
                        enemy.HasTurned = true;
                    }

                    break;
            }

            UpdatePlans();
        }

        private void Promote(Enemy pawn)
        {
            Vector2Int cell = pawn.Cell;
            pawn.Removed = true;
            enemies.Remove(pawn);
            Board.Remove(pawn);
            Enemy promoted = CreateEnemy(pawn.Data.promotesTo, cell);
            EnemyPromoted?.Invoke(pawn, promoted);
        }

        private void GiveCheck(Enemy enemy)
        {
            if (enemy.Data.isBoss || KingStrikes <= 0)
            {
                SetPhase(MatchPhase.Lost);
                return;
            }

            // The king captures like in chess: he takes the square and stays there until the wave is over.
            KingStrikes--;
            untilWaveMayEnd = PauseAfterStrike;
            RemoveEnemy(enemy, EnemyExit.StruckByKing);
            MoveKing(enemy.Cell);

            // Whoever he now stands next to needs a full turn first, so one strike never triggers the next at once.
            foreach (Enemy other in enemies)
            {
                if (Board.IsNextToKing(other.Cell))
                {
                    // Enemies later in this beat still count it down.
                    bool comesLater = turnOrder.IndexOf(other) > turnOrder.IndexOf(enemy);
                    other.BeatsUntilMove = ToBeats(other.Data.secondsPerMove) + (comesLater ? 1 : 0);
                }
            }
        }

        private void MoveKing(Vector2Int cell)
        {
            Board.Move(King, cell);
            TowerMoved?.Invoke(King);
        }

        private void ActTowers()
        {
            // Pieces sent out during this step join the list, but act from the next step on.
            int count = towers.Count;

            for (int i = 0; i < count; i++)
            {
                Tower tower = towers[i];

                if (tower.IsStunned)
                {
                    tower.StunnedFor = Mathf.Max(0f, tower.StunnedFor - StepLength);
                    continue;
                }

                if (tower.Data.secondsPerStep > 0f)
                {
                    March(tower);
                }

                tower.Cooldown = Mathf.Max(0f, tower.Cooldown - StepLength);

                // Tolerance keeps rounding from delaying a shot by a whole step.
                if (tower.Cooldown > 0.001f)
                {
                    continue;
                }

                if (tower.Data.attackMode == AttackMode.Summon ? TrySummon(tower) : TryFire(tower))
                {
                    tower.Cooldown = tower.Data.secondsPerShot;
                }
            }
        }

        private bool TryFire(Tower tower)
        {
            CollectTargets(tower);

            if (targets.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < targets.Count; i++)
            {
                bool isSplash = i > 0 && tower.Data.attackMode == AttackMode.Bomb;
                targets[i].TakeDamage(isSplash ? tower.Data.splashDamage : tower.Data.damage);
            }

            TowerFired?.Invoke(tower, targets);

            foreach (Enemy enemy in targets)
            {
                EnemyDamaged?.Invoke(enemy);

                if (enemy.Health <= 0f)
                {
                    RemoveEnemy(enemy, EnemyExit.Shot);
                }
            }

            return true;
        }

        /// <summary>Sends out a soldier to the first free square ahead: straight, then to the sides.</summary>
        private bool TrySummon(Tower tower)
        {
            int summoned = 0;

            foreach (Tower other in towers)
            {
                summoned += other.Owner == tower ? 1 : 0;
            }

            if (summoned >= tower.Data.maxSummoned)
            {
                return false;
            }

            foreach (int side in SoldierSides)
            {
                Vector2Int cell = tower.Cell + new Vector2Int(side, 1);

                if (!Board.Contains(cell) || Board.IsSpawnZone(cell) || Board[cell] != null)
                {
                    continue;
                }

                Tower soldier = new Tower(tower.Data.summon, tower);
                towers.Add(soldier);
                Board.Place(soldier, cell);
                TowerPlaced?.Invoke(soldier);
                UpdatePlans();
                return true;
            }

            return false;
        }

        /// <summary>Soldiers walk ahead until somebody stands in their way.</summary>
        private void March(Tower tower)
        {
            tower.UntilStep -= StepLength;
            Vector2Int ahead = tower.Cell + Vector2Int.up;

            if (tower.UntilStep > 0.001f || !Board.Contains(ahead) || Board.IsSpawnZone(ahead) || Board[ahead] != null)
            {
                return;
            }

            tower.UntilStep = tower.Data.secondsPerStep;
            Board.Move(tower, ahead);
            TowerMoved?.Invoke(tower);
            UpdatePlans();
        }

        private void CollectTargets(Tower tower)
        {
            targets.Clear();
            Board.CollectAttackCells(tower.Data, tower.Cell, cells);

            foreach (Vector2Int cell in cells)
            {
                if (Board[cell] is Enemy enemy)
                {
                    targets.Add(enemy);
                }
            }

            if (tower.Data.attackMode != AttackMode.AllInPattern && targets.Count > 0)
            {
                Enemy best = targets[0];

                foreach (Enemy enemy in targets)
                {
                    if (enemy.Cell.y < best.Cell.y || (enemy.Cell.y == best.Cell.y && enemy.Health < best.Health))
                    {
                        best = enemy;
                    }
                }

                targets.Clear();
                targets.Add(best);

                if (tower.Data.attackMode == AttackMode.Bomb)
                {
                    AddNeighbours(best.Cell);
                }
            }
        }

        private void AddNeighbours(Vector2Int center)
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    if ((x != 0 || y != 0) && Board[center + new Vector2Int(x, y)] is Enemy enemy)
                    {
                        targets.Add(enemy);
                    }
                }
            }
        }

        private void FinishWave()
        {
            for (int i = towers.Count - 1; i >= 0; i--)
            {
                towers[i].StunnedFor = 0f;

                if (towers[i].Owner != null)
                {
                    RemoveTower(towers[i], false);
                }
            }

            if (Board.KingCell != Board.KingHome)
            {
                MoveKing(Board.KingHome);
            }

            Material += Table.waveBonusBase + Table.waveBonusPerWave * (WaveIndex + 1);

            if (WaveIndex + 1 >= Table.waves.Count)
            {
                SetPhase(MatchPhase.Won);
                return;
            }

            WaveIndex++;
            PlanWave();
            SetPhase(MatchPhase.Build);
        }

        private void PlanWave()
        {
            spawns.Clear();
            List<int> columns = new List<int>();

            foreach (WaveGroup group in Table.waves[WaveIndex].groups)
            {
                for (int i = 0; i < group.count; i++)
                {
                    int spawnBeat = Mathf.RoundToInt((group.startDelay + i * group.spawnInterval) / BeatLength);

                    if (group.columns.Length > 0)
                    {
                        spawns.Add(new PlannedSpawn(spawnBeat, group.enemy, group.columns[i % group.columns.Length]));
                        continue;
                    }

                    if (columns.Count == 0)
                    {
                        for (int column = 0; column < Board.Columns; column++)
                        {
                            columns.Add(column);
                        }
                    }

                    // Every column is used once before one repeats, so waves spread out evenly.
                    int pick = random.Next(columns.Count);
                    spawns.Add(new PlannedSpawn(spawnBeat, group.enemy, columns[pick]));
                    columns.RemoveAt(pick);
                }
            }

            spawns.Sort(PlannedSpawn.ByBeat);
        }

        private bool TrySpawn(EnemyData data, int preferredColumn)
        {
            for (int row = Board.Rows - 1; row >= Board.Rows - Board.SpawnRows; row--)
            {
                for (int offset = 0; offset < Board.Columns; offset++)
                {
                    Vector2Int cell = new Vector2Int((preferredColumn + offset) % Board.Columns, row);

                    if (Board[cell] != null)
                    {
                        continue;
                    }

                    Enemy enemy = CreateEnemy(data, cell);
                    EnemySpawned?.Invoke(enemy);
                    return true;
                }
            }

            return false;
        }

        private Enemy CreateEnemy(EnemyData data, Vector2Int cell)
        {
            Enemy enemy = new Enemy(data, Table.waves[WaveIndex].toughness)
            {
                BeatsUntilMove = ToBeats(data.secondsPerMove),
                BeatsUntilSummon = ToBeats(data.summonInterval),
                BeatsUntilStun = ToBeats(data.stunInterval)
            };
            enemies.Add(enemy);
            Board.Place(enemy, cell);
            UpdatePlans();
            return enemy;
        }

        private void RemoveTower(Tower tower, bool captured)
        {
            towers.Remove(tower);
            Board.Remove(tower);
            TowerRemoved?.Invoke(tower, captured);
        }

        private void RemoveEnemy(Enemy enemy, EnemyExit exit)
        {
            enemy.Removed = true;
            enemies.Remove(enemy);
            Board.Remove(enemy);

            if (exit != EnemyExit.StruckByKing)
            {
                Material += enemy.Data.reward;
            }

            UpdatePlans();
            EnemyRemoved?.Invoke(enemy, exit);
        }

        private void UpdatePlans()
        {
            foreach (Enemy enemy in enemies)
            {
                enemy.Plan = planner.Plan(enemy);
            }
        }

        private void SetPhase(MatchPhase phase)
        {
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        private static int ToBeats(float seconds) => Mathf.Max(1, Mathf.RoundToInt(seconds / BeatLength));
    }
}
