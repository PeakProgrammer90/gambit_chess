using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace YourMoveStranger.Match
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
            public float Length;
            public float Arc;
        }

        private const float FlightTime = 0.12f;
        private const float ThrowTime = 0.3f;
        private const float ThrowHeight = 2f;
        private const float ShotSize = 0.18f;
        private const float BombSize = 0.34f;

        [SerializeField] private Material material;

        private readonly List<Shot> shots = new List<Shot>();
        private ObjectPool<Transform> pool;

        private void Awake()
        {
            pool = new ObjectPool<Transform>(CreateBall, ball => ball.gameObject.SetActive(true), ball => ball.gameObject.SetActive(false));
        }

        /// <summary>A quick shot in a straight line.</summary>
        public void Fire(Vector3 from, Transform target) => Launch(from, target, ShotSize, FlightTime, 0f);

        /// <summary>A bomb that flies over other pieces.</summary>
        public void Throw(Vector3 from, Transform target) => Launch(from, target, BombSize, ThrowTime, ThrowHeight);

        private void Launch(Vector3 from, Transform target, float size, float length, float arc)
        {
            Transform ball = pool.Get();
            ball.position = from;
            ball.localScale = Vector3.one * size;
            shots.Add(new Shot { Ball = ball, From = from, Target = target, To = target.position, Length = length, Arc = arc });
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

                if (shot.Age >= shot.Length)
                {
                    pool.Release(shot.Ball);
                    shots.RemoveAt(i);
                    continue;
                }

                float progress = shot.Age / shot.Length;
                shot.Ball.position = Vector3.Lerp(shot.From, shot.To, progress) + Vector3.up * (shot.Arc * Mathf.Sin(progress * Mathf.PI));
                shots[i] = shot;
            }
        }

        private Transform CreateBall()
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Shot";
            Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(transform, false);
            ball.GetComponent<MeshRenderer>().sharedMaterial = material;
            return ball.transform;
        }
    }
}
