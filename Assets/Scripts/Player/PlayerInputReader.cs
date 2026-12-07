using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoRun.Player
{
    /// <summary>
    /// Reads Move / Jump / Dash from Input System actions (asset: Assets/Settings/Input/EchoRunControls).
    /// Button presses are stored with a timestamp so the motor can buffer them (press slightly
    /// before landing still jumps). No per-frame allocations: callbacks are bound once in OnEnable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour, IPlayerInput
    {
        [Tooltip("Value / Vector2 action, e.g. EchoRunControls > Player/Move.")]
        [SerializeField] private InputActionReference moveAction;

        [Tooltip("Button action, e.g. EchoRunControls > Player/Jump.")]
        [SerializeField] private InputActionReference jumpAction;

        [Tooltip("Button action, e.g. EchoRunControls > Player/Dash.")]
        [SerializeField] private InputActionReference dashAction;

        private const float NeverPressed = float.NegativeInfinity;

        private float _lastJumpPressTime = NeverPressed;
        private float _lastDashPressTime = NeverPressed;
        private bool _inputEnabled = true;
        private bool _warnedMissing;

        public Vector2 Move
        {
            get
            {
                if (!_inputEnabled || !IsUsable(moveAction)) return Vector2.zero;
                return Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
            }
        }

        public bool JumpHeld => _inputEnabled && IsUsable(jumpAction) && jumpAction.action.IsPressed();

        /// <summary>Disable to freeze player control (pause menus, cutscenes, level complete).</summary>
        public bool InputEnabled
        {
            get => _inputEnabled;
            set
            {
                _inputEnabled = value;
                if (!value)
                {
                    _lastJumpPressTime = NeverPressed;
                    _lastDashPressTime = NeverPressed;
                }
            }
        }

        public bool HasBufferedJump(float bufferTime) => Time.time - _lastJumpPressTime <= bufferTime;
        public void ConsumeJump() => _lastJumpPressTime = NeverPressed;

        public bool HasBufferedDash(float bufferTime) => Time.time - _lastDashPressTime <= bufferTime;
        public void ConsumeDash() => _lastDashPressTime = NeverPressed;

        private void OnEnable()
        {
            if (!IsUsable(moveAction) || !IsUsable(jumpAction) || !IsUsable(dashAction))
            {
                if (!_warnedMissing)
                {
                    Debug.LogWarning($"{nameof(PlayerInputReader)} on '{name}' is missing one or more Input Action references. " +
                                     "Assign Player/Move, Player/Jump and Player/Dash from EchoRunControls.", this);
                    _warnedMissing = true;
                }
            }

            if (IsUsable(moveAction)) moveAction.action.Enable();
            if (IsUsable(jumpAction))
            {
                jumpAction.action.performed += OnJumpPerformed;
                jumpAction.action.Enable();
            }
            if (IsUsable(dashAction))
            {
                dashAction.action.performed += OnDashPerformed;
                dashAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (IsUsable(jumpAction)) jumpAction.action.performed -= OnJumpPerformed;
            if (IsUsable(dashAction)) dashAction.action.performed -= OnDashPerformed;
            _lastJumpPressTime = NeverPressed;
            _lastDashPressTime = NeverPressed;
        }

        private void OnJumpPerformed(InputAction.CallbackContext _)
        {
            if (_inputEnabled) _lastJumpPressTime = Time.time;
        }

        private void OnDashPerformed(InputAction.CallbackContext _)
        {
            if (_inputEnabled) _lastDashPressTime = Time.time;
        }

        private static bool IsUsable(InputActionReference reference) => reference != null && reference.action != null;
    }
}
