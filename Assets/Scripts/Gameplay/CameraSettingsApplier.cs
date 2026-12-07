using EchoRun.SaveSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Applies the camera sensitivity and invert-Y settings to the follow camera's
    /// CinemachineInputAxisController (mouse and gamepad). The gains set up in the Inspector are
    /// treated as the 1x values and multiplied, so they are never lost.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraSettingsApplier : MonoBehaviour
    {
        [Tooltip("The follow camera's input controller. If empty, it is searched on this GameObject.")]
        [SerializeField] private CinemachineInputAxisController axisController;

        [Tooltip("Name of the vertical (pitch) axis controller; its sign flips when Invert Camera Y is on.")]
        [SerializeField] private string verticalAxisName = "Look Orbit Y";

        private float[] _baseGains;

        private void Awake()
        {
            if (axisController == null) axisController = GetComponent<CinemachineInputAxisController>();
            if (axisController == null)
            {
                Debug.LogWarning($"{nameof(CameraSettingsApplier)} on '{name}': no CinemachineInputAxisController assigned.", this);
                enabled = false;
                return;
            }

            var controllers = axisController.Controllers;
            _baseGains = new float[controllers.Count];
            for (int i = 0; i < controllers.Count; i++)
                _baseGains[i] = controllers[i] != null && controllers[i].Input != null ? controllers[i].Input.Gain : 1f;
        }

        private void OnEnable()
        {
            SaveService.SettingsChanged += Apply;
            Apply(SaveService.Settings);
        }

        private void OnDisable() => SaveService.SettingsChanged -= Apply;

        private void Apply(GameSettingsData settings)
        {
            if (axisController == null || _baseGains == null) return;
            var controllers = axisController.Controllers;
            int count = Mathf.Min(controllers.Count, _baseGains.Length);
            for (int i = 0; i < count; i++)
            {
                var c = controllers[i];
                if (c == null || c.Input == null) continue;
                float gain = _baseGains[i] * settings.cameraSensitivity;
                if (settings.invertCameraY && c.Name == verticalAxisName) gain = -gain;
                c.Input.Gain = gain;
            }
        }
    }
}
