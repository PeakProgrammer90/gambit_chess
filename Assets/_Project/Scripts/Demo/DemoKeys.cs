using YourMoveStranger.Common;
using YourMoveStranger.Core;
using YourMoveStranger.Match;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace YourMoveStranger.Demo
{
    /// <summary>
    /// Keys for showing and testing the game, and a list of them. This assembly only exists in a demo build,
    /// which play.sh makes by defining DEMO_BUILD.
    /// </summary>
    public sealed class DemoKeys : MonoBehaviour
    {
        private const int Gift = 100;
        private const float ListWidth = 560f;
        private static readonly Color Black = new Color(0.03f, 0.02f, 0.02f, 0.98f);
        private static readonly Color Faded = new Color(0.57f, 0.54f, 0.45f);
        private static readonly Key[] RoomKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        private static readonly (string Key, string Effect)[] Texts =
        {
            ("1 to 4", "Go to this opponent's room"),
            ("N", "Skip to the next wave"),
            ("M", $"Get {Gift} material"),
            ("V", "Win the match"),
            ("L", "Lose the match"),
            ("H", "Show or hide this list")
        };

        private VisualElement list;
        private bool isListShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject(nameof(DemoKeys), typeof(DemoKeys)));

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return;
            }

            if (keyboard[Key.H].wasPressedThisFrame)
            {
                isListShown = !isListShown;
                ShowList();
            }

            for (int i = 0; i < RoomKeys.Length; i++)
            {
                if (keyboard[RoomKeys[i]].wasPressedThisFrame)
                {
                    PlayerProgress.Pretend(i);
                    SceneFlow.EnterCabin(true);
                    return;
                }
            }

            MatchController controller = FindAnyObjectByType<MatchController>();

            if (controller != null && controller.Match != null && !controller.IsPaused)
            {
                ChangeMatch(keyboard, controller.Match);
            }
        }

        private static void ChangeMatch(Keyboard keyboard, MatchSimulation match)
        {
            if (keyboard[Key.N].wasPressedThisFrame)
            {
                match.SkipWave();
            }
            else if (keyboard[Key.M].wasPressedThisFrame)
            {
                match.AddMaterial(Gift);
            }
            else if (keyboard[Key.V].wasPressedThisFrame)
            {
                match.Win();
            }
            else if (keyboard[Key.L].wasPressedThisFrame)
            {
                match.Lose();
            }
        }

        /// <summary>The list goes into whatever lies over the picture in this scene, so it has the same writing.</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            list = null;

            foreach (UIDocument document in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                // Writing on the table is drawn into a texture.
                if (document.panelSettings.targetTexture != null)
                {
                    continue;
                }

                VisualElement screen = document.rootVisualElement.Q(className: "screen") ?? document.rootVisualElement;

                if (scene.name == "Menu")
                {
                    screen.Add(CreateHint());
                }

                list = CreateList();
                screen.Add(list);
                ShowList();
                return;
            }
        }

        private void ShowList()
        {
            if (list != null)
            {
                list.style.display = isListShown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static VisualElement CreateHint()
        {
            Label hint = new Label("Demo build. H shows the keys.") { pickingMode = PickingMode.Ignore };
            hint.style.position = Position.Absolute;
            hint.style.left = 40f;
            hint.style.bottom = 66f;
            hint.style.color = Faded;
            return hint;
        }

        private static VisualElement CreateList()
        {
            VisualElement list = new VisualElement { pickingMode = PickingMode.Ignore };
            list.style.position = Position.Absolute;
            list.style.right = 0f;
            list.style.top = 0f;
            list.style.bottom = 0f;
            list.style.width = ListWidth;
            list.style.paddingLeft = 50f;
            list.style.justifyContent = Justify.Center;
            list.style.backgroundColor = Black;

            foreach ((string key, string effect) in Texts)
            {
                VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.style.flexDirection = FlexDirection.Row;
                row.style.marginBottom = 18f;
                Label name = new Label(key) { pickingMode = PickingMode.Ignore };
                name.style.width = 110f;
                row.Add(name);
                row.Add(new Label(effect) { pickingMode = PickingMode.Ignore });
                list.Add(row);
            }

            return list;
        }
    }
}
