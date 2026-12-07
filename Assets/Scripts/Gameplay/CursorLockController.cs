using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Desktop / Editor testing helper: locks and hides the mouse cursor when the game view is
    /// clicked so mouse movement orbits the camera, and releases it on Escape.
    /// Does nothing on Android/iOS, where the camera will be driven by touch (Milestone 4).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CursorLockController : MonoBehaviour
    {
        [Tooltip("Lock the cursor as soon as Play Mode starts.")]
        [SerializeField] private bool lockOnStart = true;

        [Tooltip("Behaviours enabled only while the cursor is locked, e.g. the camera's CinemachineInputAxisController, " +
                 "so moving the mouse to the Inspector does not spin the camera.")]
        [SerializeField] private Behaviour[] enabledOnlyWhileLocked = new Behaviour[0];

        private void Start()
        {
            if (Application.isMobilePlatform) { enabled = false; return; }
            SetLocked(lockOnStart);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetLocked(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                SetLocked(true);
        }

        private void OnDisable()
        {
            if (!Application.isMobilePlatform) SetLocked(false);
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
