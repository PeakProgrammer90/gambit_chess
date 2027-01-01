using YourMoveStranger.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YourMoveStranger.Common
{
    /// <summary>Moves between the menu, the rooms of the cabin and a match.</summary>
    public static class SceneFlow
    {
        private const string MenuScene = "Assets/Scenes/Menu.unity";
        private const string HubScene = "Assets/Scenes/Hub.unity";
        private const string MatchScene = "Assets/Scenes/Match.unity";

        /// <summary>The table the player sat down at. Null when the match scene was started directly.</summary>
        public static TableData SelectedTable { get; private set; }

        /// <summary>Counted from 0, or -1 before the first match.</summary>
        public static int SelectedIndex { get; private set; } = -1;

        /// <summary>The player has just walked out of the cabin.</summary>
        public static bool IsComingOut { get; private set; }

        /// <summary>The way into the cabin was skipped, so its door is skipped as well.</summary>
        public static bool IsInHurry { get; private set; }

        private static AsyncOperation prepared;
        private static string preparedPath;

        public static void EnterMatch(TableData table, int index)
        {
            SelectedTable = table;
            SelectedIndex = index;
            Go(MatchScene);
        }

        /// <summary>These load the next scene in the background, so that there is no pause on the way.</summary>
        public static void PrepareCabin() => Prepare(HubScene);
        public static void PrepareMatch() => Prepare(MatchScene);
        public static void PrepareOutside() => Prepare(MenuScene);

        private static void Prepare(string path)
        {
            // Slowly, because somebody is walking in the meantime.
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            preparedPath = path;
#if UNITY_EDITOR
            prepared = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            prepared = SceneManager.LoadSceneAsync(path);
#endif
            prepared.allowSceneActivation = false;
        }

        /// <summary>Walks in from outside, to the last room that is open.</summary>
        /// <param name="isInHurry">Starts inside instead of at the door.</param>
        public static void EnterCabin(bool isInHurry)
        {
            SelectedTable = null;
            SelectedIndex = -1;
            IsComingOut = false;
            IsInHurry = isInHurry;
            Go(HubScene);
        }

        public static void GoOutside()
        {
            SelectedTable = null;
            SelectedIndex = -1;
            IsComingOut = true;
            Go(MenuScene);
        }

        /// <summary>Changes to a scene that may be prepared already.</summary>
        private static void Go(string path)
        {
            if (prepared == null || preparedPath != path)
            {
                Load(path);
                return;
            }

            Application.backgroundLoadingPriority = ThreadPriority.High;
            prepared.allowSceneActivation = true;
            prepared = null;
        }

        /// <summary>Stands up from the table after a match.</summary>
        public static void ReturnToHub()
        {
            Load(HubScene);
        }

        private static void Load(string path)
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            // Works in the editor even when a scene is missing from the build list.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(path);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSelection()
        {
            SelectedTable = null;
            SelectedIndex = -1;
            IsComingOut = false;
            IsInHurry = false;
            prepared = null;
        }
    }
}
