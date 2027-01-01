using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>Ten scratches for an amount between nothing and everything, and a red one that the player drags along them.</summary>
    public sealed class InkStrokes
    {
        private const int Count = 10;

        private readonly VisualElement row;
        private readonly Action<float> moved;
        private readonly VisualElement[] strokes = new VisualElement[Count];
        private readonly VisualElement handle = new VisualElement { pickingMode = PickingMode.Ignore };

        /// <param name="row">An empty element. The scratches are spread over its width.</param>
        /// <param name="moved">Gets the place the player points at, from 0 to 1. Has to call <see cref="Show"/>.</param>
        public InkStrokes(VisualElement row, Action<float> moved)
        {
            this.row = row;
            this.moved = moved;

            for (int i = 0; i < Count; i++)
            {
                strokes[i] = new VisualElement { pickingMode = PickingMode.Ignore };
                strokes[i].AddToClassList("stroke");
                strokes[i].EnableInClassList("odd", i % 3 == 1);
                strokes[i].style.left = Length.Percent(100f * (i + 0.5f) / Count);
                row.Add(strokes[i]);
            }

            handle.AddToClassList("stroke");
            handle.AddToClassList("handle");
            row.Add(handle);
            row.RegisterCallback<PointerDownEvent>(OnPressed);
            row.RegisterCallback<PointerMoveEvent>(OnMoved);
            row.RegisterCallback<PointerUpEvent>(pointer => row.ReleasePointer(pointer.pointerId));
        }

        public void Show(float amount)
        {
            handle.style.left = Length.Percent(100f * amount);

            for (int i = 0; i < Count; i++)
            {
                strokes[i].EnableInClassList("off", (i + 0.5f) / Count > amount);
            }
        }

        private void OnPressed(PointerDownEvent pointer)
        {
            row.CapturePointer(pointer.pointerId);
            Move(pointer.localPosition.x);
        }

        private void OnMoved(PointerMoveEvent pointer)
        {
            if (row.HasPointerCapture(pointer.pointerId))
            {
                Move(pointer.localPosition.x);
            }
        }

        private void Move(float x) => moved(Mathf.Clamp01(x / row.layout.width));
    }
}
