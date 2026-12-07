using System;
using EchoRun.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoRun.Echo
{
    public enum EchoState
    {
        /// <summary>No recording and no clone.</summary>
        Idle,
        /// <summary>The player's movement is being recorded.</summary>
        Recording,
        /// <summary>The clone exists and is replaying (or holding its last pose).</summary>
        Active,
    }

    /// <summary>
    /// Runs the Echo loop: Echo button starts recording -> Echo button again (or the time limit)
    /// stops it -> the player returns to where the recording started -> the clone replays the
    /// recording. Only one clone exists; it is created once and reused (pool of one).
    /// Delete button removes the clone or cancels a recording. Pressing Echo while a clone exists
    /// deletes it and starts a new recording.
    /// UI and touch buttons (Milestone 4) call <see cref="PressEcho"/> / <see cref="DeleteEcho"/> or
    /// trigger the same Input System actions.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EchoManager : MonoBehaviour
    {
        [Tooltip("Echo tuning asset. Required.")]
        [SerializeField] private EchoSettings settings;

        [Tooltip("Recorder on the player. Required.")]
        [SerializeField] private EchoRecorder recorder;

        [Tooltip("Echo clone prefab (EchoPlayback + stickman visual with the transparent blue material). Required.")]
        [SerializeField] private EchoPlayback echoPrefab;

        [Tooltip("Optional marker shown at the recording start point while recording.")]
        [SerializeField] private GameObject recordStartMarker;

        [Tooltip("Button action that starts/stops recording, e.g. EchoRunControls > Player/Echo.")]
        [SerializeField] private InputActionReference echoAction;

        [Tooltip("Button action that deletes the clone or cancels recording, e.g. EchoRunControls > Player/DeleteEcho.")]
        [SerializeField] private InputActionReference deleteEchoAction;

        /// <summary>Raised whenever <see cref="State"/> changes.</summary>
        public event Action<EchoState> StateChanged;

        public EchoState State { get; private set; } = EchoState.Idle;
        /// <summary>Seconds recorded so far while recording (for a UI timer).</summary>
        public float RecordingElapsed => recorder != null ? recorder.Elapsed : 0f;
        public float MaxRecordDuration => settings != null ? settings.maxRecordDuration : 0f;
        /// <summary>The clone, or null if it was never created. Check <see cref="State"/> for whether it is in use.</summary>
        public EchoPlayback ActiveEcho => State == EchoState.Active ? _echo : null;

        private EchoPlayback _echo;
        private PlayerMotor _playerMotor;
        private bool _configured;

        private void Awake()
        {
            _configured = Validate();
            if (!_configured) return;

            _playerMotor = recorder.GetComponent<PlayerMotor>();
            if (recordStartMarker != null) recordStartMarker.SetActive(false);
            CreateEchoInstance();
        }

        private void OnEnable()
        {
            if (!_configured) return;
            recorder.ReachedMaxDuration += OnReachedMaxDuration;
            if (echoAction != null && echoAction.action != null)
            {
                echoAction.action.performed += OnEchoPerformed;
                echoAction.action.Enable();
            }
            if (deleteEchoAction != null && deleteEchoAction.action != null)
            {
                deleteEchoAction.action.performed += OnDeletePerformed;
                deleteEchoAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (!_configured) return;
            recorder.ReachedMaxDuration -= OnReachedMaxDuration;
            if (echoAction != null && echoAction.action != null) echoAction.action.performed -= OnEchoPerformed;
            if (deleteEchoAction != null && deleteEchoAction.action != null) deleteEchoAction.action.performed -= OnDeletePerformed;
        }

        /// <summary>Echo button: start recording, or stop it and release the clone.</summary>
        public void PressEcho()
        {
            if (!_configured) return;
            if (State == EchoState.Recording) FinishRecording();
            else StartRecording();
        }

        /// <summary>Deletes the clone, or cancels the recording in progress.</summary>
        public void DeleteEcho()
        {
            if (!_configured) return;
            if (State == EchoState.Recording) recorder.CancelRecording();
            if (_echo != null)
            {
                _echo.Stop();
                _echo.gameObject.SetActive(false);
            }
            ShowMarker(false);
            SetState(EchoState.Idle);
        }

        private void StartRecording()
        {
            // Only one clone at a time: recording a new Echo removes the old one.
            DeleteEcho();
            if (!recorder.BeginRecording()) return;

            if (recordStartMarker != null)
            {
                recordStartMarker.transform.SetPositionAndRotation(recorder.StartPosition, recorder.StartRotation);
                ShowMarker(true);
            }
            SetState(EchoState.Recording);
        }

        private void FinishRecording()
        {
            recorder.EndRecording();
            ShowMarker(false);

            EchoRecording recording = recorder.Recording;
            if (recording.Duration < settings.minRecordDuration)
            {
                recorder.CancelRecording();
                SetState(EchoState.Idle);
                return;
            }

            if (settings.returnPlayerToRecordStart && _playerMotor != null)
                _playerMotor.Teleport(recorder.StartPosition, recorder.StartRotation);

            _echo.gameObject.SetActive(true);
            _echo.Play(recording, settings.loopPlayback, settings.playbackStartDelay);
            SetState(EchoState.Active);
        }

        private void OnReachedMaxDuration()
        {
            if (State == EchoState.Recording) FinishRecording();
        }

        private void OnEchoPerformed(InputAction.CallbackContext _) => PressEcho();
        private void OnDeletePerformed(InputAction.CallbackContext _) => DeleteEcho();

        private void CreateEchoInstance()
        {
            _echo = Instantiate(echoPrefab);
            _echo.name = "Echo";
            _echo.EnsureCapacity(settings.FrameCapacity); // allocate the playback buffer now, not mid-game
            _echo.gameObject.SetActive(false);
        }

        private void ShowMarker(bool visible)
        {
            if (recordStartMarker != null) recordStartMarker.SetActive(visible);
        }

        private void SetState(EchoState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }

        private bool Validate()
        {
            bool ok = true;
            if (settings == null) { Debug.LogError($"{nameof(EchoManager)}: assign {nameof(EchoSettings)}.", this); ok = false; }
            if (recorder == null) { Debug.LogError($"{nameof(EchoManager)}: assign the player's {nameof(EchoRecorder)}.", this); ok = false; }
            if (echoPrefab == null) { Debug.LogError($"{nameof(EchoManager)}: assign the Echo prefab.", this); ok = false; }
            if (echoAction == null || deleteEchoAction == null)
                Debug.LogWarning($"{nameof(EchoManager)}: Echo input actions are not assigned; only code/UI can control the Echo.", this);
            if (!ok) enabled = false;
            return ok;
        }
    }
}
