using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>
    /// Looks at the board from the player's chair. Bent over it, the board fills the window next to the HUD.
    /// Sitting back, the camera moves so far away that the opponent fits into the picture as well.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        private const float ArrivalLength = 2f;
        /// <summary>Where the camera of the cabin stops, seen from the chair. The movement goes on from there.</summary>
        private static readonly Vector3 ArrivalOffset = new Vector3(0f, 2f, -9f);
        private const float ArrivalTilt = -8f;
        /// <summary>The first frames after loading are slow, and the view may not jump in them.</summary>
        private const float LongestStep = 1f / 30f;
        /// <summary>Narrower screens show the same things from left to right, and more above and below them.</summary>
        private const float NarrowestAspect = 16f / 9f;

        private const float LeanTime = 0.45f;
        private const float LeanStep = 0.5f;

        [Tooltip("View from the chair. 90 looks straight down, smaller values show more depth.")]
        [SerializeField, Range(20f, 90f)] private float seatedTilt = 50f;
        [Tooltip("View while leaning over the board with the mouse wheel.")]
        [SerializeField, Range(20f, 90f)] private float leaningTilt = 60f;
        [Tooltip("Part of the screen the scene may fill, from 0 to 1. The rest belongs to the HUD.")]
        [SerializeField] private Rect boardArea = new Rect(0.2f, 0.02f, 0.58f, 0.97f);
        private readonly Vector3[] points = new Vector3[5];
        private Camera view;
        private Vector3 opponentTop;
        private Vector3 farLeft;
        private Vector3 farRight;
        private Vector3 seat;
        private float lastAspect;
        private float fieldOfView;
        private float arrival = ArrivalLength;
        private float shake;
        private float lean;
        private float leanTarget;
        private float leanVelocity;

        /// <summary>True while the board fills the picture and the opponent is out of it.</summary>
        public bool IsBentOver => lean > 0.55f;

        private float Tilt => Mathf.Lerp(seatedTilt, leaningTilt, lean);

        public Camera View => view != null ? view : view = GetComponent<Camera>();

        /// <summary>Fits the board and the top of the opponent into the picture.</summary>
        public void Frame(BoardView boardView, Board board, Vector3 top)
        {
            opponentTop = top;
            fieldOfView = fieldOfView > 0f ? fieldOfView : View.fieldOfView;
            float right = board.Columns;
            float far = board.Rows;
            points[0] = boardView.transform.TransformPoint(new Vector3(-1.2f, 0f, -1.2f));
            points[1] = boardView.transform.TransformPoint(new Vector3(right + 0.2f, 0f, -1.2f));
            farLeft = boardView.transform.TransformPoint(new Vector3(-1.2f, 0f, far));
            farRight = boardView.transform.TransformPoint(new Vector3(right + 0.2f, 0f, far));
            Fit();
        }

        /// <summary>Starts a short glide from standing at the table into the chair.</summary>
        public void Arrive()
        {
            arrival = 0f;
        }

        /// <summary>Bends over the board, or sits back to look at the opponent.</summary>
        public void BendOver(bool isBent) => leanTarget = isBent ? 1f : 0f;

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

            arrival = Mathf.Min(ArrivalLength, arrival + Mathf.Min(Time.deltaTime, LongestStep));
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.2f);
            float remaining = Mathf.Pow(1f - arrival / ArrivalLength, 3f);
            transform.rotation = Quaternion.Euler(Tilt + ArrivalTilt * remaining, 0f, 0f);
            transform.position = seat + ArrivalOffset * remaining
                                      + new Vector3(Mathf.Sin(Time.time * 61f), Mathf.Sin(Time.time * 73f), 0f) * shake;
        }

        private void Fit()
        {
            lastAspect = View.aspect;
            float aspect = Mathf.Max(NarrowestAspect, View.aspect);
            View.orthographic = false;
            View.fieldOfView = Camera.HorizontalToVerticalFieldOfView(Camera.VerticalToHorizontalFieldOfView(fieldOfView, aspect), View.aspect);
            Quaternion rotation = Quaternion.Euler(Tilt, 0f, 0f);
            Quaternion toView = Quaternion.Inverse(rotation);
            float slope = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f;
            // Pieces on the last row stand higher than the edge of the board.
            Vector3 headroom = Vector3.up * (1.5f * lean);
            points[2] = farLeft + headroom;
            points[3] = farRight + headroom;
            // The opponent leaves the picture at its upper edge while the player bends over.
            points[4] = Vector3.Lerp(opponentTop, (points[2] + points[3]) / 2f, lean);
            float left = (boardArea.xMin - 0.5f) * slope * aspect;
            float right = (boardArea.xMax - 0.5f) * slope * aspect;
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
