using System;
using GambitDefense.Common;
using GambitDefense.Rendering;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Menu
{
    /// <summary>The title and the settings. Both are written on the darkness at the left edge.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuHud : MonoBehaviour
    {
        private const string Away = "away";
        private const string Open = "open";
        private const string Quiet = "quiet";
        private const string Chosen = "chosen";
        private const float FirstFade = 0.9f;

        private VisualElement root;
        private VisualElement title;
        private VisualElement settings;
        private VisualElement keys;
        private Button fullscreenOn;
        private Button fullscreenOff;
        private VisualElement sharpness;
        private InkStrokes sharpnessStrokes;
        private Label sharpnessShare;
        private Label sharpnessNote;
        private Button startOver;
        private Label startOverNote;
        private ScreenFade fade;
        private bool isSure;
        private int shownHeight;

        public event Action StartedOver;

        public bool IsShowingSettings => !settings.ClassListContains(Away);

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
            sharpness = root.Q("sharpness");
            sharpnessStrokes = new InkStrokes(sharpness, SetSharpness);
            sharpnessShare = root.Q<Label>("sharpnessShare");
            sharpnessNote = root.Q<Label>("sharpnessNote");
            startOver = root.Q<Button>("startOver");
            startOver.clicked += OnStartOver;
            startOverNote = root.Q<Label>("startOverNote");
            root.Q<Button>("close").clicked += HideSettings;
            HideSettings();
            ShowSharpness();
            fade.In(FirstFade);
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

        // How far down the sharpness may go depends on the window, which can change at any time.
        private void Update()
        {
            if (Screen.height != shownHeight)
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
