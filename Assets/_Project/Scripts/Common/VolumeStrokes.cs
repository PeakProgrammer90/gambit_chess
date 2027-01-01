using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Common
{
    /// <summary>Ten scratches for how loud the game is, and a red one that the player drags along them.</summary>
    public sealed class VolumeStrokes
    {
        private const int Count = 10;

        private readonly VisualElement row;
        private readonly VisualElement[] strokes = new VisualElement[Count];
        private readonly VisualElement handle = new VisualElement { pickingMode = PickingMode.Ignore };

        /// <param name="row">An empty element. The scratches are spread over its width.</param>
        public VolumeStrokes(VisualElement row)
        {
            this.row = row;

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
            Refresh();
        }

        private void OnPressed(PointerDownEvent pointer)
        {
            row.CapturePointer(pointer.pointerId);
            Set(pointer.localPosition.x);
        }

        private void OnMoved(PointerMoveEvent pointer)
        {
            if (row.HasPointerCapture(pointer.pointerId))
            {
                Set(pointer.localPosition.x);
            }
        }

        private void Set(float x)
        {
            SoundVolume.Level = x / row.layout.width;
            Refresh();
        }

        private void Refresh()
        {
            handle.style.left = Length.Percent(100f * SoundVolume.Level);

            for (int i = 0; i < Count; i++)
            {
                strokes[i].EnableInClassList("off", (i + 0.5f) / Count > SoundVolume.Level);
            }
        }
    }
}
