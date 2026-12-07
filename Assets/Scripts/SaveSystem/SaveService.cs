using System;
using System.IO;
using UnityEngine;

namespace EchoRun.SaveSystem
{
    /// <summary>
    /// Owns the single <see cref="SaveData"/> for the running game. Loads it before the first scene,
    /// applies global settings (frame rate, volume), and writes it to
    /// Application.persistentDataPath/echorun_save.json when something important changes
    /// (level completed, checkpoint reached, settings closed) and when the app loses focus or quits,
    /// which is the last reliable moment on Android.
    /// </summary>
    public static class SaveService
    {
        public const string FileName = "echorun_save.json";

        private static SaveData _data;
        private static ISaveStorage _storage;
        private static bool _dirty;

        /// <summary>Raised after <see cref="NotifySettingsChanged"/>, so cameras and UI can re-read settings.</summary>
        public static event Action<GameSettingsData> SettingsChanged;

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static GameSettingsData Settings => Data.settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            // Static state survives between Play Mode sessions when domain reload is disabled.
            _data = null;
            _storage = null;
            _dirty = false;
            SettingsChanged = null;

            Load();
            ApplyGlobalSettings();

            Application.focusChanged -= OnFocusChanged;
            Application.focusChanged += OnFocusChanged;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        /// <summary>(Re)loads from disk, falling back to the backup and then to defaults.</summary>
        public static void Load()
        {
            _storage ??= new FileSaveStorage(Path.Combine(Application.persistentDataPath, FileName));
            _data = SaveLoader.Load(_storage, JsonUtility.FromJson<SaveData>, out SaveSource source);
            _dirty = false;
            if (source == SaveSource.Backup)
                Debug.LogWarning("[Echo Run] Save file was damaged; loaded the backup copy.");
        }

        /// <summary>Marks the save as changed. It is written by <see cref="Save"/> or when the app is paused/closed.</summary>
        public static void MarkDirty() => _dirty = true;

        /// <summary>Writes the save now if anything changed (or always, if <paramref name="force"/>).</summary>
        public static void Save(bool force = false)
        {
            if (_data == null || (!_dirty && !force)) return;
            string json = JsonUtility.ToJson(_data, prettyPrint: true);
            if (_storage.Write(json))
            {
                _dirty = false;
            }
            else
            {
                string error = _storage is FileSaveStorage file ? file.LastError : "unknown error";
                Debug.LogError($"[Echo Run] Could not write the save file: {error}");
            }
        }

        /// <summary>Call after changing fields of <see cref="Settings"/>. Applies and broadcasts them.</summary>
        public static void NotifySettingsChanged()
        {
            Settings.Sanitize();
            MarkDirty();
            ApplyGlobalSettings();
            SettingsChanged?.Invoke(Settings);
        }

        /// <summary>Deletes all progress and settings (used by a "Reset progress" option and tests).</summary>
        public static void ResetAll()
        {
            _data = new SaveData();
            _data.Sanitize();
            _dirty = true;
            Save();
            ApplyGlobalSettings();
            SettingsChanged?.Invoke(Settings);
        }

        private static void ApplyGlobalSettings()
        {
            GameSettingsData s = Settings;
            // vSyncCount must be 0 for targetFrameRate to apply on desktop; mobile ignores vSyncCount.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = s.targetFrameRate;
            AudioListener.volume = s.masterVolume;
        }

        private static void OnFocusChanged(bool hasFocus)
        {
            if (!hasFocus) Save();
        }

        private static void OnQuitting() => Save();
    }
}
