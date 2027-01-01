using System.Collections.Generic;
using YourMoveStranger.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace YourMoveStranger.Rendering
{
    /// <summary>How many pictures the game draws in a second at most. Kept between sessions.</summary>
    public static class FrameRate
    {
        /// <summary>One picture for every picture the screen shows.</summary>
        public const int MatchScreen = 0;
        public const int Unlimited = -1;

        private const string LimitKey = "YourMoveStranger.FrameRate";
        /// <summary>Unity cannot leave out more of the screen's pictures than this.</summary>
        private const int LongestWait = 4;
        /// <summary>A 59.94 Hz screen counts as one with 60.</summary>
        private const float Tolerance = 0.02f;
        private const float TimeBetweenLooks = 1f;

        private static int limit;
        private static bool isFree;
        private static double knownScreen;
        private static float nextLook;

        /// <summary>Pictures in a second, or <see cref="MatchScreen"/> or <see cref="Unlimited"/>.</summary>
        public static int Limit
        {
            get => limit;
            set
            {
                limit = value;
                SavedValues.SetInt(LimitKey, value);
                Apply();
            }
        }

        /// <summary>Lets the game run as fast as it can for a while, whatever the player has chosen.</summary>
        public static bool IsFree
        {
            get => isFree;
            set
            {
                isFree = value;
                Apply();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            limit = SavedValues.GetInt(LimitKey, MatchScreen);
            isFree = false;
            nextLook = 0f;
            Apply();
            RenderPipelineManager.beginContextRendering -= LookAtScreen;
            RenderPipelineManager.beginContextRendering += LookAtScreen;

            if (Application.platform == RuntimePlatform.OSXPlayer)
            {
                RenderPipelineManager.beginContextRendering -= LeaveRoom;
                RenderPipelineManager.beginContextRendering += LeaveRoom;
            }

            Application.quitting -= Stop;
            Application.quitting += Stop;
        }

        // The quality settings are a file of the project, which has to stay as it is when Play Mode ends.
        private static void Stop()
        {
            RenderPipelineManager.beginContextRendering -= LookAtScreen;
            RenderPipelineManager.beginContextRendering -= LeaveRoom;
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
        }

        // The window may be moved to another screen.
        private static void LookAtScreen(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + TimeBetweenLooks;

                if (Screen.currentResolution.refreshRateRatio.value != knownScreen)
                {
                    Apply();
                }
            }
        }

        private static void LeaveRoom(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (limit == Unlimited && !isFree)
            {
                Application.targetFrameRate = RoomForScreen.GetRate((float)knownScreen);
            }
        }

        private static void Apply()
        {
            RoomForScreen.Restart();
            knownScreen = Screen.currentResolution.refreshRateRatio.value;
            int wait = isFree || limit == Unlimited ? 0 : limit == MatchScreen ? 1 : GetWait((float)knownScreen / limit);
            QualitySettings.vSyncCount = wait;
            Application.targetFrameRate = wait == 0 && !isFree && limit > 0 ? limit : -1;
        }

        /// <summary>
        /// Showing every second or third picture of the screen is steadier than counting the time, but only works if the numbers fit.
        /// </summary>
        /// <returns>How many pictures of the screen each picture of the game stays, or 0 if they do not fit.</returns>
        private static int GetWait(float screenPictures)
        {
            int whole = Mathf.Max(1, Mathf.RoundToInt(screenPictures));
            bool fits = screenPictures <= 1f || Mathf.Abs(screenPictures - whole) < Tolerance * whole;
            return fits && whole <= LongestWait ? whole : 0;
        }
    }
}
