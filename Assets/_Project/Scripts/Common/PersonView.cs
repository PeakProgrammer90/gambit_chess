using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace YourMoveStranger.Common
{
    /// <summary>
    /// Brings a character to life: breathing, blinking, walking and small gestures.
    /// Assign the joints of any model to use it. Legs and eyes are optional.
    /// The carved opponents are still: they do not breathe or blink, and only their head follows whoever they watch.
    /// </summary>
    public sealed class PersonView : MonoBehaviour
    {
        private const float GestureLength = 0.9f;
        private const float StillGestureLength = 2.6f;
        private const float BlinkLength = 0.12f;
        private const float LeanAngle = 11f;
        private const float StepAngle = 28f;
        private const float LongestLookAside = 38f;
        private const float LongestStillLookAside = 74f;
        private const float StillTilt = 9f;
        /// <summary>People move in single pictures, like in an old hand-drawn film.</summary>
        private const float PicturesPerSecond = 12f;

        private enum Gesture
        {
            None,
            Nod,
            ShakeHead,
            Reach
        }

        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform eyes;
        [Tooltip("Sits without breathing or blinking.")]
        [SerializeField] private bool isStill;

        private Vector3 bodyPosition;
        private Quaternion bodyRotation;
        private Quaternion headRotation;
        private Quaternion leftArmRotation;
        private Quaternion rightArmRotation;
        private Quaternion leftLegRotation;
        private Quaternion rightLegRotation;
        private bool hasLegs;
        private Gesture gesture;
        private float gestureAge;
        private float phase;
        private float stride;
        private float nextBlink;
        private float nextPicture;
        private Vector3 lookPoint;
        private float lookUntil;
        private float look;
        private float lean;
        private Transform watched;
        private float watchedHeight;
        private float stillPitch;
        private float stillYaw;
        private float tilt;
        private float wantedTilt;
        private float nextTilt;

        /// <summary>A foot touches the ground.</summary>
        public event Action Stepped;

        /// <summary>0 stands still, 1 walks at full speed.</summary>
        public float Walk { get; set; }

        public Transform Head => head;

        /// <summary>Bends over the table, because it gets exciting.</summary>
        public bool LeansIn { get; set; }

        /// <summary>How fast the head of a still person turns, in degrees per second. The default is slow enough to miss the moment when it starts.</summary>
        public float TurnSpeed { get; set; } = 26f;

        /// <summary>Turns the head to a point for a while.</summary>
        public void LookAt(Vector3 point, float seconds)
        {
            lookPoint = point;
            lookUntil = Time.time + seconds;
        }

        /// <summary>Turns the head away for a while. The angles are in degrees, seen from a head that looks straight ahead: right and down are positive.</summary>
        public void LookAside(float yaw, float pitch, float seconds)
        {
            Vector3 direction = head.parent.rotation * headRotation * Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            LookAt(head.position + direction * 50f, seconds);
        }

        /// <summary>Keeps the face turned to somebody whenever there is nothing else to look at. Null ends it.</summary>
        public void Watch(Transform somebody, float height = 0f)
        {
            watched = somebody;
            watchedHeight = height;
        }

        public void Nod() => Play(Gesture.Nod);
        public void ShakeHead() => Play(Gesture.ShakeHead);
        public void Reach() => Play(Gesture.Reach);

        private void Awake()
        {
            bodyPosition = body.localPosition;
            bodyRotation = body.localRotation;
            headRotation = head.localRotation;
            leftArmRotation = leftArm.localRotation;
            rightArmRotation = rightArm.localRotation;
            hasLegs = leftLeg != null && rightLeg != null;
            SteadyInk.Hold(this);

            if (hasLegs)
            {
                leftLegRotation = leftLeg.localRotation;
                rightLegRotation = rightLeg.localRotation;
            }

            // People who start at different moments do not breathe in step.
            phase = Random.value * 10f;
            nextBlink = Time.time + Random.Range(1f, 4f);
            nextTilt = Time.time + Random.Range(8f, 20f);
        }

        private void Update()
        {
            float before = stride;
            stride += Time.deltaTime * 9f * Walk;
            gestureAge += Time.deltaTime;
            look = Mathf.MoveTowards(look, Time.time < lookUntil ? 1f : 0f, Time.deltaTime * 5f);
            lean = Mathf.MoveTowards(lean, LeansIn ? 1f : 0f, Time.deltaTime * 1.5f);

            // The feet pass each other in the air and land half a swing later.
            if (Mathf.Floor(stride / Mathf.PI + 0.5f) > Mathf.Floor(before / Mathf.PI + 0.5f))
            {
                Stepped?.Invoke();
            }

            if (Time.time < nextPicture)
            {
                return;
            }

            nextPicture = Time.time + 1f / PicturesPerSecond;

            if (isStill)
            {
                ShowStill();
                return;
            }

            float time = Time.time + phase;
            float swing = Mathf.Sin(stride) * StepAngle * Walk;
            // A slight forward lean and a little weight from foot to foot.
            float waddle = Mathf.Cos(stride) * 1.6f * Walk;
            float bob = Mathf.Sin(time * 2.2f) * 0.006f + Mathf.Abs(Mathf.Cos(stride)) * 0.03f * Walk;
            body.localPosition = bodyPosition + Vector3.up * bob;
            body.localRotation = bodyRotation * Quaternion.Euler(5f * Walk + LeanAngle * lean, 0f, waddle);

            float pitch = Mathf.Sin(time * 0.7f) * 3f;
            float yaw = Mathf.Sin(time * 0.43f) * 9f * (1f - Walk);
            float reach = 0f;
            TurnToLookPoint(ref pitch, ref yaw);

            if (gesture != Gesture.None)
            {
                float progress = Mathf.Clamp01(gestureAge / GestureLength);
                float strength = Mathf.Sin(progress * Mathf.PI);

                switch (gesture)
                {
                    case Gesture.Nod:
                        pitch += Mathf.Sin(progress * Mathf.PI * 4f) * 14f * strength;
                        break;
                    case Gesture.ShakeHead:
                        yaw += Mathf.Sin(progress * Mathf.PI * 5f) * 24f * strength;
                        pitch += 12f * strength;
                        break;
                    case Gesture.Reach:
                        reach = strength;
                        break;
                }

                if (progress >= 1f)
                {
                    gesture = Gesture.None;
                }
            }

            head.localRotation = headRotation * Quaternion.Euler(pitch, yaw, 0f);
            leftArm.localRotation = leftArmRotation * Quaternion.Euler(-swing * 0.7f, 0f, 0f);
            rightArm.localRotation = rightArmRotation * Quaternion.Euler(swing * 0.7f - 28f * reach, 0f, 0f);

            if (hasLegs)
            {
                leftLeg.localRotation = leftLegRotation * Quaternion.Euler(swing, 0f, 0f);
                rightLeg.localRotation = rightLegRotation * Quaternion.Euler(-swing, 0f, 0f);
            }

            if (eyes == null)
            {
                return;
            }

            if (Time.time >= nextBlink + BlinkLength)
            {
                nextBlink = Time.time + Random.Range(2f, 5f);
            }

            eyes.localScale = new Vector3(1f, Time.time >= nextBlink ? 0.1f : 1f, 1f);
        }

        private void ShowStill()
        {
            const float Step = 1f / PicturesPerSecond;
            float pitch = 0f;
            float yaw = 0f;

            if (Time.time < lookUntil)
            {
                GetAngles(lookPoint, out pitch, out yaw);
            }
            else if (watched != null)
            {
                GetAngles(watched.position + Vector3.up * watchedHeight, out pitch, out yaw);
            }

            // Every now and then the head comes to rest a little askew, and stays like that.
            if (Time.time >= nextTilt)
            {
                nextTilt = Time.time + Random.Range(9f, 30f);
                wantedTilt = Random.value < 0.4f ? 0f : Random.Range(-StillTilt, StillTilt);
            }

            stillPitch = Mathf.MoveTowards(stillPitch, Mathf.Clamp(pitch * 0.6f, -22f, 26f), TurnSpeed * Step);
            stillYaw = Mathf.MoveTowards(stillYaw, Mathf.Clamp(yaw, -LongestStillLookAside, LongestStillLookAside), TurnSpeed * Step);
            tilt = Mathf.MoveTowards(tilt, wantedTilt, StillTilt * 0.5f * Step);
            float extraPitch = 0f;
            float extraTilt = 0f;
            float reach = 0f;

            if (gesture != Gesture.None)
            {
                float progress = Mathf.Clamp01(gestureAge / StillGestureLength);
                float strength = Mathf.SmoothStep(0f, 1f, Mathf.Sin(progress * Mathf.PI));

                switch (gesture)
                {
                    case Gesture.Nod:
                        extraPitch = 13f * strength;
                        break;
                    case Gesture.ShakeHead:
                        extraTilt = 17f * strength;
                        break;
                    case Gesture.Reach:
                        reach = strength;
                        break;
                }

                if (progress >= 1f)
                {
                    gesture = Gesture.None;
                }
            }

            body.localRotation = bodyRotation * Quaternion.Euler(LeanAngle * Mathf.SmoothStep(0f, 1f, lean), 0f, 0f);
            head.localRotation = headRotation * Quaternion.Euler(stillPitch + extraPitch, stillYaw, tilt + extraTilt);
            rightArm.localRotation = rightArmRotation * Quaternion.Euler(-16f * reach, 0f, 0f);
        }

        private void GetAngles(Vector3 point, out float pitch, out float yaw)
        {
            Vector3 direction = Quaternion.Inverse(head.parent.rotation * headRotation) * (point - head.position);
            yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
        }

        private void TurnToLookPoint(ref float pitch, ref float yaw)
        {
            if (look <= 0f)
            {
                return;
            }

            GetAngles(lookPoint, out float down, out float aside);
            yaw = Mathf.Lerp(yaw, Mathf.Clamp(aside, -LongestLookAside, LongestLookAside), look);
            // The whole face still has to be seen, so the head only drops part of the way.
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(down * 0.45f, -15f, 20f), look);
        }

        private void Play(Gesture next)
        {
            if (gesture == Gesture.None)
            {
                gesture = next;
                gestureAge = 0f;
            }
        }
    }
}
