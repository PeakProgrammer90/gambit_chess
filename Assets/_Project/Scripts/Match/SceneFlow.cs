using GambitDefense.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GambitDefense.Match
{
    /// <summary>Moves between the tournament hall and a match, and remembers what has been won.</summary>
    public static class SceneFlow
    {
        private const string HubScene = "Assets/Scenes/Hub.unity";
        private const string MatchScene = "Assets/Scenes/Match.unity";
        private const string BeatenKey = "GambitDefense.BeatenTables";

        /// <summary>The table chosen in the hall. Null when the match scene was started directly.</summary>
        public static TableData SelectedTable { get; private set; }

        /// <summary>Counted from 0, or -1 before the first match.</summary>
        public static int SelectedIndex { get; private set; } = -1;

        /// <summary>How many tables have been beaten. The table with this index is the next open one.</summary>
        public static int BeatenTables => PlayerPrefs.GetInt(BeatenKey, 0);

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

        public static void RecordWin()
        {
            int beaten = Mathf.Max(0, SelectedIndex) + 1;

            if (beaten > BeatenTables)
            {
                PlayerPrefs.SetInt(BeatenKey, beaten);
                PlayerPrefs.Save();
            }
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
