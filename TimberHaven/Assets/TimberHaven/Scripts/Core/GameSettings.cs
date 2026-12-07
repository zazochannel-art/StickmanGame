using System;
using UnityEngine;

namespace TimberHaven
{
    /// <summary>Player options kept in PlayerPrefs, separate from game progress.</summary>
    public static class GameSettings
    {
        private const string SoundKey = "timberhaven.sound";

        public static event Action Changed;

        public static bool SoundOn
        {
            get => PlayerPrefs.GetInt(SoundKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(SoundKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }
    }
}
