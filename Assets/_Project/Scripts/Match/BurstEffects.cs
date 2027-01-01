using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Short particle bursts for hits, landings and beaten pieces.</summary>
    public sealed class BurstEffects : MonoBehaviour
    {
        [SerializeField] private ParticleSystem chips;
        [SerializeField] private ParticleSystem dust;

        public void Chips(Vector3 position, Color color, int count)
        {
            Emit(chips, position, color, count);
        }

        public void Dust(Vector3 position, Color color, int count)
        {
            Emit(dust, position, color, count);
        }

        private static void Emit(ParticleSystem system, Vector3 position, Color color, int count)
        {
            system.transform.position = position;
            ParticleSystem.EmitParams settings = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
            system.Emit(settings, count);
        }
    }
}
