using YourMoveStranger.Common;
using UnityEngine;

namespace YourMoveStranger.Menu
{
    /// <summary>The mountain in front of the cabin: the door starts the game, the signpost has the rest.</summary>
    public sealed class MenuController : MonoBehaviour
    {
        private const float FarthestTarget = 200f;
        private const float Ajar = 0.45f;
        /// <summary>Counted in footprints before the last one, which lies on the doorstep.</summary>
        private const float DoorOpensAt = 6.6f;
        private const float DarkAt = 1.8f;
        private const float DarkLength = 0.6f;
        private const float SkipLength = 0.35f;
        /// <summary>The click that starts the walk may not skip it as well.</summary>
        private const float SkipAfter = 0.4f;
        /// <summary>On the way back from the cabin, as a part of that way.</summary>
        private const float DoorClosesAt = 0.16f;
        private const float TitleAt = 0.6f;

        [SerializeField] private MenuInput input;
        [SerializeField] private MenuHud hud;
        [SerializeField] private MenuCamera walker;
        [SerializeField] private Camera view;
        [SerializeField] private MenuTarget doorTarget;
        [SerializeField] private MenuTarget settingsTarget;
        [SerializeField] private MenuTarget quitTarget;
        [SerializeField] private SwingDoor door;
        [SerializeField] private WindowWatcher watcher;
        [SerializeField] private SoundPlayer player;
        [SerializeField] private SoundSet sounds;

        private MenuTarget hovered;
        private bool isWalking;
        private bool isInside;
        private bool isLeaving;
        private float walkStart;

        private void OnEnable()
        {
            input.Selected += OnSelected;
            input.WentInside += GoInside;
            input.WentBack += OnBack;
            input.Pressed += Skip;
            walker.Stepped += OnStepped;
        }

        private void OnDisable()
        {
            input.Selected -= OnSelected;
            input.WentInside -= GoInside;
            input.WentBack -= OnBack;
            input.Pressed -= Skip;
            walker.Stepped -= OnStepped;
        }

        private void Start()
        {
            if (SceneFlow.IsComingOut)
            {
                isLeaving = true;
                hud.HideTitle();
                door.Snap(1f);
                walker.ComeBack();
            }
        }

        private void Update()
        {
            if (isWalking)
            {
                Walk();
            }
            else if (isLeaving)
            {
                Leave();
            }
            else
            {
                Vector2 pointer = input.Pointer;
                Vector2 part = view.ScreenToViewportPoint(pointer);
                walker.Pointer = new Vector2(Mathf.Clamp(part.x * 2f - 1f, -1f, 1f), Mathf.Clamp(part.y * 2f - 1f, -1f, 1f));
                watcher.Tick(pointer, view);
                Hover(hud.IsBusy ? null : FindTarget(pointer));
            }
        }

        private void Walk()
        {
            if (door.Target < 1f && walker.FootprintsLeft < DoorOpensAt)
            {
                door.Target = 1f;
                player.Play(sounds.doorOpen);
            }

            if (walker.FootprintsLeft < DarkAt)
            {
                Enter(false, DarkLength);
            }
        }

        /// <summary>The view goes back to its place, while the door falls shut and the title returns.</summary>
        private void Leave()
        {
            if (door.Target > 0f && walker.WayBack > DoorClosesAt)
            {
                door.Target = 0f;
                player.Play(sounds.doorClose);
            }

            if (walker.WayBack > TitleAt)
            {
                hud.ShowTitle();
            }

            isLeaving = walker.WayBack < 1f;
        }

        private void Enter(bool isInHurry, float seconds)
        {
            if (!isInside)
            {
                isInside = true;
                hud.ShowKeys(false);
                hud.FadeOut(() => SceneFlow.EnterCabin(isInHurry), seconds);
            }
        }

        /// <summary>Whoever knows the way does not have to climb it every time.</summary>
        private void Skip()
        {
            if (isWalking && Time.time > walkStart + SkipAfter)
            {
                Enter(true, SkipLength);
            }
            else if (isLeaving)
            {
                walker.HurryBack();
            }
        }

        private void OnStepped(bool isOnStairs) => player.Play(isOnStairs ? sounds.stairStep : sounds.snowStep);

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
            player.Play(hovered == doorTarget ? sounds.doorAjar : sounds.move, 1f, 0.6f);
        }

        private void OnSelected()
        {
            if (isWalking || isLeaving || hovered == null)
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
            if (isWalking || isLeaving)
            {
                return;
            }

            if (hud.IsBusy)
            {
                hud.CloseNotice();
                return;
            }

            Hover(null);
            isWalking = true;
            walkStart = Time.time;
            hud.HideTitle();
            hud.ShowKeys(true);
            walker.WalkToDoor();
            SceneFlow.PrepareCabin();
        }

        private void OnBack()
        {
            if (hud.IsShowingSettings)
            {
                hud.HideSettings();
            }
            else
            {
                hud.CloseNotice();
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
