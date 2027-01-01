using System.Collections.Generic;
using UnityEngine;

namespace YourMoveStranger.Match
{
    public enum MarkShape
    {
        Fill,
        Frame,
        Dot
    }

    /// <summary>Paints marks on squares. Marks are set again every frame, flashes shrink away on their own.</summary>
    public sealed class HighlightView : MonoBehaviour
    {
        private struct Flash
        {
            public Vector2Int Cell;
            public Color Color;
            public float Age;
        }

        private const float FlashLength = 0.35f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private BoardView board;
        [SerializeField] private Material fill;
        [SerializeField] private Material frame;
        [SerializeField] private Material dot;

        /// <summary>The marks of this frame come first, the rest are left over from busier ones and hidden.</summary>
        private readonly List<MeshRenderer> marks = new List<MeshRenderer>();
        private readonly List<Flash> flashes = new List<Flash>();
        private MaterialPropertyBlock block;
        private int used;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        public void Begin()
        {
            used = 0;
        }

        public void Mark(Vector2Int cell, Color color, MarkShape shape = MarkShape.Fill, float size = 0.94f)
        {
            if (used == marks.Count)
            {
                marks.Add(CreateQuad());
            }

            MeshRenderer quad = marks[used];
            quad.enabled = true;
            quad.sharedMaterial = shape == MarkShape.Fill ? fill : shape == MarkShape.Frame ? frame : dot;
            // Later marks lie slightly higher, so overlapping colours never flicker.
            quad.transform.position = board.GetPosition(cell) + Vector3.up * (0.02f + used * 0.0003f);
            quad.transform.localScale = new Vector3(size, size, 1f);
            block.SetColor(BaseColor, color);
            quad.SetPropertyBlock(block);
            used++;
        }

        public void AddFlash(Vector2Int cell, Color color)
        {
            flashes.Add(new Flash { Cell = cell, Color = color });
        }

        public void End()
        {
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                Flash flash = flashes[i];
                flash.Age += Time.deltaTime;

                if (flash.Age >= FlashLength)
                {
                    flashes.RemoveAt(i);
                    continue;
                }

                flashes[i] = flash;
                Mark(flash.Cell, flash.Color, MarkShape.Fill, 0.94f * (1f - flash.Age / FlashLength));
            }

            for (int i = used; i < marks.Count; i++)
            {
                marks[i].enabled = false;
            }
        }

        private MeshRenderer CreateQuad()
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Mark";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            MeshRenderer meshRenderer = quad.GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return meshRenderer;
        }
    }
}
