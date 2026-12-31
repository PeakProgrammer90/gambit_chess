using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>
    /// Looks at the board from the player's chair. It moves so far back that the whole board and the
    /// opponent fit next to the HUD at any window size.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        private const float ArrivalLength = 1.6f;

        private const float LeanTime = 0.25f;
        private const float LeanStep = 0.34f;

        [Tooltip("View from the chair. 90 looks straight down, smaller values show more depth.")]
        [SerializeField, Range(20f, 90f)] private float seatedTilt = 40f;
        [Tooltip("View while leaning over the board with the mouse wheel.")]
        [SerializeField, Range(20f, 90f)] private float leaningTilt = 62f;
        [Tooltip("Part of the screen the scene may fill, from 0 to 1. The rest belongs to the HUD.")]
        [SerializeField] private Rect boardArea = new Rect(0.2f, 0.02f, 0.58f, 0.97f);
        [Tooltip("Highest point of the opponent, measured from the middle of the board's far edge.")]
        [SerializeField] private Vector3 opponentHead = new Vector3(0f, 6.4f, 5.4f);

        private readonly Vector3[] points = new Vector3[5];
        private Camera view;
        private Vector3 seat;
        private float lastAspect;
        private float arrival = ArrivalLength;
        private float shake;
        private float lean;
        private float leanTarget;
        private float leanVelocity;

        private float Tilt => Mathf.Lerp(seatedTilt, leaningTilt, lean);

        public Camera View => view != null ? view : view = GetComponent<Camera>();

        public void Frame(BoardView boardView, Board board)
        {
            float right = board.Columns;
            float far = board.Rows;
            points[0] = boardView.transform.TransformPoint(new Vector3(-1.2f, 0f, -1.2f));
            points[1] = boardView.transform.TransformPoint(new Vector3(right + 0.2f, 0f, -1.2f));
            points[2] = boardView.transform.TransformPoint(new Vector3(-1.2f, 0f, far));
            points[3] = boardView.transform.TransformPoint(new Vector3(right + 0.2f, 0f, far));
            points[4] = boardView.transform.TransformPoint(new Vector3((right - 1f) / 2f, 0f, far - 0.5f) + opponentHead);
            Fit();
        }

        /// <summary>Starts a short glide from standing at the table into the chair.</summary>
        public void Arrive()
        {
            arrival = 0f;
        }

        /// <summary>1 leans further over the board, -1 sits back.</summary>
        public void Lean(float direction)
        {
            leanTarget = Mathf.Clamp01(leanTarget + direction * LeanStep);
        }

        public void Shake(float strength)
        {
            shake = Mathf.Max(shake, strength);
        }

        private void LateUpdate()
        {
            bool isLeaning = !Mathf.Approximately(lean, leanTarget);
            lean = isLeaning ? Mathf.SmoothDamp(lean, leanTarget, ref leanVelocity, LeanTime) : leanTarget;

            if (isLeaning || !Mathf.Approximately(lastAspect, View.aspect))
            {
                Fit();
            }

            arrival = Mathf.Min(ArrivalLength, arrival + Time.deltaTime);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.2f);
            float remaining = Mathf.Pow(1f - arrival / ArrivalLength, 3f);
            transform.rotation = Quaternion.Euler(Tilt - 14f * remaining, 0f, 0f);
            transform.position = seat + new Vector3(0f, 2f, -9f) * remaining
                                      + new Vector3(Mathf.Sin(Time.time * 61f), Mathf.Sin(Time.time * 73f), 0f) * shake;
        }

        private void Fit()
        {
            lastAspect = View.aspect;
            View.orthographic = false;
            Quaternion rotation = Quaternion.Euler(Tilt, 0f, 0f);
            Quaternion toView = Quaternion.Inverse(rotation);
            float slope = Mathf.Tan(View.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f;
            float left = (boardArea.xMin - 0.5f) * slope * View.aspect;
            float right = (boardArea.xMax - 0.5f) * slope * View.aspect;
            float bottom = (boardArea.yMin - 0.5f) * slope;
            float top = (boardArea.yMax - 0.5f) * slope;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;

            foreach (Vector3 point in points)
            {
                // Where the edges of the allowed screen area would touch this point for a camera at depth 0.
                Vector3 local = toView * point;
                minX = Mathf.Min(minX, local.x - left * local.z);
                maxX = Mathf.Max(maxX, local.x - right * local.z);
                minY = Mathf.Min(minY, local.y - bottom * local.z);
                maxY = Mathf.Max(maxY, local.y - top * local.z);
            }

            float depth = Mathf.Min((minX - maxX) / (right - left), (minY - maxY) / (top - bottom));
            float x = (minX + left * depth + maxX + right * depth) / 2f;
            float y = (minY + bottom * depth + maxY + top * depth) / 2f;
            seat = rotation * new Vector3(x, y, depth);
            transform.SetPositionAndRotation(seat, rotation);
        }
    }
}
