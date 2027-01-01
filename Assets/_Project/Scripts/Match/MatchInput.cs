using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YourMoveStranger.Match
{
    /// <summary>Translates the input actions into what the player wants to do. Keys are set in GameControls.inputactions.</summary>
    public sealed class MatchInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference point;
        [SerializeField] private InputActionReference select;
        [SerializeField] private InputActionReference sell;
        [SerializeField] private InputActionReference startWave;
        [SerializeField] private InputActionReference pause;
        [SerializeField] private InputActionReference lean;

        public event Action Selected;
        public event Action SellPressed;
        public event Action WavePressed;
        public event Action PausePressed;

        /// <summary>1 leans further over the board, -1 sits back.</summary>
        public event Action<float> Leaned;

        public Vector2 Pointer => point.action.ReadValue<Vector2>();

        private void OnEnable()
        {
            select.action.performed += OnSelect;
            sell.action.performed += OnSell;
            startWave.action.performed += OnStartWave;
            pause.action.performed += OnPause;
            lean.action.performed += OnLean;
            point.action.actionMap.Enable();
        }

        private void OnDisable()
        {
            point.action.actionMap.Disable();
            select.action.performed -= OnSelect;
            sell.action.performed -= OnSell;
            startWave.action.performed -= OnStartWave;
            pause.action.performed -= OnPause;
            lean.action.performed -= OnLean;
        }

        private void OnSelect(InputAction.CallbackContext context) => Selected?.Invoke();
        private void OnSell(InputAction.CallbackContext context) => SellPressed?.Invoke();
        private void OnStartWave(InputAction.CallbackContext context) => WavePressed?.Invoke();
        private void OnPause(InputAction.CallbackContext context) => PausePressed?.Invoke();

        private void OnLean(InputAction.CallbackContext context)
        {
            float scroll = context.ReadValue<Vector2>().y;

            if (!Mathf.Approximately(scroll, 0f))
            {
                Leaned?.Invoke(Mathf.Sign(scroll));
            }
        }
    }
}
