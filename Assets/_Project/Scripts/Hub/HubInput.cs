using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace YourMoveStranger.Hub
{
    /// <summary>Walking and using things in the cabin. Keys are set in GameControls.inputactions.</summary>
    public sealed class HubInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference interact;
        [SerializeField] private InputActionReference pause;

        private IDisposable anyButton;

        /// <summary>Any key or button at all.</summary>
        public event Action Pressed;

        public event Action Interacted;
        public event Action PausePressed;

        public Vector2 Move => Vector2.ClampMagnitude(move.action.ReadValue<Vector2>(), 1f);

        /// <summary>The key to show in hints, for example "E".</summary>
        public string InteractKey => interact.action.GetBindingDisplayString(0);

        private void OnEnable()
        {
            interact.action.performed += OnInteract;
            pause.action.performed += OnPause;
            move.action.actionMap.Enable();
            anyButton = InputSystem.onAnyButtonPress.Call(_ => Pressed?.Invoke());
        }

        private void OnDisable()
        {
            anyButton.Dispose();
            move.action.actionMap.Disable();
            interact.action.performed -= OnInteract;
            pause.action.performed -= OnPause;
        }

        private void OnInteract(InputAction.CallbackContext context) => Interacted?.Invoke();
        private void OnPause(InputAction.CallbackContext context) => PausePressed?.Invoke();
    }
}
