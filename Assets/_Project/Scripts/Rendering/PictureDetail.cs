using YourMoveStranger.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YourMoveStranger.Rendering
{
    /// <summary>
    /// How many pixels the 3D picture is drawn with before it is stretched to the size of the window. Kept between sessions.
    /// Everything that is drawn by UI Toolkit straight onto the screen stays sharp.
    /// </summary>
    public static class PictureDetail
    {
        private const string DetailKey = "YourMoveStranger.Detail";
        /// <summary>With fewer lines than this, the writing on the table is hard to read.</summary>
        private const float FewestLines = 720f;

        /// <summary>The player changes the share of pixels in steps of this size.</summary>
        private const float Step = 0.05f;

        private static float share = 1f;

        /// <summary>The share of all pixels the player has chosen. Small windows may not go down that far, see <see cref="GetShare"/>.</summary>
        public static float Share
        {
            get => share;
            set
            {
                Try(value);
                IsChosen = true;
                SavedValues.SetFloat(DetailKey, share);
            }
        }

        /// <summary>False until a share has been set for the first time.</summary>
        public static bool IsChosen { get; private set; }

        /// <summary>Draws with this share of pixels, but does not keep it for the next session.</summary>
        public static void Try(float value) => share = Mathf.Clamp01(Mathf.Round(value / Step) * Step);

        /// <summary>The smallest share that still leaves a picture of this height enough lines. 1 if it has none to spare.</summary>
        public static float GetLowest(int height)
        {
            float side = FewestLines / Mathf.Max(height, 1);
            // A little less, so that a share which fits exactly is not rounded up.
            return Mathf.Min(1f, Mathf.Ceil(side * side / Step - 0.001f) * Step);
        }

        /// <summary>The share of pixels that is drawn of a picture of this height.</summary>
        public static float GetShare(int height) => Mathf.Max(share, GetLowest(height));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            share = SavedValues.GetFloat(DetailKey, 1f);
            IsChosen = SavedValues.Has(DetailKey);
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            RenderPipelineManager.beginCameraRendering += OnCamera;
            Application.quitting -= Stop;
            Application.quitting += Stop;
        }

        // The pipeline is a file of the project, which has to stay as it is when Play Mode ends.
        private static void Stop()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            SetScale(1f);
        }

        private static void OnCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Game)
            {
                // The pipeline scales both sides, so it takes the root of the share.
                SetScale(Mathf.Sqrt(GetShare(camera.pixelHeight)));
            }
        }

        private static void SetScale(float scale)
        {
            if (UniversalRenderPipeline.asset != null)
            {
                UniversalRenderPipeline.asset.renderScale = scale;
            }
        }
    }
}
