using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Runs a match: creates the rules, connects them with the views, and passes on what the player does.</summary>
    public sealed class MatchController : MonoBehaviour
    {
        [Tooltip("Played when this scene is started directly instead of from the cabin.")]
        [SerializeField] private TableData table;
        [SerializeField] private MatchInput input;
        [SerializeField] private BoardView board;
        [SerializeField] private BoardCamera boardCamera;
        [SerializeField] private UnitViews units;
        [SerializeField] private BoardMarks marks;
        [SerializeField] private OpponentSeat opponent;
        [SerializeField] private TableMood mood;
        [SerializeField] private ChessClock clock;
        [SerializeField] private MatchSounds sounds;
        [SerializeField] private TableHud tableHud;
        [SerializeField] private FaceStage faceStage;
        [SerializeField] private MatchHud hud;

        /// <summary>The player looks at the opponent first, and then bends over the board.</summary>
        private const float FirstLook = 3.2f;
        /// <summary>After the last move the player sees the board and the opponent for a moment, then it gets dark.</summary>
        private const float LastLook = 2.8f;

        private bool paused;

        public MatchSimulation Match { get; private set; }
        public PlayerHand Hand { get; private set; }
        public bool IsPaused => paused;

        private void Start()
        {
            table = SceneFlow.SelectedTable != null ? SceneFlow.SelectedTable : table;
            opponent.Seat(table, boardCamera.View.transform);
            mood.Apply(table);
            opponent.Said += hud.Say;
            opponent.Said += line => sounds.Speak(line, table);
            tableHud.Setup(table);
            hud.Setup(table, opponent.Portrait, faceStage.Picture);
            hud.OverlayClicked += OnOverlayClicked;
            hud.LeaveClicked += () => hud.FadeOut(SceneFlow.ReturnToHub);
            NewMatch();
            boardCamera.Arrive();
            Invoke(nameof(BendOver), FirstLook);
            hud.FadeIn();
            opponent.Greet();
        }

        private void OnEnable()
        {
            input.Selected += OnSelected;
            input.SellPressed += OnSellPressed;
            input.WavePressed += StartWave;
            input.PausePressed += TogglePause;
            input.Leaned += OnLeaned;
        }

        private void OnDisable()
        {
            input.Selected -= OnSelected;
            input.SellPressed -= OnSellPressed;
            input.WavePressed -= StartWave;
            input.PausePressed -= TogglePause;
            input.Leaned -= OnLeaned;
        }

        private void Update()
        {
            if (!paused)
            {
                Match.Tick(Time.deltaTime);
            }

            clock.IsRunning = Match.Phase == MatchPhase.Wave && !paused;
            clock.Ready = table.ownMoveCooldown > 0f ? 1f - Match.OwnMoveCooldown / table.ownMoveCooldown : 1f;
            Vector2Int? pointed = GetPointedCell();
            marks.Draw(Match, Hand, pointed);
            tableHud.Refresh(Match, Hand, GetPointedSlot(), pointed is Vector2Int cell ? Match.Board[cell] : null, GetPointedHint(pointed));
            hud.Refresh(Match, Hand, boardCamera.View, clock.TextPoint, SceneFlow.SelectedIndex <= 0);
            hud.ShowMirror(boardCamera.IsBentOver);
            opponent.IsPortraitVisible = boardCamera.IsBentOver;
            opponent.IsWaiting = !paused && !Match.IsOver;
        }

        private void BendOver() => boardCamera.BendOver(!Match.IsOver);

        private void OnLeaned(float direction)
        {
            CancelInvoke(nameof(BendOver));
            boardCamera.Lean(direction);
        }

        private void NewMatch()
        {
            CancelInvoke(nameof(ShowEnd));
            faceStage.Hide();
            Match = new MatchSimulation(table, System.Environment.TickCount);
            Match.PhaseChanged += OnPhaseChanged;
            board.Build(Match.Board);
            boardCamera.Frame(board, Match.Board, opponent.Top);
            Hand = new PlayerHand(Match);
            Hand.Refused += hud.ShowMessage;
            marks.Bind(Match);
            tableHud.Bind(Match);
            hud.Bind(Match, units, boardCamera.View);
            opponent.Bind(Match, board);
            sounds.Bind(Match, Hand);
            // The views come last: they forget a removed piece whose position the others still want to know.
            units.Bind(Match);
            SetPaused(false);
        }

        private void StartWave()
        {
            if (!paused)
            {
                Match.StartWave();
            }
        }

        private void TogglePause()
        {
            if (!Match.IsOver)
            {
                SetPaused(!paused);
            }
        }

        private void SetPaused(bool value)
        {
            paused = value;

            if (paused)
            {
                hud.ShowPause();
            }
            else
            {
                hud.HideOverlay();
            }
        }

        private void OnOverlayClicked()
        {
            if (Match.IsOver)
            {
                NewMatch();
                BendOver();
            }
            else
            {
                SetPaused(false);
            }
        }

        private void OnSelected()
        {
            if (GetPointedSlot() is ShopSlot slot)
            {
                PickFromBox(slot.Piece);
            }
            else if (GetPointedCell() is Vector2Int cell)
            {
                Hand.Use(cell);
            }
            else if (CanPoint && clock.IsHit(PointerRay))
            {
                StartWave();
            }
        }

        private void OnSellPressed()
        {
            if (GetPointedCell() is Vector2Int cell)
            {
                Hand.SellOrClear(cell);
            }
        }

        private void PickFromBox(TowerData piece)
        {
            if (Match.Phase == MatchPhase.Build && Match.Material >= piece.cost)
            {
                Hand.ToggleShopPiece(piece);
            }
        }

        /// <summary>False while the pause or the end of the match lies over the table.</summary>
        private bool CanPoint => !paused && !Match.IsOver && !hud.IsPointerOver(input.Pointer);

        private Ray PointerRay => boardCamera.View.ScreenPointToRay(input.Pointer);

        private ShopSlot GetPointedSlot() => CanPoint ? tableHud.FindSlot(PointerRay) : null;

        private Vector2Int? GetPointedCell() => CanPoint ? board.GetCell(PointerRay, Match.Board) : null;

        /// <summary>The explanation of whatever the player points at, or null.</summary>
        private (string Title, string Text)? GetPointedHint(Vector2Int? pointed)
        {
            if (!CanPoint)
            {
                return null;
            }

            if (hud.IsMirrorAt(input.Pointer))
            {
                return (table.opponentName, "Turn the mouse wheel to look up at them.");
            }

            if (pointed is Vector2Int cell)
            {
                return Match.IsSpawnMarked(cell) ? ("Marked square", "One of them starts here.") : null;
            }

            return tableHud.FindHint(PointerRay) is TableHint hint ? HintTexts.Describe(hint.Subject, Match) : null;
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            if (!Match.IsOver)
            {
                return;
            }

            CancelInvoke(nameof(BendOver));
            boardCamera.BendOver(false);
            Invoke(nameof(ShowEnd), LastLook);

            if (phase == MatchPhase.Won)
            {
                PlayerProgress.RecordWin(Mathf.Max(0, SceneFlow.SelectedIndex));
            }
        }

        private void ShowEnd()
        {
            bool isWon = Match.Phase == MatchPhase.Won;
            faceStage.Show(opponent);
            hud.ShowEnd(
                isWon ? "You won" : "Checkmate",
                isWon ? table.victoryText : $"Your king fell in wave {Match.WaveIndex + 1}.",
                "Play again",
                opponent.LastLine,
                Match.KingStrikes,
                table.kingStrikes);
        }
    }
}
