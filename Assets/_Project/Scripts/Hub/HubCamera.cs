using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Follows the player softly through the cabin and glides to a chair when the player sits down.</summary>
    public sealed class HubCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.75f, -5.7f);
        [Tooltip("How far the camera may follow to each side and into the hall.")]
        [SerializeField] private Vector2 limit = new Vector2(5.2f, 1f);
        [SerializeField] private float settleTime = 0.45f;
        [SerializeField] private float glideLength = 1.5f;

        private Vector3 focus;
        private Vector3 velocity;
        private Transform target;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Quaternion hallRotation;
        private float glide;

        private void Awake()
        {
            hallRotation = transform.rotation;
        }

        private void Start()
        {
            focus = GetFocus();
            transform.position = focus + offset;
        }

        public void GlideTo(Transform view)
        {
            target = view;
            startPosition = transform.position;
            startRotation = transform.rotation;
            glide = 0f;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                focus = Vector3.SmoothDamp(focus, GetFocus(), ref velocity, settleTime);
                transform.SetPositionAndRotation(focus + offset, hallRotation);
                return;
            }

            glide = Mathf.Min(1f, glide + Time.deltaTime / glideLength);
            float eased = Mathf.SmoothStep(0f, 1f, glide);
            transform.SetPositionAndRotation(Vector3.Lerp(startPosition, target.position, eased), Quaternion.Slerp(startRotation, target.rotation, eased));
        }

        private Vector3 GetFocus()
        {
            Vector3 position = player.position;
            return new Vector3(Mathf.Clamp(position.x, -limit.x, limit.x), 0f, Mathf.Clamp(position.z, -limit.y * 3f, limit.y));
        }
    }
}
