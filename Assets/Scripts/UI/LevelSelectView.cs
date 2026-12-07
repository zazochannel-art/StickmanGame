using System.Collections.Generic;
using EchoRun.Levels;
using EchoRun.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.UI
{
    /// <summary>
    /// Builds one button per catalog level from a template button (created once, reused on refresh).
    /// Locked levels are shown but not clickable; completed levels show their best time.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelSelectView : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [Tooltip("Inactive button used as the template; needs a TMP_Text child.")]
        [SerializeField] private Button buttonTemplate;
        [Tooltip("Parent with a Vertical Layout Group that receives the level buttons.")]
        [SerializeField] private RectTransform listRoot;

        private readonly List<Button> _buttons = new List<Button>();

        private void Awake()
        {
            if (buttonTemplate != null) buttonTemplate.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (catalog == null || buttonTemplate == null || listRoot == null)
            {
                Debug.LogWarning($"{nameof(LevelSelectView)} '{name}': Catalog, Button Template and List Root are required.", this);
                return;
            }

            SaveData save = SaveService.Data;
            for (int i = 0; i < catalog.Count; i++)
            {
                if (i >= _buttons.Count)
                {
                    Button created = Instantiate(buttonTemplate, listRoot);
                    int captured = i;
                    created.onClick.AddListener(() => OnLevelClicked(captured));
                    _buttons.Add(created);
                }

                Button button = _buttons[i];
                LevelEntry entry = catalog.Get(i);
                bool unlocked = entry != null && catalog.IsUnlocked(i, save.IsLevelCompleted);
                LevelRecord record = entry != null ? save.FindLevel(entry.levelId) : null;

                string title = entry != null ? $"{i + 1}. {entry.displayName}" : "?";
                string status = !unlocked ? "LOCKED"
                    : record != null && record.HasBestTime ? "Best " + UiTime.Format(record.bestTime)
                    : "New";

                button.gameObject.SetActive(true);
                button.interactable = unlocked;
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = title + "    " + status;
            }

            for (int i = catalog.Count; i < _buttons.Count; i++) _buttons[i].gameObject.SetActive(false);
        }

        private void OnLevelClicked(int index)
        {
            LevelEntry entry = catalog != null ? catalog.Get(index) : null;
            if (entry != null && catalog.IsUnlocked(index, SaveService.Data.IsLevelCompleted)) SceneLoader.LoadLevel(entry);
        }
    }
}
