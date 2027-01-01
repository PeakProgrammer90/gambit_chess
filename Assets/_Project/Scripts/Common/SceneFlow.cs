using GambitDefense.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GambitDefense.Common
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

        private static AsyncOperation prepared;

        public static void EnterMatch(TableData table, int index)
        {
            SelectedTable = table;
            SelectedIndex = index;
            Load(MatchScene);
        }

        /// <summary>Loads the cabin in the background, so that there is no pause at its door.</summary>
        public static void PrepareCabin()
        {
#if UNITY_EDITOR
            prepared = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(HubScene, new LoadSceneParameters(LoadSceneMode.Single));
#else
            prepared = SceneManager.LoadSceneAsync(HubScene);
#endif
            prepared.allowSceneActivation = false;
        }

        /// <summary>Walks in from outside, to the last room that is open.</summary>
        public static void EnterCabin()
        {
            SelectedTable = null;
            SelectedIndex = -1;

            if (prepared == null)
            {
                Load(HubScene);
                return;
            }

            prepared.allowSceneActivation = true;
            prepared = null;
        }

        public static void GoOutside()
        {
            ResetSelection();
            Load(MenuScene);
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
            prepared = null;
        }
    }
}
