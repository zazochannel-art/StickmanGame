using System;
using EchoRun.Echo;
using EchoRun.Gameplay;
using EchoRun.Player;
using EchoRun.SaveSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoRun.Levels
{
    /// <summary>
    /// Per-level flow: tracks play time, pauses and resumes, completes the level when the player
    /// reaches a <see cref="LevelGoal"/> (freezing player and Echo controls and saving the result),
    /// and restarts the level. UI (HUD, pause menu, results screen) only calls the public methods
    /// and listens to the events here; it holds no game rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelController : MonoBehaviour
    {
        [Tooltip("Stable id used for saving progress, e.g. 'L01_Tutorial'. Must match the Level Catalog entry.")]
        [SerializeField] private string levelId = "L01_Tutorial";

        [SerializeField] private PlayerInputReader playerInput;
        [Tooltip("Optional. Disabled while paused and after completion so no Echo can be recorded.")]
        [SerializeField] private EchoManager echoManager;
        [Tooltip("Optional. Used to clear the saved checkpoint on a full restart.")]
        [SerializeField] private CheckpointSystem checkpoints;
        [Tooltip("Button action that restarts from the last checkpoint, e.g. EchoRunControls > Player/Restart.")]
        [SerializeField] private InputActionReference restartAction;
        [Tooltip("Button action that toggles the pause menu, e.g. EchoRunControls > Player/Pause.")]
        [SerializeField] private InputActionReference pauseAction;

        /// <summary>Raised once when the level is completed. Argument: completion time in seconds.</summary>
        public event Action<float> LevelCompleted;

        /// <summary>Raised when an online co-op restart puts everyone back at the start without reloading the scene.</summary>
        public event Action RunReset;

        public string LevelId => levelId;
        public bool IsCompleted { get; private set; }
        public bool IsPaused => GamePause.IsPaused;
        /// <summary>Seconds since the level started (stops counting on completion and while paused).</summary>
        public float ElapsedTime { get; private set; }
        /// <summary>Saved result of the completed run. Valid once <see cref="IsCompleted"/> is true.</summary>
        public CompletionResult LastResult { get; private set; }
        /// <summary>The local player's input reader (also used by co-op code to find the local player).</summary>
        public PlayerInputReader PlayerInput => playerInput;
        public EchoManager EchoManager => echoManager;

        private void Awake()
        {
            // Entering a level never starts paused, even if the previous scene was left paused.
            GamePause.ResetForSceneLoad();
            if (!string.IsNullOrEmpty(levelId) && SaveService.Data.lastPlayedLevelId != levelId)
            {
                SaveService.Data.lastPlayedLevelId = levelId;
                SaveService.MarkDirty();
            }
        }

        private void OnEnable()
        {
            if (IsUsable(restartAction))
            {
                restartAction.action.performed += OnRestartPerformed;
                restartAction.action.Enable();
            }
            if (IsUsable(pauseAction))
            {
                pauseAction.action.performed += OnPausePerformed;
                pauseAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (IsUsable(restartAction)) restartAction.action.performed -= OnRestartPerformed;
            if (IsUsable(pauseAction)) pauseAction.action.performed -= OnPausePerformed;
        }

        private void OnDestroy()
        {
            // Never leave time frozen when this level is unloaded.
            if (GamePause.IsPaused) GamePause.SetPaused(false);
        }

        private void Update()
        {
            // Time.deltaTime is 0 while paused, so the timer stops by itself.
            if (!IsCompleted) ElapsedTime += Time.deltaTime;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Android/iOS: the app went to the background (home button, phone call). Show the pause menu.
            if (pauseStatus && !IsCompleted) SetPaused(true);
        }

        /// <summary>Continues the timer from a saved value (used when starting at a checkpoint).</summary>
        public void RestoreElapsedTime(float seconds)
        {
            if (!IsCompleted && seconds > ElapsedTime) ElapsedTime = seconds;
        }

        public void SetPaused(bool paused)
        {
            if (paused && IsCompleted) return;
            GamePause.SetPaused(paused);
            bool controls = !paused && !IsCompleted;
            if (playerInput != null) playerInput.InputEnabled = controls;
            if (echoManager != null) echoManager.enabled = controls;
        }

        public void TogglePause() => SetPaused(!GamePause.IsPaused);

        /// <summary>
        /// The local player reached the goal. Offline this completes the level; online the host is
        /// told and completes it for everyone (<see cref="CompleteFromNetwork"/>).
        /// </summary>
        public void CompleteLevel()
        {
            if (IsCompleted) return;
            if (NetworkSessionBridge.IsOnline)
            {
                NetworkSessionBridge.Current.ReportGoalReached(ElapsedTime);
                return;
            }

            FinishRun();
            LastResult = SaveService.Data.RecordCompletion(levelId, ElapsedTime);
            SaveService.MarkDirty();
            SaveService.Save();
            Debug.Log($"[Echo Run] Level '{levelId}' completed in {ElapsedTime:F2}s (best {LastResult.BestTime:F2}s{(LastResult.IsNewBest ? ", new record" : "")}).");
            LevelCompleted?.Invoke(ElapsedTime);
        }

        /// <summary>
        /// Online co-op: the host announced that a player reached the goal. Co-op runs are not
        /// saved as single-player records, so the result has no best time.
        /// </summary>
        public void CompleteFromNetwork(float teamTime)
        {
            if (IsCompleted) return;
            ElapsedTime = Mathf.Max(0f, teamTime);
            FinishRun();
            LastResult = new CompletionResult(ElapsedTime, -1f, false, false);
            Debug.Log($"[Echo Run] Co-op level '{levelId}' completed in {ElapsedTime:F2}s.");
            LevelCompleted?.Invoke(ElapsedTime);
        }

        /// <summary>
        /// Online co-op restart: deletes the Echo, clears checkpoints and moves the local player to
        /// its start position without reloading the scene (reloading would disconnect the session).
        /// </summary>
        public void ResetRun(Vector3 spawnPosition, Quaternion spawnRotation)
        {
            if (GamePause.IsPaused) SetPaused(false);
            if (echoManager != null)
            {
                echoManager.enabled = true;
                echoManager.DeleteEcho();
            }
            if (checkpoints != null) checkpoints.ResetProgress();
            if (playerInput != null)
            {
                var fall = playerInput.GetComponent<PlayerFallRecovery>();
                if (fall != null)
                {
                    fall.SetRespawnPoint(spawnPosition, spawnRotation);
                    fall.Respawn();
                }
                playerInput.InputEnabled = true;
            }
            IsCompleted = false;
            ElapsedTime = 0f;
            RunReset?.Invoke();
        }

        private void FinishRun()
        {
            IsCompleted = true;
            if (playerInput != null) playerInput.InputEnabled = false;
            if (echoManager != null) echoManager.enabled = false;
        }

        /// <summary>
        /// Reloads the level; the player starts at the last checkpoint, if one was reached.
        /// Online only the local player is moved back to its last checkpoint (or start).
        /// </summary>
        public void RestartFromCheckpoint()
        {
            if (NetworkSessionBridge.IsOnline)
            {
                if (GamePause.IsPaused) SetPaused(false);
                var fall = playerInput != null ? playerInput.GetComponent<PlayerFallRecovery>() : null;
                if (fall != null) fall.Respawn();
                return;
            }
            SceneLoader.ReloadCurrent();
        }

        /// <summary>Reloads the level from the very start, forgetting the checkpoint. Online: restarts it for everyone.</summary>
        public void RestartLevel()
        {
            if (NetworkSessionBridge.IsOnline)
            {
                NetworkSessionBridge.Current.RequestRestartForEveryone();
                return;
            }
            if (checkpoints != null) checkpoints.ClearSavedCheckpoint();
            else if (SaveService.Data.ClearCheckpoint(levelId)) SaveService.MarkDirty();
            SceneLoader.ReloadCurrent();
        }

        private void OnRestartPerformed(InputAction.CallbackContext _)
        {
            if (!GamePause.IsPaused) RestartFromCheckpoint();
        }

        private void OnPausePerformed(InputAction.CallbackContext _)
        {
            if (!IsCompleted) TogglePause();
        }

        private static bool IsUsable(InputActionReference reference) => reference != null && reference.action != null;
    }
}
