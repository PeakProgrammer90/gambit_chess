using System;
using UnityEngine;

namespace YourMoveStranger.Core
{
    public enum PieceType
    {
        Pawn,
        Knight,
        Bishop,
        Rook,
        Queen,
        King
    }

    /// <summary>Directions a piece can go, and how many steps it can take in each of them.</summary>
    [Serializable]
    public struct MovePattern
    {
        public Vector2Int[] directions;
        [Min(1)] public int range;

        public MovePattern(int range, params Vector2Int[] directions)
        {
            this.range = range;
            this.directions = directions;
        }
    }
}
