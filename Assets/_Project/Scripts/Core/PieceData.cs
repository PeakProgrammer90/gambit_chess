using UnityEngine;

namespace GambitDefense.Core
{
    /// <summary>What the player's pieces and the enemies have in common.</summary>
    public abstract class PieceData : ScriptableObject
    {
        public PieceType type;
        public string displayName;

        [Header("Look")]
        [Tooltip("Printed on the shop card and in the list of the next wave.")]
        public Texture2D icon;
        public GameObject prefab;
        [Min(0.1f)] public float scale = 1f;
        [Tooltip("Turns the model, for example to show a knight from the side.")]
        public float turn;
        [Tooltip("How high the piece leaps when it moves. 0 slides it over the board.")]
        [Min(0f)] public float leapHeight;
        [Tooltip("The colour of this kind on the board, the shop cards and the wave list. Alpha 0 leaves the piece plain.")]
        public Color accent = Color.clear;
        [Tooltip("Height at which the paint starts, from 0 at the foot to 1 at the top.")]
        [Range(0f, 1f)] public float accentFrom = 0.5f;
    }
}
