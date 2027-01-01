using System;
using YourMoveStranger.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Hub
{
    /// <summary>Whose room this is, what is said at the place next to the player, and the key that does something there.</summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(10)] // The prompt is placed after the camera has moved.
    public sealed class HubHud : MonoBehaviour
    {
        private const string Quiet = "quiet";
        /// <summary>Longer lines are broken into two or more of about the same length.</summary>
        private const float LongestLine = 1000f;
        private const long RoomNameDelay = 900;
        private const long RoomNameLength = 4200;
        /// <summary>The height of the panel at 16:9. Narrower screens have a higher one with smaller writing.</summary>
        private const float UsualHeight = 1080f;

        private ScreenFade fade;
        private VisualElement game;
        private VisualElement talk;
        private Label roomName;
        private Label speaker;
        private Label line;
        private Label keys;
        private string usualKeys;
        private TypedText speech;
        private KeyPrompt prompt;
        private Camera view;
        private IVisualElementScheduledItem showName;
        private IVisualElementScheduledItem hideName;

        public PauseMenu Pause { get; private set; }

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            fade = new ScreenFade(root.Q("fade"));
            game = root.Q("game");
            Pause = new PauseMenu(root, "Go outside");
            roomName = root.Q<Label>("roomName");
            speaker = root.Q<Label>("speaker");
            line = root.Q<Label>("line");
            keys = root.Q<Label>("keys");
            usualKeys = keys.text;
            talk = root.Q("talk");
            speech = new TypedText(talk, line);
            prompt = new KeyPrompt(root.Q("prompt"));
            view = Camera.main;
            root.RegisterCallback<GeometryChangedEvent>(change => FitWords(change.newRect.height / UsualHeight));
        }

        private void LateUpdate() => prompt.Follow(view);

        /// <summary>Keeps lines and prompts as large as at 16:9, measured by the height of the screen.</summary>
        private void FitWords(float size)
        {
            size = Mathf.Max(1f, size);
            talk.style.scale = new Scale(new Vector2(size, size));
            prompt.Size = size;
        }

        public void Tick(float deltaTime) => speech.Tick(deltaTime);

        public void ShowRoom(string owner)
        {
            showName?.Pause();
            hideName?.Pause();
            roomName.text = owner;
            roomName.AddToClassList(Quiet);
            showName = roomName.schedule.Execute(() => roomName.RemoveFromClassList(Quiet));
            showName.ExecuteLater(RoomNameDelay);
            hideName = roomName.schedule.Execute(() => roomName.AddToClassList(Quiet));
            hideName.ExecuteLater(RoomNameDelay + RoomNameLength);
        }

        /// <summary>The player is leaving, so the name of this room should not stay on the screen.</summary>
        public void HideRoom()
        {
            showName?.Pause();
            hideName?.Pause();
            roomName.AddToClassList(Quiet);
        }

        /// <param name="key">The key that does something here.</param>
        public void ShowPlace(HubPlace place, string key, HubPlayer player)
        {
            if (place.Line.Length > 0)
            {
                speaker.text = place.Speaker;
                speaker.parent.EnableInClassList("nameless", place.Speaker.Length == 0);
                line.style.width = GetLineWidth(place.Line);
                speech.Show(place.Line);
            }
            else
            {
                speech.Hide();
            }

            if (place.Action.Length > 0)
            {
                prompt.Show(place, key, player);
            }
            else
            {
                prompt.Hide();
            }
        }

        /// <param name="isUsed">The key was pressed. Otherwise the player has walked away.</param>
        public void HidePlace(bool isUsed = false)
        {
            speech.Hide();

            if (isUsed)
            {
                prompt.Vanish();
            }
            else
            {
                prompt.Hide();
            }
        }

        /// <summary>The narrowest width with which the text does not need more lines than it has to.</summary>
        private float GetLineWidth(string text)
        {
            float height = Measure(text, LongestLine).y;
            float tooNarrow = 0f;
            float enough = Mathf.Ceil(Measure(text, LongestLine).x) + 1f;

            while (enough - tooNarrow > 2f)
            {
                float middle = Mathf.Round((tooNarrow + enough) * 0.5f);

                if (Measure(text, middle).y > height + 1f)
                {
                    tooNarrow = middle;
                }
                else
                {
                    enough = middle;
                }
            }

            return enough + 1f;
        }

        private Vector2 Measure(string text, float width) => line.MeasureTextSize(text, width, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);

        /// <summary>Tells what the keys do. Without a text it is the usual note.</summary>
        public void ShowKeys(string text = null)
        {
            keys.text = text ?? usualKeys;
            keys.RemoveFromClassList(Quiet);
        }

        public void HideKeys() => keys.AddToClassList(Quiet);

        /// <summary>The words of the room make way for the pause, and are the same again afterwards.</summary>
        public void ShowPause(bool isPaused)
        {
            Pause.Show(isPaused);
            game.EnableInClassList(Quiet, isPaused);
        }

        /// <summary>True until the first part of the room can be seen.</summary>
        public bool IsDark => fade.IsDark;
        public bool IsFading => fade.IsMoving;

        public void FadeIn(float seconds) => fade.In(seconds);
        public void FadeOut(Action finished, float seconds) => fade.Out(finished, seconds);
    }
}
