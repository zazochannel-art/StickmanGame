using Unity.Netcode;
using UnityEngine;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// The NetworkManager lives in the main menu scene and keeps itself alive across scenes
    /// (DontDestroyOnLoad). Returning to the menu would create a second one; this removes the
    /// newcomer before its NetworkManager wakes up. Put it on the NetworkManager's GameObject.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class NetworkManagerGuard : MonoBehaviour
    {
        private void Awake()
        {
            NetworkManager existing = NetworkManager.Singleton;
            if (existing != null && existing.gameObject != gameObject)
            {
                // Deactivating first stops the other components' Awake/OnEnable from running.
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}
