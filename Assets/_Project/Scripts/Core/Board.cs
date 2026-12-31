using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Core
{
    /// <summary>Which unit stands on which square. A square holds at most one unit.</summary>
    public sealed class Board
    {
        private readonly Unit[,] units;

        public int Columns { get; }
        public int Rows { get; }
        public int BuildRows { get; }
        public int SpawnRows { get; }
        public Vector2Int KingCell { get; }

        /// <summary>Changes whenever one of the player's pieces appears, disappears or moves.</summary>
        public int TowerVersion { get; private set; }

        public Board(int columns, int rows, int buildRows, int spawnRows, Vector2Int kingCell)
        {
            Columns = columns;
            Rows = rows;
            BuildRows = buildRows;
            SpawnRows = spawnRows;
            KingCell = kingCell;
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

        /// <summary>Squares a pattern reaches from a cell. The player's own pieces block the line, enemies do not.</summary>
        public void CollectAttackCells(MovePattern pattern, Vector2Int from, List<Vector2Int> result)
        {
            result.Clear();

            foreach (Vector2Int direction in pattern.directions)
            {
                for (int step = 1; step <= pattern.range; step++)
                {
                    Vector2Int cell = from + direction * step;

                    if (!Contains(cell) || this[cell] is Tower)
                    {
                        break;
                    }

                    result.Add(cell);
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

            if (tower.Data.type == PieceType.Pawn)
            {
                Vector2Int ahead = tower.Cell + Vector2Int.up;

                if (IsOwnMoveZone(ahead) && this[ahead] == null)
                {
                    result.Add(ahead);
                }

                AddIfCapturable(ahead + Vector2Int.left, result);
                AddIfCapturable(ahead + Vector2Int.right, result);
                return;
            }

            foreach (Vector2Int direction in tower.Data.ownMove.directions)
            {
                for (int step = 1; step <= tower.Data.ownMove.range; step++)
                {
                    Vector2Int cell = tower.Cell + direction * step;

                    if (!IsOwnMoveZone(cell))
                    {
                        break;
                    }

                    if (this[cell] != null)
                    {
                        AddIfCapturable(cell, result);
                        break;
                    }

                    result.Add(cell);
                }
            }
        }

        private bool IsOwnMoveZone(Vector2Int cell) => Contains(cell) && !IsSpawnZone(cell);

        private void AddIfCapturable(Vector2Int cell, List<Vector2Int> result)
        {
            if (IsOwnMoveZone(cell) && this[cell] is Enemy enemy && !enemy.Data.isBoss)
            {
                result.Add(cell);
            }
        }

        private void MarkChanged(Unit unit)
        {
            if (unit is Tower)
            {
                TowerVersion++;
            }
        }
    }
}
