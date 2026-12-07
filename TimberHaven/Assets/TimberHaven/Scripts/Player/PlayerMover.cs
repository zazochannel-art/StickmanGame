using TimberHaven.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TimberHaven.Player
{
    /// <summary>
    /// Walks the stickman with the on-screen joystick (or WASD / arrows / gamepad in the Editor),
    /// relative to the camera. Speed comes from the Boots upgrade.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMover : MonoBehaviour
    {
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform visual;
        [SerializeField, Min(0f)] private float turnSpeed = 900f;
        [SerializeField] private float gravity = -25f;
        [Tooltip("Used when there is no GameManager in the scene.")]
        [SerializeField, Min(0f)] private float fallbackSpeed = 4.5f;

        [Header("Walk bob")]
        [SerializeField] private float bobHeight = 0.08f;
        [SerializeField] private float bobFrequency = 9f;

        private CharacterController _controller;
        private float _verticalSpeed;
        private float _bobPhase;
        private Vector3 _visualBase;

        /// <summary>Horizontal velocity this frame.</summary>
        public Vector3 Velocity { get; private set; }
        public bool IsMoving => Velocity.sqrMagnitude > 0.01f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (visual) _visualBase = visual.localPosition;
        }

        private void Update()
        {
            Vector2 input = joystick ? joystick.Value : Vector2.zero;
            if (input.sqrMagnitude < 0.0001f) input = ReadDeviceInput();
            input = Vector2.ClampMagnitude(input, 1f);

            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (cameraTransform)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }

            Vector3 direction = forward * input.y + right * input.x;
            float speed = GameManager.Instance ? GameManager.Instance.Stat(UpgradeIds.Speed) : fallbackSpeed;
            Vector3 planar = direction * speed;

            if (direction.sqrMagnitude > 0.0001f)
            {
                var target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            _verticalSpeed = _controller.isGrounded ? -2f : _verticalSpeed + gravity * Time.deltaTime;
            _controller.Move((planar + Vector3.up * _verticalSpeed) * Time.deltaTime);
            Velocity = planar;

            AnimateBob(input.magnitude);
        }

        private void AnimateBob(float amount)
        {
            if (!visual) return;
            if (amount > 0.05f) _bobPhase += Time.deltaTime * bobFrequency;
            else _bobPhase = Mathf.MoveTowards(_bobPhase, Mathf.Round(_bobPhase / Mathf.PI) * Mathf.PI, Time.deltaTime * bobFrequency);
            visual.localPosition = _visualBase + Vector3.up * Mathf.Abs(Mathf.Sin(_bobPhase)) * bobHeight * Mathf.Clamp01(amount * 2f);
        }

        private static Vector2 ReadDeviceInput()
        {
            Vector2 v = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
            }
            var pad = Gamepad.current;
            if (v == Vector2.zero && pad != null) v = pad.leftStick.ReadValue();
            return v;
        }
    }
}
