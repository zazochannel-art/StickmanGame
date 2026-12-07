using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Save
{
    [Serializable]
    public sealed class UpgradeEntry
    {
        public string id;
        public int level;
        public int paid;
    }

    /// <summary>Everything that survives closing the game.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int coins;
        public List<UpgradeEntry> upgrades = new List<UpgradeEntry>();
        /// <summary>Items in the backpack, bottom first, as <see cref="ResourceType"/> values.</summary>
        public List<int> carried = new List<int>();
    }

    public static class SaveSerializer
    {
        public static string ToJson(SaveData data) => JsonUtility.ToJson(data ?? new SaveData());

        /// <summary>Parses a save. Empty or broken text gives a fresh save instead of an exception.</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
                if (data.upgrades == null) data.upgrades = new List<UpgradeEntry>();
                if (data.carried == null) data.carried = new List<int>();
                if (data.coins < 0) data.coins = 0;
                data.carried.RemoveAll(t => !Enum.IsDefined(typeof(ResourceType), t));
                return data;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Timber Haven: save data was unreadable, starting fresh.");
                return new SaveData();
            }
        }
    }
}
