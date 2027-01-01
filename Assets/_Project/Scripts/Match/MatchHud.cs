using System;
using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Match
{
    /// <summary>What does not lie on the table: the mirror with the opponent, spoken lines, messages, the pause and the end screens.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MatchHud : MonoBehaviour
    {
        private const float MessageLength = 4f;
        private const string Hidden = "hidden";

        private VisualElement root;
        private Label clockText;
        private Label keys;
        private Label message;
        private VisualElement messageBox;
        private VisualElement overlay;
        private VisualElement endCrowns;
        private Label overlayTitle;
        private Label overlayText;
        private Button overlayButton;
        private TypedText lastWords;
        private TypedText speech;
        private VisualElement speechBox;
        private VisualElement mirror;
        private VisualElement floating;
        private VisualElement danger;
        private ScreenFade fade;
        private float messageAge = MessageLength;

        public event Action OverlayClicked;
        public event Action LeaveClicked;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            clockText = root.Q<Label>("clockText");
            keys = root.Q<Label>("keys");
            message = root.Q<Label>("message");
            messageBox = root.Q("messageBox");
            overlay = root.Q("overlay");
            endCrowns = root.Q("endCrowns");
            overlayTitle = root.Q<Label>("overlayTitle");
            overlayText = root.Q<Label>("overlayText");
            overlayButton = root.Q<Button>("overlayButton");
            Label words = root.Q<Label>("lastWords");
            lastWords = new TypedText(words, words);
            mirror = root.Q("mirror");
            speechBox = root.Q("speech");
            speech = new TypedText(speechBox, root.Q<Label>("speechText"));
            floating = root.Q("floating");
            danger = root.Q("danger");
            fade = new ScreenFade(root.Q("fade"));
            _ = new VolumeStrokes(root.Q("volume"));
            overlayButton.clicked += () => OverlayClicked?.Invoke();
            root.Q<Button>("leaveButton").clicked += () => LeaveClicked?.Invoke();
        }

        /// <param name="portrait">The opponent as they sit there, for the mirror.</param>
        /// <param name="face">Only their face, for the end of the match.</param>
        public void Setup(TableData table, Texture portrait, Texture face)
        {
            root.Q<Image>("portrait").image = portrait;
            root.Q<Image>("face").image = face;
            root.Q<Label>("opponent").text = table.opponentName;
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
            messageAge = MessageLength;
        }

        /// <param name="clock">Where the words next to the clock are in the scene.</param>
        /// <param name="isFirstMatch">The words next to the clock lead through the first steps.</param>
        public void Refresh(MatchSimulation match, PlayerHand hand, Camera view, Vector3 clock, bool isFirstMatch)
        {
            clockText.PlaceAt(root, view, clock);
            clockText.text = match.Phase == MatchPhase.Build ? GetNextStep(match, hand, isFirstMatch) : match.CanMakeOwnMove ? "Your move" : "Wait";
            clockText.EnableInClassList("quiet", match.IsOver);
            clockText.EnableInClassList("waiting", match.Phase == MatchPhase.Wave && !match.CanMakeOwnMove);
            keys.EnableInClassList("quiet", match.WaveIndex > 0 || match.Phase != MatchPhase.Build);
            speech.Tick(Time.unscaledDeltaTime);
            lastWords.Tick(Time.unscaledDeltaTime);
            messageAge += Time.unscaledDeltaTime;
            messageBox.EnableInClassList("quiet", messageAge >= MessageLength);
        }

        /// <summary>Lets the opponent say a line.</summary>
        public void Say(string line)
        {
            speech.Show(line, 3.5f);
        }

        /// <summary>The opponent in a mirror, for as long as the player cannot see them across the table.</summary>
        public void ShowMirror(bool isVisible)
        {
            mirror.EnableInClassList("quiet", !isVisible);
            speechBox.EnableInClassList("below-mirror", isVisible);
        }

        public void ShowMessage(string text)
        {
            message.text = text;
            messageAge = 0f;
        }

        public void ShowPause()
        {
            ShowOverlay("Paused", string.Empty, "Continue");
            overlay.RemoveFromClassList("end");
        }

        /// <summary>The opponent's face in the dark, and what they had to say about the match.</summary>
        /// <param name="strikesLeft">How many of the crowns are still whole.</param>
        public void ShowEnd(string title, string text, string button, string line, int strikesLeft, int strikes)
        {
            ShowOverlay(title, text, button);
            overlay.AddToClassList("end");
            lastWords.Show(line);
            endCrowns.Clear();

            for (int i = 0; i < strikes; i++)
            {
                VisualElement crown = new VisualElement { pickingMode = PickingMode.Ignore };
                crown.AddToClassList("end-crown");
                crown.EnableInClassList("used", i >= strikesLeft);
                endCrowns.Add(crown);
            }
        }

        public void HideOverlay() => overlay.AddToClassList(Hidden);
        public void FadeIn() => fade.In();
        public void FadeOut(Action finished) => fade.Out(finished);

        /// <summary>True for a point of the screen on the mirror with the opponent.</summary>
        public bool IsMirrorAt(Vector2 screenPoint) => !mirror.ClassListContains("quiet") && mirror.worldBound.Contains(ToPanel(screenPoint));

        public bool IsPointerOver(Vector2 screenPoint)
        {
            return root.panel.Pick(ToPanel(screenPoint)) != null;
        }

        private Vector2 ToPanel(Vector2 screenPoint)
        {
            return RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screenPoint.x, Screen.height - screenPoint.y));
        }

        private static string GetNextStep(MatchSimulation match, PlayerHand hand, bool isFirstMatch)
        {
            // The king is always there.
            bool hasPlaced = match.Towers.Count > 1;

            if (!isFirstMatch || match.WaveIndex > 0 || hasPlaced)
            {
                return "Press your clock to begin";
            }

            return hand.ShopPiece == null ? "Take a piece from the box" : "Put it on a square with a dot";
        }

        private void ShowOverlay(string title, string text, string button)
        {
            overlayTitle.text = title;
            overlayText.text = text;
            overlayButton.text = button;
            overlay.RemoveFromClassList(Hidden);
        }

        private void OnPhaseChanged(MatchSimulation match, MatchPhase phase)
        {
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

        /// <summary>Red edges for a moment, when the king is in check.</summary>
        private void FlashDanger()
        {
            danger.RemoveFromClassList("clear");
            danger.schedule.Execute(() => danger.AddToClassList("clear")).ExecuteLater(120);
        }

        /// <summary>Text that rises from a point in the scene and fades.</summary>
        private void ShowFloating(string text, Camera view, Vector3 position)
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("floating-text");
            floating.Add(label);
            label.PlaceAt(floating, view, position);
            label.schedule.Execute(() => label.AddToClassList("rising")).ExecuteLater(30);
            label.schedule.Execute(label.RemoveFromHierarchy).ExecuteLater(900);
        }
    }
}
