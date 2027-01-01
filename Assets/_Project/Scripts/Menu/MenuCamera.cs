using UnityEngine;

namespace GambitDefense.Menu
{
    /// <summary>Stands in the wind in front of the cabin, leans after the mouse, and walks to the door.</summary>
    public sealed class MenuCamera : MonoBehaviour
    {
        [Tooltip("How far the camera moves when the mouse is at the edge of the screen.")]
        [SerializeField] private Vector2 reach = new Vector2(0.9f, 0.35f);
        [SerializeField] private Transform lookPoint;
        [SerializeField] private Transform doorView;
        [SerializeField] private float walkLength = 3.4f;
        [Tooltip("How much the view bobs with each step.")]
        [SerializeField] private float bob = 0.05f;
        [SerializeField] private float stepsPerSecond = 1.9f;

        private Vector3 origin;
        private Vector3 lean;
        private Vector3 leanSpeed;
        private Vector3 walkStart;
        private Quaternion walkStartRotation;
        private float walk = -1f;

        /// <summary>From 0 at the centre to 1 at the edge of the screen, in both directions.</summary>
        public Vector2 Pointer { get; set; }

        /// <summary>0 before the walk starts, 1 at the door.</summary>
        public float Progress => Mathf.Clamp01(walk / walkLength);

        public void WalkToDoor()
        {
            walkStart = transform.position;
            walkStartRotation = transform.rotation;
            walk = 0f;
        }

        private void Awake()
        {
            origin = transform.position;
        }

        private void LateUpdate()
        {
            if (walk >= 0f)
            {
                walk += Time.deltaTime;
                float eased = Mathf.SmoothStep(0f, 1f, Progress);
                float step = Mathf.Abs(Mathf.Sin(walk * stepsPerSecond * Mathf.PI)) * bob * Mathf.Sin(Progress * Mathf.PI);
                transform.SetPositionAndRotation(
                    Vector3.Lerp(walkStart, doorView.position, eased) + Vector3.up * step,
                    Quaternion.Slerp(walkStartRotation, doorView.rotation, eased));
                return;
            }

            Vector3 wind = new Vector3(Mathf.PerlinNoise(Time.time * 0.25f, 1f) - 0.5f, Mathf.PerlinNoise(Time.time * 0.3f, 7f) - 0.5f, 0f) * 0.22f;
            lean = Vector3.SmoothDamp(lean, new Vector3(Pointer.x * reach.x, Pointer.y * reach.y, 0f), ref leanSpeed, 0.6f);
            transform.position = origin + lean + wind;
            transform.LookAt(lookPoint);
        }
    }
}
