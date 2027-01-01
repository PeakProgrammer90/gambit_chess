using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>The chess clock on the table. Pressing it starts the next wave. During a wave its left face shows when the player may move again.</summary>
    public sealed class ChessClock : MonoBehaviour
    {
        [SerializeField] private Transform playerButton;
        [SerializeField] private Transform opponentButton;
        [SerializeField] private Transform playerHand;
        [SerializeField] private Transform opponentHand;
        [Tooltip("Grows on the player's face until their own move is ready.")]
        [SerializeField] private MeshRenderer readyMark;
        [SerializeField] private MatchTheme theme;
        [SerializeField] private float buttonTravel = 0.02f;
        [Tooltip("Where the words next to the clock are, seen from the clock.")]
        [SerializeField] private Vector3 textOffset = new Vector3(-1.5f, -0.25f, -1.35f);

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private Vector3 markSize;
        private Quaternion handStart;

        private Vector3 playerUp;
        private Vector3 opponentUp;

        public bool IsRunning { get; set; }

        /// <summary>From 0 right after the player's own move to 1 when they may move again.</summary>
        public float Ready { get; set; }

        public Vector3 TextPoint => transform.position + textOffset;

        public bool IsHit(Ray ray) => Physics.Raycast(ray, out RaycastHit hit) && hit.collider.GetComponentInParent<ChessClock>() == this;

        private void Awake()
        {
            playerUp = playerButton.localPosition;
            opponentUp = opponentButton.localPosition;
            handStart = playerHand.localRotation;
            markSize = readyMark.transform.localScale;
            block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            Press(playerButton, playerUp, IsRunning);
            Press(opponentButton, opponentUp, !IsRunning);

            readyMark.enabled = IsRunning;

            if (!IsRunning)
            {
                return;
            }

            opponentHand.Rotate(0f, 0f, -60f * Time.deltaTime, Space.Self);
            playerHand.localRotation = handStart * Quaternion.Euler(0f, 0f, -360f * Ready);
            readyMark.transform.localScale = markSize * Mathf.Lerp(0.15f, 1f, Ready);
            block.SetColor(BaseColor, Ready >= 1f ? theme.ownMove : theme.ownMoveWaiting);
            readyMark.SetPropertyBlock(block);
        }

        private void Press(Transform button, Vector3 up, bool pressed)
        {
            Vector3 target = up + Vector3.down * (pressed ? buttonTravel : 0f);
            button.localPosition = Vector3.MoveTowards(button.localPosition, target, buttonTravel * 8f * Time.deltaTime);
        }
    }
}
