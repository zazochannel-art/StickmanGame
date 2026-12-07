namespace EchoRun.Levels
{
    /// <summary>
    /// What level flow needs from an online co-op session. The gameplay assembly does not reference
    /// the netcode packages; the multiplayer assembly implements this and registers itself in
    /// <see cref="NetworkSessionBridge.Current"/>. When no session runs, everything stays single-player.
    /// </summary>
    public interface INetworkSessionBridge
    {
        /// <summary>True while connected to a co-op game (as host or client).</summary>
        bool IsOnline { get; }

        bool IsHost { get; }

        /// <summary>The local player reached the goal: the host completes the level for everyone.</summary>
        void ReportGoalReached(float time);

        /// <summary>Asks the host to restart the level for all players.</summary>
        void RequestRestartForEveryone();

        /// <summary>Host only: loads a level for all players. Returns false on clients.</summary>
        bool LoadLevel(string sceneName);

        /// <summary>Leaves the co-op game and returns to the main menu.</summary>
        void LeaveToMainMenu(string mainMenuScene);
    }

    public static class NetworkSessionBridge
    {
        public static INetworkSessionBridge Current { get; set; }

        public static bool IsOnline => Current != null && Current.IsOnline;

        /// <summary>Why the last online game ended unexpectedly; the main menu shows it once. Empty if none.</summary>
        public static string LastDisconnectMessage { get; set; } = string.Empty;
    }
}
