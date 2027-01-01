using YourMoveStranger.Common;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>The paper with the description of a piece. A string ties it to the piece it describes.</summary>
    public sealed class PaperTag : MonoBehaviour
    {
        private const float DropTime = 0.13f;
        private const float DropHeight = 0.8f;
        private const float Sag = 0.45f;

        [SerializeField] private LineRenderer thread;
        [Tooltip("The tag moves along the table between these two places.")]
        [SerializeField] private float nearest = 8f;
        [SerializeField] private float farthest = 14f;

        private readonly Vector3[] points = new Vector3[12];
        private Vector3 place;
        private float age;

        private void Awake()
        {
            place = transform.position;
            thread.useWorldSpace = true;
            thread.positionCount = points.Length;
            SteadyInk.Hold(this);
        }

        /// <summary>Drops the tag onto the table, as far away from the player as the given point.</summary>
        public void Drop(float away)
        {
            place.z = Mathf.Clamp(away, nearest, farthest);
            transform.position = place;
            age = 0f;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Ties the tag to a point, or to nothing for null.</summary>
        public void Tie(Vector3? knot)
        {
            age = Mathf.Min(DropTime, age + Time.deltaTime);
            float fallen = age / DropTime;
            transform.position = place + Vector3.up * (DropHeight * (1f - fallen * fallen));
            thread.enabled = knot.HasValue;

            if (!knot.HasValue)
            {
                return;
            }

            Vector3 hole = transform.position + Vector3.up * 0.07f;

            for (int i = 0; i < points.Length; i++)
            {
                float along = i / (points.Length - 1f);
                points[i] = Vector3.Lerp(knot.Value, hole, along) + Vector3.down * (Sag * Mathf.Sin(along * Mathf.PI));
            }

            thread.SetPositions(points);
        }
    }
}
