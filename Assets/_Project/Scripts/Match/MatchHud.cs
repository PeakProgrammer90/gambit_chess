using System;
using System.Collections.Generic;
using System.Linq;
using GambitDefense.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Match
{
    /// <summary>Shop, status line, messages and the win and checkmate screens.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MatchHud : MonoBehaviour
    {
        private const float MessageLength = 4f;

        private readonly Dictionary<TowerData, Button> shopButtons = new Dictionary<TowerData, Button>();
        private VisualElement root;
        private Label material;
        private Label lives;
        private Label wave;
        private Label ownMove;
        private VisualElement ownMoveFill;
        private Label nextWave;
        private Label message;
        private Button startButton;
        private VisualElement overlay;
        private Label overlayTitle;
        private Label overlayText;
        private Button overlayButton;
        private float messageAge = MessageLength;

        public event Action<TowerData> ShopClicked;
        public event Action StartClicked;
        public event Action OverlayClicked;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            material = root.Q<Label>("material");
            lives = root.Q<Label>("lives");
            wave = root.Q<Label>("wave");
            ownMove = root.Q<Label>("ownMove");
            ownMoveFill = root.Q("ownMoveFill");
            nextWave = root.Q<Label>("nextWave");
            message = root.Q<Label>("message");
            startButton = root.Q<Button>("startButton");
            overlay = root.Q("overlay");
            overlayTitle = root.Q<Label>("overlayTitle");
            overlayText = root.Q<Label>("overlayText");
            overlayButton = root.Q<Button>("overlayButton");
            startButton.clicked += () => StartClicked?.Invoke();
            overlayButton.clicked += () => OverlayClicked?.Invoke();
        }

        public void Setup(TableData table)
        {
            root.Q<Label>("opponent").text = table.opponentName;
            VisualElement shop = root.Q("shop");
            shop.Clear();
            shopButtons.Clear();

            foreach (TowerData tower in table.shop)
            {
                Button button = new Button(() => ShopClicked?.Invoke(tower));
                button.AddToClassList("shop-item");
                // Space starts the wave, so buttons must not react to it.
                button.focusable = false;
                Label title = new Label($"{tower.displayName}   {tower.cost}");
                title.AddToClassList("shop-title");
                Label description = new Label(tower.description);
                description.AddToClassList("shop-description");
                button.Add(title);
                button.Add(description);
                shop.Add(button);
                shopButtons.Add(tower, button);
            }

            startButton.focusable = false;
            overlayButton.focusable = false;
            message.text = string.Empty;
        }

        public void Refresh(MatchSimulation match, TowerData selected)
        {
            bool building = match.Phase == MatchPhase.Build;
            bool inWave = match.Phase == MatchPhase.Wave;
            material.text = $"Material {match.Material}";
            lives.text = $"Schach-Leben {match.Lives}";
            wave.text = $"Welle {match.WaveIndex + 1}/{match.Table.waves.Count}";
            startButton.SetEnabled(building);
            startButton.text = building ? "Schachuhr drücken\n(Leertaste)" : "Welle läuft";
            nextWave.text = (building ? "Nächste Welle:\n" : "Diese Welle:\n") + Describe(match.Spawns);

            float cooldown = match.Table.ownMoveCooldown;
            float ready = cooldown > 0f ? 1f - match.OwnMoveCooldown / cooldown : 1f;
            ownMoveFill.style.width = Length.Percent(inWave ? ready * 100f : 0f);
            ownMove.text = !inWave ? "Eigener Zug: während der Welle"
                : match.CanMakeOwnMove ? "Eigener Zug bereit!"
                : $"Eigener Zug in {Mathf.CeilToInt(match.OwnMoveCooldown)} s";
            ownMove.EnableInClassList("ready", match.CanMakeOwnMove);

            foreach (KeyValuePair<TowerData, Button> entry in shopButtons)
            {
                entry.Value.SetEnabled(building && match.Material >= entry.Key.cost);
                entry.Value.EnableInClassList("selected", entry.Key == selected);
            }

            messageAge += Time.unscaledDeltaTime;
            message.EnableInClassList("hidden", messageAge >= MessageLength);
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            messageAge = 0f;
        }

        public void ShowOverlay(string title, string text, string button)
        {
            overlayTitle.text = title;
            overlayText.text = text;
            overlayButton.text = button;
            overlay.RemoveFromClassList("hidden");
        }

        public void HideOverlay()
        {
            overlay.AddToClassList("hidden");
        }

        public bool IsPointerOver(Vector2 screenPoint)
        {
            Vector2 topDown = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
            return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, topDown)) != null;
        }

        private static string Describe(IReadOnlyList<PlannedSpawn> spawns)
        {
            return string.Join("\n", spawns.GroupBy(spawn => spawn.Enemy).Select(group => $"{group.Count()} × {group.Key.displayName}"));
        }
    }
}
