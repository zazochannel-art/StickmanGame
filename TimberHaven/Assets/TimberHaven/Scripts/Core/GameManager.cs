using System;
using System.Collections.Generic;
using TimberHaven.Economy;
using TimberHaven.Save;
using UnityEngine;

namespace TimberHaven
{
    /// <summary>
    /// Owns the wallet, the upgrade levels and saving. One per scene.
    /// Saves a moment after any change, and when the app is paused or closed.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameBalance balance;
        [Tooltip("Seconds to wait after a change before writing the save.")]
        [SerializeField, Min(0f)] private float autoSaveDelay = 1f;

        private ISaveStore _store;
        private readonly List<ResourceType> _savedCarried = new List<ResourceType>();
        private Func<List<int>> _carriedSnapshot;
        private bool _dirty;
        private float _saveAt;

        public GameBalance Balance => balance;
        public Wallet Wallet { get; private set; }
        public UpgradeState Upgrades { get; private set; }

        /// <summary>Raised when any upgrade levels up, so stats can be read again.</summary>
        public event Action StatsChanged;

        /// <summary>Backpack contents from the last save, bottom first.</summary>
        public IReadOnlyList<ResourceType> SavedCarried => _savedCarried;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (balance == null)
            {
                Debug.LogWarning("Timber Haven: no GameBalance assigned, using defaults.");
                balance = ScriptableObject.CreateInstance<GameBalance>();
            }

            _store = new PlayerPrefsSaveStore();
            LoadFromStore();

            Wallet.Changed += _ => MarkDirty();
            Upgrades.ProgressChanged += _ => MarkDirty();
            Upgrades.LevelChanged += (_, __) =>
            {
                MarkDirty();
                StatsChanged?.Invoke();
            };
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Current value of an upgrade stat, such as speed or capacity.</summary>
        public float Stat(string upgradeId)
        {
            var def = balance.Find(upgradeId);
            return def == null ? 0f : def.ValueAt(Upgrades.GetLevel(upgradeId));
        }

        /// <summary>Lets the backpack be included in saves.</summary>
        public void RegisterCarriedSource(Func<List<int>> snapshot) => _carriedSnapshot = snapshot;

        public void MarkDirty()
        {
            if (!_dirty) _saveAt = Time.unscaledTime + autoSaveDelay;
            _dirty = true;
        }

        private void Update()
        {
            if (_dirty && Time.unscaledTime >= _saveAt) SaveNow();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        private void OnApplicationQuit() => SaveNow();

        public void SaveNow()
        {
            if (Wallet == null) return;
            var data = new SaveData { coins = Wallet.Coins };
            foreach (var u in balance.upgrades)
            {
                if (u == null || string.IsNullOrEmpty(u.id)) continue;
                data.upgrades.Add(new UpgradeEntry { id = u.id, level = Upgrades.GetLevel(u.id), paid = Upgrades.GetPaid(u.id) });
            }
            if (_carriedSnapshot != null) data.carried = _carriedSnapshot();
            _store.Save(SaveSerializer.ToJson(data));
            _dirty = false;
        }

        /// <summary>Deletes the save and restarts with nothing. Used by the dev reset button.</summary>
        public void ResetProgress()
        {
            _store.Clear();
            _dirty = false;
            _carriedSnapshot = null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
        }

        private void LoadFromStore()
        {
            var data = SaveSerializer.FromJson(_store.Load());
            Wallet = new Wallet(data.coins);
            Upgrades = new UpgradeState();
            foreach (var e in data.upgrades)
            {
                if (e == null) continue;
                Upgrades.Restore(e.id, e.level, e.paid, balance.Find(e.id));
            }
            _savedCarried.Clear();
            foreach (var t in data.carried) _savedCarried.Add((ResourceType)t);
        }
    }
}
