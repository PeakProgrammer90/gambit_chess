using UnityEngine;

namespace GambitDefense.Common
{
    /// <summary>Makes a light breathe like a fire.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class FlickeringLight : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float strength = 0.45f;
        [SerializeField] private float speed = 5f;

        private Light flame;
        private float fullIntensity;

        private void Awake()
        {
            flame = GetComponent<Light>();
            fullIntensity = flame.intensity;
        }

        private void Update()
        {
            float noise = Mathf.PerlinNoise(Time.time * speed, transform.position.x);
            flame.intensity = fullIntensity * (1f - strength * noise);
        }
    }
}
