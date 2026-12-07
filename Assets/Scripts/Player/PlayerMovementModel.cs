using UnityEngine;

namespace EchoRun.Player
{
    /// <summary>Input for one movement step, already converted to world space.</summary>
    public struct MovementInput
    {
        /// <summary>World-space horizontal direction (normalized) or zero.</summary>
        public Vector3 Direction;
        /// <summary>0..1 after dead-zone remapping.</summary>
        public float Amount;
        public bool JumpHeld;
        /// <summary>A jump press is waiting in the buffer.</summary>
        public bool JumpRequested;
        /// <summary>A dash press is waiting in the buffer.</summary>
        public bool DashRequested;
        /// <summary>Current horizontal facing of the character, used as dash direction without stick input.</summary>
        public Vector3 Facing;
    }

    /// <summary>What happened during one step. The caller applies Displacement with its collider.</summary>
    public struct MovementStepResult
    {
        public Vector3 Displacement;
        public bool ConsumedJump;
        public bool ConsumedDash;
        public bool Jumped;
        public bool WasAirJump;
        public bool Dashed;
        /// <summary>Direction the body should turn towards this frame (zero = keep facing).</summary>
        public Vector3 FaceDirection;
    }

    /// <summary>
    /// Pure movement rules (no physics engine calls): acceleration, gravity, jump with coyote time
    /// and buffering, variable jump height, air jumps and dash. <see cref="PlayerMotor"/> feeds it
    /// input, moves the CharacterController by the returned displacement and reports collisions back
    /// with <see cref="ApplyCollisions"/>. Keeping the rules here makes them unit-testable outside
    /// Play Mode (see Assets/Tests) and reusable for a networked player later.
    /// </summary>
    public sealed class PlayerMovementModel
    {
        public PlayerMovementSettings Settings { get; set; }

        public bool IsGrounded { get; private set; }
        public bool IsDashing => _dashTimeLeft > 0f;
        public Vector3 HorizontalVelocity => _horizontalVelocity;
        public float VerticalSpeed => _verticalSpeed;
        public Vector3 Velocity => new Vector3(_horizontalVelocity.x, _verticalSpeed, _horizontalVelocity.z);
        public int AirJumpsUsed => _airJumpsUsed;
        public int AirDashesUsed => _airDashesUsed;
        public float DashCooldownRemaining => _dashCooldownLeft > 0f ? _dashCooldownLeft : 0f;

        private Vector3 _horizontalVelocity;
        private float _verticalSpeed;
        private float _timeSinceGrounded;
        private bool _jumpedSinceGrounded;
        private int _airJumpsUsed;
        private int _airDashesUsed;
        private float _dashTimeLeft;
        private float _dashCooldownLeft;
        private Vector3 _dashDirection;
        private bool _dashEndedLastStep;
        private bool _gravityAppliedThisStep;
        private float _averageVerticalSpeedThisStep;

        public PlayerMovementModel(PlayerMovementSettings settings)
        {
            Settings = settings;
        }

        /// <summary>Clears all motion (teleport, respawn).</summary>
        public void ResetMotion()
        {
            _horizontalVelocity = Vector3.zero;
            _verticalSpeed = 0f;
            _dashTimeLeft = 0f;
            _dashEndedLastStep = false;
            _airJumpsUsed = 0;
            _airDashesUsed = 0;
            _jumpedSinceGrounded = false;
            _timeSinceGrounded = 0f;
            IsGrounded = false;
        }

        /// <summary>Advances the simulation by <paramref name="dt"/> seconds and returns the displacement to apply.</summary>
        public MovementStepResult Step(in MovementInput input, float dt)
        {
            var result = new MovementStepResult();
            if (Settings == null || dt <= 0f) return result;
            _gravityAppliedThisStep = false;

            // Ground bookkeeping uses the collision result of the previous step.
            if (IsGrounded)
            {
                _timeSinceGrounded = 0f;
                _airJumpsUsed = 0;
                _airDashesUsed = 0;
                // Only re-arm the ground jump once we are no longer moving up, otherwise the frame a
                // jump starts (still touching the floor) would allow a second "ground" jump.
                if (_verticalSpeed <= 0f) _jumpedSinceGrounded = false;
            }
            else
            {
                _timeSinceGrounded += dt;
            }

            _dashCooldownLeft -= dt;

            // A dash that finished last frame hands over to normal running speed now.
            if (_dashEndedLastStep)
            {
                _dashEndedLastStep = false;
                _horizontalVelocity = _dashDirection * (Settings.runSpeed * Settings.dashExitSpeedFactor);
            }

            if (input.DashRequested) TryStartDash(input, ref result);

            bool dashMovedThisStep = false;
            if (IsDashing)
            {
                // A jump cancels the dash so dash -> jump chains feel responsive.
                if (input.JumpRequested && CanJumpNow())
                {
                    EndDash();
                }
                else
                {
                    TickDash(dt);
                    dashMovedThisStep = true;
                }
            }

            if (!dashMovedThisStep)
            {
                UpdateHorizontalVelocity(input, dt);
                if (input.JumpRequested) TryJump(ref result);
                ApplyGravity(input.JumpHeld, dt);
            }

            result.FaceDirection = dashMovedThisStep ? _dashDirection : (input.Amount > 0f ? input.Direction : Vector3.zero);
            // Under constant gravity the exact displacement uses the average of the start and end
            // vertical speed; plain Euler (end speed * dt) would make jump height depend on frame rate.
            float verticalStepSpeed = _gravityAppliedThisStep ? _averageVerticalSpeedThisStep : _verticalSpeed;
            result.Displacement = new Vector3(_horizontalVelocity.x * dt, verticalStepSpeed * dt, _horizontalVelocity.z * dt);
            return result;
        }

