using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>The chess clock on the table. Pressing it starts the next wave.</summary>
    public sealed class ChessClock : MonoBehaviour
    {
        [SerializeField] private Transform playerButton;
        [SerializeField] private Transform opponentButton;
        [SerializeField] private Transform[] hands;
        [SerializeField] private float buttonTravel = 0.02f;

        private Vector3 playerUp;
        private Vector3 opponentUp;

        public bool IsRunning { get; set; }

        public bool IsHit(Ray ray) => Physics.Raycast(ray, out RaycastHit hit) && hit.collider.GetComponentInParent<ChessClock>() == this;

        private void Awake()
        {
            playerUp = playerButton.localPosition;
            opponentUp = opponentButton.localPosition;
        }

        private void Update()
        {
            Press(playerButton, playerUp, IsRunning);
            Press(opponentButton, opponentUp, !IsRunning);

            if (!IsRunning)
            {
                return;
            }

            foreach (Transform hand in hands)
            {
                hand.Rotate(0f, 0f, -60f * Time.deltaTime, Space.Self);
            }
        }

        private void Press(Transform button, Vector3 up, bool pressed)
        {
            Vector3 target = up + Vector3.down * (pressed ? buttonTravel : 0f);
            button.localPosition = Vector3.MoveTowards(button.localPosition, target, buttonTravel * 8f * Time.deltaTime);
        }
    }
}
