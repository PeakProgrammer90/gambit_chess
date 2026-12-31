using GambitDefense.Common;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Runs the tournament hall: who the player talks to and when a match starts.</summary>
    public sealed class HubController : MonoBehaviour
    {
        private const float SitLength = 1.7f;

        [SerializeField] private TournamentData tournament;
        [Tooltip("One seat for each table of the tournament, in the same order.")]
        [SerializeField] private HubTable[] seats;
        [SerializeField] private HubInput input;
        [SerializeField] private HubPlayer player;
        [SerializeField] private HubCamera hubCamera;
        [SerializeField] private Camera view;
        [SerializeField] private HubHud hud;
        [SerializeField] private HubSounds sounds;
        [SerializeField] private float talkDistance = 1.7f;

        private HubTable near;
        private bool sitting;

        private void Awake()
        {
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i].Setup(tournament.tables[i], i, PlayerProgress.BeatenTables);
            }

            if (SceneFlow.SelectedIndex >= 0 && SceneFlow.SelectedIndex < seats.Length)
            {
                // Back from a match: stand up next to the chair.
                player.Place(seats[SceneFlow.SelectedIndex].Chair + new Vector3(0.2f, 0f, -0.9f), 180f);
            }
        }

        private void OnEnable() => input.Interacted += OnInteracted;
        private void OnDisable() => input.Interacted -= OnInteracted;

        private void Start()
        {
            hud.AddSigns(seats);
        }

        private void Update()
        {
            if (sitting)
            {
                return;
            }

            HubTable closest = FindNear();

            if (closest == near)
            {
                return;
            }

            near = closest;

            if (near != null)
            {
                near.Greet(player.transform);
                sounds.Speak(near);
                hud.ShowTalk(near, input.InteractKey);
            }
            else
            {
                hud.HideTalk();
            }
        }

        private void LateUpdate()
        {
            hud.PlaceSigns(seats, view);
        }

        private async void OnInteracted()
        {
            if (sitting || near == null || !near.CanPlay)
            {
                return;
            }

            sitting = true;
            hud.HideTalk();
            hud.HideSigns();
            player.gameObject.SetActive(false);
            near.SitDown();
            sounds.SitDown();
            hubCamera.GlideTo(near.SeatView);

            try
            {
                await Awaitable.WaitForSecondsAsync(SitLength, destroyCancellationToken);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }

            hud.FadeOut(() => SceneFlow.EnterMatch(near.Table, System.Array.IndexOf(seats, near)));
        }

        private HubTable FindNear()
        {
            HubTable best = null;
            float bestDistance = talkDistance;

            foreach (HubTable seat in seats)
            {
                float distance = Vector3.Distance(player.transform.position, seat.Chair);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = seat;
                }
            }

            return best;
        }
    }
}
