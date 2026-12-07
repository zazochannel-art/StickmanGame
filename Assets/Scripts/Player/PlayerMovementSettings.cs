using UnityEngine;

namespace EchoRun.Player
{
    /// <summary>
    /// Tunable movement values for the stickman. Kept in a ScriptableObject so designers can
    /// tweak feel in Play Mode without touching code, and so several characters (player, later
    /// the networked co-op partner) can share one profile.
    /// Create via: Assets > Create > Echo Run > Player Movement Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "Echo Run/Player Movement Settings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [Header("Ground movement")]
        [Tooltip("Top horizontal speed in metres per second at full stick / key input.")]
        [Min(0f)] public float runSpeed = 6f;

        [Tooltip("How fast the player reaches the target speed on the ground (m/s²).")]
        [Min(0f)] public float groundAcceleration = 60f;

        [Tooltip("How fast the player stops on the ground when there is no input (m/s²).")]
        [Min(0f)] public float groundDeceleration = 70f;

        [Tooltip("Turn speed of the body towards the movement direction, in degrees per second.")]
        [Min(0f)] public float turnSpeed = 900f;

        [Tooltip("Stick input below this magnitude is ignored.")]
        [Range(0f, 0.5f)] public float inputDeadZone = 0.1f;

        [Header("Air movement")]
        [Tooltip("Horizontal acceleration while airborne (m/s²). Lower than ground for weightier jumps.")]
        [Min(0f)] public float airAcceleration = 30f;

        [Tooltip("Horizontal deceleration while airborne with no input (m/s²).")]
        [Min(0f)] public float airDeceleration = 10f;

        [Header("Gravity")]
        [Tooltip("Base gravity (positive number, m/s²). Jump heights below are computed from this value.")]
        [Min(0.01f)] public float gravity = 30f;

        [Tooltip("Gravity multiplier while falling. >1 makes the fall snappier than the rise.")]
        [Min(1f)] public float fallGravityMultiplier = 1.6f;

        [Tooltip("Gravity multiplier while rising and the jump button is released early (variable jump height).")]
        [Min(1f)] public float jumpReleaseGravityMultiplier = 2.5f;

        [Tooltip("Maximum fall speed (m/s).")]
        [Min(1f)] public float maxFallSpeed = 30f;

        [Tooltip("Small constant downward speed applied while grounded so CharacterController.isGrounded stays reliable on slopes and steps.")]
        [Min(0f)] public float groundStickSpeed = 3f;

        [Header("Jump")]
        [Tooltip("Apex height of the first (ground) jump in metres when the button is held.")]
        [Min(0f)] public float jumpHeight = 1.6f;

        [Tooltip("Apex height of each air jump (double jump), measured from where it starts.")]
        [Min(0f)] public float airJumpHeight = 1.3f;

        [Tooltip("Number of extra jumps allowed in the air. 1 = classic double jump.")]
        [Min(0)] public int maxAirJumps = 1;

        [Tooltip("Grace period after walking off a ledge during which a ground jump is still allowed (seconds).")]
        [Min(0f)] public float coyoteTime = 0.12f;

        [Tooltip("A jump pressed this long before landing is still executed on landing (seconds).")]
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Header("Dash")]
        [Tooltip("Distance covered by one dash in metres (if nothing blocks it).")]
        [Min(0f)] public float dashDistance = 5f;

        [Tooltip("Duration of the dash in seconds.")]
        [Min(0.01f)] public float dashDuration = 0.18f;

        [Tooltip("Time after a dash starts before another dash is allowed (seconds).")]
        [Min(0f)] public float dashCooldown = 0.6f;

        [Tooltip("Number of dashes allowed per airtime. Ground dashes are limited only by the cooldown.")]
        [Min(0)] public int maxAirDashes = 1;

        [Tooltip("If true, gravity is suspended during the dash so an air dash travels horizontally.")]
        public bool dashIgnoresGravity = true;

        [Tooltip("Horizontal speed kept after the dash, as a fraction of Run Speed.")]
        [Range(0f, 1.5f)] public float dashExitSpeedFactor = 1f;

        [Tooltip("A dash pressed this long before it becomes available is still executed (seconds).")]
        [Min(0f)] public float dashBufferTime = 0.1f;

        /// <summary>Dash speed in m/s derived from distance and duration.</summary>
        public float DashSpeed => dashDistance / Mathf.Max(0.01f, dashDuration);

        /// <summary>Initial upward speed needed to reach <paramref name="height"/> under base gravity: v = sqrt(2gh).</summary>
        public float JumpVelocityForHeight(float height) => Mathf.Sqrt(2f * gravity * Mathf.Max(0f, height));
    }
}
