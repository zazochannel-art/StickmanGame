using EchoRun.Echo;
using EchoRun.Levels;
using EchoRun.Player;
using UnityEngine;

namespace EchoRun.Gameplay.Feedback
{
    /// <summary>
    /// Turns gameplay events into sounds and particles. Gameplay code only raises events and never
    /// knows about audio or effects; this is the only place that connects the two.
    /// One per level. Missing references are looked up once at start.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FeedbackHooks : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private EchoManager echoManager;
        [SerializeField] private LevelController level;
        [SerializeField] private CheckpointSystem checkpoints;
        [SerializeField] private PressurePlate[] plates = new PressurePlate[0];

        [Header("Colours")]
        [SerializeField] private Color dustColor = new Color(0.75f, 0.75f, 0.72f);
        [SerializeField] private Color echoColor = new Color(0.3f, 0.65f, 1f);
        [SerializeField] private Color plateColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color checkpointColor = new Color(0.2f, 0.9f, 1f);

        [Tooltip("Landings slower than this (m/s) make no sound.")]
        [SerializeField, Min(0f)] private float minLandingSpeed = 3f;

        private EchoState _lastEchoState;
        // One handler per plate so we know which plate changed without allocating closures later.
        private System.Action<bool>[] _plateHandlers;

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerMotor>();
            if (echoManager == null) echoManager = FindFirstObjectByType<EchoManager>();
            if (level == null) level = FindFirstObjectByType<LevelController>();
            if (checkpoints == null) checkpoints = FindFirstObjectByType<CheckpointSystem>();
        }

        private void OnEnable()
        {
            if (player != null)
            {
                player.Jumped += OnJumped;
                player.Dashed += OnDashed;
                player.Landed += OnLanded;
            }
            if (echoManager != null)
            {
                _lastEchoState = echoManager.State;
                echoManager.StateChanged += OnEchoStateChanged;
            }
            if (checkpoints != null) checkpoints.CheckpointReached += OnCheckpoint;
            if (level != null) level.LevelCompleted += OnLevelCompleted;

            if (_plateHandlers == null || _plateHandlers.Length != plates.Length)
            {
                _plateHandlers = new System.Action<bool>[plates.Length];
                for (int i = 0; i < plates.Length; i++)
                {
                    PressurePlate plate = plates[i];
                    _plateHandlers[i] = pressed => OnPlateChanged(plate, pressed);
                }
            }
            for (int i = 0; i < plates.Length; i++)
            {
                if (plates[i] != null) plates[i].StateChanged += _plateHandlers[i];
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.Jumped -= OnJumped;
                player.Dashed -= OnDashed;
                player.Landed -= OnLanded;
            }
            if (echoManager != null) echoManager.StateChanged -= OnEchoStateChanged;
            if (checkpoints != null) checkpoints.CheckpointReached -= OnCheckpoint;
            if (level != null) level.LevelCompleted -= OnLevelCompleted;
            for (int i = 0; i < plates.Length && _plateHandlers != null; i++)
            {
                if (plates[i] != null) plates[i].StateChanged -= _plateHandlers[i];
            }
        }

        private Vector3 Feet => player != null ? player.transform.position : transform.position;

        private void OnJumped(bool airJump)
        {
            if (airJump)
            {
                AudioService.Play(SfxId.DoubleJump);
                VfxPlayer.Emit(VfxKind.Sparkle, Feet, Color.white, 6);
            }
            else
            {
                AudioService.Play(SfxId.Jump);
                VfxPlayer.Emit(VfxKind.Dust, Feet, dustColor, 6);
            }
        }

        private void OnDashed()
        {
            AudioService.Play(SfxId.Dash);
            VfxPlayer.Emit(VfxKind.Dust, Feet + Vector3.up * 0.5f, dustColor, 10);
        }

        private void OnLanded(float impactSpeed)
        {
            if (impactSpeed < minLandingSpeed) return;
            float strength = Mathf.Clamp01(impactSpeed / 15f);
            AudioService.Play(SfxId.Land, 0.4f + 0.6f * strength);
            VfxPlayer.Emit(VfxKind.Dust, Feet, dustColor, 4 + Mathf.RoundToInt(10f * strength));
        }

        private void OnEchoStateChanged(EchoState state)
        {
            EchoState previous = _lastEchoState;
            _lastEchoState = state;
            switch (state)
            {
                case EchoState.Recording:
                    AudioService.Play(SfxId.EchoRecordStart);
                    break;
                case EchoState.Active:
                    AudioService.Play(SfxId.EchoRelease);
                    EchoPlayback echo = echoManager.ActiveEcho;
                    if (echo != null) VfxPlayer.Emit(VfxKind.Sparkle, echo.transform.position + Vector3.up, echoColor, 16);
                    break;
                case EchoState.Idle:
                    if (previous != EchoState.Idle) AudioService.Play(SfxId.EchoDelete);
                    break;
            }
        }

        private void OnPlateChanged(PressurePlate plate, bool pressed)
        {
            AudioService.Play(pressed ? SfxId.PlatePress : SfxId.PlateRelease);
            if (pressed && plate != null) VfxPlayer.Emit(VfxKind.Sparkle, plate.transform.position + Vector3.up * 0.2f, plateColor, 10);
        }

        private void OnCheckpoint(Checkpoint checkpoint)
        {
            AudioService.Play(SfxId.Checkpoint);
            Vector3 at = checkpoint != null ? checkpoint.transform.position : Feet;
            VfxPlayer.Emit(VfxKind.Sparkle, at + Vector3.up * 1.5f, checkpointColor, 20);
        }

        private void OnLevelCompleted(float time)
        {
            AudioService.Play(SfxId.LevelComplete);
            VfxPlayer.Emit(VfxKind.Confetti, Feet + Vector3.up * 2f, Color.white, 60);
        }
    }
}
