namespace EchoRun.Gameplay
{
    /// <summary>
    /// Lets objects other than the local player and the local Echo press pressure plates, e.g. the
    /// network stand-ins of other players and their Echo clones in co-op. Put it on a component of
    /// the object (or a parent of its collider).
    /// </summary>
    public interface IPlateOccupant
    {
        /// <summary>False while the occupant should be ignored (hidden, not spawned yet).</summary>
        bool CanPressPlates { get; }

        /// <summary>True for Echo clones (plates with Accept Echo), false for players (plates with Accept Player).</summary>
        bool IsEchoOccupant { get; }
    }
}
