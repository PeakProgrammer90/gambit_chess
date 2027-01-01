using System;
using System.Threading;
using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Hub
{
    /// <summary>Leads the player through the rooms of the cabin: which doors are open, who talks and when a match starts.</summary>
    public sealed class HubController : MonoBehaviour
    {
        private const float SeatPace = 0.6f;
        private const float LowerLength = 0.55f;
        /// <summary>The picture goes dark while the camera still moves towards the board, and the match goes on with the same movement.</summary>
        private const float SitFadeAt = 1.45f;
        private const float SitFade = 0.5f;
        /// <summary>How long the door swings before the player starts to walk.</summary>
        private const float DoorLength = 0.55f;
        private const float DoorPace = 0.62f;
        private const float AsidePace = 0.45f;
        private const float EntryPace = 0.5f;
        /// <summary>How long the open door stays empty when the player comes in from outside, counted from the black screen.</summary>
        private const float EmptyDoorLength = 0.45f;
        private const float EntryFade = 0.7f;
        private const float SkipFade = 0.25f;
        private const string SkipKeys = "Any key: skip";
        private const float LeaveFade = 0.7f;
        private const float UsualFade = 0.4f;
        /// <summary>How much closer the camera comes while that door is empty, in metres.</summary>
        private const float FirstDistance = 0.9f;
        private const float DoorCloseLength = 0.8f;
        private const float OutOfViewDelay = 1.5f;
        private const float LightLength = 1.9f;
        private const float UnlockDelay = 1.3f;

        [SerializeField] private TournamentData tournament;
        [Tooltip("One room for each table of the tournament, in the same order.")]
        [SerializeField] private HubRoom[] rooms;
        [SerializeField] private HubInput input;
        [SerializeField] private HubPlayer player;
        [SerializeField] private HubCamera hubCamera;
        [SerializeField] private HubHud hud;
        [SerializeField] private HubSounds sounds;
        [Tooltip("Falls in from the snow while the door to the outside is open. Its place is measured from the door.")]
        [SerializeField] private Light nightLight;
        [SerializeField] private float talkDistance = 1.5f;

        private int current;
        private HubPlace near;
        private bool isBusy;
        private bool isPaused;
        private CancellationTokenSource entry;

        private HubRoom Room => rooms[current];

        private void Awake()
        {
            nightLight.enabled = false;

            for (int i = 0; i < rooms.Length; i++)
            {
                TableData next = i + 1 < rooms.Length ? tournament.tables[i + 1] : null;
                rooms[i].Setup(tournament.tables[i], next, i < PlayerProgress.BeatenTables, PlayerProgress.IsExitOpen(i), i == SceneFlow.SelectedIndex);
                rooms[i].gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            input.Interacted += OnInteracted;
            input.Pressed += SkipEntry;
            input.PausePressed += OnPausePressed;
        }

        private void OnDisable()
        {
            input.Interacted -= OnInteracted;
            input.Pressed -= SkipEntry;
            input.PausePressed -= OnPausePressed;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            hud.Pause.Continued += () => SetPaused(false);
            hud.Pause.Left += LeaveCabin;
            int played = SceneFlow.SelectedIndex;

            if (played >= 0 && played < rooms.Length)
            {
                // Back from a match: stand up next to the chair.
                Enter(played, rooms[played].Table.Position + new Vector3(0.2f, 0f, -0.9f), 180f);
                hud.ShowRoom(Room.Table.Speaker);

                if (played < PlayerProgress.BeatenTables)
                {
                    Invoke(nameof(Unlock), UnlockDelay);
                }

                hud.FadeIn(UsualFade);
            }
            else
            {
                current = Mathf.Min(PlayerProgress.BeatenTables, rooms.Length - 1);

                if (SceneFlow.IsInHurry)
                {
                    StandInside();
                }
                else
                {
                    ComeIn(Room.Entry);
                    hud.FadeIn(EntryFade);
                }
            }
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
                hud.HidePlace();
                return;
            }

            near.Approach();
            hud.ShowPlace(near, input.InteractKey, player);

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
            if (isBusy || isPaused || near == null || near.Action.Length == 0)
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

        /// <summary>Only while the player walks around freely.</summary>
        private void OnPausePressed()
        {
            if (hud.IsFading)
            {
                return;
            }

            if (isPaused)
            {
                hud.Pause.GoBack();
            }
            else if (!isBusy)
            {
                SetPaused(true);
            }
        }

        /// <summary>Everybody stands still, and a line that is being spoken goes on afterwards.</summary>
        private void SetPaused(bool value)
        {
            isPaused = value;
            Time.timeScale = isPaused ? 0f : 1f;
            sounds.HoldSpeech(isPaused);
            hud.ShowPause(isPaused);
        }

        /// <summary>From the pause straight to the mountain, no matter how far the door is.</summary>
        private void LeaveCabin()
        {
            BeBusy();
            player.enabled = false;
            player.Stand();
            Time.timeScale = 1f;
            SceneFlow.PrepareOutside();
            hud.FadeOut(SceneFlow.GoOutside, LeaveFade);
        }

        private async void SitDown(HubTable table)
        {
            BeBusy();
            hud.HideRoom();
            hud.HideKeys();
            SceneFlow.PrepareMatch();
            hubCamera.GlideTo(table.SeatView);
            FadeIntoMatch(table);

            try
            {
                await player.WalkTo(table.GetPlaceBeside(player.transform.position), SeatPace, destroyCancellationToken);
                await player.WalkTo(table.Position, SeatPace, destroyCancellationToken, table.transform.position);
                sounds.SitDown();
                await player.LowerTo(table.SeatedHead, LowerLength, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The match has started.
            }
        }

        private async void FadeIntoMatch(HubTable table)
        {
            if (await Wait(SitFadeAt))
            {
                hud.FadeOut(() => SceneFlow.EnterMatch(table.Table, current), SitFade);
            }
        }

        private async void GoThrough(HubDoor door)
        {
            bool goesOn = door == Room.Exit;
            int next = current + (goesOn ? 1 : -1);
            BeBusy();
            CancelInvoke(nameof(CloseOtherRooms));
            hud.HideRoom();

            try
            {
                // Out of the way first, or the door would swing through the player.
                player.Passing = door;
                await player.WalkTo(door.Beside, AsidePace, destroyCancellationToken, door.Behind);
                player.Stand();
                door.Open();
                sounds.OpenDoor();
                await Awaitable.WaitForSecondsAsync(DoorLength, destroyCancellationToken);

                if (next < 0 || next >= rooms.Length)
                {
                    hud.HideKeys();
                    SceneFlow.PrepareOutside();
                    await player.WalkTo(door.Behind, DoorPace, destroyCancellationToken);
                    player.Stand();
                    hud.FadeOut(SceneFlow.GoOutside, LeaveFade);
                    return;
                }

                HubRoom left = Room;
                HubDoor other = goesOn ? rooms[next].Entry : rooms[next].Exit;
                hubCamera.IsPassing = true;
                rooms[next].gameObject.SetActive(true);
                rooms[next].Table.Watch(player.transform);
                other.StandOpen();
                ChangeLight(left, rooms[next]);
                await player.WalkTo(door.Behind, DoorPace, destroyCancellationToken);
                door.Close();
                current = next;
                hubCamera.Follow(Room);
                player.Passing = other;
                await player.WalkTo(other.Inside, DoorPace, destroyCancellationToken);
                Arrive(other);
                Invoke(nameof(CloseOtherRooms), OutOfViewDelay);
            }
            catch (OperationCanceledException)
            {
                // The scene was left in the meantime.
            }
        }

        /// <summary>The door from outside stands open on the dark for a moment before somebody walks in.</summary>
        private async void ComeIn(HubDoor door)
        {
            BeBusy();
            Enter(current, door.Behind, door.Spot.eulerAngles.y, FirstDistance);
            player.Passing = door;
            door.SwingWide();
            sounds.Creak();
            nightLight.transform.SetParent(door.transform, false);
            nightLight.enabled = true;
            hud.ShowKeys(SkipKeys);
            entry = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);

            try
            {
                while (hud.IsDark)
                {
                    await Awaitable.NextFrameAsync(entry.Token);
                }

                await Awaitable.WaitForSecondsAsync(EmptyDoorLength, entry.Token);
                await player.WalkTo(door.Inside, EntryPace, entry.Token);
                entry = null;
                hud.ShowKeys();
                Arrive(door);
                await ShutOutNight();
            }
            catch (OperationCanceledException)
            {
                // Skipped, or the scene was left in the meantime.
            }
        }

        private void SkipEntry()
        {
            if (entry == null || hud.IsDark)
            {
                return;
            }

            entry.Cancel();
            entry = null;
            player.Stand();
            hud.FadeOut(StandInside, SkipFade);
        }

        /// <summary>Starts in the room, with the door closed already.</summary>
        private void StandInside()
        {
            HubDoor door = Room.Entry;
            Enter(current, door.Inside, door.Spot.eulerAngles.y);
            door.Shut();
            nightLight.enabled = false;
            hud.ShowKeys();
            Settle();
            hud.FadeIn(UsualFade);
        }

        private async Awaitable ShutOutNight()
        {
            float full = nightLight.intensity;

            for (float age = 0f; age < DoorCloseLength; age += Time.deltaTime)
            {
                nightLight.intensity = full * (1f - Mathf.SmoothStep(0f, 1f, age / DoorCloseLength));
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            nightLight.enabled = false;
        }

        /// <summary>A room is switched off once the camera no longer sees it.</summary>
        private void CloseOtherRooms()
        {
            foreach (HubRoom room in rooms)
            {
                room.gameObject.SetActive(room == Room);
            }
        }

        private void Arrive(HubDoor door)
        {
            door.Close();
            sounds.CloseDoor();
            Settle();
        }

        /// <summary>The player can walk around again.</summary>
        private void Settle()
        {
            player.Passing = null;
            hubCamera.IsPassing = false;
            hud.ShowRoom(Room.Table.Speaker);
            player.Release();
            isBusy = false;
        }

        /// <summary>One room goes dark while the other one comes out of the dark.</summary>
        private async void ChangeLight(HubRoom from, HubRoom to)
        {
            try
            {
                for (float age = 0f; age < LightLength; age += Time.deltaTime)
                {
                    from.SetGlow(1f - Mathf.Clamp01(age / LightLength * 1.4f));
                    to.SetGlow(Mathf.SmoothStep(0f, 1f, age / LightLength));
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                }

                to.SetGlow(1f);
            }
            catch (OperationCanceledException)
            {
                // The scene was left in the meantime.
            }
        }

        private void BeBusy()
        {
            isBusy = true;
            near = null;
            hud.HidePlace(true);
        }

        private void Enter(int index, Vector3 position, float turn, float cameraDistance = 0f)
        {
            Room.gameObject.SetActive(false);
            current = index;
            Room.gameObject.SetActive(true);
            Room.SetGlow(1f);
            player.Place(position, turn);
            hubCamera.Enter(Room, cameraDistance);
            Room.Table.Watch(player.transform);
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
