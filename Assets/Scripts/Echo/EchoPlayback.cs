using System;
using EchoRun.Player;
using UnityEngine;

namespace EchoRun.Echo
{
    /// <summary>
    /// Drives the Echo clone along a recorded path. The clone replays positions and rotations
    /// (not inputs), so it follows exactly the path the player took regardless of frame rate.
    /// The clone carries a kinematic Rigidbody and a trigger collider so pressure plates
    /// (Milestone 3) can detect it while the player can walk through it.
    /// Implements <see cref="IStickmanMotionSource"/> so the same stickman animator animates it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EchoPlayback : MonoBehaviour, IStickmanMotionSource
    {
        [Tooltip("Samples this clone can hold. Must be at least EchoSettings.FrameCapacity; EchoManager sets it before the first Play.")]
        [Min(2)] [SerializeField] private int capacity = 512;

        public event Action<bool> Jumped;
        /// <summary>Raised once when a non-looping playback reaches its last sample.</summary>
        public event Action PlaybackFinished;

        public bool IsPlaying { get; private set; }
        public bool IsFinished { get; private set; }
        public float PlaybackTime => _time;
        public float Duration => _recording != null ? _recording.Duration : 0f;

        // IStickmanMotionSource
        public float HorizontalSpeed { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsDashing { get; private set; }
        public float RunSpeed => _recording != null ? _recording.ReferenceRunSpeed : 6f;

        private EchoRecording _recording;
        private float _time;
        private float _delayLeft;
        private bool _loop;
        private int _cursor;
        private Rigidbody _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (_body != null)
            {
                _body.isKinematic = true;
                _body.useGravity = false;
            }
        }

        /// <summary>Makes sure the internal buffer can hold <paramref name="frames"/> samples (allocates only when it must grow).</summary>
        public void EnsureCapacity(int frames)
        {
            if (frames > capacity) capacity = frames;
            if (_recording == null || _recording.Capacity < capacity) _recording = new EchoRecording(capacity);
        }

        /// <summary>
        /// Copies <paramref name="source"/> and starts replaying it from its first sample.
        /// The clone holds the first pose for <paramref name="startDelay"/> seconds.
        /// </summary>
        public void Play(EchoRecording source, bool loop, float startDelay)
        {
            if (source == null || source.Count == 0)
            {
                Debug.LogWarning($"{nameof(EchoPlayback)}: nothing to play.", this);
                return;
            }

            EnsureCapacity(source.Count);
            _recording.CopyFrom(source);
            _loop = loop;
            _delayLeft = Mathf.Max(0f, startDelay);
            _time = 0f;
            _cursor = 0;
            IsFinished = false;
            IsPlaying = true;
            ApplyPose(0f);
        }

        /// <summary>Stops playback and leaves the clone where it is.</summary>
        public void Stop()
        {
            IsPlaying = false;
            HorizontalSpeed = 0f;
            IsDashing = false;
        }

        private void Update()
        {
            if (!IsPlaying) return;

            float dt = Time.deltaTime;
            if (_delayLeft > 0f)
            {
                _delayLeft -= dt;
                if (_delayLeft > 0f) return;
                dt = -_delayLeft; // carry the remainder of this frame into playback
                _delayLeft = 0f;
            }

            float duration = _recording.Duration;
            float previous = _time;
            _time += dt;

            if (_time >= duration)
            {
                FireEvents(_recording.CollectEvents(previous, duration));
                if (_loop && duration > 0f)
                {
                    _time -= duration * Mathf.Floor(_time / duration);
                    _cursor = 0;
                    FireEvents(_recording.CollectEvents(-1f, _time));
                }
                else
                {
                    _time = duration;
                    ApplyPose(_time);
                    // Holding the last pose: stand still so the run cycle stops.
                    HorizontalSpeed = 0f;
                    IsDashing = false;
                    IsPlaying = false;
                    IsFinished = true;
                    PlaybackFinished?.Invoke();
                    return;
                }
            }
            else
            {
                FireEvents(_recording.CollectEvents(previous, _time));
            }

            ApplyPose(_time);
        }

        private void ApplyPose(float time)
        {
            _recording.Evaluate(time, ref _cursor, out Vector3 position, out Quaternion rotation,
                                out float speed, out EchoFrameFlags state);
            transform.SetPositionAndRotation(position, rotation);
            HorizontalSpeed = speed;
            IsGrounded = (state & EchoFrameFlags.Grounded) != 0;
            IsDashing = (state & EchoFrameFlags.Dashing) != 0;
        }

        private void FireEvents(EchoFrameFlags events)
        {
            if ((events & EchoFrameFlags.Jumped) != 0) Jumped?.Invoke(false);
            if ((events & EchoFrameFlags.AirJumped) != 0) Jumped?.Invoke(true);
        }
    }
}
