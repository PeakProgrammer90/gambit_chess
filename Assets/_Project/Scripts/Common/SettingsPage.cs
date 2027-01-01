using System;
using System.Collections.Generic;
using YourMoveStranger.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace YourMoveStranger.Common
{
    /// <summary>Everything the player can set. The same page on the title screen and in every pause, so new settings only have to be added here.</summary>
    public sealed class SettingsPage
    {
        private const string Chosen = "chosen";
        private const string Hidden = "hidden";
        private const long TimeBetweenLooks = 100;

        private readonly MenuPages pages;
        private readonly VisualElement page;
        private readonly InkStrokes volume;
        private readonly Button fullscreenOn;
        private readonly Button fullscreenOff;
        private readonly Dictionary<Button, int> frameRates = new Dictionary<Button, int>();
        private readonly VisualElement resolution;
        private readonly InkStrokes resolutionStrokes;
        private readonly Label resolutionShare;
        private readonly Label resolutionNote;
        private readonly Button startOver;
        private readonly Label startOverNote;
        private bool isSure;
        private int shownHeight;

        /// <summary>The player has seen enough. Whoever opened the settings shows something else.</summary>
        public event Action Closed;

        public bool IsOpen => pages.Current == page;

        /// <param name="root">Contains Settings.uxml.</param>
        /// <param name="canStartOver">Only outside the cabin, or the doors would lock around the player.</param>
        public SettingsPage(VisualElement root, MenuPages pages, bool canStartOver)
        {
            this.pages = pages;
            page = root.Q("settings");
            volume = new InkStrokes(page.Q("volume"), SetVolume);
            fullscreenOn = page.Q<Button>("fullscreenOn");
            fullscreenOn.clicked += () => SetFullscreen(true);
            fullscreenOff = page.Q<Button>("fullscreenOff");
            fullscreenOff.clicked += () => SetFullscreen(false);
            AddFrameRate("frames30", 30);
            AddFrameRate("frames60", 60);
            AddFrameRate("framesScreen", FrameRate.MatchScreen);
            AddFrameRate("framesUnlimited", FrameRate.Unlimited);
            page.Q("framesUnlimited").EnableInClassList(Hidden, !FrameRate.CanBeUnlimited);
            resolution = page.Q("resolution");
            resolutionStrokes = new InkStrokes(resolution, SetResolution);
            resolutionShare = page.Q<Label>("resolutionShare");
            resolutionNote = page.Q<Label>("resolutionNote");
            startOver = page.Q<Button>("startOver");
            startOver.clicked += OnStartOver;
            startOverNote = page.Q<Label>("startOverNote");
            page.Q("startOverRow").EnableInClassList(Hidden, !canStartOver);
            page.Q<Button>("settingsClose").clicked += Close;
            page.schedule.Execute(WatchWindow).Every(TimeBetweenLooks);
        }

        public void Open()
        {
            isSure = false;
            volume.Show(SoundVolume.Level);
            ShowFullscreen(Screen.fullScreen);
            ShowFrameRate();
            ShowResolution();
            ShowStartOver();
            pages.Show(page);
        }

        public void Close()
        {
            if (IsOpen)
            {
                Closed?.Invoke();
            }
        }

        private void SetVolume(float level)
        {
            SoundVolume.Level = level;
            volume.Show(SoundVolume.Level);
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
            Button button = page.Q<Button>(choice);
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

        // How far down the resolution may go depends on the window, which can change at any time.
        private void WatchWindow()
        {
            if (IsOpen && Screen.height != shownHeight)
            {
                ShowResolution();
            }
        }

        /// <param name="place">0 is the lowest resolution this window allows, 1 is every pixel.</param>
        private void SetResolution(float place)
        {
            PictureDetail.Share = Mathf.Lerp(PictureDetail.GetLowest(shownHeight), 1f, place);
            ShowResolution();
        }

        private void ShowResolution()
        {
            shownHeight = Screen.height;
            float lowest = PictureDetail.GetLowest(shownHeight);
            float share = PictureDetail.GetShare(shownHeight);
            bool hasChoice = lowest < 1f;
            resolution.EnableInClassList(Hidden, !hasChoice);
            resolutionStrokes.Show(Mathf.InverseLerp(lowest, 1f, share));
            resolutionShare.text = $"{share * 100f:0}%";
            resolutionNote.text = hasChoice ? "Less is faster, but blurry." : "No lower in this window.";
        }

        private void OnStartOver()
        {
            if (isSure)
            {
                PlayerProgress.Reset();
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
