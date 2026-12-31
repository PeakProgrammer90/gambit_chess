using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Match
{
    public enum MarkShape
    {
        Fill,
        Frame,
        Dot
    }

    /// <summary>Marks squares on the board. Marks are set again every frame, flashes fade on their own.</summary>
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

        private readonly List<MeshRenderer> pool = new List<MeshRenderer>();
        private readonly List<Flash> flashes = new List<Flash>();
        private MaterialPropertyBlock block;
        private int used;

        public void Begin()
        {
            used = 0;
        }

        public void Mark(Vector2Int cell, Color color, MarkShape shape = MarkShape.Fill, float size = 0.94f)
        {
            if (used == pool.Count)
            {
                pool.Add(CreateQuad());
            }

            MeshRenderer quad = pool[used];
            quad.gameObject.SetActive(true);
            quad.sharedMaterial = shape == MarkShape.Fill ? fill : shape == MarkShape.Frame ? frame : dot;
            // Later marks lie slightly higher, so overlapping colours never flicker.
            quad.transform.position = board.GetPosition(cell) + Vector3.up * (0.02f + used * 0.0003f);
            quad.transform.localScale = new Vector3(size, size, 1f);
            block ??= new MaterialPropertyBlock();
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
                Color color = flash.Color;
                color.a *= 1f - flash.Age / FlashLength;
                Mark(flash.Cell, color);
            }

            for (int i = used; i < pool.Count; i++)
            {
                pool[i].gameObject.SetActive(false);
            }
        }

        private MeshRenderer CreateQuad()
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Highlight";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            MeshRenderer meshRenderer = quad.GetComponent<MeshRenderer>();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return meshRenderer;
        }
    }
}
