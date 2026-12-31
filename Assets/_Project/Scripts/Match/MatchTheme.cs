using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Every colour the match uses on the board. Blue belongs to the player, red is danger, gold is the enemy's next move.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Match Theme")]
    public sealed class MatchTheme : ScriptableObject
    {
        [Header("Player")]
        public Color build = Color.white;
        public Color attack = Color.white;
        public Color ownMove = Color.blue;
        public Color ownMoveWaiting = Color.gray;
        public Color stomp = Color.white;
        public Color ownChips = Color.white;

        [Header("Enemy")]
        public Color spawn = Color.yellow;
        public Color nextMove = Color.yellow;
        public Color danger = Color.red;
        public Color enemyChips = Color.black;
        public Color dust = Color.white;

        [Header("Health")]
        public Material healthBar;
        public Color healthBack = Color.black;
        public Color healthFill = Color.red;
    }
}
