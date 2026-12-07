using System;
using UnityEngine;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Small shared state between UI and gameplay helpers that must not know about each other:
    /// whether a full-screen menu is open (cursor must be free) and whether on-screen touch
    /// controls are in use (cursor must never be locked, camera is driven by touch drags).
    /// </summary>
    public static class GameUiState
    {
        private static int _openMenus;

        public static bool MenuOpen => _openMenus > 0;
        public static bool TouchControlsActive { get; private set; }

        /// <summary>Raised when <see cref="MenuOpen"/> or <see cref="TouchControlsActive"/> changes.</summary>
        public static event Action Changed;

        /// <summary>Call with true when a menu opens and false when it closes (calls are counted).</summary>
        public static void SetMenuOpen(bool open)
        {
            bool before = MenuOpen;
            _openMenus = Mathf.Max(0, _openMenus + (open ? 1 : -1));
            if (before != MenuOpen) Changed?.Invoke();
        }

        public static void SetTouchControlsActive(bool active)
        {
            if (TouchControlsActive == active) return;
            TouchControlsActive = active;
            Changed?.Invoke();
        }

        /// <summary>Clears menu state; called when a scene is loaded so a destroyed menu cannot leave it stuck.</summary>
        public static void ResetForSceneLoad()
        {
            bool changed = _openMenus != 0;
            _openMenus = 0;
            if (changed) Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _openMenus = 0;
            TouchControlsActive = false;
            Changed = null;
        }
    }
}