        /// <summary>
        /// Report what the collider hit after moving. Returns true on the frame the character lands;
        /// <paramref name="impactSpeed"/> is the downward speed at that moment.
        /// </summary>
        public bool ApplyCollisions(bool grounded, bool hitCeiling, out float impactSpeed)
        {
            impactSpeed = 0f;
            if (hitCeiling && _verticalSpeed > 0f) _verticalSpeed = 0f;

            bool landed = grounded && !IsGrounded;
            if (landed) impactSpeed = _verticalSpeed < 0f ? -_verticalSpeed : 0f;
            IsGrounded = grounded;
            return landed;
        }

        private bool CanGroundJump() =>
            !_jumpedSinceGrounded && (IsGrounded || _timeSinceGrounded <= Settings.coyoteTime);

        private bool CanJumpNow() => CanGroundJump() || _airJumpsUsed < Settings.maxAirJumps;

        private void TryJump(ref MovementStepResult result)
        {
            if (CanGroundJump())
            {
                _verticalSpeed = Settings.JumpVelocityForHeight(Settings.jumpHeight);
                _jumpedSinceGrounded = true;
                IsGrounded = false;
                result.ConsumedJump = true;
                result.Jumped = true;
            }
            else if (_airJumpsUsed < Settings.maxAirJumps)
            {
                // Replace vertical speed so the double jump feels the same rising or falling.
                _verticalSpeed = Settings.JumpVelocityForHeight(Settings.airJumpHeight);
                _jumpedSinceGrounded = true;
                _airJumpsUsed++;
                result.ConsumedJump = true;
                result.Jumped = true;
                result.WasAirJump = true;
            }
            // Otherwise the press stays buffered and fires on landing if still fresh.
        }

        private void UpdateHorizontalVelocity(in MovementInput input, float dt)
        {
            Vector3 target = input.Direction * (Settings.runSpeed * input.Amount);
            bool hasInput = input.Amount > 0f;
            float rate = IsGrounded
                ? (hasInput ? Settings.groundAcceleration : Settings.groundDeceleration)
                : (hasInput ? Settings.airAcceleration : Settings.airDeceleration);
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, target, rate * dt);
        }

        private void ApplyGravity(bool jumpHeld, float dt)
        {
            if (IsGrounded && _verticalSpeed <= 0f)
            {
                // Push into the floor so CharacterController.isGrounded stays true on slopes/steps.
                _verticalSpeed = -Settings.groundStickSpeed;
                return;
            }

            float multiplier = 1f;
            if (_verticalSpeed < 0f) multiplier = Settings.fallGravityMultiplier;
            else if (!jumpHeld) multiplier = Settings.jumpReleaseGravityMultiplier; // short hop

            float before = _verticalSpeed;
            _verticalSpeed -= Settings.gravity * multiplier * dt;
            if (_verticalSpeed < -Settings.maxFallSpeed) _verticalSpeed = -Settings.maxFallSpeed;
            _averageVerticalSpeedThisStep = 0.5f * (before + _verticalSpeed);
            _gravityAppliedThisStep = true;
        }

        private void TryStartDash(in MovementInput input, ref MovementStepResult result)
        {
            if (IsDashing || _dashCooldownLeft > 0f) return;
            if (!IsGrounded && _airDashesUsed >= Settings.maxAirDashes) return;

            Vector3 facing = new Vector3(input.Facing.x, 0f, input.Facing.z);
            if (input.Amount > 0f && input.Direction.sqrMagnitude > 0f) _dashDirection = input.Direction;
            else if (facing.sqrMagnitude > 0.0001f) _dashDirection = facing.normalized;
            else _dashDirection = Vector3.forward;

            _dashTimeLeft = Settings.dashDuration;
            _dashCooldownLeft = Settings.dashCooldown;
            if (!IsGrounded) _airDashesUsed++;
            if (Settings.dashIgnoresGravity) _verticalSpeed = 0f;
            _horizontalVelocity = _dashDirection * Settings.DashSpeed;

            result.ConsumedDash = true;
            result.Dashed = true;
        }

        private void TickDash(float dt)
        {
            // Clamp the last dash frame so the total distance equals dashDistance regardless of frame rate.
            float activeTime = dt < _dashTimeLeft ? dt : _dashTimeLeft;
            float speedScale = activeTime / dt;
            _horizontalVelocity = _dashDirection * (Settings.DashSpeed * speedScale);

            if (Settings.dashIgnoresGravity)
                _verticalSpeed = IsGrounded ? -Settings.groundStickSpeed : 0f;
            else
                ApplyGravity(true, dt);

            _dashTimeLeft -= dt;
            if (_dashTimeLeft <= 0f)
            {
                _dashTimeLeft = 0f;
                _dashEndedLastStep = true;
            }
        }

        private void EndDash()
        {
            _dashTimeLeft = 0f;
            _horizontalVelocity = _dashDirection * (Settings.runSpeed * Settings.dashExitSpeedFactor);
        }
    }
}
