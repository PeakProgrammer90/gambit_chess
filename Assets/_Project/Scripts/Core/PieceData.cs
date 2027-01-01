using UnityEngine;

namespace YourMoveStranger.Core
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
    }
}
