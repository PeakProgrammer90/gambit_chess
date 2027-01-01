using UnityEngine;

namespace GambitDefense.Common
{
    /// <summary>A door leaf that swings on its hinge, in single pictures like everything else that moves.</summary>
    public sealed class SwingDoor : MonoBehaviour
    {
        private const float PicturesPerSecond = 12f;

        [SerializeField] private Transform leaf;
        [Tooltip("How far the door opens, in degrees.")]
        [SerializeField] private float fullAngle = 78f;
        [SerializeField] private float settleTime = 0.45f;

        private float shown;
        private float speed;
        private float nextPicture;

        /// <summary>0 is closed, 1 is wide open.</summary>
        public float Target { get; set; }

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
            shown = Mathf.SmoothDamp(shown, Target, ref speed, settleTime);

            if (Time.time >= nextPicture)
            {
                nextPicture = Time.time + 1f / PicturesPerSecond;
                Show();
            }
        }

        private void Show() => leaf.localRotation = Quaternion.Euler(0f, shown * fullAngle, 0f);
    }
}
