using System.Collections.Generic;
using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>Lets somebody disappear in the dark and come out of it again. Needs materials with the Woodcut shader.</summary>
    public sealed class DarkenedFigure
    {
        /// <summary>Without any line around it, a figure would get black lines between its parts.</summary>
        private const float FaintestHalo = 0.01f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Halo = Shader.PropertyToID("_Halo");

        private readonly Renderer[] parts;
        private readonly List<Material> materials = new List<Material>();
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly MaterialPropertyBlock usual = new MaterialPropertyBlock();
        private float shown = 1f;

        public DarkenedFigure(Component figure)
        {
            parts = figure.GetComponentsInChildren<Renderer>(true);
        }

        /// <param name="light">0 is black, 1 is the usual look.</param>
        public void Show(float light)
        {
            light = Mathf.Clamp01(light);

            if (Mathf.Approximately(light, shown))
            {
                return;
            }

            shown = light;

            foreach (Renderer part in parts)
            {
                part.GetSharedMaterials(materials);
                part.GetPropertyBlock(usual);

                for (int i = 0; i < materials.Count; i++)
                {
                    block.Clear();

                    if (light < 1f)
                    {
                        block.SetFloat(SteadyInk.Seed, usual.HasFloat(SteadyInk.Seed) ? usual.GetFloat(SteadyInk.Seed) : -1f);
                        block.SetColor(BaseColor, materials[i].GetColor(BaseColor) * light);
                        block.SetFloat(Halo, materials[i].GetFloat(Halo) * Mathf.Max(FaintestHalo, light * light));
                    }

                    part.SetPropertyBlock(light < 1f ? block : null, i);
                }
            }
        }
    }
}
