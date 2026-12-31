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
    public sealed class TowerData : ScriptableObject
    {
        public PieceType type;
        public string displayName;
        [TextArea] public string description;
        [Min(0)] public int cost;

        [Header("Attack")]
        public AttackMode attackMode;
        [Min(0f)] public float damage;
        [Min(0.05f)] public float secondsPerShot = 1f;
        public MovePattern attack;

        [Header("Own move")]
        [Tooltip("Pawns ignore this: they step straight ahead and capture diagonally, as in chess.")]
        public MovePattern ownMove;

        [Header("Look")]
        public GameObject prefab;
        [Min(0.1f)] public float scale = 1f;
        [Tooltip("Turns the model, for example to show a knight from the side.")]
        public float turn;
    }
}
