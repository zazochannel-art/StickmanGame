using System;
using EchoRun.Gameplay;
using EchoRun.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.UI
{
    /// <summary>
    /// Options screen shared by the main menu and the pause menu. Every change is applied at once
    /// through <see cref="SaveService.NotifySettingsChanged"/>; the file is written when the panel closes.
    /// Toggle-like options are buttons that cycle through values, which work well with touch.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValue;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValue;
        [SerializeField] private Button invertYButton;
        [SerializeField] private TMP_Text invertYLabel;
        [SerializeField] private Button touchControlsButton;
        [SerializeField] private TMP_Text touchControlsLabel;
        [SerializeField] private Button frameRateButton;
        [SerializeField] private TMP_Text frameRateLabel;
        [SerializeField] private Button backButton;

        private Action _onClosed;
        private bool _refreshing;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = GameSettingsData.MinSensitivity;
                sensitivitySlider.maxValue = GameSettingsData.MaxSensitivity;
                sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            }
            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }
            if (invertYButton != null) invertYButton.onClick.AddListener(OnInvertYClicked);
            if (touchControlsButton != null) touchControlsButton.onClick.AddListener(OnTouchControlsClicked);
            if (frameRateButton != null) frameRateButton.onClick.AddListener(OnFrameRateClicked);
            if (backButton != null) backButton.onClick.AddListener(Close);
        }

        /// <summary>Shows the panel. <paramref name="onClosed"/> runs after Back is pressed.</summary>
        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            _isOpen = true;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            gameObject.SetActive(false);
            SaveService.Save();
            Action callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        private void Refresh()
        {
            _refreshing = true;
            GameSettingsData s = SaveService.Settings;
            if (sensitivitySlider != null) sensitivitySlider.value = s.cameraSensitivity;
            if (volumeSlider != null) volumeSlider.value = s.masterVolume;
            _refreshing = false;
            UpdateLabels(s);
        }

        private void UpdateLabels(GameSettingsData s)
        {
            if (sensitivityValue != null) sensitivityValue.SetText("{0:1}x", s.cameraSensitivity);
            if (volumeValue != null) volumeValue.SetText("{0}%", Mathf.RoundToInt(s.masterVolume * 100f));
            if (invertYLabel != null) invertYLabel.text = s.invertCameraY ? "Invert camera Y: ON" : "Invert camera Y: OFF";
            if (touchControlsLabel != null)
            {
                touchControlsLabel.text = s.touchControls switch
                {
                    TouchControlsMode.AlwaysOn => "Touch controls: ON",
                    TouchControlsMode.AlwaysOff => "Touch controls: OFF",
                    _ => "Touch controls: AUTO",
                };
            }
            if (frameRateLabel != null) frameRateLabel.text = s.targetFrameRate >= 60 ? "Frame rate: 60 FPS" : "Frame rate: 30 FPS (battery saver)";
        }

        private void OnSensitivityChanged(float value)
        {
            if (_refreshing) return;
            SaveService.Settings.cameraSensitivity = value;
            Commit();
        }

        private void OnVolumeChanged(float value)
        {
            if (_refreshing) return;
            SaveService.Settings.masterVolume = value;
            Commit();
        }

        private void OnInvertYClicked()
        {
            SaveService.Settings.invertCameraY = !SaveService.Settings.invertCameraY;
            Commit();
        }

        private void OnTouchControlsClicked()
        {
            GameSettingsData s = SaveService.Settings;
            s.touchControls = s.touchControls switch
            {
                TouchControlsMode.Auto => TouchControlsMode.AlwaysOn,
                TouchControlsMode.AlwaysOn => TouchControlsMode.AlwaysOff,
                _ => TouchControlsMode.Auto,
            };
            Commit();
        }

        private void OnFrameRateClicked()
        {
            SaveService.Settings.targetFrameRate = SaveService.Settings.targetFrameRate >= 60 ? 30 : 60;
            Commit();
        }

        private void Commit()
        {
            SaveService.NotifySettingsChanged();
            UpdateLabels(SaveService.Settings);
        }

        private void OnDisable()
        {
            // Disabled by a scene change while open: still save.
            if (_isOpen) { _isOpen = false; SaveService.Save(); }
        }
    }
}
