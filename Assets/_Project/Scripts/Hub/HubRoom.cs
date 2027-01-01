using System.Collections.Generic;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>One opponent's room. Only the room the player is in exists, the others are switched off.</summary>
    public sealed class HubRoom : MonoBehaviour
    {
        [SerializeField] private HubTable table;
        [SerializeField] private HubDoor entry;
        [SerializeField] private HubDoor exit;
        [Tooltip("How far the camera may move to the left and right of the middle.")]
        [SerializeField] private float cameraSide = 1f;
        [Tooltip("Nearest and furthest point the camera follows the player to, along the room.")]
        [SerializeField] private Vector2 cameraDepth = new Vector2(-3f, 1f);

        public HubTable Table => table;
        public HubDoor Entry => entry;
        public HubDoor Exit => exit;

        public IEnumerable<HubPlace> Places
        {
            get
            {
                yield return table;
                yield return entry;
                yield return exit;
            }
        }

        /// <param name="next">The opponent behind the exit, or null if it leads outside.</param>
        public void Setup(TableData data, TableData next, bool isBeaten)
        {
            table.Setup(data, isBeaten);
            entry.Setup(false, string.Empty, false);
            exit.Setup(!isBeaten, next != null ? next.lines.locked : "Locked. There is snow on the floor in front of it.", true);
        }

        /// <summary>The point the camera should follow while the player stands at the given position.</summary>
        public Vector3 GetFocus(Vector3 player)
        {
            Vector3 origin = transform.position;
            return new Vector3(
                origin.x + Mathf.Clamp(player.x - origin.x, -cameraSide, cameraSide),
                0f,
                origin.z + Mathf.Clamp(player.z - origin.z, cameraDepth.x, cameraDepth.y));
        }
    }
}
