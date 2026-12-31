using UnityEngine;

namespace GambitDefense.Core
{
    public enum EnemyBehaviour
    {
        /// <summary>Finds the shortest way to the king with its own moves.</summary>
        HuntKing,

        /// <summary>Walks straight down its column and costs a life on the last row, like a pawn.</summary>
        MarchForward
    }

    /// <summary>One enemy piece or boss.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Enemy")]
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

        [Header("Boss")]
        public bool isBoss;
        public EnemyData summon;
        [Min(0)] public int summonCount;
        [Min(0f)] public float summonInterval;
    }
}
