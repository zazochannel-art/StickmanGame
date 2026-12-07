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

    [Serializable]
    public sealed class UnlockEntry
    {
        public string id;
        public bool unlocked;
        public int paid;
    }

    /// <summary>Items waiting in and made by a building such as the sawmill.</summary>
    [Serializable]
    public sealed class ProcessorEntry
    {
        public string id;
        public int input;
        public int output;
    }

    /// <summary>Everything that survives closing the game.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public int coins;
        public List<UpgradeEntry> upgrades = new List<UpgradeEntry>();
        /// <summary>Items in the backpack, bottom first, as <see cref="ResourceType"/> values.</summary>
        public List<int> carried = new List<int>();
        /// <summary>Added in version 2.</summary>
        public List<UnlockEntry> unlocks = new List<UnlockEntry>();
        /// <summary>Added in version 2.</summary>
        public List<ProcessorEntry> processors = new List<ProcessorEntry>();

        public ProcessorEntry FindProcessor(string id)
        {
            foreach (var p in processors)
                if (p != null && p.id == id) return p;
            return null;
        }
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
                if (data.unlocks == null) data.unlocks = new List<UnlockEntry>();
                if (data.processors == null) data.processors = new List<ProcessorEntry>();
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
