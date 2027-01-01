using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>
    /// The Woodcut shader cuts every object in another direction, which it takes from the place of the object.
    /// On things that move, the cuts would change in every frame. This keeps them as they are.
    /// </summary>
    public static class SteadyInk
    {
        public static readonly int Seed = Shader.PropertyToID("_Seed");

        /// <summary>Keeps the cuts on all parts of something that is about to move.</summary>
        public static void Hold(Component thing)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();

            foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true))
            {
                part.GetPropertyBlock(block);
                block.SetFloat(Seed, GetSeed(part.transform.position));
                part.SetPropertyBlock(block);
            }
        }

        /// <summary>The same number as in Woodcut.shader.</summary>
        private static float GetSeed(Vector3 place)
        {
            float x = Frac((place.x * 7.13f + place.y * 3.7f + 11f) * 0.1031f);
            float y = Frac((place.z * 7.13f + place.y * 3.7f + 11f) * 0.1030f);
            float mixed = x * (y + 33.33f) + y * (x + 33.33f);
            x += mixed;
            y += mixed;
            return Frac((x + y) * x);
        }

        private static float Frac(float value) => value - Mathf.Floor(value);
    }
}
