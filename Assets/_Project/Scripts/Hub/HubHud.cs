using System;
using GambitDefense.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Hub
{
    /// <summary>Whose room this is, and the line that belongs to the place next to the player.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HubHud : MonoBehaviour
    {
        private const string Quiet = "quiet";
        private const string Empty = "empty";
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
        private Label hint;
        private Label keys;
        private string usualKeys;
        private TypedText speech;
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
            hint = root.Q<Label>("hint");
            keys = root.Q<Label>("keys");
            usualKeys = keys.text;
            talk = root.Q("talk");
            speech = new TypedText(talk, line);
            root.RegisterCallback<GeometryChangedEvent>(change => FitTalk(change.newRect.height / UsualHeight));
        }

        /// <summary>Keeps the spoken lines as large as at 16:9, measured by the height of the screen.</summary>
        private void FitTalk(float size)
        {
            bool isNarrow = size > 1.01f;
            talk.style.scale = isNarrow ? new Scale(new Vector2(size, size)) : StyleKeyword.Null;
            talk.style.transformOrigin = isNarrow ? new TransformOrigin(Length.Percent(50f), Length.Percent(100f)) : StyleKeyword.Null;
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

        public void ShowTalk(HubPlace place, string key)
        {
            SetText(speaker, place.Speaker);
            SetText(hint, place.Action.Length > 0 ? $"[{key}]  {place.Action}" : string.Empty);
            line.EnableInClassList(Empty, place.Line.Length == 0);
            speech.Show(place.Line);
        }

        public void HideTalk() => speech.Hide();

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

        private static void SetText(Label label, string text)
        {
            label.text = text;
            label.EnableInClassList(Empty, text.Length == 0);
        }
    }
}
