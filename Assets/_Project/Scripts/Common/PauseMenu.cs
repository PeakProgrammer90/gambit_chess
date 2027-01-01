using System;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>The pause with the settings behind it. The same in the cabin and in a match.</summary>
    public sealed class PauseMenu
    {
        private readonly MenuPages pages;
        private readonly VisualElement page;
        private readonly SettingsPage settings;

        /// <summary>The player wants to go on.</summary>
        public event Action Continued;

        /// <summary>The player wants to get out of here. The page stays, but takes no more clicks.</summary>
        public event Action Left;

        /// <param name="root">Contains Pause.uxml.</param>
        /// <param name="leave">What the player does to get out of here.</param>
        public PauseMenu(VisualElement root, string leave)
        {
            pages = new MenuPages(root);
            page = root.Q("pause");
            settings = new SettingsPage(root, pages, false);
            settings.Closed += () => pages.Show(page);
            root.Q<Button>("pauseContinue").clicked += () => Continued?.Invoke();
            root.Q<Button>("pauseSettings").clicked += settings.Open;
            Button leaveButton = root.Q<Button>("pauseLeave");
            leaveButton.text = leave;
            leaveButton.clicked += Leave;
        }

        public void Show(bool isShown) => pages.Show(isShown ? page : null);

        /// <summary>One step: from the settings to the pause, and from there to the game.</summary>
        public void GoBack()
        {
            if (settings.IsOpen)
            {
                settings.Close();
            }
            else
            {
                Continued?.Invoke();
            }
        }

        private void Leave()
        {
            page.SetEnabled(false);
            Left?.Invoke();
        }
    }
}
