using UnityEngine;

namespace YourMoveStranger.Core
{
    public enum AttackMode
    {
        /// <summary>Hits one enemy: the first in one of its lines, preferring the one closest to the king's row.</summary>
        SingleTarget,

        /// <summary>Hits every enemy on its attack squares at once.</summary>
        AllInPattern,

        /// <summary>Throws a bomb over other pieces at one enemy. It also hurts the enemies around it.</summary>
        Bomb,

        /// <summary>Does not attack itself, but sends out other pieces.</summary>
        Summon
    }

    /// <summary>One of the player's pieces.</summary>
    [CreateAssetMenu(menuName = "Your Move, Stranger/Tower")]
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
        [Tooltip("Only for bombs: damage to enemies on the 8 squares around the target.")]
        [Min(0f)] public float splashDamage;

        [Header("Soldiers")]
        [Tooltip("Only for summoners: the piece sent out with every shot.")]
        public TowerData summon;
        [Min(0)] public int maxSummoned;
        [Tooltip("Seconds per step for pieces that march ahead by themselves. 0 stays in place.")]
        [Min(0f)] public float secondsPerStep;
        [Tooltip("How often an enemy has to capture this piece before it falls.")]
        [Min(1)] public int toughness = 1;

        [Header("Own move")]
        public MovePattern ownMove;
        [Tooltip("For pieces like the pawn, which step straight ahead but capture diagonally.")]
        public bool capturesDifferently;
        [Tooltip("Only used when the piece captures differently.")]
        public MovePattern ownCapture;
    }
}
