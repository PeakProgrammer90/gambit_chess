using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>One of the king's strikes. It lies on the table whole, and broken once he has used it.</summary>
    public sealed class IronCrown : MonoBehaviour
    {
        private const float FallTime = 0.22f;
        private const float FallHeight = 1.4f;

        [SerializeField] private Transform whole;
        [SerializeField] private Transform broken;

        private float fallAge = FallTime;

        public bool IsWhole
        {
            get => whole.gameObject.activeSelf;
            set
            {
                if (value == IsWhole)
                {
                    return;
                }

                whole.gameObject.SetActive(value);
                broken.gameObject.SetActive(!value);
                fallAge = value ? FallTime : 0f;
            }
        }

        private void Update()
        {
            fallAge = Mathf.Min(FallTime, fallAge + Time.deltaTime);
            float fallen = fallAge / FallTime;
            broken.localPosition = Vector3.up * (FallHeight * (1f - fallen * fallen));
        }
    }
}
