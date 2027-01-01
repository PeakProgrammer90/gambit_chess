using System;
using System.Collections.Generic;
using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Hub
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

        private Light[] lights;
        private float[] fullLights;

        public HubTable Table => table;
        public HubDoor Entry => entry;
        public HubDoor Exit => exit;

        /// <summary>How bright the room is, from 0 to 1. Rooms come out of the dark when somebody walks in.</summary>
        public void SetGlow(float glow)
        {
            table.Glow = glow;

            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].intensity = fullLights[i] * glow;
            }
        }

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
        /// <param name="isExitOpen">The player can go on to the next room.</param>
        /// <param name="wasPlayed">The player has just come back from a match in this room.</param>
        public void Setup(TableData data, TableData next, bool isBeaten, bool isExitOpen, bool wasPlayed)
        {
            // The lamp and the fire change their brightness on their own.
            lights = Array.FindAll(GetComponentsInChildren<Light>(true), light => light != table.Lamp && !light.TryGetComponent(out FlickeringLight _));
            fullLights = Array.ConvertAll(lights, light => light.intensity);
            table.Setup(data, isBeaten, wasPlayed);
            entry.Setup(false, string.Empty, false);
            exit.Setup(!isExitOpen, next != null ? next.lines.locked : "Locked. There's snow on the floor in front of it.", true);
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
