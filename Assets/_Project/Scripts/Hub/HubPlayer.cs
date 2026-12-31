using GambitDefense.Match;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GambitDefense.Hub
{
    /// <summary>The player's own character in the hall. WASD or the arrow keys.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class HubPlayer : MonoBehaviour
    {
        [SerializeField] private float speed = 3.2f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private PersonView person;

        private CharacterController body;
        private Vector3 velocity;

        // Looked up on first use, because the hall may place the player before this object wakes up.
        private CharacterController Body => body != null ? body : body = GetComponent<CharacterController>();

        public void Place(Vector3 position, float turn)
        {
            Body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
            Body.enabled = true;
        }

        private void Update()
        {
            Vector2 input = ReadInput();
            Vector3 wanted = new Vector3(input.x, 0f, input.y) * speed;
            velocity = Vector3.MoveTowards(velocity, wanted, acceleration * Time.deltaTime);
            Body.SimpleMove(velocity);
            person.Walk = velocity.magnitude / speed;

            if (wanted.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wanted), turnSpeed * Time.deltaTime);
            }
        }

        private static Vector2 ReadInput()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed, keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            float y = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed, keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }
    }
}
