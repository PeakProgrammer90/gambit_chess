using GambitDefense.Core;
using GambitDefense.Common;
using UnityEngine;

namespace GambitDefense.Hub
{
    public enum TableState
    {
        Locked,
        Open,
        Beaten,
        /// <summary>The player has earned it, but the table has no waves yet.</summary>
        Unfinished
    }

    /// <summary>One table in the tournament cabin with its opponent, lamp and barrier.</summary>
    public sealed class HubTable : MonoBehaviour
    {
        private const float DimmedLight = 0.5f;

        [SerializeField] private PersonView opponent;
        [SerializeField] private Light lamp;
        [SerializeField] private GameObject barrier;
        [SerializeField] private GameObject emptyChair;
        [SerializeField] private GameObject seatedPlayer;
        [Tooltip("Where the camera goes when the player sits down.")]
        [SerializeField] private Transform seatView;
        [SerializeField] private Transform nameAnchor;

        private float fullLight;

        public TableData Table { get; private set; }
        public string OpponentName => Table.opponentName;
        public Transform SeatView => seatView;
        public Vector3 NamePosition => nameAnchor.position;
        public Vector3 Chair => emptyChair.transform.position;
        public TableState State { get; private set; }
        public bool CanPlay => State == TableState.Open || State == TableState.Beaten;

        public string Line => State switch
        {
            TableState.Locked => Table.lines.locked,
            TableState.Open => Table.lines.open,
            TableState.Beaten => Table.lines.beaten,
            _ => Table.lines.unfinished
        };

        public void Setup(TableData table, int index, int beatenTables)
        {
            Table = table;
            State = index > beatenTables ? TableState.Locked
                : !table.IsPlayable ? TableState.Unfinished
                : index < beatenTables ? TableState.Beaten
                : TableState.Open;

            fullLight = lamp.intensity;
            lamp.intensity = State == TableState.Locked ? fullLight * DimmedLight : fullLight;
            lamp.shadows = State == TableState.Locked ? LightShadows.None : LightShadows.Soft;
            barrier.SetActive(State == TableState.Locked);
            seatedPlayer.SetActive(false);
        }

        public void Greet(Transform visitor)
        {
            opponent.LookAt(visitor.position + Vector3.up * 1.4f, 3f);

            if (State == TableState.Locked)
            {
                opponent.ShakeHead();
            }
            else
            {
                opponent.Nod();
            }
        }

        public void SitDown()
        {
            seatedPlayer.SetActive(true);
            opponent.Reach();
        }

        private void Update()
        {
            // Old bulbs flicker now and then, those over locked tables more often.
            float limit = State == TableState.Locked ? 0.72f : 0.93f;
            float noise = Mathf.PerlinNoise(Time.time * 3f, transform.position.x * 7.3f);
            float target = State == TableState.Locked ? fullLight * DimmedLight : fullLight;
            lamp.intensity = noise > limit ? target * 0.55f : target;
        }
    }
}
