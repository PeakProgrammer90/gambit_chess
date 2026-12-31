using System;
using System.Collections.Generic;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>What the player has picked up, and what a click on a square does with it.</summary>
    public sealed class PlayerHand
    {
        private readonly MatchSimulation match;
        private readonly List<Vector2Int> moves = new List<Vector2Int>();

        /// <summary>The piece picked in the shop, or null.</summary>
        public TowerData ShopPiece { get; private set; }

        /// <summary>The piece on the board that is about to move, or null.</summary>
        public Tower Tower { get; private set; }

        /// <summary>Raised with a reason when a click could not do what the player wanted.</summary>
        public event Action<string> Refused;

        public PlayerHand(MatchSimulation match)
        {
            this.match = match;
            match.PhaseChanged += _ => Clear();
            match.TowerRemoved += (tower, _) => Tower = tower == Tower ? null : Tower;
        }

        public void ToggleShopPiece(TowerData piece)
        {
            ShopPiece = ShopPiece == piece ? null : piece;
        }

        public void Clear()
        {
            ShopPiece = null;
            Tower = null;
        }

        /// <summary>True when a click on the square does something with what the player holds.</summary>
        public bool CanUse(Vector2Int cell)
        {
            if (match.Phase == MatchPhase.Build)
            {
                return ShopPiece != null && match.CanBuyAt(ShopPiece, cell);
            }

            if (Tower == null)
            {
                return false;
            }

            match.Board.CollectOwnMoves(Tower, moves);
            return moves.Contains(cell);
        }

        public void Use(Vector2Int cell)
        {
            if (match.Phase == MatchPhase.Build && ShopPiece != null)
            {
                Buy(cell);
            }
            else if (match.Board[cell] is Tower tower)
            {
                Tower = Tower == tower ? null : tower;
            }
            else if (Tower != null)
            {
                match.TryOwnMove(Tower, cell);
                Tower = null;
            }
        }

        /// <summary>Sells the piece on the square. Anywhere else, the player puts down what they hold.</summary>
        public void SellOrClear(Vector2Int cell)
        {
            if (!(match.Board[cell] is Tower tower) || !match.TrySell(tower))
            {
                Clear();
            }
        }

        private void Buy(Vector2Int cell)
        {
            if (match.TryBuy(ShopPiece, cell))
            {
                if (match.Material < ShopPiece.cost)
                {
                    ShopPiece = null;
                }

                return;
            }

            Refused?.Invoke(match.Board.IsBuildZone(cell)
                ? "This square is taken."
                : $"You can only build on rows 1 to {match.Board.BuildRows}.");
        }
    }
}
