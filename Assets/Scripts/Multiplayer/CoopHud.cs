using EchoRun.Levels;
using TMPro;
using UnityEngine;

namespace EchoRun.Multiplayer
{
    /// <summary>In-level line "CODE ABC123 · 2/4 players", shown only in an online game.</summary>
    [DisallowMultipleComponent]
    public sealed class CoopHud : MonoBehaviour
    {
        [Tooltip("Child text; this component must sit on an always-active parent because it hides the label offline.")]
        [SerializeField] private TMP_Text label;
        [Tooltip("Seconds between refreshes (player count changes rarely).")]
        [SerializeField, Min(0.1f)] private float refreshInterval = 0.5f;

        private float _nextRefresh;
        private int _shownCount = -1;

        private void Update()
        {
            if (label == null || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + refreshInterval;

            bool online = NetworkSessionBridge.IsOnline;
            if (label.gameObject.activeSelf != online) label.gameObject.SetActive(online);
            if (!online) { _shownCount = -1; return; }

            var session = CoopSession.Instance.Session;
            int count = session != null ? session.PlayerCount : 1;
            if (count == _shownCount) return;
            _shownCount = count;
            string code = session != null ? session.Code : "?";
            label.text = $"CODE {code}   {count}/{CoopSession.MaxPlayers} players";
        }
    }
}
