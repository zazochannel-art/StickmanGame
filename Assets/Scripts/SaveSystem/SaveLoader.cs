using System;

namespace EchoRun.SaveSystem
{
    /// <summary>Where a loaded save came from.</summary>
    public enum SaveSource
    {
        Primary,
        Backup,
        /// <summary>No usable save; fresh defaults.</summary>
        Defaults,
    }

    /// <summary>
    /// Load rules, kept free of Unity types so they can be tested: try the main save, then the
    /// backup, then fall back to defaults. A file that does not parse is treated as missing.
    /// </summary>
    public static class SaveLoader
    {
        /// <param name="parse">Turns save text into data; may throw or return null for bad input.</param>
        public static SaveData Load(ISaveStorage storage, Func<string, SaveData> parse, out SaveSource source)
        {
            if (storage == null) throw new ArgumentNullException(nameof(storage));
            if (parse == null) throw new ArgumentNullException(nameof(parse));

            SaveData data = TryParse(storage.ReadPrimary(), parse);
            if (data != null) { source = SaveSource.Primary; return data; }

            data = TryParse(storage.ReadBackup(), parse);
            if (data != null) { source = SaveSource.Backup; return data; }

            source = SaveSource.Defaults;
            var fresh = new SaveData();
            fresh.Sanitize();
            return fresh;
        }

        private static SaveData TryParse(string text, Func<string, SaveData> parse)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                SaveData data = parse(text);
                if (data == null) return null;
                data.Sanitize();
                return data;
            }
            catch (Exception)
            {
                // Corrupt or incompatible text: treat as missing so the next source is tried.
                return null;
            }
        }
    }
}
