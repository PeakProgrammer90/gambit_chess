using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Core
{
    /// <summary>
    /// Decides the next move of each enemy with a breadth-first search over that enemy's own chess moves.
    /// Enemies walk around the player's pieces. Only when no way is free do they capture what blocks them.
    /// </summary>
    public sealed class EnemyPlanner
    {
        private const int Unreachable = int.MaxValue;

        private sealed class DistanceFields
        {
            public int TowerVersion = -1;
            public int[,] AroundTowers;
            public int[,] ThroughTowers;
        }

        private readonly Board board;
        private readonly int pawnWaitTurns;
        private readonly Dictionary<EnemyData, DistanceFields> cache = new Dictionary<EnemyData, DistanceFields>();
        private readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();

        public EnemyPlanner(Board board, int pawnWaitTurns)
        {
            this.board = board;
            this.pawnWaitTurns = pawnWaitTurns;
        }

        public EnemyPlan Plan(Enemy enemy)
        {
            if (board.IsNextToKing(enemy.Cell))
            {
                return new EnemyPlan(EnemyIntent.Check, board.KingCell);
            }

            return enemy.Data.behaviour == EnemyBehaviour.MarchForward ? PlanMarcher(enemy) : PlanHunter(enemy);
        }

        private EnemyPlan PlanMarcher(Enemy enemy)
        {
            Vector2Int ahead = enemy.Cell + Vector2Int.down;
            bool breaksThrough = ahead.y == 0 && !board.IsNextToKing(ahead);

            switch (board[ahead])
            {
                case null:
                    return new EnemyPlan(EnemyIntent.Move, ahead, breaksThrough);
                case Tower _:
                    return enemy.WaitedTurns < pawnWaitTurns
                        ? new EnemyPlan(EnemyIntent.Blocked, ahead)
                        : new EnemyPlan(EnemyIntent.Capture, ahead, breaksThrough);
                default:
                    return new EnemyPlan(EnemyIntent.Wait, enemy.Cell);
            }
        }

        private EnemyPlan PlanHunter(Enemy enemy)
        {
            DistanceFields fields = GetFields(enemy.Data);
            bool mustCapture = fields.AroundTowers[enemy.Cell.x, enemy.Cell.y] == Unreachable;
            int[,] distances = mustCapture ? fields.ThroughTowers : fields.AroundTowers;

            // Enemies that block each other for several turns may step aside, so they never lock up.
            bool mayStepAside = enemy.WaitedTurns >= pawnWaitTurns;
            int bestDistance = mayStepAside ? Unreachable : distances[enemy.Cell.x, enemy.Cell.y];
            int bestToKing = int.MaxValue;
            Vector2Int best = enemy.Cell;
            bool found = false;

            foreach (Vector2Int direction in enemy.Data.move.directions)
            {
                for (int step = 1; step <= enemy.Data.move.range; step++)
                {
                    Vector2Int cell = enemy.Cell + direction * step;

                    if (!board.Contains(cell) || cell == board.KingCell || board[cell] is Enemy)
                    {
                        break;
                    }

                    bool isTower = board[cell] is Tower;

                    if (isTower && !mustCapture)
                    {
                        break;
                    }

                    int distance = distances[cell.x, cell.y];
                    int toKing = (cell - board.KingCell).sqrMagnitude;

                    if (distance < bestDistance || (found && distance == bestDistance && toKing < bestToKing))
                    {
                        bestDistance = distance;
                        bestToKing = toKing;
                        best = cell;
                        found = true;
                    }

                    if (isTower)
                    {
                        break;
                    }
                }
            }

            if (!found)
            {
                return new EnemyPlan(EnemyIntent.Wait, enemy.Cell);
            }

            return new EnemyPlan(board[best] is Tower ? EnemyIntent.Capture : EnemyIntent.Move, best);
        }

        private DistanceFields GetFields(EnemyData data)
        {
            if (!cache.TryGetValue(data, out DistanceFields fields))
            {
                fields = new DistanceFields
                {
                    AroundTowers = new int[board.Columns, board.Rows],
                    ThroughTowers = new int[board.Columns, board.Rows]
                };
                cache.Add(data, fields);
            }

            if (fields.TowerVersion != board.TowerVersion)
            {
                Fill(fields.AroundTowers, data.move, false);
                Fill(fields.ThroughTowers, data.move, true);
                fields.TowerVersion = board.TowerVersion;
            }

            return fields;
        }

        /// <summary>Counts the moves to a square next to the king, searching backwards from there.</summary>
        private void Fill(int[,] distances, MovePattern pattern, bool throughTowers)
        {
            queue.Clear();

            for (int column = 0; column < board.Columns; column++)
            {
                for (int row = 0; row < board.Rows; row++)
                {
                    Vector2Int cell = new Vector2Int(column, row);
                    bool isGoal = board.IsNextToKing(cell) && (throughTowers || !(board[cell] is Tower));
                    distances[column, row] = isGoal ? 0 : Unreachable;

                    if (isGoal)
                    {
                        queue.Enqueue(cell);
                    }
                }
            }

            while (queue.Count > 0)
            {
                Vector2Int target = queue.Dequeue();
                int distance = distances[target.x, target.y] + 1;

                foreach (Vector2Int direction in pattern.directions)
                {
                    for (int step = 1; step <= pattern.range; step++)
                    {
                        Vector2Int cell = target - direction * step;

                        if (!board.Contains(cell) || cell == board.KingCell)
                        {
                            break;
                        }

                        bool isTower = board[cell] is Tower;

                        if (isTower && !throughTowers)
                        {
                            break;
                        }

                        if (distances[cell.x, cell.y] == Unreachable)
                        {
                            distances[cell.x, cell.y] = distance;
                            queue.Enqueue(cell);
                        }

                        if (isTower)
                        {
                            break;
                        }
                    }
                }
            }
        }
    }
}
