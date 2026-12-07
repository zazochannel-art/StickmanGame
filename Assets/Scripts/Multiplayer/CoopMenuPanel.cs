using EchoRun.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// Main menu "Co-op" screen: Host game (creates a game and shows its code in the level) or
    /// Join with a code typed by the player. Shows progress and errors in plain words.
    /// Back is handled by the main menu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoopMenuPanel : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private TMP_Text statusText;
        [Tooltip("Buttons disabled while connecting (e.g. Back).")]
        [SerializeField] private Button[] disableWhileBusy = new Button[0];

        private void Awake()
        {
            if (hostButton != null) hostButton.onClick.AddListener(OnHost);
            if (joinButton != null) joinButton.onClick.AddListener(OnJoin);
            if (codeInput != null)
            {
                codeInput.characterLimit = 12;
                codeInput.contentType = TMP_InputField.ContentType.Alphanumeric;
            }
        }

        private CoopSession _session;

        private void OnEnable()
        {
            _session = CoopSession.Instance;
            _session.StatusChanged += SetStatus;
            // Show why the last online game ended, once.
            SetStatus(string.IsNullOrEmpty(NetworkSessionBridge.LastDisconnectMessage) ? "Play the levels together online (2-4 players)." : NetworkSessionBridge.LastDisconnectMessage);
            NetworkSessionBridge.LastDisconnectMessage = string.Empty;
            SetBusy(CoopSession.Instance.IsBusy);
        }

        private void OnDisable()
        {
            if (_session != null) _session.StatusChanged -= SetStatus;
            _session = null;
        }

        private async void OnHost()
        {
            LevelEntry first = catalog != null ? catalog.Get(0) : null;
            if (first == null) { SetStatus("No levels in the catalog."); return; }
            SetBusy(true);
            string error = await CoopSession.Instance.HostAsync(first.sceneName);
            if (this == null) return; // the menu scene was unloaded (level loaded): nothing to update
            SetBusy(false);
            if (error != null) SetStatus(error);
        }

        private async void OnJoin()
        {
            string code = codeInput != null ? codeInput.text : string.Empty;
            SetBusy(true);
            string error = await CoopSession.Instance.JoinAsync(code);
            if (this == null) return;
            SetBusy(false);
            if (error != null) SetStatus(error);
        }

        private void SetBusy(bool busy)
        {
            if (hostButton != null) hostButton.interactable = !busy;
            if (joinButton != null) joinButton.interactable = !busy;
            if (codeInput != null) codeInput.interactable = !busy;
            for (int i = 0; i < disableWhileBusy.Length; i++)
            {
                if (disableWhileBusy[i] != null) disableWhileBusy[i].interactable = !busy;
            }
        }

        private void SetStatus(string text)
        {
            if (statusText != null) statusText.text = text;
        }
    }
}
