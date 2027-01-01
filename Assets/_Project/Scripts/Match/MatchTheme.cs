using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Every colour the match uses on the board. Blue belongs to the player, red is danger, gold is the enemy's next move.</summary>
    [CreateAssetMenu(menuName = "Your Move, Stranger/Match Theme")]
    public sealed class MatchTheme : ScriptableObject
    {
        [Header("Player")]
        public Color build = Color.white;
        public Color attack = Color.white;
        public Color ownMove = Color.blue;
        public Color ownMoveWaiting = Color.gray;
        public Color stomp = Color.white;
        public Color ownChips = Color.white;
        [Tooltip("The round felt under the player's pieces. Dark, so that the white pieces stand out.")]
        public Color ownBase = Color.black;

        [Tooltip("The thin frame on the square under the mouse.")]
        public Color pointed = Color.white;

        [Header("Enemy")]
        public Color spawn = Color.yellow;
        public Color nextMove = Color.yellow;
        public Color danger = Color.red;
        public Color enemyChips = Color.black;
        public Color dust = Color.white;
        [Tooltip("The round felt under enemy pieces. Light, so that the black pieces stand out.")]
        public Color enemyBase = Color.white;

        [Header("Pieces")]
        public Material pieceBase;

        [Header("Health")]
        public Material healthBar;
        public Color healthBack = Color.black;
        public Color healthFill = Color.red;
    }
}
