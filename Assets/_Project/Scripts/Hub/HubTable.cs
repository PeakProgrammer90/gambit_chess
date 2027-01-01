using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Hub
{
    public enum TableState
    {
        Open,
        Beaten,
        /// <summary>The table has no waves yet.</summary>
        Unfinished
    }

    /// <summary>The table of a room with its lamp and the opponent, who keeps looking at the player.</summary>
    public sealed class HubTable : HubPlace
    {
        private const float EyeHeight = 1.5f;
        private const float BesideChair = 0.5f;
        private const float SeatHeight = 0.5f;
        /// <summary>Far enough from the chair that somebody standing in front of it does not hide the prompt.</summary>
        private const float PromptAside = 0.64f;

        [SerializeField] private PersonView opponent;
        [SerializeField] private Light lamp;
        [SerializeField] private GameObject emptyChair;
        [Tooltip("Never shown. Its head is where the player's head goes.")]
        [SerializeField] private GameObject seatedPlayer;
        [Tooltip("Where the camera goes when the player sits down.")]
        [SerializeField] private Transform seatView;

        private float fullLight;
        private bool isBack;
        private string line = string.Empty;

        /// <summary>0 is dark, 1 is normal.</summary>
        public float Glow { get; set; } = 1f;

        public TableData Table { get; private set; }
        public Light Lamp => lamp;
        public Transform SeatView => seatView;
        public TableState State { get; private set; }
        public bool CanPlay => State != TableState.Unfinished;
        public override Vector3 Position => emptyChair.transform.position;
        public override string Speaker => Table.opponentName;
        public override string Action => CanPlay ? "Sit down" : string.Empty;

        public override string Line => line;

        public override Vector3 GetPromptPoint(bool elsewhere) => Position + new Vector3(elsewhere ? -PromptAside : PromptAside, SeatHeight, 0f);

        /// <summary>The opponent says something else each time.</summary>
        public override void Approach()
        {
            line = State switch
            {
                TableState.Open => LinePicker.Pick(isBack && Table.lines.again.Length > 0 ? Table.lines.again : Table.lines.open),
                TableState.Beaten => LinePicker.Pick(Table.lines.beaten),
                _ => Table.lines.unfinished
            };
        }

        /// <param name="wasPlayed">The player has just come back from a match at this table.</param>
        public void Setup(TableData table, bool isBeaten, bool wasPlayed)
        {
            isBack = wasPlayed;
            Table = table;
            State = !table.IsPlayable ? TableState.Unfinished : isBeaten ? TableState.Beaten : TableState.Open;
            fullLight = lamp.intensity;
            seatedPlayer.SetActive(false);
        }

        public void Watch(Transform visitor)
        {
            opponent.Watch(visitor, EyeHeight);
        }

        /// <summary>Where somebody stands before sitting down, next to the chair on the side they come from.</summary>
        public Vector3 GetPlaceBeside(Vector3 visitor)
        {
            float side = visitor.x < Position.x ? -1f : 1f;
            return Position + new Vector3(side * BesideChair, 0f, 0f);
        }

        /// <summary>The player's head when sitting.</summary>
        public Vector3 SeatedHead => seatedPlayer.GetComponent<PersonView>().Head.position;

        private void Update()
        {
            // Old bulbs get weaker now and then.
            float noise = Mathf.PerlinNoise(Time.time * 3f, transform.position.x * 7.3f);
            lamp.intensity = Glow * fullLight * (1f - 0.45f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 0.96f, noise)));
        }
    }
}
