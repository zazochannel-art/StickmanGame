using System;
using UnityEngine;

namespace TimberHaven.Economy
{
    /// <summary>Balance data for one upgrade track.</summary>
    [Serializable]
    public sealed class UpgradeDefinition
    {
        public string id;
        public string displayName;
        [Min(1)] public int baseCost = 20;
        [Min(1f)] public float costGrowth = 1.6f;
        [Min(1)] public int maxLevel = 5;
        public float baseValue;
        public float valuePerLevel;

        /// <summary>Coins needed to go from <paramref name="currentLevel"/> to the next level; 0 when maxed.</summary>
        public int CostForLevel(int currentLevel)
        {
            if (currentLevel < 0) currentLevel = 0;
            if (currentLevel >= maxLevel) return 0;
            double cost = baseCost * Math.Pow(costGrowth, currentLevel);
            return (int)Math.Max(1, Math.Min(int.MaxValue, Math.Round(cost, MidpointRounding.AwayFromZero)));
        }

        /// <summary>The stat value this upgrade gives at a level.</summary>
        public float ValueAt(int level) => baseValue + valuePerLevel * Math.Max(0, Math.Min(level, maxLevel));
    }
}
