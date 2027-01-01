using UnityEngine;

namespace YourMoveStranger.Menu
{
    /// <summary>Something on the mountain that can be clicked. It moves a little while the mouse is over it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class MenuTarget : MonoBehaviour
    {
        private const float PicturesPerSecond = 12f;

        [Tooltip("What moves under the mouse. Leave empty if something else shows it.")]
        [SerializeField] private Transform moving;
        [SerializeField] private Vector3 hoverTurn = new Vector3(0f, 0f, 3.5f);
        [SerializeField] private Vector3 hoverShift = new Vector3(0f, 0f, 0.06f);
        [SerializeField] private float settleTime = 0.12f;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private float shown;
        private float speed;
        private float nextPicture;

        public bool IsHovered { get; set; }

        private void Awake()
        {
            if (moving != null)
            {
                restPosition = moving.localPosition;
                restRotation = moving.localRotation;
            }
        }

        private void Update()
        {
            shown = Mathf.SmoothDamp(shown, IsHovered ? 1f : 0f, ref speed, settleTime);

            if (moving == null || Time.time < nextPicture)
            {
                return;
            }

            nextPicture = Time.time + 1f / PicturesPerSecond;
            moving.localPosition = restPosition + hoverShift * shown;
            moving.localRotation = restRotation * Quaternion.Euler(hoverTurn * shown);
        }
    }
}
