using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Gives each table its own room, light, paper colour and things lying next to the board.</summary>
    public sealed class TableMood : MonoBehaviour
    {
        private static readonly int PaperTint = Shader.PropertyToID("_PaperTint");

        [SerializeField] private Light tableLamp;
        [SerializeField] private Light[] roomLights;
        [Tooltip("Where the opponent's things are put.")]
        [SerializeField] private Transform things;
        [Tooltip("The room is built around this seat.")]
        [SerializeField] private Transform opponent;
        [Tooltip("Crackles only in a room with a stove.")]
        [SerializeField] private AudioSource fire;

        public void Apply(TableData table)
        {
            MatchMood mood = table.mood;
            tableLamp.intensity *= mood.lampStrength;

            foreach (Light roomLight in roomLights)
            {
                roomLight.intensity *= mood.roomStrength;
            }

            // The alpha says how much of the usual paper colour is replaced.
            // Global colours are not converted to linear by themselves.
            Shader.SetGlobalColor(PaperTint, mood.paper.linear);

            RoomView room = table.room != null ? Instantiate(table.room).GetComponent<RoomView>() : null;

            if (room != null)
            {
                room.Surround(opponent, mood.roomStrength);
            }

            fire.gameObject.SetActive(room != null && room.HasFire);

            if (table.things != null)
            {
                Instantiate(table.things, things, false);
            }
        }

        private void OnDisable()
        {
            Shader.SetGlobalColor(PaperTint, Color.clear);
        }
    }
}
