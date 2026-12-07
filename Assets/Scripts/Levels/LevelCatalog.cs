using System;
using UnityEngine;

namespace EchoRun.Levels
{
    [Serializable]
    public sealed class LevelEntry
    {
        [Tooltip("Stable id used in the save file. Must match the LevelController's Level Id.")]
        public string levelId;
        [Tooltip("Name shown in the level select menu.")]
        public string displayName;
        [Tooltip("Scene name (not path). The scene must be enabled in the Build Profile scene list.")]
        public string sceneName;
    }

    /// <summary>
    /// The ordered list of levels plus the main menu scene. Level select, "Continue" and
    /// "Next level" read it. A level is unlocked when the previous one has been completed.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Echo Run/Level Catalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Tooltip("Scene name of the main menu.")]
        public string mainMenuScene = "MainMenu";

        public LevelEntry[] levels = new LevelEntry[0];

        public int Count => levels != null ? levels.Length : 0;

        public LevelEntry Get(int index) => index >= 0 && index < Count ? levels[index] : null;

        public int IndexOf(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return -1;
            for (int i = 0; i < Count; i++)
            {
                if (levels[i] != null && levels[i].levelId == levelId) return i;
            }
            return -1;
        }

        public LevelEntry Find(string levelId) => Get(IndexOf(levelId));

        /// <summary>The level after <paramref name="levelId"/>, or null if it is the last one (or unknown).</summary>
        public LevelEntry GetNext(string levelId)
        {
            int index = IndexOf(levelId);
            return index < 0 ? null : Get(index + 1);
        }

        /// <param name="isCompleted">Returns whether a level id has been completed (from the save).</param>
        public bool IsUnlocked(int index, Func<string, bool> isCompleted)
        {
            if (index <= 0) return index == 0 && Count > 0;
            if (index >= Count) return false;
            LevelEntry previous = levels[index - 1];
            return previous != null && isCompleted != null && isCompleted(previous.levelId);
        }
    }
}
