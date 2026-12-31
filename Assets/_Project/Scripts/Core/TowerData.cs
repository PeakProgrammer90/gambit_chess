using UnityEngine;

namespace GambitDefense.Core
{
    public enum AttackMode
    {
        /// <summary>Hits one enemy: the first in one of its lines, preferring the one closest to the king's row.</summary>
        SingleTarget,

        /// <summary>Hits every enemy on its attack squares at once.</summary>
        AllInPattern
    }

    /// <summary>One of the player's pieces.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Tower")]
    public sealed class TowerData : PieceData
    {
        [Header("Shop")]
        [TextArea] public string description;
        [Min(0)] public int cost;

        [Header("Attack")]
        public AttackMode attackMode;
        [Min(0f)] public float damage;
        [Min(0.05f)] public float secondsPerShot = 1f;
        public MovePattern attack;

        [Header("Own move")]
        public MovePattern ownMove;
        [Tooltip("For pieces like the pawn, which step straight ahead but capture diagonally.")]
        public bool capturesDifferently;
        [Tooltip("Only used when the piece captures differently.")]
        public MovePattern ownCapture;
    }
}
