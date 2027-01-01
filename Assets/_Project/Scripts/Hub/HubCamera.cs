using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Follows the player softly through the cabin and glides to a chair when the player sits down.</summary>
    public sealed class HubCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.95f, -5.9f);
        [SerializeField] private float settleTime = 0.45f;
        [SerializeField] private float glideLength = 1.5f;

        private HubRoom room;
        private Vector3 focus;
        private Vector3 velocity;
        private Transform target;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Quaternion roomRotation;
        private float glide;

        private void Awake()
        {
            roomRotation = transform.rotation;
        }

        /// <summary>Jumps into a room.</summary>
        public void Enter(HubRoom next)
        {
            room = next;
            target = null;
            velocity = Vector3.zero;
            focus = room.GetFocus(player.position);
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
                focus = Vector3.SmoothDamp(focus, room.GetFocus(player.position), ref velocity, settleTime);
                transform.SetPositionAndRotation(focus + offset, roomRotation);
                return;
            }

            glide = Mathf.Min(1f, glide + Time.deltaTime / glideLength);
            float eased = Mathf.SmoothStep(0f, 1f, glide);
            transform.SetPositionAndRotation(Vector3.Lerp(startPosition, target.position, eased), Quaternion.Slerp(startRotation, target.rotation, eased));
        }
    }
}
