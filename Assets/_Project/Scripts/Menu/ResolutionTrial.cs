using System;
using System.Collections;
using System.Collections.Generic;
using YourMoveStranger.Common;
using YourMoveStranger.Rendering;
using UnityEngine;

namespace YourMoveStranger.Menu
{
    /// <summary>
    /// Times the title screen when the game is played for the first time, and lowers the resolution if matches would clearly be too slow.
    /// Nobody sees the title in the meantime, but it is still drawn in full behind the black of <see cref="MenuHud"/>, so the times are right.
    /// </summary>
    public sealed class ResolutionTrial : MonoBehaviour
    {
        /// <summary>Right after loading everything is slower than usual, and the computer still compiles the shaders.</summary>
        private const float Settling = 2f;
        private const float Timing = 2f;
        /// <summary>A shader may take seconds to compile, and somebody may look at another window, which stops the game. That may not use up the time.</summary>
        private const float LongestFrame = 0.25f;
        /// <summary>After a change, until the new pictures are on the screen.</summary>
        private const float Pause = 0.5f;

        /// <summary>A wave takes up to twice as long to draw as the title, measured in a build.</summary>
        private const float WaveWeight = 2f;
        /// <summary>A wave with this many pictures in a second is left alone.</summary>
        public const float GoodEnough = 45f;
        private const float SlowWave = 1f / GoodEnough;
        private const float GoodWave = 1f / 60f;
        /// <summary>The part of a frame that stays the same no matter how many pixels there are.</summary>
        private const float FixedPart = 0.14f;
        private const float LowestGuess = 0.6f;
        /// <summary>If fewer pixels help less than this, something else holds the game up, and the picture may as well be sharp.</summary>
        private const float LeastGain = 0.1f;

        private readonly List<float> times = new List<float>();

#if DEMO_BUILD
        /// <summary>A demo forgets the result, so it would measure at every start.</summary>
        public static bool IsNeeded => false;
#else
        /// <summary>In the editor the times would be those of the editor.</summary>
        public static bool IsNeeded => !PictureDetail.IsChosen && !SceneFlow.IsComingOut && !Application.isEditor && PictureDetail.GetLowest(Screen.height) < 1f;
#endif

        /// <summary>Pictures in a second that a match should reach with every pixel, and then with the chosen resolution.</summary>
        public event Action<float, float> Finished;

        private IEnumerator Start()
        {
            for (float settled = 0f; settled < Settling; settled += Mathf.Min(Time.unscaledDeltaTime, LongestFrame))
            {
                yield return null;
            }

            // Otherwise every time would be that of the screen.
            FrameRate.IsFree = true;
            yield return new WaitForSecondsRealtime(Pause);
            yield return Measure();
            float title = GetUsual();
            float wave = title * WaveWeight;
            float better = wave;
            float share = 1f;

            if (wave > SlowWave)
            {
                share = Mathf.Clamp((GoodWave / wave - FixedPart) / (1f - FixedPart), LowestGuess, 1f);
                PictureDetail.Try(share);
                yield return new WaitForSecondsRealtime(Pause);
                yield return Measure();
                better = GetUsual() * WaveWeight;
                share = better < wave * (1f - LeastGain) ? share : 1f;
            }

            PictureDetail.Share = share;
            FrameRate.IsFree = false;
            Finished?.Invoke(1f / wave, 1f / better);
        }

        private void OnDisable() => FrameRate.IsFree = false;

        private IEnumerator Measure()
        {
            times.Clear();

            for (float timed = 0f; timed < Timing;)
            {
                yield return null;
                times.Add(Time.unscaledDeltaTime);
                timed += Mathf.Min(Time.unscaledDeltaTime, LongestFrame);
            }
        }

        /// <summary>The time in the middle, so that single slow frames do not count.</summary>
        private float GetUsual()
        {
            times.Sort();
            return times[times.Count / 2];
        }
    }
}
