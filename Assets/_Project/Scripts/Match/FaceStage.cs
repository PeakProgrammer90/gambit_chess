using System.Collections.Generic;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>The opponent's face alone in the dark, for the screens at the end of a match.</summary>
    public sealed class FaceStage : MonoBehaviour
    {
        [Tooltip("Sees only the opponent.")]
        [SerializeField] private Camera view;
        [Tooltip("The only light that stays on.")]
        [SerializeField] private Light lamp;
        [SerializeField] private Camera room;
        [Tooltip("From where the face is seen.")]
        [SerializeField] private Vector3 direction = new Vector3(-0.16f, 0.02f, -1f);
        [Tooltip("How much room there is around the head.")]
        [SerializeField] private float margin = 1.55f;
        [Tooltip("How far right of the middle the face is, as a part of the picture's width.")]
        [SerializeField] private float side = 0.3f;

        /// <summary>People move in single pictures, so more of them would only cost time. The same as in PersonView.</summary>
        private const float PicturesPerSecond = 12f;

        private readonly List<Light> roomLights = new List<Light>();
        private OpponentSeat shown;
        private int roomMask;
        private float nextPicture;

        public Texture Picture => view.targetTexture;

        private void Awake()
        {
            view.enabled = false;
            lamp.enabled = false;
            // Shifts the lens instead of the camera, so that the face is not seen at an angle.
            Matrix4x4 lens = view.projectionMatrix;
            lens.m02 = -2f * side;
            view.projectionMatrix = lens;
        }

        public void Show(OpponentSeat opponent)
        {
            if (shown != null)
            {
                return;
            }

            shown = opponent;
            opponent.Watch(view.transform);

            foreach (Light other in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (other != lamp && other.enabled)
                {
                    other.enabled = false;
                    roomLights.Add(other);
                }
            }

            // Nobody sees the room behind the black screen, so it is not drawn.
            roomMask = room.cullingMask;
            room.cullingMask = 0;
            lamp.enabled = true;
            nextPicture = 0f;
        }

        public void Hide()
        {
            if (shown == null)
            {
                return;
            }

            shown.Watch(room.transform);
            shown = null;
            roomLights.ForEach(other => other.enabled = true);
            roomLights.Clear();
            room.cullingMask = roomMask;
            lamp.enabled = false;
            view.enabled = false;
        }

        private void LateUpdate()
        {
            if (shown == null)
            {
                return;
            }

            view.enabled = Time.unscaledTime >= nextPicture;

            if (view.enabled)
            {
                nextPicture = Time.unscaledTime + 1f / PicturesPerSecond;
                shown.Face(view, direction, margin);
            }
        }
    }
}
