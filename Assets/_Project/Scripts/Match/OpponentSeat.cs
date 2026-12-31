using System;
using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GambitDefense.Match
{
    /// <summary>The opponent on the other side of the board, who watches the match and comments on it.</summary>
    public sealed class OpponentSeat : MonoBehaviour
    {
        private PersonView person;
        private OpponentLines lines;

        public event Action<string> Said;

        /// <summary>The highest point of the opponent, so the camera can keep all of them in view.</summary>
        public Vector3 Top { get; private set; }

        public void Seat(TableData table)
        {
            person = Instantiate(table.opponentPrefab, transform).GetComponent<PersonView>();
            lines = table.lines;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);

            foreach (Renderer part in person.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(part.bounds);
            }

            Top = new Vector3(transform.position.x, bounds.max.y, transform.position.z);
        }

        public void Bind(MatchSimulation match)
        {
            match.TowerRemoved += (_, captured) =>
            {
                if (captured)
                {
                    React(person.Nod, lines.tookPiece);
                }
            };
            match.EnemyRemoved += OnEnemyRemoved;
            match.PhaseChanged += OnPhaseChanged;
        }

        public void Greet() => Say(lines.greeting);

        private void OnEnemyRemoved(Enemy enemy, EnemyExit exit)
        {
            if (exit == EnemyExit.GaveCheck)
            {
                React(person.Nod, lines.gaveCheck);
            }
            else if (exit == EnemyExit.CapturedByPlayer || enemy.Data.isBoss)
            {
                React(person.ShakeHead, lines.gotStomped);
            }
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Wave:
                    React(person.Reach, lines.waveStart);
                    break;
                case MatchPhase.Won:
                    React(person.ShakeHead, lines.lost);
                    break;
                case MatchPhase.Lost:
                    React(person.Nod, lines.won);
                    break;
            }
        }

        private void React(Action gesture, string[] options)
        {
            gesture();
            Say(options);
        }

        private void Say(string[] options)
        {
            if (options.Length > 0)
            {
                Said?.Invoke(options[Random.Range(0, options.Length)]);
            }
        }
    }
}
