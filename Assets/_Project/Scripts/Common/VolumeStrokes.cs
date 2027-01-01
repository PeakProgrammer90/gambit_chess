using UnityEngine.UIElements;

namespace GambitDefense.Common
{
    /// <summary>The scratches for how loud the game is.</summary>
    public sealed class VolumeStrokes
    {
        private readonly InkStrokes strokes;

        /// <param name="row">An empty element. The scratches are spread over its width.</param>
        public VolumeStrokes(VisualElement row)
        {
            strokes = new InkStrokes(row, Set);
            strokes.Show(SoundVolume.Level);
        }

        private void Set(float level)
        {
            SoundVolume.Level = level;
            strokes.Show(SoundVolume.Level);
        }
    }
}
