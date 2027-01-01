using System.Threading;
using GambitDefense.Common;
using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>The player's own character in the cabin.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class HubPlayer : MonoBehaviour
    {
        [SerializeField] private float speed = 3.2f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private PersonView person;
        [SerializeField] private HubInput input;

        private CharacterController body;
        private Vector3 velocity;

        // Looked up on first use, because the cabin may place the player before this object wakes up.
        private CharacterController Body => body != null ? body : body = GetComponent<CharacterController>();

        public void Place(Vector3 position, float turn)
        {
            Body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
            Body.enabled = true;
            velocity = Vector3.zero;
        }

        /// <summary>Walks to a point without the player's help, through doors and everything else.</summary>
        public async Awaitable WalkTo(Vector3 target, float pace, CancellationToken stop)
        {
            enabled = false;
            Body.enabled = false;
            target.y = transform.position.y;
            Vector3 way = target - transform.position;

            while (way.sqrMagnitude > 0.0004f)
            {
                velocity = Vector3.MoveTowards(velocity, way.normalized * (speed * pace), acceleration * Time.deltaTime);
                person.Walk = velocity.magnitude / speed;
                transform.position = Vector3.MoveTowards(transform.position, target, velocity.magnitude * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), turnSpeed * Time.deltaTime);
                await Awaitable.NextFrameAsync(stop);
                way = target - transform.position;
            }
        }

        /// <summary>Gives the legs back to the player.</summary>
        public void Release()
        {
            Body.enabled = true;
            enabled = true;
        }

        private void Update()
        {
            Vector2 direction = input.Move;
            Vector3 wanted = new Vector3(direction.x, 0f, direction.y) * speed;
            velocity = Vector3.MoveTowards(velocity, wanted, acceleration * Time.deltaTime);
            Body.SimpleMove(velocity);
            person.Walk = velocity.magnitude / speed;

            if (wanted.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(wanted), turnSpeed * Time.deltaTime);
            }
        }
    }
}
