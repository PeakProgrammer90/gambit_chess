using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    public static class PanelPoint
    {
        /// <summary>Puts a full-screen panel's element at the place where a point of the scene is seen.</summary>
        public static void PlaceAt(this VisualElement element, VisualElement screen, Camera view, Vector3 position)
        {
            Vector3 point = view.WorldToViewportPoint(position);
            element.style.left = point.x * screen.layout.width;
            element.style.top = (1f - point.y) * screen.layout.height;
        }
    }
}
