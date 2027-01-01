using System.Collections.Generic;
using System.Linq;
using YourMoveStranger.Core;
using NUnit.Framework;
using UnityEngine;

namespace YourMoveStranger.Tests
{
    /// <summary>Checks the rules from DESIGN.md on small hand-made tables, independent of the balancing data.</summary>
    public sealed class MatchSimulationTests
    {
        private static readonly Vector2Int[] KnightJumps =
        {
            new Vector2Int(1, 2), new Vector2Int(2, 1), new Vector2Int(2, -1), new Vector2Int(1, -2),
            new Vector2Int(-1, -2), new Vector2Int(-2, -1), new Vector2Int(-2, 1), new Vector2Int(-1, 2)
        };

        private static readonly Vector2Int[] Straight =
        {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };

        private static readonly Vector2Int[] Diagonal =
        {
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1)
        };

        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            created.ForEach(Object.DestroyImmediate);
            created.Clear();
        }

        [Test]
        public void EnemyPawnWalksStraightThenTurnsToTheKing()
        {
            MatchSimulation match = StartMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down)), out Enemy pawn, 0);
            List<Vector2Int> way = new List<Vector2Int>();
            match.EnemyMoved += enemy => way.Add(enemy.Cell);

            Run(match, 60f);

            Assert.That(way.Where(cell => cell.y > 0).All(cell => cell.x == 0), "It must not leave its column before the last row.");
            Assert.That(way.Last(), Is.EqualTo(new Vector2Int(3, 0)), "It walks along the last row up to the king.");
            Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 1));
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Won), "A strike must not stop the wave from ending.");
        }

        [Test]
        public void KingTakesTheSquareAndReturnsAfterTheWave()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Rook, new MovePattern(4, Straight)), 2);
            match.Table.waves[0].groups[0].spawnInterval = 30f;
            match = new MatchSimulation(match.Table, 1);
            Vector2Int struck = default;
            match.EnemyRemoved += (enemy, exit) => struck = exit == EnemyExit.StruckByKing ? enemy.Cell : struck;
            match.StartWave();

            for (float time = 0f; time < 29f; time += 0.05f)
            {
                match.Tick(0.05f);
            }

            Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 1));
            Assert.That(struck, Is.Not.EqualTo(match.Table.kingCell));
            Assert.That(match.King.Cell, Is.EqualTo(struck), "He stays where he struck while the wave runs.");
            Assert.That(match.Board.KingCell, Is.EqualTo(struck), "Enemies must look for him there.");

            Run(match, 120f);
            Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 2));
            Assert.That(match.King.Cell, Is.EqualTo(match.Table.kingCell));
            Assert.That(match.Board[match.Table.kingCell], Is.EqualTo(match.King));
        }

        [Test]
        public void EnemyAfterTheLastStrikeIsCheckmate()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Rook, new MovePattern(4, Straight)), 4);
            match.Table.kingStrikes = 3;
            match = new MatchSimulation(match.Table, 1);
            int struck = 0;
            match.EnemyRemoved += (_, exit) => struck += exit == EnemyExit.StruckByKing ? 1 : 0;
            match.StartWave();
            Run(match, 120f);

            Assert.That(struck, Is.EqualTo(3));
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Lost));
        }

        [Test]
        public void StrikesNeverFollowEachOtherAtOnce()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                MatchSimulation match = CreateMatch(Enemy(PieceType.Rook, new MovePattern(4, Straight)), 8, seed);
                float now = 0f;
                float last = -10f;
                float shortest = 10f;
                match.EnemyRemoved += (_, _) =>
                {
                    shortest = Mathf.Min(shortest, now - last);
                    last = now;
                };
                match.StartWave();

                for (; now < 120f; now += 0.05f)
                {
                    match.Tick(0.05f);
                }

                Assert.That(shortest, Is.GreaterThan(0.9f), $"Seed {seed}: no time to react.");
            }
        }

        [Test]
        public void OwnPieceCannotTakeTheSquareOfTheAbsentKing()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Rook, new MovePattern(4, Straight)), 2);
            match.Table.waves[0].groups[0].spawnInterval = 40f;
            match = new MatchSimulation(match.Table, 1);
            TowerData rook = Tower(PieceType.Rook, 0f);
            rook.ownMove = new MovePattern(14, Straight);
            match.TryBuy(rook, new Vector2Int(0, 0));
            match.StartWave();

            for (float time = 0f; time < 35f; time += 0.05f)
            {
                match.Tick(0.05f);
            }

            Assert.That(match.King.Cell, Is.Not.EqualTo(match.Table.kingCell));
            Assert.That(match.TryOwnMove(match.Towers[1], match.Table.kingCell), Is.False);
        }

        [Test]
        public void EnemyPawnWaitsThreeTurnsThenCaptures()
        {
            TowerData blocker = Tower(PieceType.Bishop, 0f);
            MatchSimulation match = CreateMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down)));
            int column = match.Spawns[0].Column;
            match.TryBuy(blocker, new Vector2Int(column, 5));
            match.StartWave();

            int captures = 0;
            float blockedSince = -1f;
            float capturedAt = -1f;
            match.TowerRemoved += (tower, captured) => captures += captured ? 1 : 0;

            for (float time = 0f; time < 60f && captures == 0; time += 0.05f)
            {
                match.Tick(0.05f);

                if (blockedSince < 0f && match.Enemies.Count > 0 && match.Enemies[0].Plan.Intent == EnemyIntent.Blocked)
                {
                    blockedSince = time;
                }

                capturedAt = time;
            }

            Assert.That(captures, Is.EqualTo(1));
            Assert.That(capturedAt - blockedSince, Is.EqualTo(4f).Within(0.2f), "Three turns of waiting, capture on the fourth.");
        }

        [Test]
        public void EnemyWalksAroundPiecesWhileAWayIsFree()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Rook, new MovePattern(1, Straight)));

            for (int column = 0; column < 7; column++)
            {
                match.TryBuy(Tower(PieceType.Bishop, 0f), new Vector2Int(column, 4));
            }

            int captures = 0;
            match.TowerRemoved += (tower, captured) => captures++;
            match.StartWave();
            Run(match, 120f);

            Assert.That(captures, Is.Zero);
            Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 1), "It must have reached the king through the gap.");
        }

        [Test]
        public void EnemyCapturesWhenNoWayIsFree()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Rook, new MovePattern(1, Straight)));

            for (int column = 0; column < 8; column++)
            {
                match.TryBuy(Tower(PieceType.Bishop, 0f), new Vector2Int(column, 4));
            }

            int captures = 0;
            match.TowerRemoved += (tower, captured) => captures++;
            match.StartWave();
            Run(match, 120f);

            Assert.That(captures, Is.EqualTo(1));
            Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 1));
        }

        [TestCase(PieceType.Knight)]
        [TestCase(PieceType.Bishop)]
        [TestCase(PieceType.Rook)]
        public void EveryPieceReachesTheKingFromEveryColumn(PieceType type)
        {
            MovePattern pattern = type == PieceType.Knight ? new MovePattern(1, KnightJumps)
                : type == PieceType.Bishop ? new MovePattern(3, Diagonal)
                : new MovePattern(4, Straight);

            for (int seed = 0; seed < 30; seed++)
            {
                MatchSimulation match = CreateMatch(Enemy(type, pattern), 1, seed);
                match.StartWave();
                Run(match, 120f);
                Assert.That(match.Phase, Is.EqualTo(MatchPhase.Won), $"Seed {seed} never finished.");
                Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 1));
            }
        }

        [Test]
        public void PawnIsPromotedOnTheFourthRow()
        {
            EnemyData pawn = Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down));
            pawn.promotesTo = Enemy(PieceType.Queen, new MovePattern(3, Straight));
            MatchSimulation match = StartMatch(pawn, out _, 0);
            Vector2Int cell = default;
            match.EnemyPromoted += (_, queen) => cell = queen.Cell;

            Run(match, 60f);

            Assert.That(cell, Is.EqualTo(new Vector2Int(0, 3)));
            Assert.That(match.KingStrikes, Is.EqualTo(match.Table.kingStrikes - 1), "The queen goes on to the king.");
        }

        [Test]
        public void BombFliesOverPiecesAndSplashes()
        {
            EnemyData target = Enemy(PieceType.Rook, new MovePattern(1, Straight));
            target.maxHealth = 1000f;
            target.secondsPerMove = 100f;
            MatchSimulation match = CreateMatch(target, 3);
            match.Table.waves[0].groups[0].columns = new[] { 3, 4, 2 };
            match.Table.waves[0].groups[0].spawnInterval = 0f;
            match = new MatchSimulation(match.Table, 1);
            TowerData bishop = Tower(PieceType.Bishop, 30f);
            bishop.attackMode = AttackMode.Bomb;
            bishop.splashDamage = 15f;
            bishop.attack = new MovePattern(14, Diagonal);
            bishop.secondsPerShot = 100f;
            List<Vector2Int> cells = new List<Vector2Int>();
            match.TryBuy(Tower(PieceType.Pawn, 0f), new Vector2Int(1, 2));
            match.Board.CollectAttackCells(bishop, new Vector2Int(0, 1), cells);
            Assert.That(cells.Contains(new Vector2Int(2, 3)), Is.True, "Bombs fly over the player's own pieces.");
            Assert.That(cells.Contains(new Vector2Int(1, 2)), Is.False);

            bishop.attack = new MovePattern(14, Vector2Int.up);
            match.TryBuy(bishop, new Vector2Int(3, 3));
            match.StartWave();
            Run(match, 2f);

            Assert.That(match.Enemies.Count, Is.EqualTo(3));
            Assert.That(match.Enemies.Sum(enemy => enemy.MaxHealth - enemy.Health), Is.EqualTo(60f), "30 for the target and 15 for each of its two neighbours.");
        }

        [Test]
        public void QueenSendsOutALimitedNumberOfSoldiersThatLeaveAfterTheWave()
        {
            EnemyData enemy = Enemy(PieceType.Rook, new MovePattern(1, Straight));
            enemy.secondsPerMove = 3f;
            MatchSimulation match = CreateMatch(enemy);
            TowerData soldier = Tower(PieceType.Pawn, 0f);
            soldier.secondsPerStep = 1f;
            TowerData queen = Tower(PieceType.Queen, 0f);
            queen.attackMode = AttackMode.Summon;
            queen.secondsPerShot = 2f;
            queen.summon = soldier;
            queen.maxSummoned = 3;
            match.TryBuy(queen, new Vector2Int(0, 1));
            match.StartWave();
            int most = 0;

            for (float time = 0f; time < 120f && match.Phase == MatchPhase.Wave; time += 0.05f)
            {
                match.Tick(0.05f);
                most = Mathf.Max(most, match.Towers.Count(tower => tower.Owner != null));
            }

            Assert.That(most, Is.EqualTo(3));
            Assert.That(match.Towers.Any(tower => tower.Owner != null), Is.False);
        }

        [Test]
        public void ToughPieceStandsUntilItIsHitOften()
        {
            TowerData blocker = Tower(PieceType.Pawn, 0f);
            blocker.toughness = 2;
            MatchSimulation match = CreateMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down)));
            match.TryBuy(blocker, new Vector2Int(match.Spawns[0].Column, 5));
            int hits = 0;
            int captures = 0;
            match.TowerHit += _ => hits++;
            match.TowerRemoved += (_, captured) => captures += captured ? 1 : 0;
            match.StartWave();
            Run(match, 60f);

            Assert.That(hits, Is.EqualTo(1));
            Assert.That(captures, Is.EqualTo(1));
        }

        [Test]
        public void BossParalysesOneRowForAWhile()
        {
            EnemyData boss = Enemy(PieceType.King, new MovePattern(1, Straight));
            boss.secondsPerMove = 100f;
            boss.maxHealth = 1000f;
            boss.stunInterval = 5f;
            boss.stunLength = 3f;
            MatchSimulation match = CreateMatch(boss);
            match.TryBuy(Tower(PieceType.Bishop, 0f), new Vector2Int(1, 4));
            int row = -1;
            match.RowStunned += value => row = value;
            match.StartWave();
            Run(match, 6f);
            Tower tower = match.Towers[1];

            Assert.That(row, Is.EqualTo(4));
            Assert.That(tower.IsStunned, Is.True);
            Assert.That(match.King.IsStunned, Is.False);
            Run(match, 3f);
            Assert.That(tower.IsStunned, Is.False);
        }

        [Test]
        public void EnemyNextToTheKingWaitsOneTurnBeforeCheck()
        {
            MatchSimulation match = StartMatch(Enemy(PieceType.Rook, new MovePattern(4, Straight)), out _, 0);
            float arrived = -1f;
            float check = -1f;
            match.EnemyRemoved += (enemy, exit) => check = 0f;

            for (float time = 0f; time < 60f && check < 0f; time += 0.05f)
            {
                match.Tick(0.05f);

                if (arrived < 0f && match.Enemies.Count > 0 && match.Board.IsNextToKing(match.Enemies[0].Cell))
                {
                    arrived = time;
                }

                if (check >= 0f)
                {
                    check = time;
                }
            }

            Assert.That(check - arrived, Is.EqualTo(1f).Within(0.1f));
        }

        [Test]
        public void BossReachingTheKingEndsTheMatch()
        {
            EnemyData boss = Enemy(PieceType.Rook, new MovePattern(1, Straight));
            boss.isBoss = true;
            MatchSimulation match = CreateMatch(boss);
            match.StartWave();
            Run(match, 120f);
            Assert.That(match.Phase, Is.EqualTo(MatchPhase.Lost));
        }

        [Test]
        public void PlannedMoveIsAlwaysTheMoveThatHappens()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Knight, new MovePattern(1, KnightJumps)), 12);
            match.TryBuy(Tower(PieceType.Bishop, 0f), new Vector2Int(3, 1));
            match.TryBuy(Tower(PieceType.Bishop, 0f), new Vector2Int(4, 2));
            Dictionary<Enemy, Vector2Int> planned = new Dictionary<Enemy, Vector2Int>();
            int wrong = 0;
            int moves = 0;
            match.EnemyMoved += enemy =>
            {
                moves++;
                wrong += planned.TryGetValue(enemy, out Vector2Int cell) && cell != enemy.Cell ? 1 : 0;
            };
            match.StartWave();

            for (int i = 0; i < 2400; i++)
            {
                planned.Clear();

                foreach (Enemy enemy in match.Enemies)
                {
                    planned[enemy] = enemy.Plan.Cell;
                }

                match.Tick(0.05f);
            }

            Assert.That(moves, Is.GreaterThan(20));
            Assert.That(wrong, Is.LessThanOrEqualTo(moves / 10), "Only a square another enemy takes in the same beat may change a plan.");
        }

        [Test]
        public void OwnMoveCapturesAndStartsCooldown()
        {
            EnemyData walker = Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down));
            walker.reward = 5;
            MatchSimulation match = CreateMatch(walker);
            int column = match.Spawns[0].Column;
            TowerData rook = Tower(PieceType.Rook, 0f);
            rook.ownMove = new MovePattern(14, Straight);
            Vector2Int home = new Vector2Int(column, 0);
            home = home == match.Table.kingCell ? new Vector2Int(column, 2) : home;
            match.TryBuy(rook, home);
            Tower tower = match.Towers.Last();
            Assert.That(match.TryOwnMove(tower, home + Vector2Int.up), Is.False, "No own move before the wave.");

            match.StartWave();

            while (match.Enemies.Count == 0 || match.Board.IsSpawnZone(match.Enemies[0].Cell))
            {
                match.Tick(0.05f);
            }

            int material = match.Material;
            Vector2Int target = match.Enemies[0].Cell;
            Assert.That(match.TryOwnMove(tower, target), Is.True);
            Assert.That(tower.Cell, Is.EqualTo(target));
            Assert.That(match.Enemies, Is.Empty);
            Assert.That(match.Material, Is.EqualTo(material + 5));
            Assert.That(match.CanMakeOwnMove, Is.False);
        }

        [Test]
        public void APawnStepsStraightAndCapturesDiagonally()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down)));
            int column = match.Spawns[0].Column;
            int beside = column == 0 ? 1 : column - 1;
            TowerData pawn = Tower(PieceType.Pawn, 0f);
            pawn.ownMove = new MovePattern(1, Vector2Int.up);
            pawn.capturesDifferently = true;
            pawn.ownCapture = new MovePattern(1, new Vector2Int(-1, 1), new Vector2Int(1, 1));
            match.TryBuy(pawn, new Vector2Int(beside, 6));
            Tower tower = match.Towers.Last();
            List<Vector2Int> moves = new List<Vector2Int>();
            match.StartWave();

            while (match.Enemies.Count == 0 || match.Enemies[0].Cell.y > 7)
            {
                match.Board.CollectOwnMoves(tower, moves);
                Assert.That(moves, Is.EqualTo(new[] { new Vector2Int(beside, 7) }), "Nothing to capture yet.");
                match.Tick(0.05f);
            }

            match.Board.CollectOwnMoves(tower, moves);
            Assert.That(moves, Is.EquivalentTo(new[] { new Vector2Int(beside, 7), new Vector2Int(column, 7) }));
        }

        [Test]
        public void OwnMoveCannotCaptureABoss()
        {
            EnemyData boss = Enemy(PieceType.Rook, new MovePattern(1, Straight));
            boss.isBoss = true;
            MatchSimulation match = CreateMatch(boss);
            TowerData rook = Tower(PieceType.Rook, 0f);
            rook.ownMove = new MovePattern(14, Straight);
            match.TryBuy(rook, new Vector2Int(match.Spawns[0].Column, 6));
            Tower tower = match.Towers.Last();
            match.StartWave();

            while (match.Enemies.Count == 0 || match.Board.IsSpawnZone(match.Enemies[0].Cell))
            {
                match.Tick(0.05f);
            }

            Assert.That(match.TryOwnMove(tower, match.Enemies[0].Cell), Is.False);
        }

        [Test]
        public void ArmorReducesDamageButNeverToZero()
        {
            EnemyData data = Enemy(PieceType.Rook, new MovePattern(1, Straight));
            data.armor = 5f;
            StartMatch(data, out Enemy enemy, 0);
            enemy.TakeDamage(20f);
            enemy.TakeDamage(3f);
            Assert.That(enemy.Health, Is.EqualTo(data.maxHealth - 16f));
        }

        [TestCase(false, 2.5f)]
        [TestCase(true, 1f)]
        public void ToughWavesRaiseTheHealthOfAllButBosses(bool isBoss, float expected)
        {
            EnemyData data = Enemy(PieceType.Rook, new MovePattern(1, Straight));
            data.isBoss = isBoss;
            MatchSimulation match = CreateMatch(data);
            match.Table.waves[0].toughness = 2.5f;
            match.StartWave();
            match.Tick(1f);
            Assert.That(match.Enemies[0].MaxHealth, Is.EqualTo(data.maxHealth * expected));
            Assert.That(match.Enemies[0].Health, Is.EqualTo(match.Enemies[0].MaxHealth));
        }

        [Test]
        public void ExtraHealthTellsHowMuchTougherTheWaveIs()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down)));
            Assert.That(match.ExtraHealth, Is.Zero);

            match.Table.waves[0].toughness = 1.35f;
            Assert.That(match.ExtraHealth, Is.EqualTo(35));
        }

        [Test]
        public void OnlyTheSquaresOfTheNextWaveAreMarked()
        {
            MatchSimulation match = CreateMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down)));
            Vector2Int start = new Vector2Int(match.Spawns[0].Column, match.Board.Rows - 1);

            Assert.That(match.IsSpawnMarked(start));
            Assert.That(match.IsSpawnMarked(start + Vector2Int.down), Is.False);
            Assert.That(match.IsSpawnMarked(new Vector2Int((start.x + 1) % match.Board.Columns, start.y)), Is.False);

            match.StartWave();
            Assert.That(match.IsSpawnMarked(start), Is.False, "The marks are gone while the wave runs.");
        }

        [Test]
        public void OwnPiecesBlockAttackLinesButKnightsJump()
        {
            Board board = CreateMatch(Enemy(PieceType.Pawn, new MovePattern(1, Vector2Int.down))).Board;
            List<Vector2Int> cells = new List<Vector2Int>();
            // The king on e1 blocks the first row.
            board.CollectAttackCells(AttackWith(new MovePattern(14, Straight)), new Vector2Int(2, 0), cells);
            Assert.That(cells, Has.Member(new Vector2Int(3, 0)));
            Assert.That(cells, Has.No.Member(new Vector2Int(5, 0)));
            board.CollectAttackCells(AttackWith(new MovePattern(1, KnightJumps)), new Vector2Int(4, 1), cells);
            Assert.That(cells, Has.Member(new Vector2Int(5, 3)));
        }

        private static void Run(MatchSimulation match, float seconds)
        {
            for (float time = 0f; time < seconds; time += 0.05f)
            {
                match.Tick(0.05f);
            }
        }

        /// <summary>Starts a one-enemy match whose enemy walks down the given column.</summary>
        private MatchSimulation StartMatch(EnemyData enemy, out Enemy spawned, int column)
        {
            for (int seed = 0; seed < 500; seed++)
            {
                MatchSimulation match = CreateMatch(enemy, 1, seed);

                if (match.Spawns[0].Column != column)
                {
                    continue;
                }

                match.StartWave();
                match.Tick(0.05f);
                spawned = match.Enemies[0];
                return match;
            }

            throw new AssertionException("No seed produced the column.");
        }

        private MatchSimulation CreateMatch(EnemyData enemy, int count = 1, int seed = 1)
        {
            TableData table = Create<TableData>();
            table.king = Tower(PieceType.King, 0f);
            table.startMaterial = 1000;
            table.kingStrikes = count + 2;
            WaveData wave = new WaveData();
            wave.groups.Add(new WaveGroup { enemy = enemy, count = count });
            table.waves.Add(wave);
            return new MatchSimulation(table, seed);
        }

        private TowerData Tower(PieceType type, float damage)
        {
            TowerData data = Create<TowerData>();
            data.type = type;
            data.damage = damage;
            data.attack = new MovePattern(1);
            data.ownMove = new MovePattern(1);
            return data;
        }

        private TowerData AttackWith(MovePattern attack)
        {
            TowerData data = Tower(PieceType.Rook, 0f);
            data.attack = attack;
            return data;
        }

        private EnemyData Enemy(PieceType type, MovePattern move)
        {
            EnemyData data = Create<EnemyData>();
            data.type = type;
            data.behaviour = type == PieceType.Pawn ? EnemyBehaviour.MarchForward : EnemyBehaviour.HuntKing;
            data.move = move;
            data.maxHealth = 1000f;
            data.secondsPerMove = 1f;
            return data;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T instance = ScriptableObject.CreateInstance<T>();
            created.Add(instance);
            return instance;
        }
    }
}
