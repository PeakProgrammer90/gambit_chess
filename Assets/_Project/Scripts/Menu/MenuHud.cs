using System;
using System.Collections;
using YourMoveStranger.Common;
using YourMoveStranger.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Menu
{
    /// <summary>
    /// The title on the landscape. For the settings, darkness comes in from the left instead.
    /// While the computer compiles shaders or is measured, the landscape would stutter. So it stays behind black, and only a notice is shown.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuHud : MonoBehaviour
    {
        private const string Behind = "behind";
        private const string Quiet = "quiet";
        private const float FirstFade = 0.9f;
        /// <summary>Usually the shaders are ready when the title is. Only if they take longer than this, the player is told about it.</summary>
        private const float Patience = 0.5f;
        /// <summary>Nobody could read a notice that is gone sooner.</summary>
        private const float ShortestNotice = 2f;
        /// <summary>How long the result stays if the player does not go on.</summary>
        private const float ResultTime = 10f;
        /// <summary>The first frames are slow, and the game may have been in the background. Both count as one short step.</summary>
        private const float LongestStep = 0.1f;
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
            StartCoroutine(Open());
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

        private IEnumerator Open()
        {
            isHeld = true;

            if (SharpnessTrial.IsNeeded)
            {
                ShowNotice("On the first start, the game compiles its shaders and checks how fast this computer is. It takes a few seconds.");
                gameObject.AddComponent<SharpnessTrial>().Finished += ShowResult;
                yield break;
            }

            for (float waited = 0f; !ShaderWarmUp.IsDone && waited < Patience; waited += Step)
            {
                yield return null;
            }

            if (!ShaderWarmUp.IsDone)
            {
                ShowNotice("The game is compiling its shaders. It takes a few seconds.");

                for (float shown = 0f; !ShaderWarmUp.IsDone || shown < ShortestNotice; shown += Step)
                {
                    yield return null;
                }
            }

            Reveal();
        }

        private static float Step => Mathf.Min(Time.unscaledDeltaTime, LongestStep);

        private void ShowNotice(string text)
        {
            noticeTitle.text = "One moment";
            noticeText.text = text;
            noticeClose.visible = false;
            notice.RemoveFromClassList(Quiet);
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
            string result = framesBefore >= SharpnessTrial.GoodEnough
                ? $"Matches should run at {InWords(framesBefore)} frames per second here. Nothing was changed."
                : PictureDetail.Share < 1f
                    ? $"Matches would only run at {InWords(framesBefore)} frames per second here. Sharpness is now {share} instead of 100%, which makes it {InWords(framesAfter)}."
                    : $"Matches may only run at {InWords(framesBefore)} frames per second here. Lowering the sharpness did not help, so nothing was changed.";
            noticeTitle.text = "All set";
            noticeText.text = result + "\n\nYou can change Sharpness and Frame rate in the settings.";
            noticeClose.visible = true;
            hasResult = true;
            StartCoroutine(CloseLater());
        }

        private IEnumerator CloseLater()
        {
            for (float shown = 0f; hasResult && shown < ResultTime; shown += Step)
            {
                yield return null;
            }

            CloseNotice();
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
