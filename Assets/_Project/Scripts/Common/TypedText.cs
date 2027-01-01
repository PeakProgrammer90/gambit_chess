using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>Writes a line letter by letter, as if it was being spoken.</summary>
    public sealed class TypedText
    {
        private const float LettersPerSecond = 38f;

        private readonly VisualElement box;
        private readonly Label label;
        private string line = string.Empty;
        private float age;
        private float hold;
        private int letters;

        public TypedText(VisualElement box, Label label)
        {
            this.box = box;
            this.label = label;
        }

        /// <summary>Shows the line for the given seconds after its last letter.</summary>
        public void Show(string text, float holdSeconds = float.PositiveInfinity)
        {
            line = text;
            hold = holdSeconds;
            age = 0f;
            letters = -1;
            box.RemoveFromClassList("quiet");
        }

        public void Hide()
        {
            line = string.Empty;
            box.AddToClassList("quiet");
        }

        public void Tick(float deltaTime)
        {
            if (line.Length == 0)
            {
                return;
            }

            age += deltaTime;
            int spoken = Mathf.Min(line.Length, Mathf.FloorToInt(age * LettersPerSecond));

            if (letters != spoken)
            {
                // The rest is there but invisible, so the words do not move while the line grows.
                letters = spoken;
                label.text = $"{line.Substring(0, letters)}<alpha=#00>{line.Substring(letters)}";
            }

            if (age > line.Length / LettersPerSecond + hold)
            {
                Hide();
            }
        }
    }
}
