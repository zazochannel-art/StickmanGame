using System;
using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Global pause: stops game time and audio. Gameplay scripts that read input through callbacks
    /// (player, Echo) are disabled by <see cref="Levels.LevelController"/> while paused, because
    /// Input System callbacks still fire when Time.timeScale is 0.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        /// <summary>Raised when <see cref="IsPaused"/> changes.</summary>
        public static event Action<bool> Changed;

        public static void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            Changed?.Invoke(paused);
        }

        /// <summary>Unpauses without raising events. Called when loading a scene so time never stays frozen.</summary>
        public static void ResetForSceneLoad()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            Changed = null;
        }
    }
}
