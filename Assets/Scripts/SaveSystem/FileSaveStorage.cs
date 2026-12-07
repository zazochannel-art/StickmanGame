using System;
using System.IO;

namespace EchoRun.SaveSystem
{
    /// <summary>
    /// Stores the save as a text file. Writes go to a temporary file first and then replace the
    /// real file, so a crash or a killed app during saving cannot leave a half-written save.
    /// The previous save is kept as "&lt;name&gt;.bak" and used if the main file is damaged.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        private readonly string _path;
        private readonly string _backupPath;
        private readonly string _tempPath;

        /// <summary>Last error message, for logging by the caller. Empty if the last call succeeded.</summary>
        public string LastError { get; private set; } = string.Empty;

        public string FilePath => _path;

        public FileSaveStorage(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("Save path is required.", nameof(path));
            _path = path;
            _backupPath = path + ".bak";
            _tempPath = path + ".tmp";
        }

        public string ReadPrimary() => ReadFile(_path);
        public string ReadBackup() => ReadFile(_backupPath);

        public bool Write(string contents)
        {
            LastError = string.Empty;
            try
            {
                string directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                File.WriteAllText(_tempPath, contents ?? string.Empty);

                if (File.Exists(_path))
                {
                    // Atomic on the same volume; the old file becomes the backup.
                    File.Replace(_tempPath, _path, _backupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(_tempPath, _path);
                }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException)
            {
                LastError = e.Message;
                // Some file systems do not support Replace; fall back to copy + overwrite.
                try
                {
                    if (File.Exists(_path)) File.Copy(_path, _backupPath, overwrite: true);
                    File.Copy(_tempPath, _path, overwrite: true);
                    File.Delete(_tempPath);
                    LastError = string.Empty;
                    return true;
                }
                catch (Exception fallback) when (fallback is IOException || fallback is UnauthorizedAccessException)
                {
                    LastError = fallback.Message;
                    return false;
                }
            }
        }

        private string ReadFile(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                LastError = e.Message;
                return null;
            }
        }
    }
}
