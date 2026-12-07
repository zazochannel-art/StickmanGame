using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.SaveSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EchoRun.UI
{
    /// <summary>
    /// Main menu: Continue (last played level, from its checkpoint), Play (level select),
    /// Settings and Quit. Escape / Android Back returns from a sub-panel.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private LevelSelectView levelSelect;
        [SerializeField] private SettingsPanel settingsPanel;
        [Tooltip("Optional online co-op screen (its Host/Join logic lives in the multiplayer assembly).")]
        [SerializeField] private GameObject coopPanel;

        [Header("Main panel buttons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button levelSelectBackButton;
        [SerializeField] private Button coopButton;
        [SerializeField] private Button coopBackButton;

        private void Awake()
        {
            GamePause.ResetForSceneLoad();
            GameUiState.ResetForSceneLoad();

            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
            if (playButton != null) playButton.onClick.AddListener(ShowLevelSelect);
            if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
                // iOS apps must not quit themselves; WebGL cannot.
                bool canQuit = Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.WebGLPlayer;
                quitButton.gameObject.SetActive(canQuit);
            }
            if (levelSelectBackButton != null) levelSelectBackButton.onClick.AddListener(ShowMain);
            if (coopButton != null)
            {
                coopButton.onClick.AddListener(ShowCoop);
                coopButton.gameObject.SetActive(coopPanel != null);
            }
            if (coopBackButton != null) coopBackButton.onClick.AddListener(ShowMain);
        }

        private void Start()
        {
            // The menu always uses the cursor (desktop testing).
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Back from an online game that ended unexpectedly: open the co-op screen, which shows why.
            if (coopPanel != null && !string.IsNullOrEmpty(NetworkSessionBridge.LastDisconnectMessage)) ShowCoop();
            else ShowMain();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (settingsPanel != null && settingsPanel.IsOpen) settingsPanel.Close();
            else if (levelSelectPanel != null && levelSelectPanel.activeSelf) ShowMain();
            else if (coopPanel != null && coopPanel.activeSelf && (coopBackButton == null || coopBackButton.interactable)) ShowMain();
        }

        private void ShowMain()
        {
            SetPanels(main: true, select: false);
            if (continueButton != null) continueButton.gameObject.SetActive(GetContinueLevel() != null);
        }

        private void ShowCoop()
        {
            SetPanels(main: false, select: false);
            if (coopPanel != null) coopPanel.SetActive(true);
        }

        private void ShowLevelSelect()
        {
            SetPanels(main: false, select: true);
            if (levelSelect != null) levelSelect.Refresh();
        }

        private void ShowSettings()
        {
            if (settingsPanel == null) return;
            SetPanels(main: false, select: false);
            settingsPanel.Open(ShowMain);
        }

        private void SetPanels(bool main, bool select)
        {
            if (mainPanel != null) mainPanel.SetActive(main);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(select);
            if (coopPanel != null) coopPanel.SetActive(false);
        }

        /// <summary>The last played level if it is still in the catalog and unlocked; otherwise null.</summary>
        private LevelEntry GetContinueLevel()
        {
            if (catalog == null) return null;
            SaveData save = SaveService.Data;
            int index = catalog.IndexOf(save.lastPlayedLevelId);
            if (index < 0 || !catalog.IsUnlocked(index, save.IsLevelCompleted)) return null;
            return catalog.Get(index);
        }

        private void OnContinue()
        {
            LevelEntry level = GetContinueLevel();
            if (level != null) SceneLoader.LoadLevel(level);
        }

        private static void Quit()
        {
            SaveService.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
