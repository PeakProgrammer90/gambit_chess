using System;
using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace YourMoveStranger.Match
{
    /// <summary>The opponent on the other side of the board, who watches the match and comments on it.</summary>
    public sealed class OpponentSeat : MonoBehaviour
    {
        private const float GlanceLength = 1.1f;
        private const float PicturesPerSecond = 12f;
        /// <summary>Counted from 0. An enemy this close to the king makes the opponent lean in.</summary>
        private const int ExcitingRow = 3;
        /// <summary>A look lasts a little longer than planned, so the eyes do not go back to the player in between.</summary>
        private const float LookOverlap = 0.3f;

        [Tooltip("Where a bored opponent looks, as degrees to the right and down. Each look strays a little from these.")]
        [SerializeField] private Vector2[] boredLooks =
        {
            new Vector2(-66f, -4f), new Vector2(-38f, -26f), new Vector2(-24f, 38f), new Vector2(8f, -36f),
            new Vector2(14f, 42f), new Vector2(40f, -14f), new Vector2(68f, 6f)
        };
        [Tooltip("How far a look may stray, in degrees.")]
        [SerializeField] private float lookSpread = 7f;
        [Tooltip("Shortest and longest time a bored opponent looks at the same thing, in seconds.")]
        [SerializeField] private Vector2 boredLookLength = new Vector2(0.9f, 3.2f);
        [Tooltip("The same while following the pieces on the board.")]
        [SerializeField] private Vector2 boardLookLength = new Vector2(0.8f, 2.4f);
        [Tooltip("How often a bored opponent looks back at the player to see if anything happens.")]
        [SerializeField, Range(0f, 1f)] private float hopefulChance = 0.2f;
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
        private float faceSize;
        private float nextPicture;
        private PersonView person;
        private OpponentLines lines;
        private OpponentHabits habits;
        private float idleTime;
        private float lastLine;
        private bool isBored;
        private int lastLook = -1;
        private float nextLook;
        private MatchSimulation match;
        private BoardView board;

        public event Action<string> Said;

        public string LastLine { get; private set; } = string.Empty;

        public Texture Portrait => portrait.targetTexture;

        /// <summary>The picture only moves while somebody can see it.</summary>
        public bool IsPortraitVisible { get; set; }

        /// <summary>The player could do something. Only this time makes an opponent bored.</summary>
        public bool IsWaiting { get; set; }

        /// <summary>The highest point of the opponent, so the camera can keep all of them in view.</summary>
        public Vector3 Top { get; private set; }

        /// <param name="player">Whom the opponent looks at while nothing happens on the board.</param>
        public void Seat(TableData table, Transform player)
        {
            person = Instantiate(table.opponentPrefab, transform).GetComponent<PersonView>();
            person.Watch(player);
            lines = table.lines;
            habits = table.habits;
            person.TurnSpeed = habits.turnSpeed;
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
            faceSize = Mathf.Max(head.size.x, head.size.y);

            // The seat's layer lets a camera look at the opponent alone.
            foreach (Transform part in person.GetComponentsInChildren<Transform>())
            {
                part.gameObject.layer = gameObject.layer;
            }
        }

        private void Update()
        {
            GetBored();
            LookAround();
            // People move in single pictures, so more of them would only cost time.
            bool isDue = IsPortraitVisible && Time.unscaledTime >= nextPicture;
            portrait.enabled = isDue;

            if (isDue)
            {
                // Follows the head a moment too late.
                face = Vector3.Lerp(face, person.Head.position, 0.3f);
                Frame(portrait, face + faceCenter, portraitDirection, portraitMargin);
                portrait.nearClipPlane = Mathf.Max(0.1f, transform.position.z - portraitStart - portrait.transform.position.z);
            }

            nextPicture = isDue ? Time.unscaledTime + 1f / PicturesPerSecond : nextPicture;
        }

        /// <summary>Whom the opponent looks at while nothing happens on the board.</summary>
        public void Watch(Transform somebody) => person.Watch(somebody);

        /// <summary>Puts a camera in front of the face.</summary>
        public void Face(Camera view, Vector3 direction, float margin) => Frame(view, person.Head.position + faceCenter, direction, margin);

        private void Frame(Camera view, Vector3 center, Vector3 direction, float margin)
        {
            float distance = faceSize * margin / (2f * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad));
            view.transform.position = center + direction.normalized * distance;
            view.transform.LookAt(center);
        }

        public void Bind(MatchSimulation newMatch, BoardView newBoard)
        {
            match = newMatch;
            board = newBoard;
            person.LeansIn = false;
            EndBoredom();
            match.OwnMoveMade += tower => OnOwnMove(tower.Cell);
            match.TowerPlaced += OnTowerPlaced;
            match.EnemyMoved += _ => person.LeansIn = IsExciting(match);
            match.EnemyDamaged += OnEnemyDamaged;
            match.TowerRemoved += (tower, captured) =>
            {
                if (!captured)
                {
                    EndBoredomUnlessSummoned(tower);
                }
                else
                {
                    Glance(tower.Cell);
                    person.Nod();
                    SayIfQuiet(lines.tookPiece);
                }
            };
            match.EnemyRemoved += OnEnemyRemoved;
            match.PhaseChanged += OnPhaseChanged;
        }

        private void GetBored()
        {
            if (habits.boredAfter <= 0f || !IsWaiting || match.Phase != MatchPhase.Build)
            {
                return;
            }

            idleTime += Time.deltaTime;

            if (idleTime >= habits.boredAfter && !isBored)
            {
                isBored = true;
                nextLook = 0f;
                SayIfQuiet(lines.waiting);
            }
        }

        private void LookAround()
        {
            if (Time.time < nextLook)
            {
                return;
            }

            if (isBored)
            {
                LookSomewhere();
            }
            else if (habits.watchesBoard && match.Phase == MatchPhase.Wave)
            {
                LookAtBoard();
            }
        }

        /// <summary>At the walls, the ceiling, the own hands, never twice at the same thing, and now and then at the player.</summary>
        private void LookSomewhere()
        {
            float length = Random.Range(boredLookLength.x, boredLookLength.y);
            nextLook = Time.time + length;
            TurnHead();

            if (lastLook >= 0 && Random.value < hopefulChance)
            {
                lastLook = -1;
                person.LookAt(transform.position, 0f);
                return;
            }

            int look = Random.Range(0, boredLooks.Length);
            look = look == lastLook ? (look + 1 + Random.Range(0, boredLooks.Length - 1)) % boredLooks.Length : look;
            lastLook = look;
            Vector2 stray = Random.insideUnitCircle * lookSpread;
            person.LookAside(boredLooks[look].x + stray.x, boredLooks[look].y + stray.y, length + LookOverlap);
        }

        /// <summary>Mostly at the enemy that is closest to the king, sometimes at another one or at the king himself.</summary>
        private void LookAtBoard()
        {
            Vector2Int cell = match.Table.kingCell;
            float choice = Random.value;

            if (match.Enemies.Count > 0 && choice < 0.85f)
            {
                Enemy watched = match.Enemies[Random.Range(0, match.Enemies.Count)];

                if (choice < 0.55f)
                {
                    foreach (Enemy enemy in match.Enemies)
                    {
                        watched = enemy.Cell.y < watched.Cell.y ? enemy : watched;
                    }
                }

                cell = watched.Cell;
            }
            else if (match.Enemies.Count == 0)
            {
                cell = new Vector2Int(Random.Range(0, match.Table.columns), Random.Range(match.Table.buildRows, match.Table.rows));
            }

            float length = Random.Range(boardLookLength.x, boardLookLength.y);
            nextLook = Time.time + length;
            TurnHead();
            person.LookAt(board.GetPosition(cell), length + LookOverlap);
        }

        /// <summary>Nobody turns the head equally fast every time.</summary>
        private void TurnHead() => person.TurnSpeed = habits.turnSpeed * Random.Range(0.5f, 1f);

        /// <summary>Looks at something that has just happened.</summary>
        private void Glance(Vector2Int cell)
        {
            person.TurnSpeed = habits.turnSpeed;
            person.LookAt(board.GetPosition(cell), GlanceLength + LookOverlap);
            nextLook = Time.time + GlanceLength;
        }

        private void EndBoredom()
        {
            // Back to the player, unless something else comes up at once.
            person.TurnSpeed = habits.turnSpeed;
            person.LookAt(transform.position, 0f);
            nextLook = 0f;
            idleTime = 0f;
            isBored = false;
        }

        /// <summary>Soldiers come and go by themselves, everything else is the player's doing.</summary>
        private void EndBoredomUnlessSummoned(Tower tower)
        {
            if (match.Table.shop.Contains(tower.Data))
            {
                EndBoredom();
            }
        }

        private void OnTowerPlaced(Tower tower)
        {
            EndBoredomUnlessSummoned(tower);

            if (habits.watchesBoard && match.Phase == MatchPhase.Build)
            {
                Glance(tower.Cell);
            }
        }

        private void OnEnemyDamaged(Enemy enemy)
        {
            // Whoever follows the board anyway would only jump from hit to hit.
            if (!habits.watchesBoard)
            {
                Glance(enemy.Cell);
            }
        }

        private void OnOwnMove(Vector2Int cell)
        {
            EndBoredom();
            Glance(cell);

            if (Random.value < habits.commentChance)
            {
                SayIfQuiet(lines.playerMoved);
            }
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
            else if (enemy.Data.isBoss)
            {
                React(habits.approvesOfLosses ? person.Nod : person.ShakeHead, lines.gotStomped);
            }
            else if (exit == EnemyExit.CapturedByPlayer)
            {
                (habits.approvesOfLosses ? (Action)person.Nod : person.ShakeHead)();
                SayIfQuiet(lines.gotStomped);
            }
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            EndBoredom();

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

        private void SayIfQuiet(string[] options)
        {
            if (Time.time >= lastLine + habits.quietTime)
            {
                Say(options);
            }
        }

        private void Say(string[] options)
        {
            if (options.Length > 0)
            {
                lastLine = Time.time;
                LastLine = LinePicker.Pick(options);
                Said?.Invoke(LastLine);
            }
        }
    }
}
