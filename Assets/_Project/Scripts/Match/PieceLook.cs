using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Paints the upper part of a piece in the colour of its kind, so the kinds can be told apart at a glance.</summary>
    public static class PieceLook
    {
        private static readonly int Accent = Shader.PropertyToID("_Accent");
        private static readonly int AccentFrom = Shader.PropertyToID("_AccentFrom");

        public static void Paint(GameObject piece, PieceData data)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();

            foreach (MeshFilter part in piece.GetComponentsInChildren<MeshFilter>())
            {
                Bounds bounds = part.sharedMesh.bounds;
                block.SetColor(Accent, data.accent);
                block.SetFloat(AccentFrom, Mathf.Lerp(bounds.min.y, bounds.max.y, data.accentFrom));
                part.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }
        }
    }
}
