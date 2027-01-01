using GambitDefense.Common;
using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>A door of a room. It leads to another room or outside.</summary>
    public sealed class HubDoor : HubPlace
    {
        private const float Ajar = 0.2f;
        /// <summary>How far behind the door the dark begins.</summary>
        private const float DarkDepth = 0.7f;

        [SerializeField] private SwingDoor door;
        [Tooltip("The player stands here when coming in, and faces the same way.")]
        [SerializeField] private Transform spot;
        [Tooltip("Optional. Shines only while the door is unlocked.")]
        [SerializeField] private Light lamp;
        [SerializeField] private string action = "Open the door";

        private string lockedLine;

        public bool IsLocked { get; private set; }
        public Transform Spot => spot;
        /// <summary>In the dark behind the door.</summary>
        public Vector3 Behind => transform.position - transform.forward * DarkDepth + Vector3.up * (spot.position.y - transform.position.y);
        public override Vector3 Position => spot.position;
        public override string Speaker => string.Empty;
        public override string Line => IsLocked ? lockedLine : string.Empty;
        public override string Action => IsLocked ? string.Empty : action;

        /// <summary>An unlocked door stands a little open, so it can be seen from the table.</summary>
        public void Setup(bool isLocked, string whenLocked, bool standsOpen)
        {
            IsLocked = isLocked;
            lockedLine = whenLocked;
            door.Snap(standsOpen && !isLocked ? Ajar : 0f);

            if (lamp != null)
            {
                lamp.enabled = !isLocked;
            }
        }

        public void Open() => door.Target = 1f;
        public void Close() => door.Target = 0f;

        /// <summary>Opens the door without the movement, for somebody who comes in.</summary>
        public void StandOpen() => door.Snap(1f);
    }
}
