using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Hub
{
    /// <summary>
    /// A key in a ring, next to the thing it is for, and what it does there. It stays at its place in the room while the camera moves.
    /// If the player stands in front of it, it goes to the other place that the thing has for it.
    /// </summary>
    public sealed class KeyPrompt
    {
        private const string Quiet = "quiet";
        private const float RingRadius = 36f;
        /// <summary>From the middle of the ring to the words beside or below it.</summary>
        private const float WordsAside = 46f;
        private const float WordsBelow = 38f;
        private const float ScreenMargin = 24f;
        /// <summary>How wide the player is, as a part of their height.</summary>
        private const float PlayerWidth = 0.36f;
        private const float HairHeight = 0.2f;
        private const float ChangeLength = 0.12f;

        private readonly VisualElement box;
        private readonly VisualElement key;
        private readonly VisualElement words;
        private HubPlace place;
        private HubPlayer player;
        private bool isShown;
        private bool isElsewhere;
        private float hiddenUntil;

        /// <param name="box">Lies over the whole picture, because the ring can be anywhere on it.</param>
        public KeyPrompt(VisualElement box)
        {
            this.box = box;
            key = box.Q("promptKey");
            words = box.Q("promptWords");
            box.visible = false;
        }

        /// <summary>1 on screens up to 16:9. Narrower screens need larger writing.</summary>
        public float Size { get; set; } = 1f;

        public void Show(HubPlace newPlace, string keyName, HubPlayer visitor)
        {
            place = newPlace;
            player = visitor;
            SetText(key, keyName);
            key.EnableInClassList("long", keyName.Length > 2);
            SetText(words, place.Action);
            isShown = true;
            isElsewhere = false;
            hiddenUntil = 0f;
            box.visible = true;
        }

        /// <summary>The player has walked away. The prompt stays at its place while it fades.</summary>
        public void Hide()
        {
            isShown = false;
            box.AddToClassList(Quiet);
        }

        /// <summary>The key was pressed.</summary>
        public void Vanish()
        {
            Hide();
            box.visible = false;
        }

        /// <summary>After the camera has moved.</summary>
        public void Follow(Camera view)
        {
            if (place == null)
            {
                return;
            }

            Rect visitor = GetPlayerArea(view);
            Rect area = Put(view, isElsewhere, out Vector2 ring, out Vector2 text);

            if (isShown && area.Overlaps(visitor) && !Put(view, !isElsewhere, out Vector2 nextRing, out Vector2 nextText).Overlaps(visitor))
            {
                isElsewhere = !isElsewhere;
                ring = nextRing;
                text = nextText;
                hiddenUntil = box.ClassListContains(Quiet) ? 0f : Time.time + ChangeLength;
                box.visible = false;
                box.AddToClassList(Quiet);
            }

            MoveTo(key, ring);
            MoveTo(words, text);

            if (isShown && Time.time >= hiddenUntil)
            {
                box.visible = true;
                box.RemoveFromClassList(Quiet);
            }
        }

        /// <param name="ring">The middle of the ring.</param>
        /// <param name="text">The middle of the words.</param>
        /// <returns>Everything the prompt covers.</returns>
        private Rect Put(Camera view, bool elsewhere, out Vector2 ring, out Vector2 text)
        {
            Vector2 half = words.layout.size * (0.5f * Size);
            float radius = RingRadius * Size;
            ring = ToPanel(view, place.GetPromptPoint(elsewhere));
            ring = KeepInside(ring, Vector2.one * radius);
            float side = elsewhere ? -1f : 1f;
            text = ring + new Vector2(side * (WordsAside * Size + half.x), 0f);

            if (place.HasWordsBelow || KeepInside(text, half) != text)
            {
                text = KeepInside(ring + new Vector2(0f, WordsBelow * Size + half.y), half);
                ring.y = text.y - half.y - WordsBelow * Size;
            }

            return Rect.MinMaxRect(
                Mathf.Min(ring.x - radius, text.x - half.x),
                Mathf.Min(ring.y - radius, text.y - half.y),
                Mathf.Max(ring.x + radius, text.x + half.x),
                Mathf.Max(ring.y + radius, text.y + half.y));
        }

        private Rect GetPlayerArea(Camera view)
        {
            Vector3 feet = player.transform.position;
            Vector2 bottom = ToPanel(view, feet);
            Vector2 top = ToPanel(view, new Vector3(feet.x, player.HeadHeight + HairHeight, feet.z));
            float width = (bottom.y - top.y) * PlayerWidth;
            return new Rect(bottom.x - width * 0.5f, top.y, width, bottom.y - top.y);
        }

        private Vector2 ToPanel(Camera view, Vector3 point)
        {
            Vector3 seen = view.WorldToViewportPoint(point);
            return new Vector2(seen.x * box.layout.width, (1f - seen.y) * box.layout.height);
        }

        private Vector2 KeepInside(Vector2 point, Vector2 half) => new Vector2(
            Mathf.Clamp(point.x, ScreenMargin + half.x, box.layout.width - ScreenMargin - half.x),
            Mathf.Clamp(point.y, ScreenMargin + half.y, box.layout.height - ScreenMargin - half.y));

        /// <summary>The letters and their outline are two labels.</summary>
        private static void SetText(VisualElement box, string text) => box.Query<Label>().ForEach(label => label.text = text);

        private void MoveTo(VisualElement element, Vector2 middle)
        {
            element.style.translate = new Translate(middle.x - element.layout.width * 0.5f, middle.y - element.layout.height * 0.5f);
            element.style.scale = new Scale(new Vector2(Size, Size));
        }
    }
}
