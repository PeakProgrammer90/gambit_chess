using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GambitDefense.Menu
{
    /// <summary>Pointing and clicking on the mountain. Keys are set in GameControls.inputactions.</summary>
    public sealed class MenuInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference point;
        [SerializeField] private InputActionReference select;
        [SerializeField] private InputActionReference goInside;
        [SerializeField] private InputActionReference back;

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
        }

        private void OnDisable()
        {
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
