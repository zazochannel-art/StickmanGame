using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// A platform that moves back and forth between its start position and start + <see cref="travel"/>.
    /// Position is computed from <see cref="PlatformClock"/> every frame (not accumulated), so it never
    /// drifts and is identical on every device in co-op.
    ///
    /// Riders: the player's motor asks the platform it stands on for <see cref="FrameDelta"/> and adds it
    /// to its own movement, so the player is carried without being parented. Runs before the player
    /// (execution order) and syncs physics once per frame so the CharacterController collides with the
    /// platform's new position.
    ///
    /// Setup: a collider (non-trigger) on this object or its children; a kinematic Rigidbody is added if missing.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [Tooltip("World-space offset from the start position to the far end.")]
        [SerializeField] private Vector3 travel = new Vector3(0f, 0f, 8f);
        [Tooltip("Seconds to go from one end to the other.")]
        [SerializeField, Min(0.1f)] private float travelTime = 3f;
        [Tooltip("Seconds to wait at each end.")]
        [SerializeField, Min(0f)] private float waitTime = 1f;
        [Tooltip("Fraction of a cycle (0..1) to stagger this platform from others.")]
        [SerializeField, Range(0f, 1f)] private float phaseOffset;

        private static int _lastSyncFrame = -1;
        private static int _movedFrame = -1;

        private Vector3 _origin;
        private Vector3 _lastPosition;
        private int _deltaFrame = -1;

        /// <summary>How far the platform moved in its last update. Riders should use <see cref="DeltaThisFrame"/>.</summary>
        public Vector3 FrameDelta { get; private set; }

        public Vector3 Travel => travel;
        public Vector3 Origin => _origin;

        private void Awake()
        {
            _origin = transform.position;
            _lastPosition = _origin;
            if (!TryGetComponent(out Rigidbody body))
            {
                body = gameObject.AddComponent<Rigidbody>();
            }
            // Kinematic: moved by code, pushes nothing by physics, cheap for the physics engine to update.
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
        }

        private void OnEnable()
        {
            // Snap to the current clock position without reporting a jump as movement.
            transform.position = Evaluate(PlatformClock.Now);
            _lastPosition = transform.position;
            FrameDelta = Vector3.zero;
        }

        private void Update()
        {
            Vector3 next = Evaluate(PlatformClock.Now);
            FrameDelta = next - _lastPosition;
            _deltaFrame = Time.frameCount;
            _lastPosition = next;
            if (FrameDelta.sqrMagnitude <= 0f) return;
            transform.position = next;
            _movedFrame = Time.frameCount;
        }

        /// <summary>Movement this frame, or zero if the platform has not updated this frame (e.g. disabled).</summary>
        public Vector3 DeltaThisFrame => _deltaFrame == Time.frameCount ? FrameDelta : Vector3.zero;

        /// <summary>
        /// Makes the physics world match the platforms moved this frame, so a CharacterController moved
        /// afterwards collides with their new positions. Called by riders right before they move;
        /// syncs at most once per frame and only if a platform actually moved.
        /// </summary>
        public static void SyncPhysicsOnce()
        {
            int frame = Time.frameCount;
            if (_movedFrame != frame || _lastSyncFrame == frame) return;
            _lastSyncFrame = frame;
            Physics.SyncTransforms();
        }

        /// <summary>Position at a clock time.</summary>
        public Vector3 Evaluate(double time)
        {
            return _origin + travel * PlatformPath.Evaluate(time, travelTime, waitTime, phaseOffset);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 start = Application.isPlaying ? _origin : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(start, start + travel);
            Gizmos.DrawWireSphere(start + travel, 0.3f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastSyncFrame = -1;
            _movedFrame = -1;
        }
    }
}
