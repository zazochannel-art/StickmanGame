using UnityEngine;

namespace TimberHaven
{
    /// <summary>App-wide settings for phones, applied once before the first scene loads.</summary>
    public static class MobileRuntimeSettings
    {
        /// <summary>Android runs at 30 fps unless asked; 60 keeps walking and the camera smooth.</summary>
        public const int TargetFrameRate = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
            // Players often watch helpers work without touching the screen: don't let it dim and lock.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // Portrait only (also set in Player Settings by Timber Haven > Android > Apply Android Settings).
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;
        }
    }
}
