using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Pooled shots. They are only decoration: the hit has already happened in the rules.</summary>
    public sealed class ProjectileView : MonoBehaviour
    {
        private struct Shot
        {
            public Transform Ball;
            public Vector3 From;
            public Transform Target;
            public Vector3 To;
            public float Age;
        }

        private const float FlightTime = 0.12f;

        [SerializeField] private Material material;

        private readonly List<Shot> shots = new List<Shot>();
        private readonly Stack<Transform> pool = new Stack<Transform>();

        public void Fire(Vector3 from, Transform target)
        {
            Transform ball = pool.Count > 0 ? pool.Pop() : CreateBall();
            ball.position = from;
            ball.gameObject.SetActive(true);
            shots.Add(new Shot { Ball = ball, From = from, Target = target, To = target.position });
        }

        private void Update()
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Age += Time.deltaTime;

                if (shot.Target != null)
                {
                    shot.To = shot.Target.position + Vector3.up * 0.3f;
                }

                if (shot.Age >= FlightTime)
                {
                    shot.Ball.gameObject.SetActive(false);
                    pool.Push(shot.Ball);
                    shots.RemoveAt(i);
                    continue;
                }

                shot.Ball.position = Vector3.Lerp(shot.From, shot.To, shot.Age / FlightTime);
                shots[i] = shot;
            }
        }

        private Transform CreateBall()
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Shot";
            Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(transform, false);
            ball.transform.localScale = Vector3.one * 0.18f;
            ball.GetComponent<MeshRenderer>().sharedMaterial = material;
            return ball.transform;
        }
    }
}
