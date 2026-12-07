using TimberHaven.Economy;
using TMPro;
using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>
    /// Stand on it to pay coins in small chunks toward the next level of one upgrade.
    /// Partial payments are kept, so the player can leave and come back.
    /// </summary>
    public sealed class UpgradePad : PlayerZone
    {
        [SerializeField] private string upgradeId = UpgradeIds.Capacity;
        [Tooltip("Seconds of standing before paying starts, so walking across doesn't spend coins.")]
        [SerializeField, Min(0f)] private float startDelay = 0.4f;
        [SerializeField, Min(0.01f)] private float payInterval = 0.04f;
        [Tooltip("A full level is paid in about this many chunks.")]
        [SerializeField, Min(1)] private int chunksPerLevel = 30;
        [SerializeField] private TMP_Text label;
        [Tooltip("Scaled on X from 0 to 1 to show progress.")]
        [SerializeField] private Transform fillBar;

        private float _next;
        private UpgradeDefinition _def;
        private Vector3 _fillFull = Vector3.one;

        public string UpgradeId => upgradeId;

        protected override void Awake()
        {
            base.Awake();
            if (fillBar) _fillFull = fillBar.localScale;
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            _def = gm.Balance.Find(upgradeId);
            if (_def == null) Debug.LogWarning($"Timber Haven: no upgrade with id '{upgradeId}' in GameBalance.", this);
            gm.Upgrades.ProgressChanged += OnProgress;
            Refresh();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance) GameManager.Instance.Upgrades.ProgressChanged -= OnProgress;
        }

        private void OnProgress(string id)
        {
            if (id == upgradeId) Refresh();
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || _def == null) return;
            if (!PlayerInside() || Time.time - EnteredAt < startDelay || Time.time < _next) return;
            if (gm.Upgrades.IsMaxed(_def)) return;

            int cost = _def.CostForLevel(gm.Upgrades.GetLevel(upgradeId));
            int chunk = Mathf.Max(1, Mathf.CeilToInt(cost / (float)chunksPerLevel));
            int amount = Mathf.Min(chunk, gm.Upgrades.Remaining(_def), gm.Wallet.Coins);
            if (amount > 0 && gm.Wallet.TrySpend(amount)) gm.Upgrades.Contribute(_def, amount);
            _next = Time.time + payInterval;
        }

        private void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _def == null) return;
            int level = gm.Upgrades.GetLevel(upgradeId);
            bool maxed = gm.Upgrades.IsMaxed(_def);

            if (label)
            {
                label.text = maxed
                    ? $"{_def.displayName}\n<size=70%>MAX</size>"
                    : $"{_def.displayName} {level + 1}\n<size=70%>{gm.Upgrades.Remaining(_def)} coins</size>";
            }

            if (fillBar)
            {
                int cost = _def.CostForLevel(level);
                float k = maxed ? 1f : cost > 0 ? gm.Upgrades.GetPaid(upgradeId) / (float)cost : 0f;
                fillBar.localScale = new Vector3(_fillFull.x * k, _fillFull.y, _fillFull.z);
                fillBar.gameObject.SetActive(k > 0.001f);
            }
        }
    }
}
