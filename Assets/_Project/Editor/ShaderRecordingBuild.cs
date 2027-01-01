using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace YourMoveStranger.Editor
{
    /// <summary>Builds the version that records the shaders, for "play.sh shaders". Unity only records in a development build.</summary>
    public static class ShaderRecordingBuild
    {
        private const string Argument = "-recorder";

        /// <summary>For the system that is chosen with -buildTarget. The path of the finished build comes after "-recorder".</summary>
        public static void Run()
        {
            string[] arguments = Environment.GetCommandLineArgs();

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = arguments[Array.IndexOf(arguments, Argument) + 1],
                target = EditorUserBuildSettings.activeBuildTarget,
                options = BuildOptions.Development
            });

            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
