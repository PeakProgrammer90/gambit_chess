using System;
using YourMoveStranger.Common;
using YourMoveStranger.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Menu
{
    /// <summary>
    /// The title on the landscape. For the settings, darkness comes in from the left instead.
    /// While the computer is measured on the first start, the landscape would stutter. So it stays behind black until the player has closed the notice.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuHud : MonoBehaviour
    {
        private const string Behind = "behind";
        private const string Quiet = "quiet";
        private const float FirstFade = 0.9f;
        /// <summary>Above this the exact number of pictures in a second does not matter to anybody.</summary>
        private const float PlentyOfFrames = 200f;

        private VisualElement root;
        private VisualElement title;
        private MenuPages pages;
        private SettingsPage settings;
        private VisualElement keys;
        private VisualElement notice;
        private Label noticeTitle;
        private Label noticeText;
        private Button noticeClose;
        private ScreenFade fade;
        /// <summary>The landscape is kept behind black.</summary>
        private bool isHeld;
        private bool hasResult;

        public bool IsShowingSettings => settings.IsOpen;

        /// <summary>While there is something to read or to set, the mountain takes no clicks.</summary>
        public bool IsBusy => isHeld || pages.Current != null;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            title = root.Q("title");
            pages = new MenuPages(root);
            settings = new SettingsPage(root, pages, true);
            settings.Closed += ClearView;
            keys = root.Q("keys");
            fade = new ScreenFade(root.Q("fade"));
            notice = root.Q("notice");
            noticeTitle = root.Q<Label>("noticeTitle");
            noticeText = root.Q<Label>("noticeText");
            noticeClose = root.Q<Button>("noticeClose");
            noticeClose.clicked += CloseNotice;
            Open();
        }

        public void ShowSettings()
        {
            title.AddToClassList(Behind);
            settings.Open();
        }

        public void HideSettings() => settings.Close();

        /// <summary>Clears the view for the way to the door or back from it.</summary>
        public void HideTitle() => title.AddToClassList(Quiet);
        public void ShowTitle() => title.RemoveFromClassList(Quiet);
        public void ShowKeys(bool isShown) => keys.EnableInClassList(Quiet, !isShown);

        public void FadeOut(Action finished, float seconds) => fade.Out(finished, seconds);

        private void ClearView()
        {
            title.RemoveFromClassList(Behind);
            pages.Show(null);
        }

        private void Open()
        {
            if (!ResolutionTrial.IsNeeded)
            {
                Reveal();
                return;
            }

            isHeld = true;
            noticeTitle.text = "One moment";
            noticeText.text = "On the first start, the game checks how fast this computer is. It takes a few seconds.";
            noticeClose.visible = false;
            notice.RemoveFromClassList(Quiet);
            gameObject.AddComponent<ResolutionTrial>().Finished += ShowResult;
        }

        /// <summary>The landscape has been moving behind the black all the time, so nothing jumps when it appears.</summary>
        private void Reveal()
        {
            isHeld = false;
            hasResult = false;
            noticeClose.pickingMode = PickingMode.Ignore;
            notice.AddToClassList(Quiet);
            fade.In(FirstFade);
        }

        private void ShowResult(float framesBefore, float framesAfter)
        {
            string share = $"{PictureDetail.Share * 100f:0}%";
            string result = framesBefore >= ResolutionTrial.GoodEnough
                ? $"The game should run at {InWords(framesBefore)} frames per second here. Nothing was changed."
                : PictureDetail.Share < 1f
                    ? $"The game would only run at {InWords(framesBefore)} frames per second here. Resolution is now {share} instead of 100%, which makes it {InWords(framesAfter)}."
                    : $"The game may only run at {InWords(framesBefore)} frames per second here. Lowering the resolution did not help, so nothing was changed.";
            noticeTitle.text = "All set";
            noticeText.text = result + "\n\nYou can change Resolution and Frame rate in the settings.";
            noticeClose.visible = true;
            hasResult = true;
        }

        private static string InWords(float frames) => frames > PlentyOfFrames ? $"more than {PlentyOfFrames:0}" : $"about {Mathf.Max(1, Mathf.RoundToInt(frames / 5f)) * 5}";

        /// <summary>Only once the result is there.</summary>
        public void CloseNotice()
        {
            if (hasResult)
            {
                Reveal();
            }
        }
    }
}
