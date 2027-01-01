using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>
    /// The walls of an opponent's room with everything in it that is not part of the table.
    /// The cabin and the match use the same prefab, so a change to a room shows up in both.
    /// </summary>
    public sealed class RoomView : MonoBehaviour
    {
        [Tooltip("Where the opponent sits, seen from the middle of the floor. The same place as in the cabin.")]
        [SerializeField] private Vector3 seat;
        [Tooltip("The lights that only belong to the walk through the cabin. A match brings its own.")]
        [SerializeField] private Light[] cabinLights = new Light[0];
        [Tooltip("There is a stove that can be heard.")]
        [SerializeField] private bool hasFire;

        public bool HasFire => hasFire;

        /// <summary>Puts the room around an opponent who is already sitting, and makes it as large as they are.</summary>
        /// <param name="strength">How strong the lights are compared with the cabin.</param>
        public void Surround(Transform opponent, float strength)
        {
            float size = opponent.lossyScale.x;
            transform.localScale = Vector3.one * size;
            transform.position = opponent.position - seat * size;

            foreach (Light cabinLight in cabinLights)
            {
                cabinLight.enabled = false;
            }

            foreach (Light roomLight in GetComponentsInChildren<Light>())
            {
                // Light gets weaker with the square of the distance.
                roomLight.range *= size;
                roomLight.intensity *= size * size * strength;
            }
        }
    }
}
