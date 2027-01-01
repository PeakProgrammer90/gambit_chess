using UnityEngine;

namespace YourMoveStranger.Core
{
    public enum EnemyBehaviour
    {
        /// <summary>Finds the shortest way to the king with its own moves.</summary>
        HuntKing,

        /// <summary>Walks straight down its column like a pawn. On the last row it turns and goes for the king.</summary>
        MarchForward
    }

    /// <summary>One enemy piece or boss.</summary>
    [CreateAssetMenu(menuName = "Your Move, Stranger/Enemy")]
    public sealed class EnemyData : PieceData
    {
        [Header("Strength")]
        [Min(1f)] public float maxHealth = 1f;
        [Tooltip("Subtracted from every hit. A hit always does at least 1 damage.")]
        [Min(0f)] public float armor;
        [Min(0)] public int reward;

        [Header("Movement")]
        public EnemyBehaviour behaviour;
        [Tooltip("Rounded to beats of half a second.")]
        [Min(0.5f)] public float secondsPerMove = 1f;
        public MovePattern move;
        [Tooltip("What the piece turns into when it gets far enough. Empty for no promotion.")]
        public EnemyData promotesTo;
        [Tooltip("Row counted from 0, so 3 is the fourth row.")]
        [Min(0)] public int promotionRow = 3;

        [Header("Boss")]
        public bool isBoss;
        [Tooltip("One of these is picked at random for every summoned piece.")]
        public EnemyData[] summons = new EnemyData[0];
        [Min(0)] public int summonCount;
        [Min(0f)] public float summonInterval;
        [Tooltip("Seconds between two calls of check, each of which paralyses a row of the player's pieces. 0 for never.")]
        [Min(0f)] public float stunInterval;
        [Min(0f)] public float stunLength = 3f;
    }
}
