using System;
using System.Collections.Generic;

namespace TimberHaven.Economy
{
    /// <summary>Which areas and buildings are bought, and coins paid toward the rest.</summary>
    public sealed class UnlockState
    {
        private readonly HashSet<string> _unlocked = new HashSet<string>();
        private readonly Dictionary<string, int> _paid = new Dictionary<string, int>();

        /// <summary>Raised with the id once the last coin is paid.</summary>
        public event Action<string> Unlocked;
        /// <summary>Raised with the id whenever coins are paid.</summary>
        public event Action<string> ProgressChanged;

        public bool IsUnlocked(string id) => id != null && _unlocked.Contains(id);
        public int GetPaid(string id) => id != null && _paid.TryGetValue(id, out var p) ? p : 0;
        public int Remaining(UnlockDefinition def) => IsUnlocked(def.id) ? 0 : Math.Max(0, def.cost - GetPaid(def.id));
        public IEnumerable<string> KnownIds
        {
            get
            {
                var set = new HashSet<string>(_unlocked);
                set.UnionWith(_paid.Keys);
                return set;
            }
        }

        /// <summary>Sets saved values without raising events.</summary>
        public void Restore(string id, bool unlocked, int paid, UnlockDefinition def = null)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (unlocked)
            {
                _unlocked.Add(id);
                _paid.Remove(id);
                return;
            }
            paid = Math.Max(0, paid);
            if (def != null) paid = Math.Min(paid, def.cost - 1);
            _paid[id] = paid;
        }

        /// <summary>Pays up to <paramref name="amount"/> coins. Returns the coins actually used.</summary>
        public int Contribute(UnlockDefinition def, int amount)
        {
            if (def == null || amount <= 0 || IsUnlocked(def.id)) return 0;
            int paid = GetPaid(def.id);
            int used = Math.Min(amount, def.cost - paid);
            paid += used;
            if (paid >= def.cost)
            {
                _paid.Remove(def.id);
                _unlocked.Add(def.id);
                ProgressChanged?.Invoke(def.id);
                Unlocked?.Invoke(def.id);
            }
            else
            {
                _paid[def.id] = paid;
                ProgressChanged?.Invoke(def.id);
            }
            return used;
        }
    }
}
