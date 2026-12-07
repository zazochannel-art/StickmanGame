using EchoRun.Gameplay;
using EchoRun.Levels;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.UI
{
    /// <summary>Pause screen. Opens and closes with <see cref="GamePause"/>; buttons call <see cref="LevelController"/>.</summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private SettingsPanel settingsPanel;

        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartCheckpointButton;
        [SerializeField] private Button restartLevelButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;

        private bool _menuRegistered;

        private void Awake()
        {
            if (level == null) level = FindFirstObjectByType<LevelController>();
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartCheckpointButton != null) restartCheckpointButton.onClick.AddListener(() => level?.RestartFromCheckpoint());
            if (restartLevelButton != null) restartLevelButton.onClick.AddListener(() => level?.RestartLevel());
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => SceneLoader.LoadMainMenu(catalog));
            if (panel != null) panel.SetActive(false);
            if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            GamePause.Changed += OnPauseChanged;
            OnPauseChanged(GamePause.IsPaused);
        }

        private void OnDisable()
        {
            GamePause.Changed -= OnPauseChanged;
            SetMenuRegistered(false);
        }

        private void OnPauseChanged(bool paused)
        {
            if (!paused && settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
            if (panel != null) panel.SetActive(paused && (settingsPanel == null || !settingsPanel.IsOpen));
            SetMenuRegistered(paused);
        }

        private void Resume()
        {
            if (level != null) level.SetPaused(false);
            else GamePause.SetPaused(false);
        }

        private void OpenSettings()
        {
            if (settingsPanel == null) return;
            if (panel != null) panel.SetActive(false);
            settingsPanel.Open(() => { if (panel != null && GamePause.IsPaused) panel.SetActive(true); });
        }

        private void SetMenuRegistered(bool open)
        {
            if (_menuRegistered == open) return;
            _menuRegistered = open;
            GameUiState.SetMenuOpen(open);
        }
    }
}
