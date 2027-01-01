using System;
using UnityEngine;

namespace YourMoveStranger.Menu
{
    /// <summary>Stands in the wind below the cabin, leans after the mouse, and climbs the steps to the door.</summary>
    public sealed class MenuCamera : MonoBehaviour
    {
        private const float EyeHeight = 1.62f;
        /// <summary>How long the gaze takes to settle on a new point.</summary>
        private const float GazeTime = 0.35f;
        /// <summary>The last steps get slower.</summary>
        private const float SlowFrom = 1.4f;
        private const float SlowestPace = 0.12f;
        private const float BackLength = 4.6f;
        private const float Hurry = 4f;
        private const float RiseOnWayBack = 0.5f;
        /// <summary>The first frames after loading are slow, and the view may not jump in them.</summary>
        private const float LongestStep = 1f / 30f;

        [Tooltip("How far the camera moves when the mouse is at the edge of the screen.")]
        [SerializeField] private Vector2 reach = new Vector2(0.9f, 0.35f);
        [SerializeField] private Transform lookPoint;
        [Tooltip("Its children are the places a foot touches, from the first step to the doorstep.")]
        [SerializeField] private Transform footprints;
        [Tooltip("How many steps through the snow lead to the first footprint.")]
        [SerializeField] private int stepsInSnow = 4;
        [SerializeField] private float stepsPerSecond = 2.1f;
        [Tooltip("How far the head rises and falls with each step.")]
        [SerializeField] private float bob = 0.045f;
        [Tooltip("How far the head moves to the foot that carries the weight.")]
        [SerializeField] private float sway = 0.035f;

        private Vector3[] feet;
        private Vector3 origin;
        private Vector3 lean;
        private Vector3 leanSpeed;
        private Vector3 gaze;
        private Vector3 gazeSpeed;
        private float walked;
        private float pace;
        private bool isWalking;
        private Vector3 backFrom;
        private float backSpeed = 1f;

        /// <summary>A foot comes down. True on a step, false in the snow.</summary>
        public event Action<bool> Stepped;

        /// <summary>From 0 at the centre to 1 at the edge of the screen, in both directions.</summary>
        public Vector2 Pointer { get; set; }

        /// <summary>How much of the way back from the door is done, from 0 to 1.</summary>
        public float WayBack { get; private set; } = 1f;

        /// <summary>Footprints between the camera and the last one, which lies on the doorstep.</summary>
        public float FootprintsLeft => feet.Length - 1 - walked;

        /// <summary>Starts in front of the open door and moves away from it, to the usual place.</summary>
        public void ComeBack()
        {
            WayBack = 0f;
            backFrom = feet[feet.Length - 2] + Vector3.up * EyeHeight;
            Retreat();
        }

        public void HurryBack() => backSpeed = Hurry;

        public void WalkToDoor()
        {
            Vector3 start = transform.position - Vector3.up * EyeHeight;

            for (int i = 0; i < stepsInSnow; i++)
            {
                float part = (float)i / stepsInSnow;
                feet[i] = Vector3.Lerp(start, feet[stepsInSnow], part);
                feet[i].y = Mathf.Lerp(start.y, feet[stepsInSnow].y, Mathf.SmoothStep(0f, 1f, part));
            }

            isWalking = true;
        }

        private void Awake()
        {
            origin = transform.position;
            gaze = lookPoint.position;
            feet = new Vector3[stepsInSnow + footprints.childCount];

            for (int i = stepsInSnow; i < feet.Length; i++)
            {
                feet[i] = footprints.GetChild(i - stepsInSnow).position;
            }
        }

        private void LateUpdate()
        {
            if (isWalking)
            {
                Walk();
                return;
            }

            if (WayBack < 1f)
            {
                WayBack = Mathf.Min(1f, WayBack + Mathf.Min(Time.deltaTime, LongestStep) * backSpeed / BackLength);
                Retreat();
                return;
            }

            Vector3 wind = new Vector3(Mathf.PerlinNoise(Time.time * 0.25f, 1f) - 0.5f, Mathf.PerlinNoise(Time.time * 0.3f, 7f) - 0.5f, 0f) * 0.22f;
            lean = Vector3.SmoothDamp(lean, new Vector3(Pointer.x * reach.x, Pointer.y * reach.y, 0f), ref leanSpeed, 0.6f);
            transform.position = origin + lean + wind;
            transform.LookAt(lookPoint);
        }

        private void Retreat()
        {
            // Hardly moves at first, and comes to rest slowly.
            float part = WayBack * WayBack * WayBack * (WayBack * (WayBack * 6f - 15f) + 10f);
            Vector3 door = feet[feet.Length - 1] + Vector3.up * 1.2f + Vector3.forward * 1.5f;
            transform.position = Vector3.Lerp(backFrom, origin, part) + Vector3.up * (Mathf.Sin(part * Mathf.PI) * RiseOnWayBack);
            transform.LookAt(Vector3.Lerp(door, lookPoint.position, part));
        }

        private void Walk()
        {
            float before = walked;
            pace = Mathf.MoveTowards(pace, Mathf.Clamp(FootprintsLeft / SlowFrom, SlowestPace, 1f), Time.deltaTime / 0.9f);
            walked = Mathf.Min(feet.Length - 1.001f, walked + Time.deltaTime * stepsPerSecond * pace);

            if (Mathf.Floor(walked) > Mathf.Floor(before))
            {
                Stepped?.Invoke(Index >= stepsInSnow);
            }

            float part = walked - Index;
            Vector3 ground = Curve(part);
            // A leg pushes the body up in the middle of a step, not evenly.
            ground.y = Mathf.Lerp(feet[Index].y, feet[Index + 1].y, Mathf.SmoothStep(0f, 1f, part));
            float weight = Mathf.Clamp01(walked);
            float side = Mathf.Sin(walked * Mathf.PI) * weight;
            transform.position = ground + Vector3.up * (EyeHeight + Mathf.Sin(part * Mathf.PI) * bob * weight) + Vector3.right * (side * sway);

            // Eyes go from the next steps to the door and back to the feet, mostly to the door.
            Vector3 door = feet[feet.Length - 1] + Vector3.up * 1.35f;
            Vector3 ahead = feet[Mathf.Min(Index + 4, feet.Length - 1)] + Vector3.up * 0.7f;
            float watchesFeet = Mathf.Clamp01(FootprintsLeft / 7f) * 0.45f;
            gaze = Vector3.SmoothDamp(gaze, Vector3.Lerp(door, ahead, watchesFeet) + Vector3.forward * 1.5f, ref gazeSpeed, GazeTime);
            transform.rotation = Quaternion.LookRotation(gaze - transform.position) * Quaternion.Euler(0f, 0f, side * -0.5f);
        }

        private int Index => Mathf.Min((int)walked, feet.Length - 2);

        /// <summary>A soft line through all footprints.</summary>
        private Vector3 Curve(float t)
        {
            Vector3 a = feet[Mathf.Max(Index - 1, 0)], b = feet[Index], c = feet[Index + 1], d = feet[Mathf.Min(Index + 2, feet.Length - 1)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }
    }
}
