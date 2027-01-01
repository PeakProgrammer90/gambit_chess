using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Core
{
    public interface IDamageable
    {
        float Health { get; }
        float MaxHealth { get; }
        bool IsAlive { get; }
        void TakeDamage(float amount);
    }

    public abstract class Unit
    {
        public Vector2Int Cell { get; internal set; }
        public abstract PieceData Piece { get; }
    }

    public sealed class Tower : Unit
    {
        public TowerData Data { get; }
        public override PieceData Piece => Data;
        public bool IsKing => Data.type == PieceType.King;
        /// <summary>The piece that sent this one out, or null when the player bought it.</summary>
        public Tower Owner { get; }
        public bool IsStunned => StunnedFor > 0f;
        internal float Cooldown;
        internal float StunnedFor;
        internal float UntilStep;
        internal int TimesHit;

        internal Tower(TowerData data, Tower owner = null)
        {
            Data = data;
            Owner = owner;
            UntilStep = data.secondsPerStep;
        }
    }

    public enum EnemyIntent
    {
        /// <summary>Another enemy is in the way.</summary>
        Wait,
        Move,
        Capture,
        /// <summary>A pawn stands in front of one of the player's pieces and will capture it later.</summary>
        Blocked,
        /// <summary>The enemy stands next to the king and costs a life on its next turn.</summary>
        Check
    }

    public readonly struct EnemyPlan
    {
        public readonly EnemyIntent Intent;
        public readonly Vector2Int Cell;
        /// <summary>True when the move itself costs a life, because a pawn reaches the last row.</summary>
        public readonly bool BreaksThrough;

        public EnemyPlan(EnemyIntent intent, Vector2Int cell, bool breaksThrough = false)
        {
            Intent = intent;
            Cell = cell;
            BreaksThrough = breaksThrough;
        }

        public bool IsDangerous => Intent == EnemyIntent.Capture || Intent == EnemyIntent.Check || BreaksThrough;
    }

    public sealed class Enemy : Unit, IDamageable
    {
        public EnemyData Data { get; }
        public override PieceData Piece => Data;
        public float Health { get; private set; }
        public float MaxHealth { get; }
        public bool IsAlive => Health > 0f && !Removed;
        public EnemyPlan Plan { get; internal set; }
        public int WaitedTurns { get; internal set; }

        internal bool Removed;
        internal int BeatsUntilMove;
        internal int BeatsUntilSummon;
        internal int BeatsUntilStun;

        internal Enemy(EnemyData data, float toughness)
        {
            Data = data;
            // Bosses are balanced one by one and stay as they are.
            Health = MaxHealth = data.isBoss ? data.maxHealth : data.maxHealth * toughness;
        }

        public void TakeDamage(float amount)
        {
            Health = Mathf.Max(0f, Health - Mathf.Max(1f, amount - Data.armor));
        }
    }

    public readonly struct PlannedSpawn
    {
        public readonly int Beat;
        public readonly EnemyData Enemy;
        public readonly int Column;

        public PlannedSpawn(int beat, EnemyData enemy, int column)
        {
            Beat = beat;
            Enemy = enemy;
            Column = column;
        }

        public static int ByBeat(PlannedSpawn a, PlannedSpawn b) => Comparer<int>.Default.Compare(a.Beat, b.Beat);
    }
}
