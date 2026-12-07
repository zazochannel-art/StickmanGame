using EchoRun.SaveSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Rotates the orbit camera from touch drags. The on-screen look area (UI) calls
    /// <see cref="AddDragDelta"/> with the finger movement in pixels. Movement is measured relative
    /// to screen height, so the same swipe turns the camera the same amount on every phone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TouchCameraLook : MonoBehaviour
    {
        [Tooltip("The follow camera's orbit component. If empty, it is searched on this GameObject.")]
        [SerializeField] private CinemachineOrbitalFollow orbit;

        [Tooltip("Degrees of yaw for a horizontal swipe as long as the screen is tall (sensitivity 1).")]
        [SerializeField, Min(1f)] private float yawDegreesPerScreenHeight = 220f;

        [Tooltip("Degrees of pitch for a vertical swipe as long as the screen is tall (sensitivity 1).")]
        [SerializeField, Min(1f)] private float pitchDegreesPerScreenHeight = 140f;

        private void Awake()
        {
            if (orbit == null) orbit = GetComponent<CinemachineOrbitalFollow>();
            if (orbit == null)
            {
                Debug.LogWarning($"{nameof(TouchCameraLook)} on '{name}': no CinemachineOrbitalFollow assigned.", this);
                enabled = false;
            }
        }

        /// <summary>Applies a finger movement in screen pixels. Ignored while paused or disabled.</summary>
        public void AddDragDelta(Vector2 pixels)
        {
            if (!isActiveAndEnabled || GamePause.IsPaused) return;
            float screenHeight = Mathf.Max(1, Screen.height);
            GameSettingsData settings = SaveService.Settings;
            float scale = settings.cameraSensitivity / screenHeight;

            // Dragging right turns the view right; dragging up looks up (unless inverted).
            InputAxis yaw = orbit.HorizontalAxis;
            yaw.Value = yaw.ClampValue(yaw.Value + pixels.x * yawDegreesPerScreenHeight * scale);
            orbit.HorizontalAxis = yaw;

            float pitchSign = settings.invertCameraY ? 1f : -1f;
            InputAxis pitch = orbit.VerticalAxis;
            pitch.Value = pitch.ClampValue(pitch.Value + pitchSign * pixels.y * pitchDegreesPerScreenHeight * scale);
            orbit.VerticalAxis = pitch;
        }
    }
}
