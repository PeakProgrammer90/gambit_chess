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
        private const float GlanceLength = 1.1f;
        /// <summary>Counted from 0. An enemy this close to the king makes the opponent lean in.</summary>
        private const int ExcitingRow = 3;

        private PersonView person;
        private OpponentLines lines;

        public event Action<string> Said;

        /// <summary>The highest point of the opponent, so the camera can keep all of them in view.</summary>
        public Vector3 Top { get; private set; }

        /// <param name="player">Whom the opponent looks at while nothing happens on the board.</param>
        public void Seat(TableData table, Transform player)
        {
            person = Instantiate(table.opponentPrefab, transform).GetComponent<PersonView>();
            person.Watch(player);
            lines = table.lines;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);

            foreach (Renderer part in person.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(part.bounds);
            }

            Top = new Vector3(transform.position.x, bounds.max.y, transform.position.z);
        }

        public void Bind(MatchSimulation match, BoardView board)
        {
            person.LeansIn = false;
            match.EnemyMoved += _ => person.LeansIn = IsExciting(match);
            match.EnemyDamaged += enemy => person.LookAt(board.GetPosition(enemy.Cell), GlanceLength);
            match.TowerRemoved += (tower, captured) =>
            {
                if (captured)
                {
                    person.LookAt(board.GetPosition(tower.Cell), GlanceLength);
                    React(person.Nod, lines.tookPiece);
                }
            };
            match.EnemyRemoved += OnEnemyRemoved;
            match.PhaseChanged += OnPhaseChanged;
        }

        private static bool IsExciting(MatchSimulation match)
        {
            foreach (Enemy enemy in match.Enemies)
            {
                if (enemy.Cell.y <= ExcitingRow)
                {
                    return true;
                }
            }

            return false;
        }

        public void Greet() => Say(lines.greeting);

        private void OnEnemyRemoved(Enemy enemy, EnemyExit exit)
        {
            if (exit == EnemyExit.StruckByKing)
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
                case MatchPhase.Build:
                    person.LeansIn = false;
                    break;
                case MatchPhase.Won:
                    person.LeansIn = false;
                    React(person.ShakeHead, lines.lost);
                    break;
                case MatchPhase.Lost:
                    person.LeansIn = true;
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
