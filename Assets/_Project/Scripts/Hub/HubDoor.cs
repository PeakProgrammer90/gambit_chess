using YourMoveStranger.Common;
using UnityEngine;

namespace YourMoveStranger.Hub
{
    /// <summary>A door of a room. It leads to another room or outside.</summary>
    public sealed class HubDoor : HubPlace
    {
        private const float Ajar = 0.2f;
        /// <summary>How far behind the door the dark begins.</summary>
        private const float DarkDepth = 0.7f;
        /// <summary>How open the door stands before somebody comes in. It swings the rest of the way by itself.</summary>
        private const float NearlyOpen = 0.8f;
        /// <summary>How far to the side and back one has to stand so that the door does not hit anybody.</summary>
        private const float StepAside = 0.35f;
        private const float StepBack = 0.25f;
        private const float StepInside = 0.65f;
        private const float HandleHeight = 1.1f;
        /// <summary>From the middle of the door to the wall next to its frame.</summary>
        private const float PromptAside = 1f;
        private const float FrameHeight = 2.35f;
        /// <summary>Between these distances from the door, somebody comes out of the dark.</summary>
        private const float LightFrom = 0.25f;
        private const float LightTo = 0.75f;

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
        /// <summary>In the room, far enough from the door to close it.</summary>
        public Vector3 Inside => spot.position + transform.forward * StepInside;
        /// <summary>Next to the door, out of the way of its leaf.</summary>
        public Vector3 Beside => spot.position + HandleSide * StepAside + transform.forward * StepBack;

        /// <summary>Points along the wall, from the hinge to the handle.</summary>
        private Vector3 HandleSide
        {
            get
            {
                Vector3 aside = Vector3.ProjectOnPlane(spot.position - door.Hinge, transform.forward);
                aside.y = 0f;
                return aside.normalized;
            }
        }

        public override Vector3 Position => spot.position;
        public override string Speaker => string.Empty;
        public override string Line => IsLocked ? lockedLine : string.Empty;
        public override string Action => IsLocked ? string.Empty : action;
        public override bool HasWordsBelow => true;

        /// <summary>On the wall next to the handle, or above the door.</summary>
        public override Vector3 GetPromptPoint(bool elsewhere) => transform.position + (elsewhere ? Vector3.up * FrameHeight : HandleSide * PromptAside + Vector3.up * HandleHeight);

        /// <summary>How much light falls on somebody who is walking through the door, from 0 to 1.</summary>
        public float GetLight(Vector3 walker) => Mathf.InverseLerp(LightFrom, LightTo, Vector3.Dot(walker - transform.position, transform.forward));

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

        /// <summary>Closes the door without the movement.</summary>
        public void Shut() => door.Snap(0f);

        /// <summary>Opens the door without the movement, for somebody who comes in.</summary>
        public void StandOpen() => door.Snap(1f);

        /// <summary>The door was pushed from the other side and is still moving a little.</summary>
        public void SwingWide()
        {
            door.Snap(NearlyOpen);
            door.Target = 1f;
        }
    }
}
