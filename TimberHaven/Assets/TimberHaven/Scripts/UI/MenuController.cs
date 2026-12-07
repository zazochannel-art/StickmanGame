using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TimberHaven.UI
{
    /// <summary>
    /// Title screen shown at launch, and a settings panel opened from the gear button.
    /// The game is paused (time scale 0) while either is open.
    /// Android back button (Escape): closes Settings, opens Settings during play, quits from the title.
    /// </summary>
    public sealed class MenuController : MonoBehaviour
    {
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button titleSettingsButton;
        [SerializeField] private Button hudSettingsButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private TMP_Text soundLabel;
        [SerializeField] private Button resetButton;
        [SerializeField] private TMP_Text resetLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private bool showTitleOnStart = true;

        private bool _resetArmed;
        private bool _openedFromTitle;

        private void Start()
        {
            playButton.onClick.AddListener(Play);
            titleSettingsButton.onClick.AddListener(() => OpenSettings(true));
            hudSettingsButton.onClick.AddListener(() => OpenSettings(false));
            soundButton.onClick.AddListener(ToggleSound);
            resetButton.onClick.AddListener(ResetPressed);
            closeButton.onClick.AddListener(CloseSettings);

            settingsPanel.SetActive(false);
            titlePanel.SetActive(showTitleOnStart);
            UpdatePause();
            RefreshLabels();
        }

        private void OnDestroy() => Time.timeScale = 1f;

        private void Update()
        {
            // The Input System reports the Android back button as the keyboard's Escape key.
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (settingsPanel.activeSelf) CloseSettings();
            else if (titlePanel.activeSelf) Quit();
            else OpenSettings(false);
        }

        private static void Quit()
        {
            // GameManager saves in OnApplicationQuit.
#if UNITY_EDITOR
            Debug.Log("Timber Haven: back on the title screen quits the app on a phone.");
#else
            Application.Quit();
#endif
        }

        private void Play()
        {
            Click();
            titlePanel.SetActive(false);
            UpdatePause();
        }

        private void OpenSettings(bool fromTitle)
        {
            Click();
            _openedFromTitle = fromTitle;
            _resetArmed = false;
            titlePanel.SetActive(false);
            settingsPanel.SetActive(true);
            RefreshLabels();
            UpdatePause();
        }

        private void CloseSettings()
        {
            Click();
            settingsPanel.SetActive(false);
            if (_openedFromTitle) titlePanel.SetActive(true);
            UpdatePause();
        }

        private void ToggleSound()
        {
            GameSettings.SoundOn = !GameSettings.SoundOn;
            Click();
            RefreshLabels();
        }

        /// <summary>First tap arms, second tap wipes the save and restarts.</summary>
        private void ResetPressed()
        {
            Click();
            if (!_resetArmed)
            {
                _resetArmed = true;
                RefreshLabels();
                return;
            }
            Time.timeScale = 1f;
            if (GameManager.Instance) GameManager.Instance.ResetProgress();
        }

        private void RefreshLabels()
        {
            if (soundLabel) soundLabel.text = GameSettings.SoundOn ? "Sound: ON" : "Sound: OFF";
            if (resetLabel) resetLabel.text = _resetArmed ? "Tap again to erase everything" : "Reset progress";
        }

        private void UpdatePause()
        {
            bool open = titlePanel.activeSelf || settingsPanel.activeSelf;
            Time.timeScale = open ? 0f : 1f;
            hudSettingsButton.gameObject.SetActive(!open);
        }

        private static void Click()
        {
            if (Audio.AudioManager.Instance) Audio.AudioManager.Instance.Play(Audio.SfxId.Click, 0.7f, 0f);
        }
    }
}
