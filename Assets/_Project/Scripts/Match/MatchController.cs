using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Runs a match: creates the rules, connects them with the views, and passes on what the player does.</summary>
    public sealed class MatchController : MonoBehaviour
    {
        [Tooltip("Played when this scene is started directly instead of from the hall.")]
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
        [SerializeField] private MatchHud hud;

        private bool paused;

        public MatchSimulation Match { get; private set; }
        public PlayerHand Hand { get; private set; }

        private void Start()
        {
            table = SceneFlow.SelectedTable != null ? SceneFlow.SelectedTable : table;
            opponent.Seat(table);
            mood.Apply(table);
            opponent.Said += hud.Say;
            opponent.Said += line => sounds.Speak(line, table.voicePitch);
            hud.Setup(table);
            hud.ShopClicked += piece => Hand.ToggleShopPiece(piece);
            hud.StartClicked += StartWave;
            hud.OverlayClicked += OnOverlayClicked;
            hud.LeaveClicked += () => hud.FadeOut(SceneFlow.ReturnToHub);
            NewMatch();
            boardCamera.Arrive();
            hud.FadeIn();
            opponent.Greet();
        }

        private void OnEnable()
        {
            input.Selected += OnSelected;
            input.SellPressed += OnSellPressed;
            input.WavePressed += StartWave;
            input.PausePressed += TogglePause;
            input.Leaned += boardCamera.Lean;
        }

        private void OnDisable()
        {
            input.Selected -= OnSelected;
            input.SellPressed -= OnSellPressed;
            input.WavePressed -= StartWave;
            input.PausePressed -= TogglePause;
            input.Leaned -= boardCamera.Lean;
        }

        private void Update()
        {
            if (!paused)
            {
                Match.Tick(Time.deltaTime);
            }

            clock.IsRunning = Match.Phase == MatchPhase.Wave && !paused;
            Vector2Int? pointed = GetPointedCell();
            marks.Draw(Match, Hand, pointed);
            hud.ShowInfo(pointed is Vector2Int cell ? Match.Board[cell] : null);
            hud.Refresh(Match, Hand);
        }

        private void NewMatch()
        {
            Match = new MatchSimulation(table, System.Environment.TickCount);
            Match.PhaseChanged += OnPhaseChanged;
            board.Build(Match.Board);
            boardCamera.Frame(board, Match.Board, opponent.Top);
            Hand = new PlayerHand(Match);
            Hand.Refused += hud.ShowMessage;
            marks.Bind(Match);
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
                hud.ShowOverlay("Paused", string.Empty, "Continue", true);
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
            }
            else
            {
                SetPaused(false);
            }
        }

        private void OnSelected()
        {
            if (paused || hud.IsPointerOver(input.Pointer))
            {
                return;
            }

            if (GetPointedCell() is Vector2Int cell)
            {
                Hand.Use(cell);
            }
            else if (clock.IsHit(boardCamera.View.ScreenPointToRay(input.Pointer)))
            {
                StartWave();
            }
        }

        private void OnSellPressed()
        {
            if (!paused && GetPointedCell() is Vector2Int cell)
            {
                Hand.SellOrClear(cell);
            }
        }

        private Vector2Int? GetPointedCell()
        {
            Vector2 point = input.Pointer;
            return !paused && !hud.IsPointerOver(point) ? board.GetCell(boardCamera.View.ScreenPointToRay(point), Match.Board, Hand.CanUse) : null;
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Won:
                    PlayerProgress.RecordWin(Mathf.Max(0, SceneFlow.SelectedIndex));
                    hud.ShowOverlay("Victory!", $"{table.opponentName} gives up. {table.victoryText}", "Play again");
                    break;
                case MatchPhase.Lost:
                    hud.ShowOverlay("Checkmate!", $"Your king fell in wave {Match.WaveIndex + 1}.", "Try again");
                    break;
            }
        }
    }
}
