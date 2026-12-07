using EchoRun.Gameplay;
using EchoRun.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoRun.Levels
{
    /// <summary>
    /// The only place that changes scenes. It unpauses the game, clears menu state and flushes the
    /// save first, so nothing (frozen time, a locked cursor, unsaved progress) leaks between scenes.
    /// </summary>
    public static class SceneLoader
    {
        public static bool LoadLevel(LevelEntry level)
        {
            if (level == null || string.IsNullOrEmpty(level.sceneName))
            {
                Debug.LogError("[Echo Run] Cannot load level: no level or scene name.");
                return false;
            }
            // Online, the host changes the level for everyone through the network scene manager.
            if (NetworkSessionBridge.IsOnline) return NetworkSessionBridge.Current.LoadLevel(level.sceneName);

            SaveService.Data.lastPlayedLevelId = level.levelId ?? string.Empty;
            SaveService.MarkDirty();
            return Load(level.sceneName);
        }

        public static bool LoadMainMenu(LevelCatalog catalog)
        {
            string scene = catalog != null && !string.IsNullOrEmpty(catalog.mainMenuScene) ? catalog.mainMenuScene : "MainMenu";
            if (NetworkSessionBridge.IsOnline)
            {
                PrepareForLoad();
                NetworkSessionBridge.Current.LeaveToMainMenu(scene);
                return true;
            }
            return Load(scene);
        }

        /// <summary>Reloads the active scene (restart). Checkpoints are restored from the save on load.</summary>
        public static bool ReloadCurrent()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex < 0)
            {
                Debug.LogError($"[Echo Run] Cannot restart: scene '{scene.name}' is not in the Build Profile scene list.");
                return false;
            }
            PrepareForLoad();
            SceneManager.LoadScene(scene.buildIndex);
            return true;
        }

        private static bool Load(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[Echo Run] Scene '{sceneName}' is not in the Build Profile scene list. " +
                               "Run Echo Run > Milestone 4 > Build Menus and Tutorial Level, or add it under File > Build Profiles.");
                return false;
            }
            PrepareForLoad();
            SceneManager.LoadScene(sceneName);
            return true;
        }

        /// <summary>Unpauses, clears menu state and flushes the save. Call before any scene change.</summary>
        public static void PrepareForLoad()
        {
            GamePause.ResetForSceneLoad();
            GameUiState.ResetForSceneLoad();
            SaveService.Save();
        }
    }
}
