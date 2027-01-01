using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>How loud the game is. Kept between sessions.</summary>
    public static class SoundVolume
    {
        private const string VolumeKey = "YourMoveStranger.Volume";
        private const float DefaultLevel = 0.8f;

        /// <summary>From 0 for silent to 1 for full.</summary>
        public static float Level
        {
            get => SavedValues.GetFloat(VolumeKey, DefaultLevel);
            set
            {
                SavedValues.SetFloat(VolumeKey, Mathf.Clamp01(value));
                Apply();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            // Ears hear loudness in ratios, so the square makes the slider feel even.
            AudioListener.volume = Level * Level;
        }
    }
}
