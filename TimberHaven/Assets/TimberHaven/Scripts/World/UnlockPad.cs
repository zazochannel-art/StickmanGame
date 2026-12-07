using TimberHaven.Economy;
using TMPro;
using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>
    /// Stand on it to pay for a new area or building. When paid, its content appears
    /// (and gates disappear), and the pad hides itself. Partial payments are kept.
    /// </summary>
    public sealed class UnlockPad : PlayerZone
    {
        [SerializeField] private string unlockId = UnlockIds.Quarry;
        [SerializeField, Min(0f)] private float startDelay = 0.4f;
        [SerializeField, Min(0.01f)] private float payInterval = 0.04f;
        [SerializeField, Min(1)] private int chunks = 40;
        [Tooltip("Turned on when bought (trees, rocks, buildings). Keep them inactive in the scene.")]
        [SerializeField] private GameObject[] showWhenUnlocked = new GameObject[0];
        [Tooltip("Turned off when bought (gates, 'locked' signs).")]
        [SerializeField] private GameObject[] hideWhenUnlocked = new GameObject[0];
        [SerializeField] private TMP_Text label;
        [SerializeField] private Transform fillBar;

        private UnlockDefinition _def;
        private float _next;
        private Vector3 _fillFull = Vector3.one;

        public string UnlockId => unlockId;

        protected override void Awake()
        {
            base.Awake();
            if (fillBar) _fillFull = fillBar.localScale;
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            _def = gm.Balance.FindUnlock(unlockId);
            if (_def == null)
            {
                Debug.LogWarning($"Timber Haven: no unlock with id '{unlockId}' in GameBalance.", this);
                return;
            }

            if (gm.Unlocks.IsUnlocked(unlockId))
            {
                Apply(false);
                return;
            }

            foreach (var go in showWhenUnlocked) if (go) go.SetActive(false);
            gm.Unlocks.ProgressChanged += OnProgress;
            gm.Unlocks.Unlocked += OnUnlocked;
            Refresh();
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.Unlocks.ProgressChanged -= OnProgress;
            gm.Unlocks.Unlocked -= OnUnlocked;
        }

        private void OnProgress(string id)
        {
            if (id == unlockId) Refresh();
        }

        private void OnUnlocked(string id)
        {
            if (id != unlockId) return;
            Unsubscribe();
            Apply(true);
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || _def == null || gm.Unlocks.IsUnlocked(unlockId)) return;
            if (!PlayerInside() || Time.time - EnteredAt < startDelay || Time.time < _next) return;

            int amount = ChunkPayment.Amount(_def.cost, gm.Unlocks.Remaining(_def), gm.Wallet.Coins, chunks);
            if (amount > 0 && gm.Wallet.TrySpend(amount)) gm.Unlocks.Contribute(_def, amount);
            _next = Time.time + payInterval;
        }

        private void Apply(bool animate)
        {
            int i = 0;
            foreach (var go in showWhenUnlocked)
            {
                if (!go) continue;
                go.SetActive(true);
                if (!animate) continue;
                // Pop each child in turn so a grove of trees grows one after another.
                foreach (Transform child in go.transform)
                {
                    var pop = child.GetComponent<PopIn>();
                    if (pop == null) pop = child.gameObject.AddComponent<PopIn>();
                    pop.enabled = true;
                    pop.Play(0.05f * i++);
                }
            }
            foreach (var go in hideWhenUnlocked) if (go) go.SetActive(false);
            gameObject.SetActive(false);
        }

        private void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm == null || _def == null) return;
            if (label) label.text = $"{_def.displayName}\n<size=70%>{gm.Unlocks.Remaining(_def)} coins</size>";
            if (fillBar)
            {
                float k = gm.Unlocks.GetPaid(unlockId) / (float)_def.cost;
                fillBar.localScale = new Vector3(_fillFull.x * k, _fillFull.y, _fillFull.z);
                fillBar.gameObject.SetActive(k > 0.001f);
            }
        }
    }
}
