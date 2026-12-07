using System;
using EchoRun.Gameplay;
using UnityEngine;

namespace EchoRun.Player
{
    /// <summary>
    /// Connects input, the movement rules (<see cref="PlayerMovementModel"/>) and the CharacterController.
    /// Each Update: read input -> convert it to camera-relative world space -> step the model ->
    /// move the CharacterController once -> report ground/ceiling contacts back to the model.
    /// All tuning lives in <see cref="PlayerMovementSettings"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerMotor : MonoBehaviour, IStickmanMotionSource
    {
        [Tooltip("Movement tuning asset. Required.")]
        [SerializeField] private PlayerMovementSettings settings;

        [Tooltip("Camera used to make movement camera-relative. If empty, Camera.main is used.")]
        [SerializeField] private Transform cameraTransform;

        /// <summary>Raised when a jump starts. Argument is true for an air jump (double jump).</summary>
        public event Action<bool> Jumped;
        /// <summary>Raised when a dash starts.</summary>
        public event Action Dashed;
        /// <summary>Raised when touching the ground after being airborne. Argument: downward speed at impact (m/s).</summary>
        public event Action<float> Landed;

        public bool IsGrounded => _model != null && _model.IsGrounded;
        public bool IsDashing => _model != null && _model.IsDashing;
        public Vector3 Velocity => _model != null ? _model.Velocity : Vector3.zero;
        public float HorizontalSpeed => _model != null ? _model.HorizontalVelocity.magnitude : 0f;
        public float VerticalSpeed => _model != null ? _model.VerticalSpeed : 0f;
        public int AirJumpsUsed => _model != null ? _model.AirJumpsUsed : 0;
        public float DashCooldownRemaining => _model != null ? _model.DashCooldownRemaining : 0f;
        public PlayerMovementSettings Settings => settings;
        public float RunSpeed => settings != null ? settings.runSpeed : 6f;

        private CharacterController _controller;
        private IPlayerInput _input;
        private PlayerMovementModel _model;
        private bool _missingSettingsLogged;

        // Moving platform the player stands on (carried by its per-frame movement).
        private MovingPlatform _platform;
        private MovingPlatform _hitPlatform;
        // Cache of the last ground collider -> platform lookup (ground rarely changes).
        private Collider _lastGroundCollider;
        private MovingPlatform _lastGroundPlatform;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<IPlayerInput>();
            _model = new PlayerMovementModel(settings);
            if (_input == null)
                Debug.LogWarning($"{nameof(PlayerMotor)} on '{name}' found no {nameof(IPlayerInput)} component (e.g. {nameof(PlayerInputReader)}). The player will not respond to input.", this);
        }

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
        }

        private void OnValidate()
        {
            // Lets a different settings asset be swapped in while playing.
            if (_model != null) _model.Settings = settings;
        }

        private void Update()
        {
            if (settings == null)
            {
                if (!_missingSettingsLogged)
                {
                    Debug.LogError($"{nameof(PlayerMotor)} on '{name}' has no {nameof(PlayerMovementSettings)} assigned. Movement is disabled.", this);
                    _missingSettingsLogged = true;
                }
                return;
            }
            if (!_controller.enabled) return;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            MovementInput frameInput = BuildInput();
            MovementStepResult step = _model.Step(frameInput, dt);

            if (step.ConsumedJump) _input?.ConsumeJump();
            if (step.ConsumedDash) _input?.ConsumeDash();

            RotateTowards(step.FaceDirection, dt);

            // Standing on a moving platform: move with it. The platform already moved this frame
            // (it runs earlier); physics is synced so the controller collides with its new position.
            Vector3 carry = _platform != null && _model.IsGrounded ? _platform.DeltaThisFrame : Vector3.zero;
            MovingPlatform.SyncPhysicsOnce();
            _hitPlatform = null;

            CollisionFlags flags = _controller.Move(step.Displacement + carry);
            bool landed = _model.ApplyCollisions(_controller.isGrounded, (flags & CollisionFlags.Above) != 0, out float impactSpeed);
            _platform = _model.IsGrounded ? _hitPlatform : null;

            if (step.Dashed) Dashed?.Invoke();
            if (step.Jumped) Jumped?.Invoke(step.WasAirJump);
            if (landed) Landed?.Invoke(impactSpeed);
        }

        /// <summary>
        /// Moves the player instantly (respawn, checkpoints, level start) and clears all motion.
        /// CharacterController caches its position, so it is disabled while the transform is set.
        /// </summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            bool wasEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = wasEnabled;

            _model?.ResetMotion();
            _platform = null;
            _input?.ConsumeJump();
            _input?.ConsumeDash();
        }

        // Called by the CharacterController during Move for every surface it touches.
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.6f) return; // walls and steep slopes are not "standing on"
            Collider c = hit.collider;
            if (c != _lastGroundCollider)
            {
                _lastGroundCollider = c;
                _lastGroundPlatform = c != null ? c.GetComponentInParent<MovingPlatform>() : null;
            }
            if (_lastGroundPlatform != null) _hitPlatform = _lastGroundPlatform;
        }

        /// <summary>Allows the camera to be assigned at runtime (e.g. spawned network players).</summary>
        public void SetCameraTransform(Transform cam) => cameraTransform = cam;

        private MovementInput BuildInput()
        {
            var frame = new MovementInput { Facing = transform.forward };
            if (_input == null) return frame;

            frame.JumpHeld = _input.JumpHeld;
            frame.JumpRequested = _input.HasBufferedJump(settings.jumpBufferTime);
            frame.DashRequested = _input.HasBufferedDash(settings.dashBufferTime);

            Vector2 raw = _input.Move;
            float magnitude = raw.magnitude;
            if (magnitude < settings.inputDeadZone) return frame;

            // Remap so speed starts from 0 right after the dead zone.
            frame.Amount = Mathf.Clamp01((magnitude - settings.inputDeadZone) / (1f - settings.inputDeadZone));

            Vector3 forward = Vector3.forward;
            Vector3 right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
                // Camera looking straight down: use its up vector as "forward".
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(cameraTransform.up, Vector3.up);
                forward.Normalize();
                right = Vector3.Cross(Vector3.up, forward);
            }

            Vector3 direction = forward * raw.y + right * raw.x;
            if (direction.sqrMagnitude > 0.0001f) frame.Direction = direction.normalized;
            else frame.Amount = 0f;
            return frame;
        }

        private void RotateTowards(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, settings.turnSpeed * dt);
        }
    }
}
