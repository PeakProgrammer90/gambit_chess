using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace YourMoveStranger.Menu
{
    /// <summary>Pointing and clicking on the mountain. Keys are set in GameControls.inputactions.</summary>
    public sealed class MenuInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference point;
        [SerializeField] private InputActionReference select;
        [SerializeField] private InputActionReference goInside;
        [SerializeField] private InputActionReference back;

        private IDisposable anyButton;

        /// <summary>Any key or button at all.</summary>
        public event Action Pressed;

        public event Action Selected;
        public event Action WentInside;
        public event Action WentBack;

        public Vector2 Pointer => point.action.ReadValue<Vector2>();

        private void OnEnable()
        {
            select.action.performed += OnSelect;
            goInside.action.performed += OnGoInside;
            back.action.performed += OnBack;
            point.action.actionMap.Enable();
            anyButton = InputSystem.onAnyButtonPress.Call(_ => Pressed?.Invoke());
        }

        private void OnDisable()
        {
            anyButton.Dispose();
            point.action.actionMap.Disable();
            select.action.performed -= OnSelect;
            goInside.action.performed -= OnGoInside;
            back.action.performed -= OnBack;
        }

        private void OnSelect(InputAction.CallbackContext context) => Selected?.Invoke();
        private void OnGoInside(InputAction.CallbackContext context) => WentInside?.Invoke();
        private void OnBack(InputAction.CallbackContext context) => WentBack?.Invoke();
    }
}
