using System;
using System.Threading.Tasks;
using EchoRun.Gameplay;
using EchoRun.Levels;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// Online co-op connection: signs in to Unity Gaming Services (anonymously), hosts a game that
    /// others join with a short code, or joins one. Traffic goes through Relay, so players on
    /// different home networks / mobile data connect without opening ports.
    ///
    /// The Multiplayer Services session starts Netcode for GameObjects itself (its default network
    /// handler): this class never calls StartHost/StartClient. The host then loads the level with
    /// the network scene manager and clients follow automatically.
    ///
    /// One instance, created on demand, kept across scenes. Registers as the level flow's
    /// <see cref="NetworkSessionBridge"/> so pause / restart / finish work online.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoopSession : MonoBehaviour, INetworkSessionBridge
    {
        public const int MaxPlayers = 4;
        private const float ConnectTimeoutSeconds = 20f;

        private static CoopSession _instance;

        /// <summary>The running instance, created if needed.</summary>
        public static CoopSession Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("CoopSession");
                    _instance = go.AddComponent<CoopSession>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        public ISession Session { get; private set; }
        public bool IsBusy { get; private set; }

        /// <summary>Progress text for the menu ("Signing in...", "Connecting...").</summary>
        public event Action<string> StatusChanged;

        private bool _leaving;
        private NetworkManager _subscribedManager;

        // ------------------------------------------------------------------ INetworkSessionBridge

        public bool IsOnline => Session != null && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        public bool IsHost => Session != null && Session.IsHost;

        public void ReportGoalReached(float time)
        {
            if (CoopLevelManager.Instance != null) CoopLevelManager.Instance.ReportGoalReached(time);
        }

        public void RequestRestartForEveryone()
        {
            if (CoopLevelManager.Instance != null) CoopLevelManager.Instance.RequestRestart();
        }

        public bool LoadLevel(string sceneName)
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer)
            {
                Debug.Log("[Echo Run] Only the host can change the level in co-op.");
                return false;
            }
            SceneLoader.PrepareForLoad();
            var status = nm.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"[Echo Run] Could not load '{sceneName}' for co-op: {status}. Is it in the Build Profile scene list?");
                return false;
            }
            return true;
        }

        public void LeaveToMainMenu(string mainMenuScene) => _ = LeaveAsync(mainMenuScene, string.Empty);

        // ------------------------------------------------------------------ lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            Unsubscribe();
            if (ReferenceEquals(NetworkSessionBridge.Current, this)) NetworkSessionBridge.Current = null;
            _instance = null;
        }

        /// <summary>Creates a co-op game and loads <paramref name="levelScene"/> for everyone. Returns an error message or null.</summary>
        public async Task<string> HostAsync(string levelScene)
        {
            if (IsBusy || Session != null) return "Already in a game.";
            IsBusy = true;
            try
            {
                string error = await EnsureSignedInAsync();
                if (error != null) return error;
                if (NetworkManager.Singleton == null) return "No NetworkManager in the scene. Rebuild the menus (Echo Run > Milestone 5).";

                Status("Creating game...");
                var options = new SessionOptions { MaxPlayers = MaxPlayers }.WithRelayNetwork();
                Session = await MultiplayerService.Instance.CreateSessionAsync(options);
                AttachSession();

                Status("Starting host...");
                if (!await WaitUntil(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening))
                {
                    await LeaveQuietlyAsync();
                    return "The network did not start. Check your internet connection and try again.";
                }

                Status("Loading level...");
                if (!LoadLevel(levelScene))
                {
                    await LeaveQuietlyAsync();
                    return $"Could not load '{levelScene}'.";
                }
                return null;
            }
            catch (Exception e)
            {
                await LeaveQuietlyAsync();
                return FriendlyError(e);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Joins a game by its code. The level loads automatically. Returns an error message or null.</summary>
        public async Task<string> JoinAsync(string code)
        {
            code = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (code.Length == 0) return "Enter the game code.";
            if (IsBusy || Session != null) return "Already in a game.";
            IsBusy = true;
            try
            {
                string error = await EnsureSignedInAsync();
                if (error != null) return error;
                if (NetworkManager.Singleton == null) return "No NetworkManager in the scene. Rebuild the menus (Echo Run > Milestone 5).";

                Status("Joining game...");
                Session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                AttachSession();

                Status("Connecting...");
                if (!await WaitUntil(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient))
                {
                    await LeaveQuietlyAsync();
                    return "Could not connect to the host.";
                }
                Status("Connected. Loading level...");
                return null;
            }
            catch (Exception e)
            {
                await LeaveQuietlyAsync();
                return FriendlyError(e);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task<string> EnsureSignedInAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    Status("Starting online services...");
                    await UnityServices.InitializeAsync();
                }
                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    Status("Signing in...");
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }
                return null;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return "Online services are not available. Check the internet connection and that the project is linked to Unity Cloud.";
            }
        }

        /// <summary>Called after a session is created or joined: hooks events and turns on online rules.</summary>
        private void AttachSession()
        {
            _leaving = false;
            NetworkSessionBridge.LastDisconnectMessage = string.Empty;
            NetworkSessionBridge.Current = this;
            GamePause.TimeFreezeAllowed = false;

            Session.RemovedFromSession += OnRemovedFromSession;
            Session.Deleted += OnRemovedFromSession;

            _subscribedManager = NetworkManager.Singleton;
            if (_subscribedManager != null) _subscribedManager.OnClientStopped += OnClientStopped;
        }

        private void Unsubscribe()
        {
            if (Session != null)
            {
                Session.RemovedFromSession -= OnRemovedFromSession;
                Session.Deleted -= OnRemovedFromSession;
            }
            if (_subscribedManager != null)
            {
                _subscribedManager.OnClientStopped -= OnClientStopped;
                _subscribedManager = null;
            }
        }

        private void OnClientStopped(bool wasHost)
        {
            if (_leaving) return;
            // The host left, the connection dropped, or the host removed us.
            string reason = NetworkManager.Singleton != null ? NetworkManager.Singleton.DisconnectReason : string.Empty;
            _ = LeaveAsync(MainMenuSceneName(), string.IsNullOrEmpty(reason) ? "Disconnected from the game." : "Disconnected: " + reason);
        }

        private void OnRemovedFromSession()
        {
            if (_leaving) return;
            _ = LeaveAsync(MainMenuSceneName(), "The game was closed.");
        }

        /// <summary>Leaves the session, stops networking and loads the main menu.</summary>
        private async Task LeaveAsync(string mainMenuScene, string message)
        {
            if (_leaving) return;
            _leaving = true;
            NetworkSessionBridge.LastDisconnectMessage = message ?? string.Empty;
            await LeaveQuietlyAsync();
            SceneLoader.PrepareForLoad();
            SceneManager.LoadScene(mainMenuScene);
        }

        private async Task LeaveQuietlyAsync()
        {
            _leaving = true;
            ISession session = Session;
            Unsubscribe();
            Session = null;
            if (ReferenceEquals(NetworkSessionBridge.Current, this)) NetworkSessionBridge.Current = null;
            GamePause.TimeFreezeAllowed = true;

            if (session != null)
            {
                try { await session.LeaveAsync(); }
                catch (Exception e) { Debug.LogWarning($"[Echo Run] Leaving the session failed: {e.Message}"); }
            }
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
        }

        private static async Task<bool> WaitUntil(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + ConnectTimeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) return false;
                await Task.Yield();
            }
            return true;
        }

        private void Status(string text)
        {
            Debug.Log("[Echo Run] " + text);
            StatusChanged?.Invoke(text);
        }

        private static string FriendlyError(Exception e)
        {
            Debug.LogException(e);
            string message = e.Message ?? string.Empty;
            if (message.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0) return "No game with that code.";
            if (message.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0) return "That game is full.";
            return "Connection failed: " + message;
        }

        private static string MainMenuSceneName()
        {
            CoopLevelManager level = CoopLevelManager.Instance;
            return level != null && level.Catalog != null ? level.Catalog.mainMenuScene : "MainMenu";
        }
    }
}
