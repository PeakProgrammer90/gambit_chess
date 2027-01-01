using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace YourMoveStranger.Core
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

    /// <summary>Everything the opponent says. Where there are several lines, one is picked that was not heard for a while.</summary>
    [Serializable]
    public sealed class OpponentLines
    {
        [Header("In the cabin")]
        [Tooltip("What the player notices at the locked door to this room.")]
        [TextArea] public string locked;
        public string[] open = new string[0];
        [Tooltip("When the player has just lost here.")]
        public string[] again = new string[0];
        public string[] beaten = new string[0];
        [Tooltip("Shown while the table has no waves yet.")]
        [TextArea] public string unfinished;

        [Header("During the match")]
        public string[] greeting = new string[0];
        public string[] waveStart = new string[0];
        public string[] tookPiece = new string[0];
        public string[] gaveCheck = new string[0];
        public string[] gotStomped = new string[0];
        [Tooltip("Now and then after the player's own move.")]
        public string[] playerMoved = new string[0];
        [Tooltip("Once, when the player takes long to place pieces. Needs Bored After.")]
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
        [Tooltip("Seconds before a wave without a new piece until the opponent loses interest and looks around. 0 means never.")]
        [Min(0f)] public float boredAfter;
        [Tooltip("Follows the pieces on the board while a wave runs, instead of watching the player.")]
        public bool watchesBoard;
        [Tooltip("Seconds of silence after a line before the opponent comments on a move or a lost piece.")]
        [Min(0f)] public float quietTime = 7f;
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
    [CreateAssetMenu(menuName = "Your Move, Stranger/Table")]
    public sealed class TableData : ScriptableObject
    {
        public string opponentName;
        [Tooltip("The person sitting on the other side of the board. Swap this prefab for a finished model later.")]
        public GameObject opponentPrefab;
        public OpponentLines lines = new OpponentLines();
        public OpponentHabits habits = new OpponentHabits();
        [Tooltip("Short pieces of whispering, strung together while the opponent talks.")]
        public AudioClip[] voice = new AudioClip[0];
        [Range(0f, 1f)] public float voiceLoudness = 1f;
        [Tooltip("Seconds until the voice trails off, even if the line is longer. 0 means it lasts as long as the line.")]
        [Min(0f)] public float longestWhisper;
        [Tooltip("What lies next to the board on this opponent's side.")]
        public GameObject things;
        [Tooltip("The opponent's room, which is also used in the cabin.")]
        public GameObject room;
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
