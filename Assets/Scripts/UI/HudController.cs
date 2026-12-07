using EchoRun.Echo;
using EchoRun.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.UI
{
    /// <summary>
    /// In-level HUD: run timer, Echo state (with a recording progress bar), a short "Checkpoint"
    /// message, and the touch pause button. Text is updated with TMP SetText (no per-frame
    /// allocations) and only when the shown value changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudController : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private EchoManager echoManager;
        [SerializeField] private CheckpointSystem checkpoints;

        [Header("Widgets")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text echoStateText;
        [Tooltip("Image of type Filled; fill shows how much of the 5 s recording is used.")]
        [SerializeField] private Image recordFill;
        [SerializeField] private GameObject recordBar;
        [SerializeField] private TMP_Text toastText;
        [Tooltip("On-screen pause button (shown with the touch controls).")]
        [SerializeField] private Button pauseButton;
        [Tooltip("Label of the touch Echo button; switches between ECHO and STOP.")]
        [SerializeField] private TMP_Text echoButtonLabel;

        [SerializeField, Min(0.1f)] private float toastDuration = 1.8f;

        private int _shownTenths = -1;
        private int _shownRecordTenths = -1;
        private float _toastHideTime;

        private void Awake()
        {
            if (level == null) level = FindFirstObjectByType<LevelController>();
            if (echoManager == null) echoManager = FindFirstObjectByType<EchoManager>();
            if (checkpoints == null) checkpoints = FindFirstObjectByType<CheckpointSystem>();
            if (pauseButton != null) pauseButton.onClick.AddListener(OnPauseClicked);
            if (toastText != null) toastText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (echoManager != null) echoManager.StateChanged += OnEchoStateChanged;
            if (checkpoints != null) checkpoints.CheckpointReached += OnCheckpointReached;
            OnEchoStateChanged(echoManager != null ? echoManager.State : EchoState.Idle);
        }

        private void OnDisable()
        {
            if (echoManager != null) echoManager.StateChanged -= OnEchoStateChanged;
            if (checkpoints != null) checkpoints.CheckpointReached -= OnCheckpointReached;
        }

        private void Update()
        {
            if (level != null && timerText != null)
            {
                int tenths = Mathf.FloorToInt(level.ElapsedTime * 10f);
                if (tenths != _shownTenths)
                {
                    _shownTenths = tenths;
                    timerText.SetText("{0:1}", tenths / 10f);
                }
            }

            if (echoManager != null && echoManager.State == EchoState.Recording)
            {
                float max = Mathf.Max(0.01f, echoManager.MaxRecordDuration);
                float elapsed = echoManager.RecordingElapsed;
                if (recordFill != null) recordFill.fillAmount = Mathf.Clamp01(elapsed / max);
                int tenths = Mathf.FloorToInt(elapsed * 10f);
                if (echoStateText != null && tenths != _shownRecordTenths)
                {
                    _shownRecordTenths = tenths;
                    echoStateText.SetText("REC {0:1} / {1:1}s", tenths / 10f, max);
                }
            }

            // Unscaled so the message still disappears if the game is paused right after.
            if (toastText != null && toastText.gameObject.activeSelf && Time.unscaledTime >= _toastHideTime)
                toastText.gameObject.SetActive(false);
        }

        private void OnEchoStateChanged(EchoState state)
        {
            _shownRecordTenths = -1;
            if (recordBar != null) recordBar.SetActive(state == EchoState.Recording);
            if (echoButtonLabel != null) echoButtonLabel.text = state == EchoState.Recording ? "STOP" : "ECHO";
            if (echoStateText == null) return;
            switch (state)
            {
                case EchoState.Recording:
                    echoStateText.text = "REC";
                    echoStateText.color = new Color(1f, 0.35f, 0.3f);
                    break;
                case EchoState.Active:
                    echoStateText.text = "Echo active";
                    echoStateText.color = new Color(0.45f, 0.75f, 1f);
                    break;
                default:
                    echoStateText.text = "Echo ready";
                    echoStateText.color = Color.white;
                    break;
            }
        }

        private void OnCheckpointReached(Checkpoint _)
        {
            if (toastText == null) return;
            toastText.text = "Checkpoint";
            toastText.gameObject.SetActive(true);
            _toastHideTime = Time.unscaledTime + toastDuration;
        }

        private void OnPauseClicked()
        {
            if (level != null && !level.IsCompleted) level.SetPaused(true);
        }
    }
}
