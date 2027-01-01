using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>Covers the whole screen between two scenes. Starts covered.</summary>
    public sealed class ScreenFade
    {
        private const float UsualLength = 0.4f;
        /// <summary>A slow frame, for example right after loading, may not swallow a part of the fade.</summary>
        private const float LongestStep = 1f / 30f;
        private const float CalmFrame = 0.05f;
        private const int CalmFrames = 2;
        private const int LongestWait = 12;
        /// <summary>The black picture has to be on the screen before the next scene is loaded.</summary>
        private const int BlackFrames = 2;

        private readonly VisualElement cover;
        private Action finished;
        private float shown = 1f;
        private float target = 1f;
        private float length = UsualLength;
        private int calm;
        private int waited;
        private int black;

        public ScreenFade(VisualElement cover)
        {
            this.cover = cover;
            Show();
            cover.schedule.Execute(Step).Every(1);
        }

        /// <summary>True until the first part of the scene can be seen.</summary>
        public bool IsDark => shown >= 1f;

        /// <summary>True from the start of a fade until it has done its work.</summary>
        public bool IsMoving => finished != null || !Mathf.Approximately(shown, target);

        /// <summary>Waits until the scene runs smoothly, then uncovers it.</summary>
        public void In(float seconds = UsualLength)
        {
            target = 0f;
            length = seconds;
            finished = null;
            calm = 0;
            waited = 0;
        }

        public void Out(Action whenBlack, float seconds = UsualLength)
        {
            target = 1f;
            length = seconds;
            finished = whenBlack;
            black = 0;
        }

        private void Step()
        {
            if (target < 1f && IsDark && !IsCalm())
            {
                return;
            }

            if (!Mathf.Approximately(shown, target))
            {
                shown = Mathf.MoveTowards(shown, target, Mathf.Min(Time.deltaTime, LongestStep) / length);
                Show();
            }
            else if (finished != null && ++black > BlackFrames)
            {
                Action next = finished;
                finished = null;
                next();
            }
        }

        private bool IsCalm()
        {
            waited++;
            calm = Time.unscaledDeltaTime < CalmFrame ? calm + 1 : 0;
            return calm > CalmFrames || waited > LongestWait;
        }

        private void Show() => cover.style.opacity = Mathf.SmoothStep(0f, 1f, shown);
    }
}
