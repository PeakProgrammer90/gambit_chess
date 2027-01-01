using System;
using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Leads the player through the rooms of the cabin: which doors are open, who talks and when a match starts.</summary>
    public sealed class HubController : MonoBehaviour
    {
        private const float SitLength = 1.7f;
        private const float DoorLength = 0.75f;
        private const float UnlockDelay = 1.3f;

        [SerializeField] private TournamentData tournament;
        [Tooltip("One room for each table of the tournament, in the same order.")]
        [SerializeField] private HubRoom[] rooms;
        [SerializeField] private HubInput input;
        [SerializeField] private HubPlayer player;
        [SerializeField] private HubCamera hubCamera;
        [SerializeField] private HubHud hud;
        [SerializeField] private HubSounds sounds;
        [SerializeField] private float talkDistance = 1.5f;

        private int current;
        private HubPlace near;
        private bool isBusy;

        private HubRoom Room => rooms[current];

        private void Awake()
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                TableData next = i + 1 < rooms.Length ? tournament.tables[i + 1] : null;
                rooms[i].Setup(tournament.tables[i], next, i < PlayerProgress.BeatenTables);
                rooms[i].gameObject.SetActive(false);
            }
        }

        private void OnEnable() => input.Interacted += OnInteracted;
        private void OnDisable() => input.Interacted -= OnInteracted;

        private void Start()
        {
            int played = SceneFlow.SelectedIndex;

            if (played >= 0 && played < rooms.Length)
            {
                // Back from a match: stand up next to the chair.
                Enter(played, rooms[played].Table.Position + new Vector3(0.2f, 0f, -0.9f), 180f);

                if (!Room.Exit.IsLocked)
                {
                    Invoke(nameof(Unlock), UnlockDelay);
                }
            }
            else
            {
                current = Mathf.Min(PlayerProgress.BeatenTables, rooms.Length - 1);
                Enter(current, rooms[current].Entry.Spot);
            }

            hud.FadeIn();
        }

        private void Update()
        {
            hud.Tick(Time.deltaTime);

            if (isBusy)
            {
                return;
            }

            HubPlace closest = FindNear();

            if (closest == near)
            {
                return;
            }

            near = closest;

            if (near == null)
            {
                hud.HideTalk();
                return;
            }

            hud.ShowTalk(near, input.InteractKey);

            if (near is HubTable table)
            {
                sounds.Speak(table);
            }
            else if (near is HubDoor { IsLocked: true })
            {
                sounds.TryDoor();
            }
        }

        private void Unlock() => sounds.UnlockDoor();

        private void OnInteracted()
        {
            if (isBusy || near == null || near.Action.Length == 0)
            {
                return;
            }

            if (near is HubTable table)
            {
                SitDown(table);
            }
            else if (near is HubDoor door)
            {
                GoThrough(door);
            }
        }

        private async void SitDown(HubTable table)
        {
            BeBusy();
            player.gameObject.SetActive(false);
            table.SitDown();
            sounds.SitDown();
            hubCamera.GlideTo(table.SeatView);

            if (await Wait(SitLength))
            {
                hud.FadeOut(() => SceneFlow.EnterMatch(table.Table, current));
            }
        }

        private async void GoThrough(HubDoor door)
        {
            bool goesOn = door == Room.Exit;
            BeBusy();
            player.enabled = false;
            door.Open();
            sounds.OpenDoor();

            if (!await Wait(DoorLength))
            {
                return;
            }

            int next = current + (goesOn ? 1 : -1);

            if (next < 0 || next >= rooms.Length)
            {
                hud.FadeOut(SceneFlow.GoOutside);
                return;
            }

            hud.FadeOut(() =>
            {
                Enter(next, goesOn ? rooms[next].Entry.Spot : rooms[next].Exit.Spot);
                hud.FadeIn();
            });
        }

        private void BeBusy()
        {
            isBusy = true;
            near = null;
            hud.HideTalk();
        }

        private void Enter(int index, Transform spot) => Enter(index, spot.position, spot.eulerAngles.y);

        private void Enter(int index, Vector3 position, float turn)
        {
            Room.gameObject.SetActive(false);
            current = index;
            Room.gameObject.SetActive(true);
            player.Place(position, turn);
            player.enabled = true;
            hubCamera.Enter(Room);
            Room.Table.Watch(player.transform);
            hud.ShowRoom(Room.Table.Speaker);
            isBusy = false;
        }

        /// <summary>False if the scene was left in the meantime.</summary>
        private async Awaitable<bool> Wait(float seconds)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(seconds, destroyCancellationToken);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        private HubPlace FindNear()
        {
            HubPlace best = null;
            float bestDistance = talkDistance;

            foreach (HubPlace place in Room.Places)
            {
                float distance = Vector3.Distance(player.transform.position, place.Position);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = place;
                }
            }

            return best;
        }
    }
}
