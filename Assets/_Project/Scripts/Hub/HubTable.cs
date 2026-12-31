using GambitDefense.Core;
using GambitDefense.Match;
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

    /// <summary>One table in the tournament hall with its opponent, lamp and barrier.</summary>
    public sealed class HubTable : MonoBehaviour
    {
        private const float DimmedLight = 0.18f;

        [SerializeField] private string opponentName;
        [Tooltip("Leave empty until the table can be played.")]
        [SerializeField] private TableData table;
        [SerializeField] private PersonView opponent;
        [SerializeField] private Light lamp;
        [SerializeField] private GameObject barrier;
        [SerializeField] private GameObject emptyChair;
        [SerializeField] private GameObject seatedPlayer;
        [Tooltip("Where the camera goes when the player sits down.")]
        [SerializeField] private Transform seatView;
        [SerializeField] private Transform nameAnchor;

        [Header("What the opponent says")]
        [SerializeField, TextArea] private string lockedLine;
        [SerializeField, TextArea] private string openLine;
        [SerializeField, TextArea] private string beatenLine;

        private float fullLight;

        public string OpponentName => opponentName;
        public TableData Table => table;
        public Transform SeatView => seatView;
        public Vector3 NamePosition => nameAnchor.position;
        public Vector3 Chair => emptyChair.transform.position;
        public TableState State { get; private set; }
        public bool CanPlay => State == TableState.Open || State == TableState.Beaten;

        public string Line => State == TableState.Locked ? lockedLine
            : State == TableState.Beaten ? beatenLine
            : State == TableState.Open ? openLine
            : "Moment, ich muss meine Figuren noch aufstellen. Komm später wieder!";

        public void Setup(int index, int beatenTables)
        {
            State = index > beatenTables ? TableState.Locked
                : table == null ? TableState.Unfinished
                : index < beatenTables ? TableState.Beaten
                : TableState.Open;

            fullLight = lamp.intensity;
            lamp.intensity = State == TableState.Locked ? fullLight * DimmedLight : fullLight;
            lamp.shadows = State == TableState.Locked ? LightShadows.None : LightShadows.Soft;
            barrier.SetActive(State == TableState.Locked);
            seatedPlayer.SetActive(false);
        }

        public void Greet()
        {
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
