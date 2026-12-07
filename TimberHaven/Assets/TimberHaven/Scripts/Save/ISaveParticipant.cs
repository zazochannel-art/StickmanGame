namespace TimberHaven.Save
{
    /// <summary>
    /// A scene object that keeps its own state in the save (the backpack, a sawmill...).
    /// It reads <see cref="GameManager.Loaded"/> in Start and registers itself to be written.
    /// </summary>
    public interface ISaveParticipant
    {
        void WriteTo(SaveData data);
    }
}
