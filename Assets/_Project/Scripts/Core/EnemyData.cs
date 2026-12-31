using UnityEngine;

namespace GambitDefense.Core
{
    /// <summary>One enemy piece or boss.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Enemy")]
    public sealed class EnemyData : ScriptableObject
    {
        public PieceType type;
        public string displayName;
        [Min(1f)] public float maxHealth = 1f;
        [Tooltip("Subtracted from every hit. A hit always does at least 1 damage.")]
        [Min(0f)] public float armor;
        [Tooltip("Rounded to beats of half a second.")]
        [Min(0.5f)] public float secondsPerMove = 1f;
        [Min(0)] public int reward;
        public MovePattern move;

        [Header("Boss")]
        public bool isBoss;
        public EnemyData summon;
        [Min(0)] public int summonCount;
        [Min(0f)] public float summonInterval;

        [Header("Look")]
        public GameObject prefab;
        [Min(0.1f)] public float scale = 1f;
        [Tooltip("Turns the model, for example to show a knight from the side.")]
        public float turn;
    }
}
