using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>A door leaf that swings on its hinge.</summary>
    public sealed class SwingDoor : MonoBehaviour
    {
        [SerializeField] private Transform leaf;
        [Tooltip("How far the door opens, in degrees.")]
        [SerializeField] private float fullAngle = 78f;
        [SerializeField] private float settleTime = 0.45f;

        private float shown;
        private float speed;

        /// <summary>0 is closed, 1 is wide open.</summary>
        public float Target { get; set; }

        /// <summary>Where the door leaf hangs.</summary>
        public Vector3 Hinge => leaf.position;

        /// <summary>Opens the door at once, without the movement.</summary>
        public void Snap(float openness)
        {
            Target = openness;
            shown = openness;
            speed = 0f;
            Show();
        }

        private void Update()
        {
            // In the pause no time passes, and SmoothDamp would divide by it.
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            shown = Mathf.SmoothDamp(shown, Target, ref speed, settleTime);
            Show();
        }

        private void Show() => leaf.localRotation = Quaternion.Euler(0f, shown * fullAngle, 0f);
    }
}
