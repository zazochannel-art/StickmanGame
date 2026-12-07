using System;
using EchoRun.Echo;
using EchoRun.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EchoRun.Levels
{
    /// <summary>
    /// Per-level flow: tracks play time, completes the level when the player reaches a
    /// <see cref="LevelGoal"/> (freezing player and Echo controls), and restarts the level by
    /// reloading the scene. Menus, results screen and saving (Milestone 4) listen to
    /// <see cref="LevelCompleted"/> and call <see cref="RestartLevel"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelController : MonoBehaviour
    {
        [Tooltip("Stable id used for saving progress, e.g. 'L01_Tutorial'.")]
        [SerializeField] private string levelId = "L01_Tutorial";

        [SerializeField] private PlayerInputReader playerInput;
        [Tooltip("Optional. Disabled when the level is completed so no new Echo can be recorded.")]
        [SerializeField] private EchoManager echoManager;
        [Tooltip("Button action that restarts the level, e.g. EchoRunControls > Player/Restart.")]
        [SerializeField] private InputActionReference restartAction;

        /// <summary>Raised once when the level is completed. Argument: completion time in seconds.</summary>
        public event Action<float> LevelCompleted;

        public string LevelId => levelId;
        public bool IsCompleted { get; private set; }
        /// <summary>Seconds since the level started (stops counting on completion).</summary>
        public float ElapsedTime { get; private set; }

        private void OnEnable()
        {
            if (restartAction != null && restartAction.action != null)
            {
                restartAction.action.performed += OnRestartPerformed;
                restartAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (restartAction != null && restartAction.action != null)
                restartAction.action.performed -= OnRestartPerformed;
        }

        private void Update()
        {
            if (!IsCompleted) ElapsedTime += Time.deltaTime;
        }

        public void CompleteLevel()
        {
            if (IsCompleted) return;
            IsCompleted = true;

            if (playerInput != null) playerInput.InputEnabled = false;
            if (echoManager != null) echoManager.enabled = false;

            Debug.Log($"[Echo Run] Level '{levelId}' completed in {ElapsedTime:F2}s. Press R (gamepad: Select) to restart.");
            LevelCompleted?.Invoke(ElapsedTime);
        }

        public void RestartLevel()
        {
            Scene scene = gameObject.scene;
            if (scene.buildIndex >= 0)
                SceneManager.LoadScene(scene.buildIndex);
            else
                Debug.LogError($"[Echo Run] Cannot restart: scene '{scene.name}' is not in the Build Profile scene list.", this);
        }

        private void OnRestartPerformed(InputAction.CallbackContext _) => RestartLevel();
    }
}
