using System;
using GambitDefense.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace GambitDefense.Menu
{
    /// <summary>The title and the settings.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuHud : MonoBehaviour
    {
        private const string Hidden = "hidden";
        private const string Quiet = "quiet";

        private VisualElement root;
        private VisualElement title;
        private VisualElement settings;
        private Label hint;
        private Button fullscreen;
        private Button startOver;
        private ScreenFade fade;
        private bool isSure;

        public event Action StartedOver;

        public bool IsShowingSettings => !settings.ClassListContains(Hidden);

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            title = root.Q("title");
            settings = root.Q("settings");
            hint = root.Q<Label>("hint");
            fade = new ScreenFade(root.Q("fade"));

            Slider volume = root.Q<Slider>("volume");
            volume.SetValueWithoutNotify(SoundVolume.Level * 100f);
            volume.RegisterValueChangedCallback(change => SoundVolume.Level = change.newValue / 100f);

            fullscreen = root.Q<Button>("fullscreen");
            fullscreen.clicked += ToggleFullscreen;
            startOver = root.Q<Button>("startOver");
            startOver.clicked += OnStartOver;
            root.Q<Button>("close").clicked += HideSettings;
            fade.In();
        }

        public void ShowHint(string text) => hint.text = text;

        public void ShowSettings()
        {
            isSure = false;
            ShowFullscreen(Screen.fullScreen);
            ShowStartOver();
            settings.RemoveFromClassList(Hidden);
        }

        public void HideSettings() => settings.AddToClassList(Hidden);

        /// <summary>Clears the view for the walk to the door.</summary>
        public void HideTitle()
        {
            title.AddToClassList(Quiet);
            hint.AddToClassList(Quiet);
        }

        public void FadeOut(Action finished) => fade.Out(finished);

        private void ToggleFullscreen()
        {
            bool isFull = !Screen.fullScreen;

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

        private void ShowFullscreen(bool isFull) => fullscreen.text = isFull ? "Fullscreen: on" : "Fullscreen: off";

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
            startOver.text = !hasProgress ? "No doors unlocked yet" : isSure ? "Lock all doors again?" : "Start over";
        }
    }
}
