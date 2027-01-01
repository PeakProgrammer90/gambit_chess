using System.Collections.Generic;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Decides which squares are marked: where the player can build and move, and what the enemies will do next.</summary>
    public sealed class BoardMarks : MonoBehaviour
    {
        private const float BuildDot = 0.16f;
        private const float MoveDot = 0.34f;
        /// <summary>Fits into the frames of the other marks. Under a piece it has to be larger than the felt.</summary>
        private const float PointedFrame = 0.72f;
        private const float PointedFrameUnderPiece = 0.94f;

        [SerializeField] private HighlightView view;
        [SerializeField] private MatchTheme theme;

        private readonly List<Vector2Int> cells = new List<Vector2Int>();

        public void Bind(MatchSimulation match)
        {
            match.TowerFired += OnTowerFired;
            match.TowerRemoved += (tower, captured) => FlashIf(captured, tower.Cell);
            match.RowStunned += row =>
            {
                for (int column = 0; column < match.Board.Columns; column++)
                {
                    view.AddFlash(new Vector2Int(column, row), theme.danger);
                }
            };
            match.EnemyRemoved += (enemy, exit) => FlashIf(exit == EnemyExit.StruckByKing, enemy.Cell);
            match.PhaseChanged += phase => FlashIf(phase == MatchPhase.Lost, match.Board.KingCell);
        }

        public void Draw(MatchSimulation match, PlayerHand hand, Vector2Int? pointed)
        {
            view.Begin();

            bool isOnPiece = pointed is Vector2Int cell && match.Board[cell] != null;

            if (isOnPiece)
            {
                view.Mark(pointed.Value, theme.pointed, MarkShape.Frame, PointedFrameUnderPiece);
            }

            if (match.Phase == MatchPhase.Build)
            {
                DrawBuildPhase(match, hand);
            }

            DrawAttackPreview(match, hand, pointed);

            foreach (Enemy enemy in match.Enemies)
            {
                DrawPlan(enemy);
            }

            foreach (Tower tower in match.Towers)
            {
                if (tower.IsStunned)
                {
                    view.Mark(tower.Cell, theme.danger, MarkShape.Frame);
                }
            }

            if (hand.Tower != null)
            {
                DrawOwnMoves(match, hand.Tower);
            }

            if (pointed.HasValue && !isOnPiece)
            {
                view.Mark(pointed.Value, theme.pointed, MarkShape.Frame, PointedFrame);
            }

            view.End();
        }

        private void DrawBuildPhase(MatchSimulation match, PlayerHand hand)
        {
            foreach (PlannedSpawn spawn in match.Spawns)
            {
                view.Mark(new Vector2Int(spawn.Column, match.Board.Rows - 1), theme.spawn, MarkShape.Frame);
            }

            if (hand.ShopPiece == null)
            {
                return;
            }

            for (int column = 0; column < match.Board.Columns; column++)
            {
                for (int row = 0; row < match.Board.BuildRows; row++)
                {
                    Vector2Int cell = new Vector2Int(column, row);

                    if (match.CanBuyAt(hand.ShopPiece, cell))
                    {
                        view.Mark(cell, theme.build, MarkShape.Dot, BuildDot);
                    }
                }
            }
        }

        private void DrawAttackPreview(MatchSimulation match, PlayerHand hand, Vector2Int? pointed)
        {
            if (!(pointed is Vector2Int cell))
            {
                return;
            }

            TowerData tower = match.Board[cell] is Tower standing ? standing.Data
                : hand.ShopPiece != null && match.CanBuyAt(hand.ShopPiece, cell) ? hand.ShopPiece
                : null;

            if (tower == null)
            {
                return;
            }

            match.Board.CollectAttackCells(tower, cell, cells);

            foreach (Vector2Int target in cells)
            {
                view.Mark(target, theme.attack, MarkShape.Frame, 0.8f);
            }
        }

        private void DrawOwnMoves(MatchSimulation match, Tower tower)
        {
            match.Board.CollectOwnMoves(tower, cells);
            Color color = match.CanMakeOwnMove ? theme.ownMove : theme.ownMoveWaiting;
            view.Mark(tower.Cell, color, MarkShape.Frame);

            foreach (Vector2Int cell in cells)
            {
                // A dot would vanish under the piece that can be captured.
                bool isCapture = match.Board[cell] != null;
                view.Mark(cell, color, isCapture ? MarkShape.Frame : MarkShape.Dot, isCapture ? 0.94f : MoveDot);
            }
        }

        private void DrawPlan(Enemy enemy)
        {
            if (enemy.Plan.Intent == EnemyIntent.Wait)
            {
                return;
            }

            if (!enemy.Plan.IsDangerous)
            {
                view.Mark(enemy.Plan.Cell, theme.nextMove, MarkShape.Frame);
                return;
            }

            // Danger pulses in size, so it catches the eye even next to other marks.
            view.Mark(enemy.Plan.Cell, theme.danger, MarkShape.Fill, 0.86f + 0.1f * Mathf.Sin(Time.time * 10f));
        }

        private void OnTowerFired(Tower tower, IReadOnlyList<Enemy> targets)
        {
            if (tower.Data.attackMode == AttackMode.SingleTarget)
            {
                return;
            }

            foreach (Enemy enemy in targets)
            {
                view.AddFlash(enemy.Cell, theme.stomp);
            }
        }

        private void FlashIf(bool condition, Vector2Int cell)
        {
            if (condition)
            {
                view.AddFlash(cell, theme.danger);
            }
        }
    }
}
