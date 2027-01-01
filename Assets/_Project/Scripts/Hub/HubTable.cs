using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Hub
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

        [SerializeField] private PersonView opponent;
        [SerializeField] private Light lamp;
        [SerializeField] private GameObject emptyChair;
        [SerializeField] private GameObject seatedPlayer;
        [Tooltip("Where the camera goes when the player sits down.")]
        [SerializeField] private Transform seatView;

        private float fullLight;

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

        public override string Line => State switch
        {
            TableState.Open => Table.lines.open,
            TableState.Beaten => Table.lines.beaten,
            _ => Table.lines.unfinished
        };

        public void Setup(TableData table, bool isBeaten)
        {
            Table = table;
            State = !table.IsPlayable ? TableState.Unfinished : isBeaten ? TableState.Beaten : TableState.Open;
            fullLight = lamp.intensity;
            seatedPlayer.SetActive(false);
        }

        public void Watch(Transform visitor)
        {
            opponent.Watch(visitor, EyeHeight);
        }

        public void SitDown()
        {
            seatedPlayer.SetActive(true);
            opponent.Watch(null);
            opponent.LookAt(seatedPlayer.transform.position + Vector3.up * EyeHeight, 60f);
        }

        private void Update()
        {
            // Old bulbs flicker now and then.
            float noise = Mathf.PerlinNoise(Time.time * 3f, transform.position.x * 7.3f);
            lamp.intensity = Glow * (noise > 0.9f ? fullLight * 0.5f : fullLight);
        }
    }
}
