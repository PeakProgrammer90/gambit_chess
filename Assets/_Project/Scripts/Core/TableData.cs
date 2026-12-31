using System;
using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Core
{
    [Serializable]
    public sealed class WaveGroup
    {
        public EnemyData enemy;
        [Min(1)] public int count = 1;
        [Min(0f)] public float startDelay;
        [Min(0f)] public float spawnInterval = 1.5f;
    }

    [Serializable]
    public sealed class WaveData
    {
        [Tooltip("Shown when the wave starts, for example to introduce a new enemy.")]
        public string infoText;
        public List<WaveGroup> groups = new List<WaveGroup>();
    }

    /// <summary>One opponent: the board, the economy and all waves.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Table")]
    public sealed class TableData : ScriptableObject
    {
        public string opponentName;

        [Header("Board")]
        [Min(3)] public int columns = 8;
        [Min(6)] public int rows = 14;
        [Min(1)] public int buildRows = 7;
        [Min(1)] public int spawnRows = 2;
        [Tooltip("Column and row counted from 0, so e1 is (4, 0).")]
        public Vector2Int kingCell = new Vector2Int(4, 0);
        public TowerData king;

        [Header("Rules")]
        [Min(1)] public int lives = 3;
        [Min(0f)] public float ownMoveCooldown = 8f;
        [Tooltip("Turns an enemy pawn waits in front of a piece before it captures it.")]
        [Min(0)] public int pawnWaitTurns = 3;

        [Header("Economy")]
        [Min(0)] public int startMaterial = 60;
        [Min(0)] public int waveBonusBase = 10;
        [Min(0)] public int waveBonusPerWave = 2;
        [Range(0f, 1f)] public float sellRefund = 0.5f;

        [Header("Content")]
        public List<TowerData> shop = new List<TowerData>();
        public List<WaveData> waves = new List<WaveData>();
    }
}
