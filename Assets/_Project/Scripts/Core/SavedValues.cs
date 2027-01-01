using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace YourMoveStranger.Core
{
    /// <summary>
    /// Progress and settings that are kept between sessions. They usually go where Unity keeps them, in <see cref="PlayerPrefs"/>.
    /// If a folder called Progress lies next to a built game, they go into a text file in there instead.
    /// A demo build forgets them when it is closed.
    /// </summary>
    public static class SavedValues
    {
        private const string FolderName = "Progress";
        private const string FileName = "progress.txt";
        private const char Separator = '=';
        private const string Title = "YourMoveStranger.";
        private const string OldTitle = "GambitDefense."; // The game was called that once. What was saved under it still counts.

        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        private static readonly string FilePath = FindFile();
#if DEMO_BUILD
        private static readonly bool UsesUnity = false;
#else
        private static readonly bool UsesUnity = FilePath == null;
#endif

        static SavedValues()
        {
            if (FilePath != null)
            {
                Read();
                Application.quitting += Save;
            }
        }

        public static bool Has(string key) => UsesUnity ? PlayerPrefs.HasKey(key) || PlayerPrefs.HasKey(OldName(key)) : Values.ContainsKey(key);

        public static int GetInt(string key, int fallback)
        {
            if (UsesUnity)
            {
                return PlayerPrefs.GetInt(key, PlayerPrefs.GetInt(OldName(key), fallback));
            }

            return Values.TryGetValue(key, out string text)
                && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;
        }

        public static float GetFloat(string key, float fallback)
        {
            if (UsesUnity)
            {
                return PlayerPrefs.GetFloat(key, PlayerPrefs.GetFloat(OldName(key), fallback));
            }

            return Values.TryGetValue(key, out string text)
                && float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : fallback;
        }

        public static void SetInt(string key, int value)
        {
            if (UsesUnity)
            {
                PlayerPrefs.SetInt(key, value);
                return;
            }

            Values[key] = value.ToString(CultureInfo.InvariantCulture);
        }

        public static void SetFloat(string key, float value)
        {
            if (UsesUnity)
            {
                PlayerPrefs.SetFloat(key, value);
                return;
            }

            Values[key] = value.ToString("R", CultureInfo.InvariantCulture);
        }

        public static void Delete(string key)
        {
            if (UsesUnity)
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.DeleteKey(OldName(key));
                return;
            }

            Values.Remove(key);
        }

        /// <summary>Writes everything down now. Without this it happens when the game is closed.</summary>
        public static void Save()
        {
            if (UsesUnity)
            {
                PlayerPrefs.Save();
                return;
            }

            if (FilePath == null)
            {
                return;
            }

            try
            {
                var lines = new List<string>();

                foreach (KeyValuePair<string, string> pair in Values)
                {
                    lines.Add(pair.Key + Separator + pair.Value);
                }

                // The old file stays whole if the game is stopped while it writes.
                string draft = FilePath + ".new";
                File.WriteAllLines(draft, lines);

                if (File.Exists(FilePath))
                {
                    File.Replace(draft, FilePath, null);
                }
                else
                {
                    File.Move(draft, FilePath);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The progress could not be written to {FilePath}: {exception.Message}");
            }
        }

        private static string OldName(string key) => key.Replace(Title, OldTitle);

        private static void Read()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return;
                }

                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int end = line.IndexOf(Separator);

                    if (end > 0)
                    {
                        Values[line.Substring(0, end).Replace(OldTitle, Title)] = line.Substring(end + 1);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The progress could not be read from {FilePath}: {exception.Message}");
            }
        }

        /// <returns>The file next to the built game, or null if there is no folder for it.</returns>
        private static string FindFile()
        {
#if DEMO_BUILD
            return null;
#else
            if (Application.isEditor)
            {
                return null;
            }

            // On a Mac the data lies inside the app, in Contents. Elsewhere it is a folder beside the game.
            string beside = Application.platform == RuntimePlatform.OSXPlayer ? "../.." : "..";
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, beside, FolderName));
            return Directory.Exists(folder) ? Path.Combine(folder, FileName) : null;
#endif
        }
    }
}
