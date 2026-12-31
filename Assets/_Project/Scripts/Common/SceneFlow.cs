using GambitDefense.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GambitDefense.Common
{
    /// <summary>Moves between the tournament hall and a match.</summary>
    public static class SceneFlow
    {
        private const string HubScene = "Assets/Scenes/Hub.unity";
        private const string MatchScene = "Assets/Scenes/Match.unity";

        /// <summary>The table chosen in the hall. Null when the match scene was started directly.</summary>
        public static TableData SelectedTable { get; private set; }

        /// <summary>Counted from 0, or -1 before the first match.</summary>
        public static int SelectedIndex { get; private set; } = -1;

        public static void EnterMatch(TableData table, int index)
        {
            SelectedTable = table;
            SelectedIndex = index;
            Load(MatchScene);
        }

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
        }
    }
}
