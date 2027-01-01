using Unity.Jobs;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace YourMoveStranger.Rendering
{
    /// <summary>
    /// Has the graphics chip prepare every shader at the start, which would otherwise hold up the game whenever something is seen for the first time.
    /// The system keeps the result, so this only takes long on the first start, and after an update of the game or of the graphics driver.
    /// What has to be prepared was recorded with "play.sh shaders". Each kind of system needs a recording of its own in Resources/Shaders.
    /// </summary>
    public static class ShaderWarmUp
    {
        private const string Folder = "Shaders";

        private static GraphicsStateCollection recording;
        private static JobHandle work;

        /// <summary>Also true if there is no recording for this system.</summary>
        public static bool IsDone => recording == null || work.IsCompleted;

        // Works in the background while the title is still loading.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            recording = null;

            if (Application.isEditor)
            {
                return;
            }

            recording = Find();

            if (recording == null)
            {
                Debug.LogWarning($"There is no shader recording for {SystemInfo.graphicsDeviceType} on {Application.platform}.");
                return;
            }

            work = recording.WarmUp();
            Debug.Log($"Preparing {recording.totalGraphicsStateCount} states of {recording.variantCount} recorded shaders.");
        }

        private static GraphicsStateCollection Find()
        {
            foreach (GraphicsStateCollection candidate in Resources.LoadAll<GraphicsStateCollection>(Folder))
            {
                if (candidate.runtimePlatform == Application.platform && candidate.graphicsDeviceType == SystemInfo.graphicsDeviceType)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
