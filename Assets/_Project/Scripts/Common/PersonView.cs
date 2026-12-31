using UnityEngine;

namespace GambitDefense.Common
{
    /// <summary>
    /// Brings a character to life: breathing, blinking, walking and small gestures.
    /// Assign the joints of any model to use it. Legs are optional, carved opponents have none.
    /// </summary>
    public sealed class PersonView : MonoBehaviour
    {
        private const float GestureLength = 0.9f;
        private const float BlinkLength = 0.12f;
        /// <summary>People move in single pictures, like the sprite they are made after.</summary>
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

        /// <summary>0 stands still, 1 walks at full speed.</summary>
        public float Walk { get; set; }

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

            if (hasLegs)
            {
                leftLegRotation = leftLeg.localRotation;
                rightLegRotation = rightLeg.localRotation;
            }

            // People who start at different moments do not breathe in step.
            phase = Random.value * 10f;
            nextBlink = Time.time + Random.Range(1f, 4f);
        }

        private void Update()
        {
            stride += Time.deltaTime * 9f * Walk;
            gestureAge += Time.deltaTime;

            if (Time.time < nextPicture)
            {
                return;
            }

            nextPicture = Time.time + 1f / PicturesPerSecond;
            float time = Time.time + phase;
            float swing = Mathf.Sin(stride) * 40f * Walk;
            // A slight forward lean and a waddle from foot to foot.
            float waddle = Mathf.Cos(stride) * 6f * Walk;
            float bob = Mathf.Sin(time * 2.2f) * 0.006f + Mathf.Abs(Mathf.Cos(stride)) * 0.05f * Walk;
            body.localPosition = bodyPosition + Vector3.up * bob;
            body.localRotation = bodyRotation * Quaternion.Euler(5f * Walk, 0f, waddle);

            float pitch = Mathf.Sin(time * 0.7f) * 3f;
            float yaw = Mathf.Sin(time * 0.43f) * 9f * (1f - Walk);
            float reach = 0f;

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

            if (Time.time >= nextBlink + BlinkLength)
            {
                nextBlink = Time.time + Random.Range(2f, 5f);
            }

            eyes.localScale = new Vector3(1f, Time.time >= nextBlink ? 0.1f : 1f, 1f);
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
