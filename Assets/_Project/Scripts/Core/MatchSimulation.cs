using System;
using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Core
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
        GaveCheck
    }

    /// <summary>
    /// The complete rules of a match without any visuals. Views listen to its events,
    /// tests run it directly at any speed.
    /// </summary>
    public sealed class MatchSimulation
    {
        public const float BeatLength = 0.5f;
        private const int StepsPerBeat = 10;
        private const float StepLength = BeatLength / StepsPerBeat;

        private readonly System.Random random;
        private readonly EnemyPlanner planner;
        private readonly List<Tower> towers = new List<Tower>();
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<PlannedSpawn> spawns = new List<PlannedSpawn>();
        private readonly List<Enemy> turnOrder = new List<Enemy>();
        private readonly List<Enemy> targets = new List<Enemy>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private float unprocessedTime;
        private int step;
        private int beat;
        private int nextSpawn;

        public TableData Table { get; }
        public Board Board { get; }
        public MatchPhase Phase { get; private set; }
        public int Material { get; private set; }
        public int Lives { get; private set; }

        /// <summary>Counted from 0. During the build phase this is the wave that comes next.</summary>
        public int WaveIndex { get; private set; }

        public float OwnMoveCooldown { get; private set; }
        public bool CanMakeOwnMove => Phase == MatchPhase.Wave && OwnMoveCooldown <= 0f;
        public bool IsOver => Phase == MatchPhase.Won || Phase == MatchPhase.Lost;
        public Tower King => towers[0];
        public IReadOnlyList<Tower> Towers => towers;
        public IReadOnlyList<Enemy> Enemies => enemies;

        /// <summary>The enemies of the current or next wave with the columns they appear on.</summary>
        public IReadOnlyList<PlannedSpawn> Spawns => spawns;

        public event Action<Tower> TowerPlaced;
        public event Action<Tower, bool> TowerRemoved;
        public event Action<Tower> TowerMoved;
        public event Action<Tower, IReadOnlyList<Enemy>> TowerFired;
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
            Lives = table.lives;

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

        public int GetRefund(Tower tower) => Mathf.FloorToInt(tower.Data.cost * Table.sellRefund);

        public bool TrySell(Tower tower)
        {
            if (Phase != MatchPhase.Build || tower.IsKing || !towers.Contains(tower))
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
            if (!CanMakeOwnMove || !towers.Contains(tower))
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

            if (step++ % StepsPerBeat == 0)
            {
                PlayBeat();
            }

            if (Phase != MatchPhase.Wave)
            {
                return;
            }

            FireTowers();

            if (nextSpawn >= spawns.Count && enemies.Count == 0)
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

                if (enemy.IsAlive && enemy.Data.summon != null && --enemy.BeatsUntilSummon <= 0)
                {
                    enemy.BeatsUntilSummon = ToBeats(enemy.Data.summonInterval);

                    for (int i = 0; i < enemy.Data.summonCount; i++)
                    {
                        TrySpawn(enemy.Data.summon, random.Next(Board.Columns));
                    }
                }
            }

            while (nextSpawn < spawns.Count && spawns[nextSpawn].Beat <= beat &&
                   TrySpawn(spawns[nextSpawn].Enemy, spawns[nextSpawn].Column))
            {
                nextSpawn++;
            }

            beat++;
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
                        RemoveTower(captured, true);
                    }

                    Board.Move(enemy, plan.Cell);
                    enemy.WaitedTurns = 0;
                    EnemyMoved?.Invoke(enemy);

                    if (plan.BreaksThrough)
                    {
                        GiveCheck(enemy);
                    }

                    break;
            }

            UpdatePlans();
        }

        private void GiveCheck(Enemy enemy)
        {
            Lives = enemy.Data.isBoss ? 0 : Lives - 1;
            RemoveEnemy(enemy, EnemyExit.GaveCheck);

            if (Lives <= 0)
            {
                SetPhase(MatchPhase.Lost);
            }
        }

        private void FireTowers()
        {
            foreach (Tower tower in towers)
            {
                tower.Cooldown = Mathf.Max(0f, tower.Cooldown - StepLength);

                // Tolerance keeps rounding from delaying a shot by a whole step.
                if (tower.Cooldown > 0.001f)
                {
                    continue;
                }

                CollectTargets(tower);

                if (targets.Count == 0)
                {
                    continue;
                }

                tower.Cooldown = tower.Data.secondsPerShot;

                foreach (Enemy enemy in targets)
                {
                    enemy.TakeDamage(tower.Data.damage);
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
            }
        }

        private void CollectTargets(Tower tower)
        {
            targets.Clear();
            Board.CollectAttackCells(tower.Data.attack, tower.Cell, cells);

            foreach (Vector2Int cell in cells)
            {
                if (Board[cell] is Enemy enemy)
                {
                    targets.Add(enemy);
                }
            }

            if (tower.Data.attackMode == AttackMode.SingleTarget && targets.Count > 1)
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
            }
        }

        private void FinishWave()
        {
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
                    if (columns.Count == 0)
                    {
                        for (int column = 0; column < Board.Columns; column++)
                        {
                            columns.Add(column);
                        }
                    }

                    // Every column is used once before one repeats, so waves spread out evenly.
                    int pick = random.Next(columns.Count);
                    int spawnBeat = Mathf.RoundToInt((group.startDelay + i * group.spawnInterval) / BeatLength);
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

                    Enemy enemy = new Enemy(data)
                    {
                        BeatsUntilMove = ToBeats(data.secondsPerMove),
                        BeatsUntilSummon = ToBeats(data.summonInterval)
                    };
                    enemies.Add(enemy);
                    Board.Place(enemy, cell);
                    UpdatePlans();
                    EnemySpawned?.Invoke(enemy);
                    return true;
                }
            }

            return false;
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

            if (exit != EnemyExit.GaveCheck)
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
