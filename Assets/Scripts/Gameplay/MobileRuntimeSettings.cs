using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>App-wide runtime settings for phones, applied once before the first scene loads.</summary>
    public static class MobileRuntimeSettings
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            // The game is played with touch controls that may be idle for a while (watching the Echo):
            // do not let the screen dim and lock mid-level.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // Landscape only (also set in Player Settings by the Milestone 6 setup).
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
        }
    }
}
