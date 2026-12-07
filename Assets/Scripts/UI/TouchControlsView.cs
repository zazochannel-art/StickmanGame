using EchoRun.Gameplay;
using EchoRun.SaveSystem;
using UnityEngine;

namespace EchoRun.UI
{
    /// <summary>
    /// Shows or hides the on-screen controls root. The joystick and buttons under it are Input
    /// System OnScreenStick / OnScreenButton components that act as a virtual gamepad, so they drive
    /// the same Move / Jump / Dash / Echo actions as a real gamepad and no gameplay code changes.
    /// Hidden while a menu is open so a finger on the menu cannot also press Jump.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchControlsView : MonoBehaviour
    {
        [Tooltip("Parent of the joystick, buttons and look area. Enabled only when touch controls are in use.")]
        [SerializeField] private GameObject controlsRoot;

        private bool _wanted;

        /// <summary>True if the current settings and platform call for touch controls.</summary>
        public static bool ShouldUseTouch(TouchControlsMode mode)
        {
            return mode switch
            {
                TouchControlsMode.AlwaysOn => true,
                TouchControlsMode.AlwaysOff => false,
                _ => Application.isMobilePlatform,
            };
        }

        private void OnEnable()
        {
            SaveService.SettingsChanged += OnSettingsChanged;
            GameUiState.Changed += Refresh;
            OnSettingsChanged(SaveService.Settings);
        }

        private void OnDisable()
        {
            SaveService.SettingsChanged -= OnSettingsChanged;
            GameUiState.Changed -= Refresh;
            GameUiState.SetTouchControlsActive(false);
        }

        private void OnSettingsChanged(GameSettingsData settings)
        {
            _wanted = ShouldUseTouch(settings.touchControls);
            // Report "touch in use" even while a menu hides the buttons, so the cursor stays free.
            GameUiState.SetTouchControlsActive(_wanted);
            Refresh();
        }

        private void Refresh()
        {
            if (controlsRoot == null) return;
            bool visible = _wanted && !GameUiState.MenuOpen;
            if (controlsRoot.activeSelf != visible) controlsRoot.SetActive(visible);
        }
    }
}
