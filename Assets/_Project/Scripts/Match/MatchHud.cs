using System;
using System.Collections.Generic;
using System.Linq;
using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Match
{
    /// <summary>Everything printed on paper around the board: shop cards, crowns, coins, messages and the end screens.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MatchHud : MonoBehaviour
    {
        private const float MessageLength = 4f;
        private const string Hidden = "hidden";

        private readonly Dictionary<TowerData, Button> shopCards = new Dictionary<TowerData, Button>();
        private readonly List<VisualElement> crowns = new List<VisualElement>();
        private VisualElement root;
        private VisualElement shop;
        private VisualElement crownRow;
        private VisualElement tallyRow;
        private Label material;
        private Label wave;
        private Label ownMove;
        private VisualElement ownMoveCard;
        private VisualElement ownMoveFill;
        private Label waveTitle;
        private Label waveHealth;
        private VisualElement waveList;
        private Label message;
        private Button startButton;
        private VisualElement overlay;
        private Label overlayTitle;
        private Label overlayText;
        private VisualElement volumeRow;
        private VisualElement info;
        private VisualElement infoIcon;
        private Label infoName;
        private Label infoSide;
        private Label infoText;
        private VisualElement infoHealth;
        private VisualElement infoHealthFill;
        private Unit shownUnit;
        private Button overlayButton;
        private TypedText speech;
        private VisualElement speechBox;
        private VisualElement portrait;
        private VisualElement floating;
        private VisualElement danger;
        private ScreenFade fade;
        private float messageAge = MessageLength;

        public event Action<TowerData> ShopClicked;
        public event Action StartClicked;
        public event Action OverlayClicked;
        public event Action LeaveClicked;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            shop = root.Q("shop");
            crownRow = root.Q("crowns");
            tallyRow = root.Q("tallies");
            material = root.Q<Label>("material");
            wave = root.Q<Label>("wave");
            ownMove = root.Q<Label>("ownMove");
            ownMoveCard = root.Q("ownMoveCard");
            ownMoveFill = root.Q("ownMoveFill");
            waveTitle = root.Q<Label>("waveTitle");
            waveHealth = root.Q<Label>("waveHealth");
            waveList = root.Q("waveList");
            message = root.Q<Label>("message");
            startButton = root.Q<Button>("startButton");
            overlay = root.Q("overlay");
            overlayTitle = root.Q<Label>("overlayTitle");
            overlayText = root.Q<Label>("overlayText");
            overlayButton = root.Q<Button>("overlayButton");
            portrait = root.Q("portrait");
            speechBox = root.Q("speech");
            speech = new TypedText(speechBox, root.Q<Label>("speechText"));
            floating = root.Q("floating");
            danger = root.Q("danger");
            fade = new ScreenFade(root.Q("fade"));
            info = root.Q("info");
            infoIcon = root.Q("infoIcon");
            infoName = root.Q<Label>("infoName");
            infoSide = root.Q<Label>("infoSide");
            infoText = root.Q<Label>("infoText");
            infoHealth = root.Q("infoHealth");
            infoHealthFill = root.Q("infoHealthFill");
            volumeRow = root.Q("volumeRow");
            Slider volume = root.Q<Slider>("volume");
            volume.SetValueWithoutNotify(SoundVolume.Level * 100f);
            volume.RegisterValueChangedCallback(change => SoundVolume.Level = change.newValue / 100f);
            startButton.clicked += () => StartClicked?.Invoke();
            overlayButton.clicked += () => OverlayClicked?.Invoke();
            root.Q<Button>("leaveButton").clicked += () => LeaveClicked?.Invoke();
        }

        public void Setup(TableData table, Texture opponent)
        {
            root.Q<Image>("portraitPicture").image = opponent;
            root.Q<Label>("opponent").text = table.opponentName;
            // With many pieces to choose from, the cards move closer together.
            root.Q("screen").EnableInClassList("compact", table.shop.Count > 3);
            shop.Clear();
            shopCards.Clear();

            foreach (TowerData tower in table.shop)
            {
                Button card = CreateShopCard(tower);
                shop.Add(card);
                shopCards.Add(tower, card);
            }

            crownRow.Clear();
            crowns.Clear();

            for (int i = 0; i < table.kingStrikes; i++)
            {
                VisualElement crown = new VisualElement();
                crown.AddToClassList("crown");
                VisualElement cross = new VisualElement();
                cross.AddToClassList("crown-cross");
                crown.Add(cross);
                crownRow.Add(crown);
                crowns.Add(crown);
            }

            tallyRow.Clear();

            // One scratch for every wave, like on the wall of somebody who waits.
            for (int i = 0; i < table.waves.Count; i++)
            {
                VisualElement tally = new VisualElement();
                tally.AddToClassList("tally");
                tally.EnableInClassList("odd", i % 3 == 1);
                tallyRow.Add(tally);
            }

            message.text = string.Empty;
        }

        public void Bind(MatchSimulation match, UnitViews units, Camera view)
        {
            match.PhaseChanged += phase => OnPhaseChanged(match, phase);
            match.TowerRemoved += (tower, captured) =>
            {
                if (captured && tower.Owner == null)
                {
                    ShowMessage($"Your {tower.Data.displayName.ToLowerInvariant()} was captured.");
                }
            };
            match.EnemyRemoved += (enemy, exit) =>
            {
                if (exit != EnemyExit.StruckByKing)
                {
                    ShowFloating($"+{enemy.Data.reward}", view, units.GetPosition(enemy) + Vector3.up);
                    return;
                }

                FlashDanger();

                ShowMessage(match.KingStrikes switch
                {
                    0 => "That was your king's last strike. The next one is checkmate.",
                    1 => "Your king took it himself. He can strike once more.",
                    _ => $"Your king took it himself. He can strike {match.KingStrikes} more times."
                });
            };
            match.EnemyPromoted += (_, promoted) => ShowMessage($"A pawn became a {promoted.Data.displayName.ToLowerInvariant()}.");
            match.RowStunned += row => ShowMessage($"Check. Your pieces on row {row + 1} freeze.");
            ShowWave(match);
        }

        public void Refresh(MatchSimulation match, PlayerHand hand)
        {
            bool building = match.Phase == MatchPhase.Build;
            material.text = match.Material.ToString();
            wave.text = $"{match.WaveIndex + 1}/{match.Table.waves.Count}";
            startButton.SetEnabled(building);
            startButton.text = building ? "Start wave" : "Wave running";

            for (int i = 0; i < tallyRow.childCount; i++)
            {
                tallyRow[i].EnableInClassList("done", i < match.WaveIndex);
                tallyRow[i].EnableInClassList("now", i == match.WaveIndex);
            }

            for (int i = 0; i < crowns.Count; i++)
            {
                crowns[i].EnableInClassList("used", i >= match.KingStrikes);
            }

            foreach (KeyValuePair<TowerData, Button> entry in shopCards)
            {
                entry.Value.SetEnabled(building && match.Material >= entry.Key.cost);
                entry.Value.EnableInClassList("selected", entry.Key == hand.ShopPiece);
            }

            RefreshOwnMove(match);
            speech.Tick(Time.unscaledDeltaTime);
            messageAge += Time.unscaledDeltaTime;
            message.EnableInClassList(Hidden, messageAge >= MessageLength);
        }

        /// <summary>Lets the opponent say a line.</summary>
        public void Say(string line)
        {
            speech.Show(line, 3.5f);
        }

        /// <summary>A small picture of the opponent, for as long as the player cannot see them across the table.</summary>
        public void ShowPortrait(bool isVisible)
        {
            portrait.EnableInClassList("away", !isVisible);
            speechBox.EnableInClassList("below-portrait", isVisible);
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            messageAge = 0f;
        }

        /// <summary>Describes the piece the player points at, or hides the card for null.</summary>
        public void ShowInfo(Unit unit)
        {
            info.EnableInClassList(Hidden, unit == null);

            if (unit == null)
            {
                shownUnit = null;
                return;
            }

            Enemy enemy = unit as Enemy;
            infoHealth.EnableInClassList(Hidden, enemy == null);

            if (enemy != null)
            {
                infoHealthFill.style.width = Length.Percent(100f * enemy.Health / enemy.MaxHealth);
            }

            if (unit == shownUnit)
            {
                return;
            }

            shownUnit = unit;
            infoName.text = unit.Piece.displayName;
            infoSide.text = enemy == null ? "Your piece" : "Enemy";
            infoText.text = enemy == null ? ((Tower)unit).Data.description : Describe(enemy);
            info.EnableInClassList("enemy", enemy != null);
            infoIcon.Clear();
            infoIcon.Add(CreateIcon(unit.Piece, "info-picture"));
        }

        public void ShowOverlay(string title, string text, string button, bool withVolume = false)
        {
            volumeRow.EnableInClassList(Hidden, !withVolume);
            overlayTitle.text = title;
            overlayText.text = text;
            overlayButton.text = button;
            overlay.RemoveFromClassList(Hidden);
        }

        public void HideOverlay() => overlay.AddToClassList(Hidden);
        public void FadeIn() => fade.In();
        public void FadeOut(Action finished) => fade.Out(finished);

        public bool IsPointerOver(Vector2 screenPoint)
        {
            Vector2 topDown = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
            return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, topDown)) != null;
        }

        private Button CreateShopCard(TowerData tower)
        {
            // Space starts the wave, so cards must not take the keyboard focus.
            Button card = new Button(() => ShopClicked?.Invoke(tower)) { focusable = false };
            card.AddToClassList("shop-card");
            card.Add(CreateIcon(tower, "shop-icon"));
            VisualElement text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("shop-text");
            card.Add(text);
            AddLabel(text, tower.displayName, "shop-title");
            AddLabel(text, tower.description, "shop-description");
            AddLabel(card, tower.cost.ToString(), "price");
            return card;
        }

        private void OnPhaseChanged(MatchSimulation match, MatchPhase phase)
        {
            ShowWave(match);
            string info = match.Table.waves[match.WaveIndex].infoText;

            if (phase == MatchPhase.Lost)
            {
                FlashDanger();
            }

            if (phase == MatchPhase.Wave && !string.IsNullOrEmpty(info))
            {
                ShowMessage(info);
            }
        }

        private void ShowWave(MatchSimulation match)
        {
            waveTitle.text = match.Phase == MatchPhase.Build ? "Next wave" : "This wave";
            float toughness = match.Table.waves[match.WaveIndex].toughness;
            waveHealth.text = $"Enemy health +{Mathf.RoundToInt((toughness - 1f) * 100f)}%";
            waveHealth.EnableInClassList(Hidden, toughness < 1.01f);
            waveList.Clear();

            foreach (IGrouping<EnemyData, PlannedSpawn> group in match.Spawns.GroupBy(spawn => spawn.Enemy))
            {
                VisualElement row = new VisualElement();
                row.AddToClassList("wave-row");
                row.EnableInClassList("boss-row", group.Key.isBoss);
                row.Add(CreateIcon(group.Key, "wave-icon"));
                AddLabel(row, group.Key.isBoss ? group.Key.displayName : $"{group.Count()} x {group.Key.displayName}", "wave-name");
                waveList.Add(row);
            }
        }

        private void RefreshOwnMove(MatchSimulation match)
        {
            bool inWave = match.Phase == MatchPhase.Wave;
            float cooldown = match.Table.ownMoveCooldown;
            float ready = cooldown > 0f ? 1f - match.OwnMoveCooldown / cooldown : 1f;
            ownMoveFill.style.height = Length.Percent(inWave ? ready * 100f : 0f);
            ownMove.text = !inWave ? "Not before the wave"
                : match.CanMakeOwnMove ? "Ready, pick a piece"
                : $"Ready in {Mathf.CeilToInt(match.OwnMoveCooldown)}";
            ownMoveCard.EnableInClassList("ready", match.CanMakeOwnMove);
        }

        /// <summary>Red edges for a moment, when the king is in check.</summary>
        private void FlashDanger()
        {
            danger.RemoveFromClassList("clear");
            danger.schedule.Execute(() => danger.AddToClassList("clear")).ExecuteLater(120);
        }

        /// <summary>Text that rises from a point in the scene and fades.</summary>
        private void ShowFloating(string text, Camera view, Vector3 position)
        {
            Label label = AddLabel(floating, text, "floating-text");
            label.PlaceAt(floating, view, position);
            label.schedule.Execute(() => label.AddToClassList("rising")).ExecuteLater(30);
            label.schedule.Execute(label.RemoveFromHierarchy).ExecuteLater(900);
        }

        private static string Describe(Enemy unit)
        {
            EnemyData enemy = unit.Data;
            string text = $"{unit.MaxHealth:0} health. Moves every {enemy.secondsPerMove:0.#} seconds.";
            text += enemy.armor > 0f ? $" Armour takes {enemy.armor} off every hit." : string.Empty;
            text += enemy.behaviour == EnemyBehaviour.MarchForward && enemy.promotesTo == null ? " On the last row it turns towards your king." : string.Empty;
            return text + (enemy.promotesTo != null ? $" Becomes a {enemy.promotesTo.displayName.ToLowerInvariant()} on row {enemy.promotionRow + 1}." : string.Empty);
        }

        /// <summary>The picture of a piece.</summary>
        private static Image CreateIcon(PieceData piece, string style)
        {
            Image icon = new Image { image = piece.icon, pickingMode = PickingMode.Ignore };
            icon.AddToClassList("piece-icon");
            icon.AddToClassList(style);

            return icon;
        }

        private static Label AddLabel(VisualElement parent, string text, string style)
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            parent.Add(label);
            return label;
        }
    }
}
