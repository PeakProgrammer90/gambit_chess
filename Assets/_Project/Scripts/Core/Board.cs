using System.Collections.Generic;
using UnityEngine;

namespace YourMoveStranger.Core
{
    /// <summary>Which unit stands on which square. A square holds at most one unit.</summary>
    public sealed class Board
    {
        private readonly Unit[,] units;

        public int Columns { get; }
        public int Rows { get; }
        public int BuildRows { get; }
        public int SpawnRows { get; }
        /// <summary>Where the king starts and where he returns after every wave.</summary>
        public Vector2Int KingHome { get; }
        /// <summary>Where the king stands right now.</summary>
        public Vector2Int KingCell { get; private set; }

        /// <summary>Changes whenever one of the player's pieces appears, disappears or moves.</summary>
        public int TowerVersion { get; private set; }

        public Board(int columns, int rows, int buildRows, int spawnRows, Vector2Int kingHome)
        {
            Columns = columns;
            Rows = rows;
            BuildRows = buildRows;
            SpawnRows = spawnRows;
            KingHome = KingCell = kingHome;
            units = new Unit[columns, rows];
        }

        public Unit this[Vector2Int cell] => Contains(cell) ? units[cell.x, cell.y] : null;

        public bool Contains(Vector2Int cell) => cell.x >= 0 && cell.x < Columns && cell.y >= 0 && cell.y < Rows;
        public bool IsBuildZone(Vector2Int cell) => Contains(cell) && cell.y < BuildRows;
        public bool IsSpawnZone(Vector2Int cell) => Contains(cell) && cell.y >= Rows - SpawnRows;

        public bool IsNextToKing(Vector2Int cell)
        {
            Vector2Int offset = cell - KingCell;
            return offset != Vector2Int.zero && Mathf.Abs(offset.x) <= 1 && Mathf.Abs(offset.y) <= 1;
        }

        internal void Place(Unit unit, Vector2Int cell)
        {
            units[cell.x, cell.y] = unit;
            unit.Cell = cell;

            if (unit is Tower { IsKing: true })
            {
                KingCell = cell;
            }

            MarkChanged(unit);
        }

        internal void Remove(Unit unit)
        {
            units[unit.Cell.x, unit.Cell.y] = null;
            MarkChanged(unit);
        }

        internal void Move(Unit unit, Vector2Int cell)
        {
            units[unit.Cell.x, unit.Cell.y] = null;
            Place(unit, cell);
        }

        /// <summary>Squares a pattern reaches from a cell. The player's own pieces block the line, enemies do not. Bombs fly over both.</summary>
        public void CollectAttackCells(TowerData data, Vector2Int from, List<Vector2Int> result)
        {
            MovePattern pattern = data.attack;
            bool fliesOver = data.attackMode == AttackMode.Bomb;
            result.Clear();

            foreach (Vector2Int direction in pattern.directions)
            {
                for (int step = 1; step <= pattern.range; step++)
                {
                    Vector2Int cell = from + direction * step;

                    if (!Contains(cell) || (this[cell] is Tower && !fliesOver))
                    {
                        break;
                    }

                    if (!(this[cell] is Tower))
                    {
                        result.Add(cell);
                    }
                }
            }
        }

        /// <summary>Squares one of the player's pieces may move to by the rules of chess. Bosses cannot be captured.</summary>
        public void CollectOwnMoves(Tower tower, List<Vector2Int> result)
        {
            result.Clear();

            if (tower.IsKing)
            {
                return;
            }

            TowerData data = tower.Data;

            if (data.capturesDifferently)
            {
                AddOwnMoves(data.ownMove, tower.Cell, true, false, result);
                AddOwnMoves(data.ownCapture, tower.Cell, false, true, result);
            }
            else
            {
                AddOwnMoves(data.ownMove, tower.Cell, true, true, result);
            }
        }

        private void AddOwnMoves(MovePattern pattern, Vector2Int from, bool toEmpty, bool toCapture, List<Vector2Int> result)
        {
            foreach (Vector2Int direction in pattern.directions)
            {
                for (int step = 1; step <= pattern.range; step++)
                {
                    Vector2Int cell = from + direction * step;

                    if (!IsOwnMoveZone(cell))
                    {
                        break;
                    }

                    if (this[cell] != null)
                    {
                        if (toCapture && IsCapturable(cell))
                        {
                            result.Add(cell);
                        }

                        break;
                    }

                    if (toEmpty)
                    {
                        result.Add(cell);
                    }
                }
            }
        }

        /// <summary>The square of the king stays free for him while he is out.</summary>
        private bool IsOwnMoveZone(Vector2Int cell) => Contains(cell) && !IsSpawnZone(cell) && cell != KingHome;

        private bool IsCapturable(Vector2Int cell) => this[cell] is Enemy enemy && !enemy.Data.isBoss;

        private void MarkChanged(Unit unit)
        {
            if (unit is Tower)
            {
                TowerVersion++;
            }
        }
    }
}
