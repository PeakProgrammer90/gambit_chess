using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace GambitDefense.Match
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

        private readonly List<MeshRenderer> marks = new List<MeshRenderer>();
        private readonly List<Flash> flashes = new List<Flash>();
        private ObjectPool<MeshRenderer> pool;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            pool = new ObjectPool<MeshRenderer>(CreateQuad, quad => quad.gameObject.SetActive(true), quad => quad.gameObject.SetActive(false));
        }

        public void Begin()
        {
            marks.ForEach(pool.Release);
            marks.Clear();
        }

        public void Mark(Vector2Int cell, Color color, MarkShape shape = MarkShape.Fill, float size = 0.94f)
        {
            MeshRenderer quad = pool.Get();
            quad.sharedMaterial = shape == MarkShape.Fill ? fill : shape == MarkShape.Frame ? frame : dot;
            // Later marks lie slightly higher, so overlapping colours never flicker.
            quad.transform.position = board.GetPosition(cell) + Vector3.up * (0.02f + marks.Count * 0.0003f);
            quad.transform.localScale = new Vector3(size, size, 1f);
            block.SetColor(BaseColor, color);
            quad.SetPropertyBlock(block);
            marks.Add(quad);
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
