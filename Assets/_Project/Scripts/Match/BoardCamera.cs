using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Fixed orthographic camera that always shows the whole board next to the shop.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        [Tooltip("90 looks straight down, smaller values show more of the pieces' shape.")]
        [SerializeField, Range(30f, 90f)] private float tilt = 52f;
        [Tooltip("Part of the screen the board may fill, from 0 to 1. The rest belongs to the HUD.")]
        [SerializeField] private Rect boardArea = new Rect(0.02f, 0.03f, 0.72f, 0.86f);
        [SerializeField] private float pieceHeight = 1.2f;

        private Camera view;
        private Bounds bounds;
        private float lastAspect;

        public Camera View => view != null ? view : view = GetComponent<Camera>();

        public void Frame(BoardView boardView, Board board)
        {
            bounds = new Bounds(boardView.GetPosition(Vector2Int.zero), Vector3.zero);
            bounds.Encapsulate(boardView.GetPosition(new Vector2Int(board.Columns - 1, board.Rows - 1)) + Vector3.up * pieceHeight);
            bounds.Expand(new Vector3(1.8f, 0f, 1.8f));
            Fit();
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(lastAspect, View.aspect))
            {
                Fit();
            }
        }

        private void Fit()
        {
            lastAspect = View.aspect;
            transform.rotation = Quaternion.Euler(tilt, 0f, 0f);
            Quaternion toView = Quaternion.Inverse(transform.rotation);
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                Vector2 point = toView * corner;
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            Vector2 size = max - min;
            float height = Mathf.Max(size.y / boardArea.height, size.x / (boardArea.width * View.aspect));
            Vector2 areaOffset = (boardArea.center - new Vector2(0.5f, 0.5f)) * new Vector2(height * View.aspect, height);
            Vector2 center = (min + max) / 2f - areaOffset;

            View.orthographic = true;
            View.orthographicSize = height / 2f;
            transform.position = transform.rotation * new Vector3(center.x, center.y, (toView * bounds.center).z - 30f);
        }
    }
}
