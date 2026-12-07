using EchoRun.Gameplay;
using Unity.Netcode;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// Moving platforms follow the network's server time while online, so every device shows
    /// them in the same place (each device computes the position itself; nothing is sent).
    /// </summary>
    public sealed class NetworkPlatformClock : IPlatformClockSource
    {
        public static readonly NetworkPlatformClock Instance = new NetworkPlatformClock();

        public bool IsAvailable
        {
            get
            {
                NetworkManager nm = NetworkManager.Singleton;
                return nm != null && nm.IsListening;
            }
        }

        public double Now => NetworkManager.Singleton.ServerTime.Time;
    }
}
