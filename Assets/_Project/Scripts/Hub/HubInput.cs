using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GambitDefense.Hub
{
    /// <summary>Walking and using things in the cabin. Keys are set in GameControls.inputactions.</summary>
    public sealed class HubInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference interact;

        public event Action Interacted;

        public Vector2 Move => Vector2.ClampMagnitude(move.action.ReadValue<Vector2>(), 1f);

        /// <summary>The key to show in hints, for example "E".</summary>
        public string InteractKey => interact.action.GetBindingDisplayString(0);

        private void OnEnable()
        {
            interact.action.performed += OnInteract;
            move.action.actionMap.Enable();
        }

        private void OnDisable()
        {
            move.action.actionMap.Disable();
            interact.action.performed -= OnInteract;
        }

        private void OnInteract(InputAction.CallbackContext context) => Interacted?.Invoke();
    }
}
