using System.Threading;
using YourMoveStranger.Common;
using UnityEngine;

namespace YourMoveStranger.Hub
{
    /// <summary>The player's own character in the cabin.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class HubPlayer : MonoBehaviour
    {
        [SerializeField] private float speed = 3.2f;
        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float turnSpeed = 720f;
        [Tooltip("Acceleration while the player walks by itself, for example through a door.")]
        [SerializeField] private float calmAcceleration = 6f;
        [SerializeField] private PersonView person;
        [SerializeField] private HubInput input;

        /// <summary>The last steps are made while already looking where the way goes on.</summary>
        private const float LastSteps = 0.6f;

        private CharacterController body;
        private DarkenedFigure figure;
        private HubDoor passing;
        private Vector3 velocity;

        // Looked up on first use, because the cabin may place the player before this object wakes up.
        private CharacterController Body => body != null ? body : body = GetComponent<CharacterController>();

        public float HeadHeight => person.Head.position.y;

        /// <summary>The door the player is walking through. Behind it there is no light.</summary>
        public HubDoor Passing
        {
            get => passing;
            set
            {
                passing = value;
                ShowLight();
            }
        }

        public void Place(Vector3 position, float turn)
        {
            Body.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f));
            Body.enabled = true;
            velocity = Vector3.zero;
        }

        /// <summary>Walks to a point without the player's help, through doors and everything else.</summary>
        /// <param name="facing">What to look at in the end. Without it the face follows the way.</param>
        public async Awaitable WalkTo(Vector3 target, float pace, CancellationToken stop, Vector3? facing = null)
        {
            enabled = false;
            Body.enabled = false;
            target.y = transform.position.y;
            Vector3 way = target - transform.position;

            while (way.sqrMagnitude > 0.0004f || !IsFacing(facing))
            {
                velocity = Vector3.MoveTowards(velocity, way.normalized * (speed * pace), calmAcceleration * Time.deltaTime);
                person.Walk = velocity.magnitude / speed;
                transform.position = Vector3.MoveTowards(transform.position, target, velocity.magnitude * Time.deltaTime);
                Vector3 ahead = facing is Vector3 point && way.magnitude < LastSteps ? Flat(point - transform.position) : way;

                if (ahead.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(ahead), turnSpeed * 0.5f * Time.deltaTime);
                }

                ShowLight();
                await Awaitable.NextFrameAsync(stop);
                way = target - transform.position;
            }
        }

        /// <summary>Lets the body down into a chair.</summary>
        /// <param name="head">Where the head is in the end.</param>
        public async Awaitable LowerTo(Vector3 head, float seconds, CancellationToken stop)
        {
            Stand();
            Vector3 from = transform.position;
            Vector3 way = head - person.Head.position;

            for (float age = 0f; age < seconds; age += Time.deltaTime)
            {
                transform.position = from + way * Mathf.SmoothStep(0f, 1f, age / seconds);
                await Awaitable.NextFrameAsync(stop);
            }

            transform.position = from + way;
        }

        /// <summary>Stops walking.</summary>
        public void Stand()
        {
            velocity = Vector3.zero;
            person.Walk = 0f;
        }

        /// <summary>Gives the legs back to the player.</summary>
        public void Release()
        {
            Body.enabled = true;
            enabled = true;
        }

        private void ShowLight()
        {
            figure ??= new DarkenedFigure(person);
            figure.Show(Passing != null ? Passing.GetLight(transform.position) : 1f);
        }

        private bool IsFacing(Vector3? point)
        {
            return point == null || Vector3.Angle(transform.forward, Flat(point.Value - transform.position)) < 3f;
        }

        private static Vector3 Flat(Vector3 direction) => new Vector3(direction.x, 0f, direction.z);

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
