using EchoRun.Gameplay;
using EchoRun.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.UI
{
    /// <summary>Results screen shown when the level is completed: time, best time, next / retry / menu.</summary>
    [DisallowMultipleComponent]
    public sealed class LevelCompletePanel : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        private bool _menuRegistered;

        private void Awake()
        {
            if (level == null) level = FindFirstObjectByType<LevelController>();
            if (panel != null) panel.SetActive(false);
            if (nextButton != null) nextButton.onClick.AddListener(LoadNext);
            if (retryButton != null) retryButton.onClick.AddListener(() => level?.RestartLevel());
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => SceneLoader.LoadMainMenu(catalog));
        }

        private void OnEnable()
        {
            if (level != null)
            {
                level.LevelCompleted += OnLevelCompleted;
                level.RunReset += OnRunReset;
            }
        }

        private void OnDisable()
        {
            if (level != null)
            {
                level.LevelCompleted -= OnLevelCompleted;
                level.RunReset -= OnRunReset;
            }
            if (_menuRegistered) { _menuRegistered = false; GameUiState.SetMenuOpen(false); }
        }

        private void OnLevelCompleted(float time)
        {
            var result = level.LastResult;
            if (timeText != null) timeText.text = "Time  " + UiTime.Format(result.Time);
            if (bestText != null) bestText.text = "Best  " + UiTime.Format(result.BestTime);
            if (newRecordBadge != null) newRecordBadge.SetActive(result.IsNewBest);
            // Online only the host can change the level for everyone.
            bool canChangeLevel = !NetworkSessionBridge.IsOnline || NetworkSessionBridge.Current.IsHost;
            if (nextButton != null)
                nextButton.gameObject.SetActive(canChangeLevel && catalog != null && catalog.GetNext(level.LevelId) != null);

            if (panel != null) panel.SetActive(true);
            if (!_menuRegistered) { _menuRegistered = true; GameUiState.SetMenuOpen(true); }
        }

        private void OnRunReset()
        {
            if (panel != null) panel.SetActive(false);
            if (_menuRegistered) { _menuRegistered = false; GameUiState.SetMenuOpen(false); }
        }

        private void LoadNext()
        {
            LevelEntry next = catalog != null ? catalog.GetNext(level.LevelId) : null;
            if (next != null) SceneLoader.LoadLevel(next);
        }
    }
}
