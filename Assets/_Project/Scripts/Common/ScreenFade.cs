using System;
using UnityEngine.UIElements;

namespace GambitDefense.Common
{
    /// <summary>Covers the whole screen between two scenes. The USS class "clear" makes it transparent.</summary>
    public sealed class ScreenFade
    {
        private const long FadeMilliseconds = 450;

        private readonly VisualElement cover;

        public ScreenFade(VisualElement cover)
        {
            this.cover = cover;
        }

        public void In()
        {
            // One short wait, so the first frame is drawn before the transition starts.
            cover.schedule.Execute(() => cover.AddToClassList("clear")).ExecuteLater(60);
        }

        public void Out(Action finished)
        {
            cover.RemoveFromClassList("clear");
            cover.schedule.Execute(finished).ExecuteLater(FadeMilliseconds);
        }
    }
}
