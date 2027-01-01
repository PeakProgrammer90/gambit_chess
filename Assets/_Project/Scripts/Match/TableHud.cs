using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Everything on the table that shows how the match stands: the box of pieces, the coins, the slates, the crowns and the tag.</summary>
    public sealed class TableHud : MonoBehaviour
    {
        private const int MaterialPerCoin = 20;
        /// <summary>Where the tag for a piece on the board lies, in rows from the player.</summary>
        private const float BoardTagPlace = 8.6f;
        /// <summary>The string leaves the tag at its far edge.</summary>
        private const float TagShift = 0.9f;
        /// <summary>How long the mouse has to rest on something before it is explained.</summary>
        private const float HintDelay = 0.35f;

        [SerializeField] private TableTexts texts;
        [Tooltip("From the player to the opponent.")]
        [SerializeField] private ShopSlot[] slots;
        [SerializeField] private IronCrown[] crowns;
        [SerializeField] private GameObject[] coins;
        [SerializeField] private PaperTag paperTag;

        private object shown;
        private string rested;
        private float restTime;
        private float shownHealth;
        private MatchPhase shownPhase;
        private int shownMaterial = -1;

        public void Setup(TableData table)
        {
            texts.ShowPrices(table.shop);

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].Fill(i < table.shop.Count ? table.shop[i] : null);
            }

            for (int i = 0; i < crowns.Length; i++)
            {
                crowns[i].gameObject.SetActive(i < table.kingStrikes);
            }

            paperTag.Hide();
        }

        public void Bind(MatchSimulation match)
        {
            match.PhaseChanged += _ => texts.ShowWave(match);
            texts.ShowWave(match);
            shownMaterial = -1;
        }

        /// <summary>The place in the box that the player points at, or null.</summary>
        public ShopSlot FindSlot(Ray ray)
        {
            return Physics.Raycast(ray, out RaycastHit hit) && hit.collider.TryGetComponent(out ShopSlot slot) ? slot : null;
        }

        /// <summary>Whatever can be explained under the pointer, or null.</summary>
        public TableHint FindHint(Ray ray)
        {
            TableHint hint = Physics.Raycast(ray, out RaycastHit hit) ? hit.collider.GetComponentInParent<TableHint>() : null;
            return hint != null && hint.TryGetComponent(out CapturedPieces pieces) && pieces.IsEmpty ? null : hint;
        }

        public void Refresh(MatchSimulation match, PlayerHand hand, ShopSlot pointedSlot, Unit pointedUnit, (string Title, string Text)? hint)
        {
            ShopSlot picked = null;

            foreach (ShopSlot slot in slots)
            {
                bool isPicked = slot.Piece != null && slot.Piece == hand.ShopPiece;
                picked = isPicked ? slot : picked;
                slot.Show(slot == pointedSlot, isPicked, match.Phase == MatchPhase.Build && slot.Piece != null && match.Material >= slot.Piece.cost);
            }

            for (int i = 0; i < crowns.Length; i++)
            {
                crowns[i].IsWhole = i < match.KingStrikes;
            }

            ShowMaterial(match.Material);
            hint = HasRested(hint?.Text) ? hint : null;
            ShopSlot described = pointedSlot != null ? pointedSlot : pointedUnit == null && hint == null ? picked : null;
            ShowTag(match, described, pointedUnit, hint);
            paperTag.Tie(described != null ? described.Neck : null);
        }

        private bool HasRested(string text)
        {
            restTime = text == rested ? restTime + Time.deltaTime : 0f;
            rested = text;
            return text != null && restTime >= HintDelay;
        }

        private void ShowMaterial(int amount)
        {
            if (amount == shownMaterial)
            {
                return;
            }

            shownMaterial = amount;
            texts.ShowMaterial(amount);

            for (int i = 0; i < coins.Length; i++)
            {
                coins[i].SetActive(i * MaterialPerCoin < amount);
            }
        }

        private void ShowTag(MatchSimulation match, ShopSlot slot, Unit unit, (string Title, string Text)? hint)
        {
            object subject = slot != null ? slot.Piece : unit != null ? unit : hint?.Text;
            float health = unit is Enemy hurt ? hurt.Health : 0f;
            bool isNew = !Equals(subject, shown);

            if (!isNew && Mathf.Approximately(health, shownHealth) && match.Phase == shownPhase)
            {
                return;
            }

            shown = subject;
            shownHealth = health;
            shownPhase = match.Phase;

            switch (subject)
            {
                case null:
                    paperTag.Hide();
                    return;
                case Enemy enemy:
                    texts.ShowTag(enemy.Data.displayName, Describe(enemy.Data), $"Health {Mathf.CeilToInt(enemy.Health)} of {enemy.MaxHealth:0}", true);
                    break;
                case Tower tower:
                    bool canSell = match.Phase == MatchPhase.Build && !tower.IsKing && tower.Owner == null;
                    texts.ShowTag(tower.Data.displayName, tower.Data.description, canSell ? $"Right click: sell for {match.GetRefund(tower)}" : string.Empty, false);
                    break;
                case TowerData piece:
                    texts.ShowTag(piece.displayName, piece.description, "Right click: sell for half", false);
                    break;
                case string text:
                    texts.ShowTag(hint?.Title, text, string.Empty, false);
                    break;
            }

            if (isNew)
            {
                paperTag.Drop(slot != null ? slot.transform.position.z + TagShift : BoardTagPlace);
            }
        }

        private static string Describe(EnemyData enemy)
        {
            string text = $"Moves every {enemy.secondsPerMove:0.#} seconds.";
            text += enemy.armor > 0f ? $" Armour takes {enemy.armor} off every hit." : string.Empty;
            text += enemy.behaviour == EnemyBehaviour.MarchForward && enemy.promotesTo == null ? " On the last row it turns towards your king." : string.Empty;
            return text + (enemy.promotesTo != null ? $" Becomes a {enemy.promotesTo.displayName.ToLowerInvariant()} on row {enemy.promotionRow + 1}." : string.Empty);
        }
    }
}
