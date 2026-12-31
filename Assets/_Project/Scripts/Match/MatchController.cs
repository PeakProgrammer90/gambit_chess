using System.Collections.Generic;
using GambitDefense.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GambitDefense.Match
{
    /// <summary>Connects the rules, the board on screen and the player's input.</summary>
    public sealed class MatchController : MonoBehaviour
    {
        private static readonly Color BuildColor = new Color(0.45f, 0.85f, 0.5f, 0.16f);
        private static readonly Color AttackColor = new Color(0.25f, 0.6f, 1f, 0.45f);
        private static readonly Color OwnMoveColor = new Color(0.3f, 0.95f, 0.4f, 0.9f);
        private static readonly Color WaitingMoveColor = new Color(0.6f, 0.7f, 0.6f, 0.35f);
        private static readonly Color SpawnColor = new Color(1f, 0.35f, 0f, 1f);
        private static readonly Color NextMoveColor = new Color(1f, 0.6f, 0f, 1f);
        private static readonly Color DangerColor = new Color(1f, 0.1f, 0.05f, 0.8f);
        private static readonly Color StompColor = new Color(1f, 0.9f, 0.55f, 0.8f);
        private static readonly Color EnemyChipColor = new Color(0.3f, 0.24f, 0.36f);
        private static readonly Color OwnChipColor = new Color(0.94f, 0.88f, 0.75f);

        [SerializeField] private TableData table;
        [SerializeField] private BoardView board;
        [SerializeField] private BoardCamera boardCamera;
        [SerializeField] private HighlightView highlights;
        [SerializeField] private ProjectileView projectiles;
        [SerializeField] private BurstEffects bursts;
        [SerializeField] private CapturedPieces beatenEnemies;
        [SerializeField] private CapturedPieces lostPieces;
        [SerializeField] private ChessClock clock;
        [SerializeField] private Transform opponentSeat;
        [SerializeField] private MatchHud hud;
        [SerializeField] private Material healthBarMaterial;

        private readonly Dictionary<Unit, UnitView> views = new Dictionary<Unit, UnitView>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private PersonView opponent;
        private Transform unitRoot;
        private TowerData shopSelection;
        private Tower selectedTower;
        private bool paused;

        public MatchSimulation Match { get; private set; }

        private void Start()
        {
            if (SceneFlow.SelectedTable != null)
            {
                table = SceneFlow.SelectedTable;
            }

            opponent = Instantiate(table.opponentPrefab, opponentSeat).GetComponent<PersonView>();
            hud.Setup(table);
            hud.ShopClicked += tower => shopSelection = shopSelection == tower ? null : tower;
            hud.StartClicked += StartWave;
            hud.OverlayClicked += OnOverlayClicked;
            hud.LeaveClicked += () => hud.FadeOut(SceneFlow.ReturnToHub);
            NewMatch();
            boardCamera.Arrive();
            hud.FadeIn();
            hud.Say(table.lines.greeting);
        }

        private void Update()
        {
            ReadKeys();

            if (!paused)
            {
                Match.Tick(Time.deltaTime);
            }

            clock.IsRunning = Match.Phase == MatchPhase.Wave && !paused;
            bool hasCell = TryGetPointedCell(out Vector2Int cell);

            if (!hasCell && !paused && IsClockClicked())
            {
                StartWave();
            }

            if (hasCell && !paused)
            {
                ReadClicks(cell);
            }

            DrawHighlights(hasCell, cell);
            hud.Refresh(Match, shopSelection);
        }

        private void NewMatch()
        {
            if (unitRoot != null)
            {
                Destroy(unitRoot.gameObject);
            }

            unitRoot = new GameObject("Units").transform;
            views.Clear();
            beatenEnemies.Clear();
            lostPieces.Clear();
            shopSelection = null;
            selectedTower = null;
            paused = false;

            Match = new MatchSimulation(table, System.Environment.TickCount);
            Match.TowerPlaced += tower => AddView(tower, tower.Data);
            Match.EnemySpawned += enemy => AddView(enemy, enemy.Data.prefab, enemy.Data.scale, enemy.Data.turn);
            Match.TowerMoved += tower => MoveView(tower, tower.Data.type);
            Match.EnemyMoved += enemy => MoveView(enemy, enemy.Data.type);
            Match.TowerRemoved += OnTowerRemoved;
            Match.EnemyRemoved += OnEnemyRemoved;
            Match.EnemyDamaged += OnEnemyDamaged;
            Match.TowerFired += OnTowerFired;
            Match.PhaseChanged += OnPhaseChanged;

            board.Build(Match.Board);
            boardCamera.Frame(board, Match.Board);
            AddView(Match.Towers[0], Match.Towers[0].Data);
            hud.HideOverlay();
        }

        private void StartWave()
        {
            if (paused)
            {
                return;
            }

            string info = table.waves[Match.WaveIndex].infoText;

            if (!Match.StartWave())
            {
                return;
            }

            opponent.Reach();
            hud.Say(table.lines.waveStart);

            if (!string.IsNullOrEmpty(info))
            {
                hud.ShowMessage(info);
            }
        }

        private void SetPaused(bool value)
        {
            paused = value;

            if (paused)
            {
                hud.ShowOverlay("Pause", string.Empty, "Weiter");
            }
            else
            {
                hud.HideOverlay();
            }
        }

        private void OnOverlayClicked()
        {
            if (Match.Phase == MatchPhase.Won || Match.Phase == MatchPhase.Lost)
            {
                NewMatch();
            }
            else
            {
                SetPaused(false);
            }
        }

        private void ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                StartWave();
            }

            if (keyboard.escapeKey.wasPressedThisFrame && (Match.Phase == MatchPhase.Build || Match.Phase == MatchPhase.Wave))
            {
                SetPaused(!paused);
            }
        }

        private bool IsClockClicked()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return false;
            }

            Vector2 point = Mouse.current.position.ReadValue();
            return !hud.IsPointerOver(point)
                   && Physics.Raycast(boardCamera.View.ScreenPointToRay(point), out RaycastHit hit)
                   && hit.collider.GetComponentInParent<ChessClock>() == clock;
        }

        private bool TryGetPointedCell(out Vector2Int cell)
        {
            cell = default;

            if (Mouse.current == null)
            {
                return false;
            }

            Vector2 point = Mouse.current.position.ReadValue();
            return !hud.IsPointerOver(point) && board.TryGetCell(boardCamera.View, point, Match.Board, IsUsable, out cell);
        }

        /// <summary>Squares where a click does something with the current selection.</summary>
        private bool IsUsable(Vector2Int cell)
        {
            if (Match.Phase == MatchPhase.Build)
            {
                return shopSelection != null && Match.CanBuyAt(shopSelection, cell);
            }

            if (selectedTower == null)
            {
                return false;
            }

            Match.Board.CollectOwnMoves(selectedTower, cells);
            return cells.Contains(cell);
        }

        private void ReadClicks(Vector2Int cell)
        {
            Tower tower = Match.Board[cell] as Tower;

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                if (tower == null || !Match.TrySell(tower))
                {
                    shopSelection = null;
                    selectedTower = null;
                }

                return;
            }

            if (!Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (Match.Phase == MatchPhase.Build && shopSelection != null)
            {
                Buy(cell);
            }
            else if (tower != null)
            {
                selectedTower = selectedTower == tower ? null : tower;
            }
            else if (selectedTower != null)
            {
                Match.TryOwnMove(selectedTower, cell);
                selectedTower = null;
            }
        }

        private void Buy(Vector2Int cell)
        {
            if (Match.TryBuy(shopSelection, cell))
            {
                if (Match.Material < shopSelection.cost)
                {
                    shopSelection = null;
                }

                return;
            }

            hud.ShowMessage(!Match.Board.IsBuildZone(cell)
                ? $"Bauen geht nur auf Reihe 1 bis {Match.Board.BuildRows}."
                : "Dieses Feld ist besetzt.");
        }

        private void DrawHighlights(bool hasCell, Vector2Int pointed)
        {
            highlights.Begin();

            if (Match.Phase == MatchPhase.Build)
            {
                DrawSpawnColumns();

                if (shopSelection != null)
                {
                    DrawBuildZone();
                }
            }

            if (hasCell && Match.Board[pointed] is Tower hovered)
            {
                DrawAttack(hovered.Data, pointed);
            }
            else if (hasCell && shopSelection != null && Match.CanBuyAt(shopSelection, pointed))
            {
                DrawAttack(shopSelection, pointed);
            }

            foreach (Enemy enemy in Match.Enemies)
            {
                DrawPlan(enemy);
            }

            if (selectedTower != null && Match.Phase == MatchPhase.Wave)
            {
                Match.Board.CollectOwnMoves(selectedTower, cells);
                cells.ForEach(cell => highlights.Mark(cell, Match.CanMakeOwnMove ? OwnMoveColor : WaitingMoveColor,
                    Match.Board[cell] is Enemy ? MarkShape.Frame : MarkShape.Dot));
            }

            highlights.End();
        }

        private void DrawSpawnColumns()
        {
            foreach (PlannedSpawn spawn in Match.Spawns)
            {
                highlights.Mark(new Vector2Int(spawn.Column, Match.Board.Rows - 1), SpawnColor, MarkShape.Frame);
            }
        }

        private void DrawBuildZone()
        {
            for (int column = 0; column < Match.Board.Columns; column++)
            {
                for (int row = 0; row < Match.Board.BuildRows; row++)
                {
                    highlights.Mark(new Vector2Int(column, row), BuildColor);
                }
            }
        }

        private void DrawAttack(TowerData tower, Vector2Int from)
        {
            Match.Board.CollectAttackCells(tower.attack, from, cells);
            cells.ForEach(cell => highlights.Mark(cell, AttackColor));
        }

        private void DrawPlan(Enemy enemy)
        {
            if (enemy.Plan.Intent == EnemyIntent.Wait)
            {
                return;
            }

            Color color = enemy.Plan.IsDangerous ? DangerColor : NextMoveColor;

            if (enemy.Plan.IsDangerous)
            {
                color.a *= 0.65f + 0.35f * Mathf.Sin(Time.time * 10f);
            }

            highlights.Mark(enemy.Plan.Cell, color, enemy.Plan.IsDangerous ? MarkShape.Fill : MarkShape.Frame);
        }

        private void AddView(Tower tower, TowerData data)
        {
            AddView(tower, data.prefab, data.scale, data.turn);
        }

        private void AddView(Unit unit, GameObject prefab, float scale, float turn)
        {
            UnitView view = UnitView.Create(unit, prefab, scale, turn, board.GetPosition(unit.Cell), unitRoot);
            view.Landed += OnLanded;
            views[unit] = view;
        }

        private void MoveView(Unit unit, PieceType type)
        {
            views[unit].MoveTo(board.GetPosition(unit.Cell), type == PieceType.Knight ? 0.9f : 0f);
        }

        private void RemoveView(Unit unit, Vector3 pushedTowards, Color chips)
        {
            UnitView view = views[unit];
            bursts.Chips(view.transform.position + Vector3.up * 0.5f, chips, 14);
            view.Topple(pushedTowards);
            views.Remove(unit);
        }

        private void OnLanded(UnitView view)
        {
            bool isBoss = view.Unit is Enemy enemy && enemy.Data.isBoss;
            bursts.Dust(view.transform.position, isBoss ? 16 : 5);

            if (isBoss)
            {
                boardCamera.Shake(0.12f);
            }
        }

        private void OnEnemyDamaged(Enemy enemy)
        {
            UnitView view = views[enemy];
            view.ShowHealth(enemy.Health / enemy.MaxHealth, healthBarMaterial, boardCamera.transform.rotation);
            bursts.Chips(view.transform.position + Vector3.up * 0.6f, EnemyChipColor, 3);
        }

        private void OnTowerRemoved(Tower tower, bool captured)
        {
            if (tower == selectedTower)
            {
                selectedTower = null;
            }

            if (captured)
            {
                highlights.AddFlash(tower.Cell, DangerColor);
                hud.ShowMessage($"{tower.Data.displayName} geschlagen!");
                lostPieces.Add(tower.Data.prefab, tower.Data.scale, tower.Data.turn);
                opponent.Nod();
                hud.Say(table.lines.tookPiece);
                boardCamera.Shake(0.06f);
            }

            RemoveView(tower, Vector3.back, OwnChipColor);
        }

        private void OnEnemyRemoved(Enemy enemy, EnemyExit exit)
        {
            if (exit == EnemyExit.GaveCheck)
            {
                highlights.AddFlash(Match.Board.KingCell, DangerColor);
                boardCamera.Shake(0.2f);
                hud.FlashDanger();
                opponent.Nod();
                hud.Say(table.lines.gaveCheck);

                if (Match.Lives > 0)
                {
                    hud.ShowMessage("Schach! Ein Leben verloren.");
                }
            }
            else
            {
                beatenEnemies.Add(enemy.Data.prefab, enemy.Data.scale, enemy.Data.turn);
                Vector3 position = views[enemy].transform.position + Vector3.up;
                hud.ShowFloating($"+{enemy.Data.reward}", boardCamera.View, position);

                if (exit == EnemyExit.CapturedByPlayer || enemy.Data.isBoss)
                {
                    opponent.ShakeHead();
                    hud.Say(table.lines.gotStomped);
                }
            }

            RemoveView(enemy, Vector3.forward, EnemyChipColor);
        }

        private void OnTowerFired(Tower tower, IReadOnlyList<Enemy> targets)
        {
            if (tower.Data.attackMode == AttackMode.AllInPattern)
            {
                views[tower].Hop();

                foreach (Enemy enemy in targets)
                {
                    highlights.AddFlash(enemy.Cell, StompColor);
                }

                return;
            }

            foreach (Enemy enemy in targets)
            {
                projectiles.Fire(views[tower].transform.position + Vector3.up * 0.5f, views[enemy].transform);
            }
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            selectedTower = null;

            switch (phase)
            {
                case MatchPhase.Won:
                    SceneFlow.RecordWin();
                    opponent.ShakeHead();
                    hud.Say(table.lines.lost);
                    hud.ShowOverlay("Sieg!", $"{table.opponentName} gibt auf.", "Noch einmal spielen");
                    break;
                case MatchPhase.Lost:
                    opponent.Nod();
                    hud.Say(table.lines.won);
                    hud.ShowOverlay("Matt!", $"Dein König ist in Welle {Match.WaveIndex + 1} gefallen.", "Neu starten");
                    break;
            }
        }
    }
}
