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
        private const float PicturesPerSecond = 12f;
        /// <summary>Counted from 0. An enemy this close to the king makes the opponent lean in.</summary>
        private const int ExcitingRow = 3;

        [Tooltip("Looks only at the opponent. Its picture is shown while the player is bent over the board.")]
        [SerializeField] private Camera portrait;
        [Tooltip("From where the portrait is taken. The distance depends on the size of the head.")]
        [SerializeField] private Vector3 portraitDirection = new Vector3(0.09f, 0.06f, -1f);
        [Tooltip("How much room there is around the head.")]
        [SerializeField] private float portraitMargin = 1.3f;
        [Tooltip("Everything closer to the player than this stays out of the portrait, above all the pieces on the board.")]
        [SerializeField] private float portraitStart = 3.9f;

        private Vector3 face;
        private Vector3 faceCenter;
        private float faceDistance;
        private float nextPicture;
        private PersonView person;
        private OpponentLines lines;

        public event Action<string> Said;

        public Texture Portrait => portrait.targetTexture;

        /// <summary>The picture only moves while somebody can see it.</summary>
        public bool IsPortraitVisible { get; set; }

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
            portrait.enabled = false;
            face = person.Head.position;
            Bounds head = new Bounds(face, Vector3.zero);

            foreach (Renderer part in person.Head.GetComponentsInChildren<Renderer>())
            {
                head.Encapsulate(part.bounds);
            }

            faceCenter = head.center - face;
            faceDistance = Mathf.Max(head.size.x, head.size.y) * portraitMargin / (2f * Mathf.Tan(portrait.fieldOfView * 0.5f * Mathf.Deg2Rad));
        }

        private void Update()
        {
            // People move in single pictures, so more of them would only cost time.
            bool isDue = IsPortraitVisible && Time.unscaledTime >= nextPicture;
            portrait.enabled = isDue;

            if (isDue)
            {
                // Follows the head a moment too late.
                face = Vector3.Lerp(face, person.Head.position, 0.3f);
                Vector3 center = face + faceCenter;
                portrait.transform.position = center + portraitDirection.normalized * faceDistance;
                portrait.transform.LookAt(center);
                portrait.nearClipPlane = Mathf.Max(0.1f, transform.position.z - portraitStart - portrait.transform.position.z);
            }

            nextPicture = isDue ? Time.unscaledTime + 1f / PicturesPerSecond : nextPicture;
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
