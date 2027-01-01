using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>
    /// Darkness at the bottom of the screen for words to stand in. To the sides and upwards it ends in cuts, like the one behind the menus.
    /// The cuts are drawn for the size of the element, so they are never stretched.
    /// </summary>
    [UxmlElement]
    public sealed partial class CutDarkness : VisualElement
    {
        /// <summary>How wide the part with the cuts is. Everything farther inside is solid.</summary>
        private const float Fringe = 230f;
        private const float Gap = 9f;
        private const float StepLength = 14f;
        private const float Softness = 0.6f;
        private const int PointsPerStep = 4;
        private static readonly Color Black = new Color32(7, 6, 5, 255);

        public CutDarkness()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height;
            Rect solid = Rect.MinMaxRect(Fringe, Fringe, width - Fringe, height);

            if (float.IsNaN(width) || solid.width <= 0f || solid.height <= 0f)
            {
                return;
            }

            var points = new List<Vertex>();
            var corners = new List<ushort>();
            AddPoint(points, solid.xMin, solid.yMin, 1f);
            AddPoint(points, solid.xMin, solid.yMax, 1f);
            AddPoint(points, solid.xMax, solid.yMin, 1f);
            AddPoint(points, solid.xMax, solid.yMax, 1f);
            AddArea(corners, 0, 1, 2, 3);

            for (float y = 0f; y < height + Gap; y += Gap)
            {
                AddCut(points, corners, y, width, solid);
            }

            MeshWriteData mesh = context.Allocate(points.Count, corners.Count);
            mesh.SetAllVertices(points.ToArray());
            mesh.SetAllIndices(corners.ToArray());
        }

        /// <summary>One wavy line from the left to the right. It gets thicker where it is darker.</summary>
        private static void AddCut(List<Vertex> points, List<ushort> corners, float y, float width, Rect solid)
        {
            bool wasDrawn = false;

            for (float x = 0f; x <= width; x += StepLength)
            {
                // Measured from the middle, so that a wider darkness does not have other cuts.
                float across = x - width * 0.5f + 5000f;
                float half = GetThickness(x, y, across, solid) * 0.5f;

                if (half <= 0f)
                {
                    wasDrawn = false;
                    continue;
                }

                float middle = y + (Mathf.PerlinNoise(across / 90f, y / 38f) - 0.5f) * 13f + (Mathf.PerlinNoise(across / 20f, y / 9f + 40f) - 0.5f) * 3f;
                float inner = Mathf.Max(0f, half - Softness);
                float strength = Mathf.Min(1f, half / Softness);
                int first = points.Count;
                AddPoint(points, x, middle - half - Softness, 0f);
                AddPoint(points, x, middle - inner, strength);
                AddPoint(points, x, middle + inner, strength);
                AddPoint(points, x, middle + half + Softness, 0f);

                for (int i = 0; wasDrawn && i < PointsPerStep - 1; i++)
                {
                    AddArea(corners, first - PointsPerStep + i, first - PointsPerStep + i + 1, first + i, first + i + 1);
                }

                wasDrawn = true;
            }
        }

        private static float GetThickness(float x, float y, float across, Rect solid)
        {
            float aside = Mathf.Max(solid.xMin - x, x - solid.xMax, 0f);
            float above = Mathf.Max(solid.yMin - y, 0f);
            float far = new Vector2(aside, above).magnitude / Fringe + (Mathf.PerlinNoise(across / 60f, y / 60f + 80f) - 0.5f) * 0.25f;
            float dark = 1f - Mathf.SmoothStep(0f, 1f, far);
            // Near the solid part neighbouring cuts run into each other.
            return Gap * (dark * 1.25f - 0.1f + Mathf.SmoothStep(0f, 1f, (dark - 0.82f) / 0.15f));
        }

        private static void AddPoint(List<Vertex> points, float x, float y, float strength)
        {
            Color tint = Black;
            tint.a = strength;
            points.Add(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = tint });
        }

        private static void AddArea(List<ushort> corners, int topLeft, int bottomLeft, int topRight, int bottomRight)
        {
            corners.Add((ushort)bottomLeft);
            corners.Add((ushort)topLeft);
            corners.Add((ushort)topRight);
            corners.Add((ushort)topRight);
            corners.Add((ushort)bottomRight);
            corners.Add((ushort)bottomLeft);
        }
    }
}
