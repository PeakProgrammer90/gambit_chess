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

        private ScreenFade fade;
        private Label roomName;
        private Label speaker;
        private Label line;
        private Label hint;
        private TypedText speech;
        private IVisualElementScheduledItem showName;
        private IVisualElementScheduledItem hideName;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            fade = new ScreenFade(root.Q("fade"));
            roomName = root.Q<Label>("roomName");
            speaker = root.Q<Label>("speaker");
            line = root.Q<Label>("line");
            hint = root.Q<Label>("hint");
            speech = new TypedText(root.Q("talk"), line);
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

        public void ShowTalk(HubPlace place, string key)
        {
            SetText(speaker, place.Speaker);
            SetText(hint, place.Action.Length > 0 ? $"[{key}]  {place.Action}" : string.Empty);
            line.EnableInClassList(Empty, place.Line.Length == 0);
            speech.Show(place.Line);
        }

        public void HideTalk() => speech.Hide();
        public void FadeIn() => fade.In();
        public void FadeOut(Action finished) => fade.Out(finished);

        private static void SetText(Label label, string text)
        {
            label.text = text;
            label.EnableInClassList(Empty, text.Length == 0);
        }
    }
}
