using TMPro;
using UnityEngine;

namespace TimberHaven.UI
{
    /// <summary>Shows the coin balance and pops when it changes.</summary>
    public sealed class CoinCounter : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private RectTransform punchTarget;
        [SerializeField] private float punchScale = 1.18f;

        private float _punch;

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Wallet.Changed += OnChanged;
            text.text = Format(gm.Wallet.Coins);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance) GameManager.Instance.Wallet.Changed -= OnChanged;
        }

        private void OnChanged(int coins)
        {
            text.text = Format(coins);
            _punch = 1f;
        }

        private void Update()
        {
            if (!punchTarget) return;
            _punch = Mathf.MoveTowards(_punch, 0f, Time.unscaledDeltaTime * 6f);
            punchTarget.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, _punch);
        }

        /// <summary>1234 -> "1,234"; 15300 -> "15.3K"; 2500000 -> "2.5M".</summary>
        public static string Format(int coins)
        {
            if (coins >= 1_000_000) return (coins / 1_000_000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "M";
            if (coins >= 10_000) return (coins / 1_000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "K";
            return coins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
