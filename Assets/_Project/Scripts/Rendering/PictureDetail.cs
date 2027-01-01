using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GambitDefense.Rendering
{
    /// <summary>
    /// How many pixels the 3D picture is drawn with before it is stretched to the size of the window. Kept between sessions.
    /// Everything that is drawn by UI Toolkit straight onto the screen stays sharp.
    /// </summary>
    public static class PictureDetail
    {
        private const string DetailKey = "GambitDefense.Detail";
        /// <summary>With fewer lines than this, the writing on the table is hard to read.</summary>
        private const float FewestLines = 720f;

        /// <summary>Shares of all pixels, from every pixel down to the fewest.</summary>
        public static readonly float[] Steps = { 1f, 0.75f, 0.5f, 0.25f };

        private static float share = 1f;

        /// <summary>The step the player has chosen. Small windows may not go down that far, see <see cref="GetShare"/>.</summary>
        public static float Share
        {
            get => share;
            set
            {
                share = value;
                PlayerPrefs.SetFloat(DetailKey, value);
            }
        }

        /// <summary>Whether a picture of this height still has enough lines at this step.</summary>
        public static bool IsEnough(float step, int height) => step >= 1f || height * Mathf.Sqrt(step) >= FewestLines;

        /// <summary>The share of pixels that is drawn of a picture of this height.</summary>
        public static float GetShare(int height)
        {
            float chosen = 1f;

            foreach (float step in Steps)
            {
                if (step >= share - 0.001f && IsEnough(step, height))
                {
                    chosen = step;
                }
            }

            return chosen;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            share = PlayerPrefs.GetFloat(DetailKey, 1f);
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
