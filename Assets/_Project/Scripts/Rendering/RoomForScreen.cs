using UnityEngine;

namespace YourMoveStranger.Rendering
{
    /// <summary>
    /// Finds the highest frame rate at which a Mac still shows the pictures evenly.
    /// macOS needs the graphics chip to put a picture on the screen. A game that draws as fast as it can never lets go of it, and then
    /// more than half of the pictures the screen could show are missing. A few percent of the time are enough to get all of them.
    /// </summary>
    internal static class RoomForScreen
    {
        /// <summary>The part of the time in which the game may keep the graphics chip busy.</summary>
        private const float Share = 0.92f;
        private const float TimeBetweenSteps = 0.2f;
        /// <summary>The chip runs faster the more it has to do, so the way up is taken in steps.</summary>
        private const float LargestStep = 1.3f;
        /// <summary>Smaller changes would only make the pictures uneven.</summary>
        private const float SmallestStep = 0.03f;
        private const float Reached = 0.97f;
        private const float Lowest = 30f;

        private static readonly FrameTiming[] Timings = new FrameTiming[1];

        private static float rate;
        private static float started;
        private static int frames;
        private static double busy;
        private static int timed;

        public static void Restart() => rate = 0f;

        /// <summary>To be asked once in every frame.</summary>
        /// <param name="screen">Pictures the screen shows in a second, where the search begins.</param>
        /// <returns>Pictures in a second that the game should draw at most.</returns>
        public static int GetRate(float screen)
        {
            float now = Time.realtimeSinceStartup;

            if (rate <= 0f)
            {
                rate = Mathf.Max(screen, Lowest);
                Begin(now);
            }

            frames++;
            FrameTimingManager.CaptureFrameTimings();

            if (FrameTimingManager.GetLatestTimings(1, Timings) > 0 && Timings[0].gpuFrameTime > 0d)
            {
                busy += Timings[0].gpuFrameTime / 1000d;
                timed++;
            }

            if (now - started >= TimeBetweenSteps)
            {
                float wanted = GetWanted(frames / (now - started));

                if (Mathf.Abs(wanted - rate) > SmallestStep * rate)
                {
                    rate = Mathf.Clamp(wanted, Lowest, rate * LargestStep);
                }

                Begin(now);
            }

            return Mathf.RoundToInt(rate);
        }

        private static float GetWanted(float drawn)
        {
            if (timed > 0)
            {
                return Share * timed / (float)busy;
            }

            // A chip that is behind reports no times.
            return drawn < Reached * rate ? Share * drawn : rate;
        }

        private static void Begin(float now)
        {
            started = now;
            frames = 0;
            busy = 0d;
            timed = 0;
        }
    }
}
