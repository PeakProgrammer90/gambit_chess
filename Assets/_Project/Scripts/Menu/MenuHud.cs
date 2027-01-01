using System;
using System.Collections.Generic;
using GambitDefense.Common;
using GambitDefense.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Menu
{
    /// <summary>The title, the settings and the notice on the first start. All are written on the darkness at the left edge.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuHud : MonoBehaviour
    {
        private const string Away = "away";
        private const string Open = "open";
        private const string Quiet = "quiet";
        private const string Chosen = "chosen";
        private const float FirstFade = 0.9f;
        /// <summary>Above this the exact number of pictures in a second does not matter to anybody.</summary>
        private const float PlentyOfFrames = 200f;

        private VisualElement root;
        private VisualElement title;
        private VisualElement settings;
        private VisualElement keys;
        private VisualElement notice;
        private Label noticeTitle;
        private Label noticeText;
        private Button noticeClose;
        private Button fullscreenOn;
        private Button fullscreenOff;
        private readonly Dictionary<Button, int> frameRates = new Dictionary<Button, int>();
        private VisualElement sharpness;
        private InkStrokes sharpnessStrokes;
        private Label sharpnessShare;
        private Label sharpnessNote;
        private Button startOver;
        private Label startOverNote;
        private ScreenFade fade;
        private bool isSure;
        private int shownHeight;
        private float shownShare;

        public event Action StartedOver;

        public bool IsShowingSettings => !settings.ClassListContains(Away);

        /// <summary>While there is something to read or to set, the mountain takes no clicks.</summary>
        public bool IsBusy => IsShowingSettings || !notice.ClassListContains(Away);

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            title = root.Q("title");
            settings = root.Q("settings");
            keys = root.Q("keys");
            fade = new ScreenFade(root.Q("fade"));
            _ = new VolumeStrokes(root.Q("volume"));
            fullscreenOn = root.Q<Button>("fullscreenOn");
            fullscreenOn.clicked += () => SetFullscreen(true);
            fullscreenOff = root.Q<Button>("fullscreenOff");
            fullscreenOff.clicked += () => SetFullscreen(false);
            frameRates.Clear();
            AddFrameRate("frames30", 30);
            AddFrameRate("frames60", 60);
            AddFrameRate("framesScreen", FrameRate.MatchScreen);
            AddFrameRate("framesUnlimited", FrameRate.Unlimited);
            ShowFrameRate();
            sharpness = root.Q("sharpness");
            sharpnessStrokes = new InkStrokes(sharpness, SetSharpness);
            sharpnessShare = root.Q<Label>("sharpnessShare");
            sharpnessNote = root.Q<Label>("sharpnessNote");
            startOver = root.Q<Button>("startOver");
            startOver.clicked += OnStartOver;
            startOverNote = root.Q<Label>("startOverNote");
            root.Q<Button>("close").clicked += HideSettings;
            notice = root.Q("notice");
            noticeTitle = root.Q<Label>("noticeTitle");
            noticeText = root.Q<Label>("noticeText");
            noticeClose = root.Q<Button>("noticeClose");
            noticeClose.clicked += CloseNotice;
            HideSettings();
            ShowSharpness();
            fade.In(FirstFade);

            if (SharpnessTrial.IsNeeded)
            {
                StartTrial();
            }
        }

        public void ShowSettings()
        {
            isSure = false;
            ShowFullscreen(Screen.fullScreen);
            ShowStartOver();
            title.AddToClassList(Open);
            settings.RemoveFromClassList(Away);
            settings.pickingMode = PickingMode.Position;
            settings.SetEnabled(true);
        }

        /// <summary>The settings fade out, but cannot be clicked any more.</summary>
        public void HideSettings()
        {
            title.RemoveFromClassList(Open);
            settings.AddToClassList(Away);
            settings.pickingMode = PickingMode.Ignore;
            settings.SetEnabled(false);
        }

        /// <summary>Clears the view for the way to the door or back from it.</summary>
        public void HideTitle() => title.AddToClassList(Quiet);
        public void ShowTitle() => title.RemoveFromClassList(Quiet);
        public void ShowKeys(bool isShown) => keys.EnableInClassList(Quiet, !isShown);

        public void FadeOut(Action finished, float seconds) => fade.Out(finished, seconds);

        private void StartTrial()
        {
            noticeTitle.text = "One moment";
            noticeText.text = "On the first start, the game checks how fast this computer is. It takes a few seconds.";
            noticeClose.SetEnabled(false);
            noticeClose.AddToClassList(Quiet);
            title.AddToClassList(Open);
            notice.RemoveFromClassList(Away);
            notice.pickingMode = PickingMode.Position;
            gameObject.AddComponent<SharpnessTrial>().Finished += ShowResult;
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
            noticeClose.SetEnabled(true);
            noticeClose.RemoveFromClassList(Quiet);
        }

        private static string InWords(float frames) => frames > PlentyOfFrames ? $"more than {PlentyOfFrames:0}" : $"about {Mathf.Max(1, Mathf.RoundToInt(frames / 5f)) * 5}";

        /// <summary>Only once the result is there.</summary>
        public void CloseNotice()
        {
            if (noticeClose.enabledSelf && !notice.ClassListContains(Away))
            {
                title.RemoveFromClassList(Open);
                notice.AddToClassList(Away);
                notice.pickingMode = PickingMode.Ignore;
                noticeClose.SetEnabled(false);
            }
        }

        private void SetFullscreen(bool isFull)
        {
            if (isFull)
            {
                Resolution screen = Screen.currentResolution;
                Screen.SetResolution(screen.width, screen.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.fullScreen = false;
            }

            // The screen itself changes at the end of the frame.
            ShowFullscreen(isFull);
        }

        private void ShowFullscreen(bool isFull)
        {
            fullscreenOn.EnableInClassList(Chosen, isFull);
            fullscreenOff.EnableInClassList(Chosen, !isFull);
        }

        private void AddFrameRate(string choice, int limit)
        {
            Button button = root.Q<Button>(choice);
            frameRates.Add(button, limit);
            button.clicked += () =>
            {
                FrameRate.Limit = limit;
                ShowFrameRate();
            };
        }

        private void ShowFrameRate()
        {
            foreach (KeyValuePair<Button, int> choice in frameRates)
            {
                choice.Key.EnableInClassList(Chosen, choice.Value == FrameRate.Limit);
            }
        }

        // How far down the sharpness may go depends on the window, which can change at any time. The trial may change it as well.
        private void Update()
        {
            if (Screen.height != shownHeight || PictureDetail.GetShare(shownHeight) != shownShare)
            {
                ShowSharpness();
            }
        }

        /// <param name="place">0 is the lowest sharpness this window allows, 1 is every pixel.</param>
        private void SetSharpness(float place)
        {
            PictureDetail.Share = Mathf.Lerp(PictureDetail.GetLowest(shownHeight), 1f, place);
            ShowSharpness();
        }

        private void ShowSharpness()
        {
            shownHeight = Screen.height;
            float lowest = PictureDetail.GetLowest(shownHeight);
            float share = PictureDetail.GetShare(shownHeight);
            shownShare = share;
            bool hasChoice = lowest < 1f;
            sharpness.EnableInClassList("hidden", !hasChoice);
            sharpnessStrokes.Show(Mathf.InverseLerp(lowest, 1f, share));
            sharpnessShare.text = $"{share * 100f:0}%";
            sharpnessNote.text = hasChoice ? "Less is faster, but blurry." : "No lower in this window.";
        }

        private void OnStartOver()
        {
            if (isSure)
            {
                StartedOver?.Invoke();
            }

            isSure = !isSure;
            ShowStartOver();
        }

        private void ShowStartOver()
        {
            bool hasProgress = PlayerProgress.BeatenTables > 0;
            startOver.SetEnabled(hasProgress);
            startOverNote.text = !hasProgress ? "No doors unlocked yet." : isSure ? "Are you sure? Click again." : "Locks every door again.";
        }
    }
}
