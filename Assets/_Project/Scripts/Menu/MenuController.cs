using GambitDefense.Common;
using UnityEngine;

namespace GambitDefense.Menu
{
    /// <summary>The mountain in front of the cabin: the door starts the game, the signpost has the rest.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        private const float FarthestTarget = 200f;
        private const float Ajar = 0.45f;
        private const float DoorOpensAt = 0.55f;

        [SerializeField] private MenuInput input;
        [SerializeField] private MenuHud hud;
        [SerializeField] private MenuCamera walker;
        [SerializeField] private Camera view;
        [SerializeField] private MenuTarget doorTarget;
        [SerializeField] private MenuTarget settingsTarget;
        [SerializeField] private MenuTarget quitTarget;
        [SerializeField] private SwingDoor door;
        [Tooltip("Falls out of the open door onto the snow.")]
        [SerializeField] private Light doorLight;
        [SerializeField] private WindowWatcher watcher;
        [SerializeField] private SoundPlayer player;
        [SerializeField] private SoundSet sounds;
        [SerializeField] private float stepGap = 0.52f;

        private MenuTarget hovered;
        private float fullDoorLight;
        private float untilStep;
        private bool isWalking;
        private bool isInside;

        private void Awake()
        {
            fullDoorLight = doorLight.intensity;
            doorLight.intensity = 0f;
        }

        private void OnEnable()
        {
            input.Selected += OnSelected;
            input.WentInside += GoInside;
            input.WentBack += OnBack;
            hud.StartedOver += PlayerProgress.Reset;
        }

        private void OnDisable()
        {
            input.Selected -= OnSelected;
            input.WentInside -= GoInside;
            input.WentBack -= OnBack;
            hud.StartedOver -= PlayerProgress.Reset;
        }

        private void Update()
        {
            if (isWalking)
            {
                Walk();
            }
            else
            {
                Vector2 pointer = input.Pointer;
                Vector2 part = view.ScreenToViewportPoint(pointer);
                walker.Pointer = new Vector2(Mathf.Clamp(part.x * 2f - 1f, -1f, 1f), Mathf.Clamp(part.y * 2f - 1f, -1f, 1f));
                watcher.Tick(pointer, view);
                Hover(hud.IsShowingSettings ? null : FindTarget(pointer));
            }

            doorLight.intensity = Mathf.MoveTowards(doorLight.intensity, fullDoorLight * door.Target, fullDoorLight * Time.deltaTime * 1.5f);
        }

        private void Walk()
        {
            untilStep -= Time.deltaTime;

            if (untilStep <= 0f && walker.Progress < 0.92f)
            {
                untilStep = stepGap;
                player.Play(sounds.snowStep);
            }

            if (door.Target < 1f && walker.Progress > DoorOpensAt)
            {
                door.Target = 1f;
                player.Play(sounds.doorOpen);
            }

            if (!isInside && walker.Progress >= 0.94f)
            {
                isInside = true;
                hud.FadeOut(SceneFlow.EnterCabin);
            }
        }

        private MenuTarget FindTarget(Vector2 pointer)
        {
            return Physics.Raycast(view.ScreenPointToRay(pointer), out RaycastHit hit, FarthestTarget) ? hit.collider.GetComponent<MenuTarget>() : null;
        }

        private void Hover(MenuTarget target)
        {
            if (target == hovered)
            {
                return;
            }

            if (hovered != null)
            {
                hovered.IsHovered = false;
            }

            hovered = target;
            door.Target = hovered == doorTarget ? Ajar : 0f;

            if (hovered == null)
            {
                return;
            }

            hovered.IsHovered = true;
            player.Play(hovered == doorTarget ? sounds.doorUnlocked : sounds.move, 1f, 0.6f);
        }

        private void OnSelected()
        {
            if (isWalking || hovered == null)
            {
                return;
            }

            if (hovered == doorTarget)
            {
                GoInside();
            }
            else if (hovered == settingsTarget)
            {
                player.Play(sounds.place);
                hud.ShowSettings();
            }
            else if (hovered == quitTarget)
            {
                Quit();
            }
        }

        private void GoInside()
        {
            if (isWalking || hud.IsShowingSettings)
            {
                return;
            }

            Hover(null);
            isWalking = true;
            hud.HideTitle();
            walker.WalkToDoor();
        }

        private void OnBack()
        {
            if (hud.IsShowingSettings)
            {
                hud.HideSettings();
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
