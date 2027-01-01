using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using YourMoveStranger.Common;
using YourMoveStranger.Core;
using YourMoveStranger.Match;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace YourMoveStranger.Demo
{
    /// <summary>
    /// Plays through the whole game by itself and writes down everything the graphics chip has to prepare for it.
    /// Starts with "-record-shaders" and the path of the file. Unity only records in a development build. "play.sh shaders" does all of it.
    /// </summary>
    public sealed class ShaderRecorder : MonoBehaviour
    {
        private const string Argument = "-record-shaders";
        private const int Plenty = 3000;
        /// <summary>Faster, but every burst and every shot is still drawn.</summary>
        private const float Speed = 2f;

        /// <summary>Where the tour is right now.</summary>
        public static string Place { get; private set; } = "start";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, Argument);

            if (index >= 0 && index + 1 < arguments.Length)
            {
                ShaderRecorder recorder = new GameObject(nameof(ShaderRecorder)).AddComponent<ShaderRecorder>();
                DontDestroyOnLoad(recorder.gameObject);
                recorder.StartCoroutine(recorder.Record(arguments[index + 1]));
            }
        }

        private IEnumerator Record(string path)
        {
            Application.runInBackground = true;
            AudioListener.volume = 0f;
            GraphicsStateCollection collection = new GraphicsStateCollection();

            if (!collection.BeginTrace())
            {
                Debug.LogError("Unity only records shaders in a development build.");
                Application.Quit(1);
                yield break;
            }

            yield return Tour();
            collection.EndTrace();
            bool isSaved = collection.SaveToFile(path);
            Debug.Log($"{(isSaved ? "Recorded" : "Could not save")} {collection.totalGraphicsStateCount} states of {collection.variantCount} shaders for {collection.graphicsDeviceType} in {path}");
            Application.Quit(isSaved ? 0 : 1);
        }

        /// <summary>Every room, every opponent, every piece and both ends of a match.</summary>
        public static IEnumerator Tour()
        {
            yield return Stay("title", 4f);
            SceneFlow.EnterCabin(false);
            yield return Stay("cabin door", 6f);
            List<TableData> tables = Resources.FindObjectsOfTypeAll<TournamentData>()[0].tables;

            for (int i = 0; i < tables.Count; i++)
            {
                PlayerProgress.Pretend(i);
                SceneFlow.EnterCabin(true);
                yield return Stay("room " + (i + 1), 4f);
            }

            HashSet<EnemyData> seen = new HashSet<EnemyData>();

            for (int i = 0; i < tables.Count; i++)
            {
                if (tables[i].IsPlayable)
                {
                    yield return Play(tables[i], i, seen);
                }
            }

            SceneFlow.EnterMatch(tables[0], 0);
            yield return Stay("match 1 again", 2f);
            FindAnyObjectByType<MatchController>().Match.Lose();
            yield return Stay("match 1 lost", 7f);
            SceneFlow.ReturnToHub();
            yield return Stay("cabin after a match", 3f);
            SceneFlow.GoOutside();
            yield return Stay("way outside", 6f);
        }

        private static IEnumerator Play(TableData table, int index, HashSet<EnemyData> seen)
        {
            string name = "match " + (index + 1);
            SceneFlow.EnterMatch(table, index);
            yield return Stay(name + " sitting down", 3f);
            FindAnyObjectByType<BoardCamera>().BendOver(true);
            yield return Stay(name + " bending over", 3f);
            MatchController controller = FindAnyObjectByType<MatchController>();
            MatchSimulation match = controller.Match;
            match.AddMaterial(Plenty);

            foreach (TowerData piece in table.shop)
            {
                controller.Hand.ToggleShopPiece(piece);
                yield return Stay($"{name} holding {piece.name}", 0.7f);
                controller.Hand.Clear();
                Buy(match, piece);
                Buy(match, piece);
                yield return Stay($"{name} placing {piece.name}", 0.7f);
            }

            while (!match.IsOver && match.WaveIndex < table.waves.Count - 1)
            {
                List<EnemyData> enemies = table.waves[match.WaveIndex].groups.Select(group => group.enemy).ToList();

                if (match.WaveIndex == 0 || enemies.Any(enemy => !seen.Contains(enemy)))
                {
                    seen.UnionWith(enemies);
                    match.StartWave();
                    Time.timeScale = Speed;
                    yield return Stay($"{name} wave {match.WaveIndex + 1}", 9f);
                    Time.timeScale = 1f;
                }

                match.SkipWave();
                yield return null;
            }

            match.Win();
            yield return Stay(name + " won", 7f);
        }

        private static void Buy(MatchSimulation match, TowerData piece)
        {
            for (int row = match.Table.buildRows - 1; row >= 0; row--)
            {
                for (int column = 0; column < match.Table.columns; column++)
                {
                    if (match.TryBuy(piece, new Vector2Int((column * 3 + row) % match.Table.columns, row)))
                    {
                        return;
                    }
                }
            }
        }

        private static IEnumerator Stay(string place, float seconds)
        {
            Place = place;
            yield return new WaitForSecondsRealtime(seconds);
        }
    }
}
