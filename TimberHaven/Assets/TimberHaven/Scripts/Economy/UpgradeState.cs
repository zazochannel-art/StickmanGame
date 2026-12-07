using System;
using System.Collections.Generic;

namespace TimberHaven.Economy
{
    /// <summary>
    /// Current level of every upgrade and the coins already paid toward the next level.
    /// Coins are paid in small chunks while the player stands on a pad, so progress is kept between visits.
    /// </summary>
    public sealed class UpgradeState
    {
        private readonly Dictionary<string, int> _levels = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _paid = new Dictionary<string, int>();

        /// <summary>Raised with (id, newLevel) when an upgrade levels up.</summary>
        public event Action<string, int> LevelChanged;
        /// <summary>Raised with the id whenever coins are paid toward an upgrade.</summary>
        public event Action<string> ProgressChanged;

        public int GetLevel(string id) => id != null && _levels.TryGetValue(id, out var l) ? l : 0;
        public int GetPaid(string id) => id != null && _paid.TryGetValue(id, out var p) ? p : 0;

        public IEnumerable<string> KnownIds
        {
            get
            {
                var set = new HashSet<string>(_levels.Keys);
                set.UnionWith(_paid.Keys);
                return set;
            }
        }

        /// <summary>Sets saved values without raising events. Values are clamped against <paramref name="def"/> when given.</summary>
        public void Restore(string id, int level, int paid, UpgradeDefinition def = null)
        {
            if (string.IsNullOrEmpty(id)) return;
            level = Math.Max(0, level);
            paid = Math.Max(0, paid);
            if (def != null)
            {
                level = Math.Min(level, def.maxLevel);
                int cost = def.CostForLevel(level);
                paid = cost == 0 ? 0 : Math.Min(paid, cost - 1);
            }
            _levels[id] = level;
            _paid[id] = paid;
        }

        /// <summary>Coins still missing for the next level; 0 when maxed.</summary>
        public int Remaining(UpgradeDefinition def)
        {
            int level = GetLevel(def.id);
            int cost = def.CostForLevel(level);
            return cost == 0 ? 0 : Math.Max(0, cost - GetPaid(def.id));
        }

        public bool IsMaxed(UpgradeDefinition def) => GetLevel(def.id) >= def.maxLevel;

        /// <summary>Pays up to <paramref name="amount"/> coins toward the next level. Returns the coins actually used.</summary>
        public int Contribute(UpgradeDefinition def, int amount)
        {
            if (def == null || amount <= 0) return 0;
            int level = GetLevel(def.id);
            if (level >= def.maxLevel) return 0;

            int cost = def.CostForLevel(level);
            int paid = GetPaid(def.id);
            int used = Math.Min(amount, cost - paid);
            paid += used;

            if (paid >= cost)
            {
                _levels[def.id] = level + 1;
                _paid[def.id] = 0;
                ProgressChanged?.Invoke(def.id);
                LevelChanged?.Invoke(def.id, level + 1);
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
