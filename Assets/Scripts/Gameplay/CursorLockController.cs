using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Desktop / Editor helper: locks and hides the mouse cursor when the game view is clicked so
    /// mouse movement orbits the camera, and releases it on Escape. The cursor is kept free while a
    /// menu is open (<see cref="GameUiState.MenuOpen"/>) and while on-screen touch controls are in use.
    /// Does nothing on Android/iOS.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CursorLockController : MonoBehaviour
    {
        [Tooltip("Lock the cursor as soon as Play Mode starts.")]
        [SerializeField] private bool lockOnStart = true;

        [Tooltip("Behaviours enabled only while the cursor is locked, e.g. the camera's CinemachineInputAxisController, " +
                 "so moving the mouse to the Inspector does not spin the camera.")]
        [SerializeField] private Behaviour[] enabledOnlyWhileLocked = new Behaviour[0];

        private bool _started;
        private int _uiChangeFrame = -1;

        private static bool LockAllowed => !GameUiState.MenuOpen && !GameUiState.TouchControlsActive;

        private void Start()
        {
            if (Application.isMobilePlatform) { enabled = false; return; }
            _started = true;
            SetLocked(lockOnStart && LockAllowed);
        }

        private void OnEnable() => GameUiState.Changed += OnUiStateChanged;

        private void OnDisable()
        {
            GameUiState.Changed -= OnUiStateChanged;
            if (!Application.isMobilePlatform) SetLocked(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            // Escape also toggles the pause menu; if that just changed the UI state this frame, it already decided the lock.
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && Time.frameCount != _uiChangeFrame)
                SetLocked(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && LockAllowed)
                SetLocked(true);
        }

        private void OnUiStateChanged()
        {
            if (!_started) return;
            _uiChangeFrame = Time.frameCount;
            // Free the cursor for menus; re-lock automatically when the last menu closes.
            SetLocked(LockAllowed);
        }

        private void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            for (int i = 0; i < enabledOnlyWhileLocked.Length; i++)
            {
                if (enabledOnlyWhileLocked[i] != null) enabledOnlyWhileLocked[i].enabled = locked;
            }
        }
    }
}
