using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Economy
{
    /// <summary>All tunable numbers of the economy, editable in the Inspector.</summary>
    [CreateAssetMenu(menuName = "Timber Haven/Game Balance", fileName = "GameBalance")]
    public sealed class GameBalance : ScriptableObject
    {
        [Header("Sell prices (coins per item)")]
        [Min(0)] public int woodPrice = 2;
        [Min(0)] public int stonePrice = 5;

        [Header("Upgrades")]
        public List<UpgradeDefinition> upgrades = CreateDefaultUpgrades();

        public int PriceOf(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Wood: return woodPrice;
                case ResourceType.Stone: return stonePrice;
                default: return 0;
            }
        }

        public UpgradeDefinition Find(string id)
        {
            if (upgrades == null) return null;
            foreach (var u in upgrades)
                if (u != null && u.id == id) return u;
            return null;
        }

        public static List<UpgradeDefinition> CreateDefaultUpgrades()
        {
            return new List<UpgradeDefinition>
            {
                new UpgradeDefinition
                {
                    id = UpgradeIds.Capacity, displayName = "Backpack",
                    baseCost = 15, costGrowth = 1.7f, maxLevel = 8, baseValue = 8f, valuePerLevel = 4f,
                },
                new UpgradeDefinition
                {
                    id = UpgradeIds.Speed, displayName = "Boots",
                    baseCost = 20, costGrowth = 1.75f, maxLevel = 6, baseValue = 4.5f, valuePerLevel = 0.5f,
                },
                new UpgradeDefinition
                {
                    id = UpgradeIds.Tool, displayName = "Axe",
                    baseCost = 30, costGrowth = 1.9f, maxLevel = 4, baseValue = 1f, valuePerLevel = 1f,
                },
            };
        }
    }
}
