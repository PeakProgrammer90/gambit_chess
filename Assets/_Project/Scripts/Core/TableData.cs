using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace GambitDefense.Core
{
    [Serializable]
    public sealed class WaveGroup
    {
        public EnemyData enemy;
        [Min(1)] public int count = 1;
        [Min(0f)] public float startDelay;
        [Min(0f)] public float spawnInterval = 1.5f;
        [Tooltip("Columns counted from 0, used in turn. Empty picks random ones.")]
        public int[] columns = new int[0];
    }

    [Serializable]
    public sealed class WaveData
    {
        [Tooltip("Shown when the wave starts, for example to introduce a new enemy.")]
        public string infoText;
        [Tooltip("Multiplies the health of all enemies in this wave except bosses. The reward stays the same.")]
        [Min(0.1f)] public float toughness = 1f;
        public List<WaveGroup> groups = new List<WaveGroup>();
    }

    /// <summary>Everything the opponent says.</summary>
    [Serializable]
    public sealed class OpponentLines
    {
        [Header("In the cabin")]
        [Tooltip("What the player notices at the locked door to this room.")]
        [TextArea] public string locked;
        [TextArea] public string open;
        [TextArea] public string beaten;
        [Tooltip("Shown while the table has no waves yet.")]
        [TextArea] public string unfinished;

        [Header("During the match. One line is picked at random.")]
        public string[] greeting = new string[0];
        public string[] waveStart = new string[0];
        public string[] tookPiece = new string[0];
        public string[] gaveCheck = new string[0];
        public string[] gotStomped = new string[0];
        [Tooltip("Now and then after the player's own move.")]
        public string[] playerMoved = new string[0];
        [Tooltip("Once, when the player has not done anything for a while. Needs Bored After.")]
        public string[] waiting = new string[0];
        public string[] won = new string[0];
        public string[] lost = new string[0];
    }

    /// <summary>How the opponent behaves at the table.</summary>
    [Serializable]
    public sealed class OpponentHabits
    {
        [Tooltip("How fast the head turns, in degrees per second. 26 is slow enough to miss the moment when it starts.")]
        [Min(1f)] public float turnSpeed = 26f;
        [Tooltip("Seconds without a move of the player until the opponent looks away. 0 means never.")]
        [Min(0f)] public float boredAfter;
        [Tooltip("How often the player's own move gets a comment.")]
        [Range(0f, 1f)] public float commentChance = 0.25f;
        [Tooltip("Nods when the player takes a piece, instead of tilting the head.")]
        public bool approvesOfLosses;
    }

    /// <summary>How the room feels during a match.</summary>
    [Serializable]
    public sealed class MatchMood
    {
        [Tooltip("Colour of the paper. The alpha says how much of the usual colour it replaces.")]
        public Color paper = Color.clear;
        [Range(0.2f, 2f)] public float lampStrength = 1f;
        [Range(0f, 2f)] public float roomStrength = 1f;
    }

    /// <summary>One opponent: the board, the economy and all waves.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Table")]
    public sealed class TableData : ScriptableObject
    {
        public string opponentName;
        [Tooltip("The person sitting on the other side of the board. Swap this prefab for a finished model later.")]
        public GameObject opponentPrefab;
        public OpponentLines lines = new OpponentLines();
        public OpponentHabits habits = new OpponentHabits();
        [Tooltip("Short pieces of whispering, strung together while the opponent talks.")]
        public AudioClip[] voice = new AudioClip[0];
        [Tooltip("What lies next to the board on this opponent's side.")]
        public GameObject things;
        public MatchMood mood = new MatchMood();
        [Tooltip("Shown after a win, for example which piece the player may use from now on.")]
        public string victoryText;

        [Header("Board")]
        [Min(3)] public int columns = 8;
        [Min(6)] public int rows = 16;
        [Min(1)] public int buildRows = 8;
        [Min(1)] public int spawnRows = 2;
        [Tooltip("Column and row counted from 0, so e1 is (4, 0).")]
        public Vector2Int kingCell = new Vector2Int(4, 0);
        public TowerData king;

        [Header("Rules")]
        [Tooltip("How often per match the king takes an enemy that reached him. The next one after that is checkmate.")]
        [FormerlySerializedAs("lives")]
        [Min(0)] public int kingStrikes = 3;
        [Min(0f)] public float ownMoveCooldown = 4f;
        [Tooltip("Turns an enemy pawn waits in front of a piece before it captures it.")]
        [Min(0)] public int pawnWaitTurns = 3;

        [Header("Economy")]
        [Min(0)] public int startMaterial = 60;
        [Min(0)] public int waveBonusBase = 10;
        [Min(0)] public int waveBonusPerWave = 2;
        [Range(0f, 1f)] public float sellRefund = 0.5f;

        [Header("Content")]
        public List<TowerData> shop = new List<TowerData>();
        [Tooltip("Without waves the opponent is there already, but the table cannot be played.")]
        public List<WaveData> waves = new List<WaveData>();

        public bool IsPlayable => waves.Count > 0;
    }
}
