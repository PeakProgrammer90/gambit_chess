using System.Collections;
using GambitDefense.Match;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GambitDefense.Hub
{
    /// <summary>Runs the tournament hall: who the player talks to and when a match starts.</summary>
    public sealed class HubController : MonoBehaviour
    {
        private const float SitLength = 1.7f;

        [Tooltip("In tournament order. Beating a table opens the next one.")]
        [SerializeField] private HubTable[] tables;
        [SerializeField] private HubPlayer player;
        [SerializeField] private HubCamera hubCamera;
        [SerializeField] private Camera view;
        [SerializeField] private HubHud hud;
        [SerializeField] private float talkDistance = 1.7f;

        private HubTable near;
        private bool sitting;

        private void Awake()
        {
            for (int i = 0; i < tables.Length; i++)
            {
                tables[i].Setup(i, SceneFlow.BeatenTables);
            }

            if (SceneFlow.SelectedIndex >= 0 && SceneFlow.SelectedIndex < tables.Length)
            {
                // Back from a match: stand up next to the chair.
                player.Place(tables[SceneFlow.SelectedIndex].Chair + new Vector3(0.2f, 0f, -0.9f), 180f);
            }
        }

        private void Start()
        {
            hud.AddSigns(tables);
        }

        private void Update()
        {
            if (sitting)
            {
                return;
            }

            HubTable closest = FindNear();

            if (closest != near)
            {
                near = closest;

                if (near != null)
                {
                    near.Greet();
                    hud.ShowTalk(near);
                }
                else
                {
                    hud.HideTalk();
                }
            }

            if (near != null && near.CanPlay && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                StartCoroutine(SitDown(near));
            }
        }

        private void LateUpdate()
        {
            hud.PlaceSigns(tables, view);
        }

        private IEnumerator SitDown(HubTable table)
        {
            sitting = true;
            hud.HideTalk();
            hud.HideSigns();
            player.gameObject.SetActive(false);
            table.SitDown();
            hubCamera.GlideTo(table.SeatView);
            yield return new WaitForSeconds(SitLength);
            hud.FadeOut(() => SceneFlow.EnterMatch(table.Table, System.Array.IndexOf(tables, table)));
        }

        private HubTable FindNear()
        {
            HubTable best = null;
            float bestDistance = talkDistance;

            foreach (HubTable table in tables)
            {
                float distance = Vector3.Distance(player.transform.position, table.Chair);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = table;
                }
            }

            return best;
        }
    }
}
