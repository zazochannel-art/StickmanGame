using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>Supplies the time that drives moving platforms (e.g. the network's shared server time).</summary>
    public interface IPlatformClockSource
    {
        /// <summary>False while the source cannot give a time (e.g. not connected).</summary>
        bool IsAvailable { get; }
        double Now { get; }
    }

    /// <summary>
    /// The clock moving platforms follow. Single-player: time since the level loaded (scaled, so
    /// platforms freeze with the pause menu). Online co-op sets <see cref="Source"/> to the shared
    /// server time so platforms are in the same place on every device.
    /// </summary>
    public static class PlatformClock
    {
        public static IPlatformClockSource Source { get; set; }

        public static double Now => Source != null && Source.IsAvailable ? Source.Now : Time.timeSinceLevelLoadAsDouble;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Source = null;
    }
}
