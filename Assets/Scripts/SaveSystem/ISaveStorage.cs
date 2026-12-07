namespace EchoRun.SaveSystem
{
    /// <summary>Where the save text lives. A file on device now; cloud save could implement it later.</summary>
    public interface ISaveStorage
    {
        /// <summary>Returns the main save text, or null if there is none or it cannot be read.</summary>
        string ReadPrimary();

        /// <summary>Returns the previous save (kept by <see cref="Write"/>), or null.</summary>
        string ReadBackup();

        /// <summary>Stores the text, keeping the previous save as the backup. Returns false on failure.</summary>
        bool Write(string contents);
    }
}
