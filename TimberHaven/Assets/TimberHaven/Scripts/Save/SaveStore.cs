using UnityEngine;

namespace TimberHaven.Save
{
    public interface ISaveStore
    {
        string Load();
        void Save(string json);
        void Clear();
    }

    /// <summary>Keeps the save in PlayerPrefs, which works on Android and iOS without file permissions.</summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        public const string Key = "timberhaven.save.v1";

        public string Load() => PlayerPrefs.GetString(Key, string.Empty);

        public void Save(string json)
        {
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
