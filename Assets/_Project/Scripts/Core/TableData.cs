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
        public string[] won = new string[0];
        public string[] lost = new string[0];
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
