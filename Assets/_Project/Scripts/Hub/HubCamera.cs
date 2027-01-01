using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Follows the player softly through the cabin and glides to a chair when the player sits down.</summary>
    public sealed class HubCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.95f, -5.9f);
        [SerializeField] private float settleTime = 0.45f;
        [Tooltip("The same while somebody walks through a door.")]
        [SerializeField] private float passingTime = 0.8f;
        [SerializeField] private float glideLength = 1.5f;

        private HubRoom room;
        private Vector3 focus;
        private Vector3 velocity;
        private Transform target;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private Quaternion roomRotation;
        private float glide;
        private float settle;

        /// <summary>Follows the player through the wall instead of staying inside the room.</summary>
        public bool IsPassing { get; set; }

        private void Awake()
        {
            roomRotation = transform.rotation;
            settle = settleTime;
        }

        /// <summary>Jumps into a room.</summary>
        public void Enter(HubRoom next)
        {
            room = next;
            target = null;
            velocity = Vector3.zero;
            focus = GetFocus();
            transform.position = focus + offset;
        }

        /// <summary>Moves on to the next room without a cut.</summary>
        public void Follow(HubRoom next) => room = next;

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
                // Comes back to its usual speed slowly, or the camera would jerk as soon as the door is closed.
                settle = Mathf.MoveTowards(settle, IsPassing ? passingTime : settleTime, Time.deltaTime * 0.3f);
                focus = Vector3.SmoothDamp(focus, GetFocus(), ref velocity, settle);
                transform.SetPositionAndRotation(focus + offset, roomRotation);
                return;
            }

            glide = Mathf.Min(1f, glide + Time.deltaTime / glideLength);
            float eased = Mathf.SmoothStep(0f, 1f, glide);
            transform.SetPositionAndRotation(Vector3.Lerp(startPosition, target.position, eased), Quaternion.Slerp(startRotation, target.rotation, eased));
        }

        private Vector3 GetFocus()
        {
            Vector3 point = room.GetFocus(player.position);
            point.x = IsPassing ? player.position.x : point.x;
            return point;
        }
    }
}
