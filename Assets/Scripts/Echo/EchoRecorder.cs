using System;
using EchoRun.Player;
using UnityEngine;

namespace EchoRun.Echo
{
    /// <summary>
    /// Samples the player's position, rotation and movement state into an <see cref="EchoRecording"/>
    /// at a fixed rate. Sampling happens in LateUpdate, after <see cref="PlayerMotor"/> has moved the
    /// player for the frame. Stops by itself at <see cref="EchoSettings.maxRecordDuration"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    [DisallowMultipleComponent]
    public sealed class EchoRecorder : MonoBehaviour
    {
        [Tooltip("Echo tuning asset. Required.")]
        [SerializeField] private EchoSettings settings;

        /// <summary>Raised when the recording reached the maximum duration and stopped by itself.</summary>
        public event Action ReachedMaxDuration;

        public bool IsRecording { get; private set; }
        /// <summary>Seconds recorded so far (or the length of the last recording).</summary>
        public float Elapsed { get; private set; }
        public float MaxDuration => settings != null ? settings.maxRecordDuration : 0f;
        public Vector3 StartPosition { get; private set; }
        public Quaternion StartRotation { get; private set; }
        /// <summary>The buffer being written. Copy it before starting another recording if you need to keep it.</summary>
        public EchoRecording Recording => _recording;
        public EchoSettings Settings => settings;

        private PlayerMotor _motor;
        private EchoRecording _recording;
        private float _nextSampleTime;
        private EchoFrameFlags _pendingEvents;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            if (settings == null)
                Debug.LogError($"{nameof(EchoRecorder)} on '{name}' has no {nameof(EchoSettings)} assigned. Recording is disabled.", this);
            else
                _recording = new EchoRecording(settings.FrameCapacity);
        }

        private void OnEnable() => _motor.Jumped += OnPlayerJumped;
        private void OnDisable()
        {
            _motor.Jumped -= OnPlayerJumped;
            CancelRecording();
        }

        /// <summary>Starts a new recording from the player's current pose. Returns false if settings are missing.</summary>
        public bool BeginRecording()
        {
            if (_recording == null) return false;

            _recording.Clear();
            _recording.ReferenceRunSpeed = _motor.RunSpeed;
            _pendingEvents = EchoFrameFlags.None;
            Elapsed = 0f;
            _nextSampleTime = settings.SampleInterval;
            StartPosition = transform.position;
            StartRotation = transform.rotation;
            IsRecording = true;
            Sample();
            return true;
        }

        /// <summary>Stops recording and stores a final sample at the current time.</summary>
        public void EndRecording()
        {
            if (!IsRecording) return;
            Sample();
            IsRecording = false;
        }

        /// <summary>Stops recording and discards it.</summary>
        public void CancelRecording()
        {
            IsRecording = false;
            _recording?.Clear();
        }

        private void LateUpdate()
        {
            if (!IsRecording) return;

            Elapsed += Time.deltaTime;
            if (Elapsed >= settings.maxRecordDuration)
            {
                Elapsed = settings.maxRecordDuration;
                EndRecording();
                ReachedMaxDuration?.Invoke();
                return;
            }

            if (Elapsed >= _nextSampleTime)
            {
                Sample();
                // Skip ahead if the frame was long (hitch) instead of recording several identical samples.
                while (_nextSampleTime <= Elapsed) _nextSampleTime += settings.SampleInterval;
            }
        }

        private void OnPlayerJumped(bool isAirJump)
        {
            if (IsRecording) _pendingEvents |= isAirJump ? EchoFrameFlags.AirJumped : EchoFrameFlags.Jumped;
        }

        private void Sample()
        {
            EchoFrameFlags flags = _pendingEvents;
            if (_motor.IsGrounded) flags |= EchoFrameFlags.Grounded;
            if (_motor.IsDashing) flags |= EchoFrameFlags.Dashing;

            var frame = new EchoFrame
            {
                Time = Elapsed,
                Position = transform.position,
                Rotation = transform.rotation,
                HorizontalSpeed = _motor.HorizontalSpeed,
                Flags = flags,
            };

            if (_recording.TryAdd(frame))
                _pendingEvents = EchoFrameFlags.None;
            else if (IsRecording)
            {
                // Buffer full: cannot happen with FrameCapacity sized from the settings, but stop safely if it does.
                Debug.LogWarning($"{nameof(EchoRecorder)}: recording buffer full at {Elapsed:F2}s, stopping.", this);
                IsRecording = false;
                ReachedMaxDuration?.Invoke();
            }
        }
    }
}
