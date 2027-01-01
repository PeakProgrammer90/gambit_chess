using System.Collections.Generic;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>
    /// The pages of a menu, one at a time, and the darkness behind them, see Pages.uss.
    /// The darkness comes in from the left and reaches as far as the open page needs. Its cut edge only moves and is never stretched.
    /// </summary>
    public sealed class MenuPages
    {
        private const string Away = "away";

        /// <summary>Before the darkness goes back, the words on it have to be gone.</summary>
        private const float NarrowingDelay = 0.1f;
        private const long FadeLength = 120;

        /// <summary>Where the darkness waits, far enough to the left that its cut edge is not seen either. The same as in Pages.uss.</summary>
        private const float OutOfSight = -320f;

        private readonly VisualElement dark;
        private float reach = OutOfSight;

        /// <summary>The open page, or null while the view is clear.</summary>
        public VisualElement Current { get; private set; }

        /// <param name="root">Contains an element called dark and any number of pages.</param>
        public MenuPages(VisualElement root)
        {
            dark = root.Q("dark");

            root.Query(className: "page").ForEach(page =>
            {
                SetOpen(page, false);
                page.visible = false;
                page.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            });
        }

        /// <param name="page">Null closes the menu.</param>
        public void Show(VisualElement page)
        {
            if (page == Current)
            {
                return;
            }

            if (Current != null)
            {
                VisualElement closed = Current;
                SetOpen(closed, false);
                // Its buttons lie on those of the other pages, and would take their clicks even when nobody sees them.
                closed.schedule.Execute(() => closed.visible = closed == Current).ExecuteLater(FadeLength);
            }

            Current = page;

            if (Current != null)
            {
                Current.visible = true;
                SetOpen(Current, true);
            }

            Fit();
        }

        /// <summary>A page that closes fades out, but cannot be clicked any more.</summary>
        private static void SetOpen(VisualElement page, bool isOpen)
        {
            page.EnableInClassList(Away, !isOpen);
            page.SetEnabled(isOpen);
        }

        private void Fit()
        {
            float needed = Current == null ? OutOfSight : Current.layout.width;

            // Before the first layout there is no width yet.
            if (float.IsNaN(needed))
            {
                return;
            }

            // A class would only count after the movement has started.
            dark.style.transitionDelay = new List<TimeValue> { needed < reach ? NarrowingDelay : 0f };
            dark.style.translate = new Translate(needed, 0f);
            reach = needed;
        }
    }
}
