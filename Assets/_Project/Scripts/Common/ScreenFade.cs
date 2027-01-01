using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace GambitDefense.Common
{
    /// <summary>Covers the whole screen between two scenes. The USS class "clear" makes it transparent.</summary>
    public sealed class ScreenFade
    {
        private const float UsualLength = 0.4f;
        /// <summary>The last frame of the fade has to be drawn before the next scene is loaded.</summary>
        private const float Margin = 0.05f;

        private readonly VisualElement cover;

        public ScreenFade(VisualElement cover)
        {
            this.cover = cover;
        }

        public void In(float seconds = UsualLength)
        {
            SetLength(seconds);
            // One short wait, so the first frame is drawn before the transition starts.
            cover.schedule.Execute(() => cover.AddToClassList("clear")).ExecuteLater(60);
        }

        public void Out(Action finished, float seconds = UsualLength)
        {
            SetLength(seconds);
            cover.RemoveFromClassList("clear");
            cover.schedule.Execute(finished).ExecuteLater((long)((seconds + Margin) * 1000f));
        }

        private void SetLength(float seconds) => cover.style.transitionDuration = new List<TimeValue> { new TimeValue(seconds) };
    }
}
