using EchoRun.Gameplay;
using EchoRun.Levels;
using Unity.Netcode;
using UnityEngine;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// Per-level co-op rules, placed in the level scene as a NetworkObject. Does nothing offline.
    /// The host (server) is the single authority for shared state:
    /// - spawns one player stand-in and one Echo stand-in per connected player, with a slot
    ///   (spawn point + colour) it assigns;
    /// - evaluates every pressure plate (it sees all players and Echo clones) and replicates the
    ///   result as a bit mask; clients only apply it, so bridges and doors match on every device;
    /// - completes or restarts the level for everyone when a player asks.
    /// Each player still moves its own stickman locally (owner authority); see <see cref="NetworkPlayerAvatar"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoopLevelManager : NetworkBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private LevelCatalog catalog;
        [Tooltip("Plates in this level, in a fixed order (at most 32). Their state is decided by the host.")]
        [SerializeField] private PressurePlate[] plates = new PressurePlate[0];
        [Tooltip("Start position per slot (player 1..4). Their forward direction is the starting facing.")]
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [SerializeField] private NetworkObject playerAvatarPrefab;
        [SerializeField] private NetworkObject echoAvatarPrefab;

        public static CoopLevelManager Instance { get; private set; }

        public LevelCatalog Catalog => catalog;
        public LevelController Level => level;

        private readonly NetworkVariable<int> _plateMask = new NetworkVariable<int>(0);
        private CoopSlots _slots;
        private bool _completed;

        private void Awake()
        {
            if (level == null) level = FindFirstObjectByType<LevelController>();
            if (plates.Length > BitMask32.MaxBits)
                Debug.LogWarning($"{nameof(CoopLevelManager)}: only the first {BitMask32.MaxBits} plates are synchronised.", this);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            PlatformClock.Source = NetworkPlatformClock.Instance;
            if (IsServer)
            {
                _slots = new CoopSlots(Mathf.Max(1, spawnPoints.Length));
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
                foreach (ulong clientId in NetworkManager.ConnectedClientsIds) SpawnAvatars(clientId);
            }
            else
            {
                // Clients show what the host decided.
                for (int i = 0; i < plates.Length; i++)
                {
                    if (plates[i] != null) plates[i].ExternalControl = true;
                }
                _plateMask.OnValueChanged += OnPlateMaskChanged;
                OnPlateMaskChanged(0, _plateMask.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            if (PlatformClock.Source == NetworkPlatformClock.Instance) PlatformClock.Source = null;
            if (IsServer && NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            _plateMask.OnValueChanged -= OnPlateMaskChanged;
            for (int i = 0; i < plates.Length; i++)
            {
                if (plates[i] != null) plates[i].ExternalControl = false;
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            int mask = 0;
            int count = Mathf.Min(plates.Length, BitMask32.MaxBits);
            for (int i = 0; i < count; i++)
            {
                if (plates[i] != null && plates[i].IsPressed) mask = BitMask32.Set(mask, i, true);
            }
            // Writing only on change keeps network traffic to a few bytes per plate change.
            if (mask != _plateMask.Value) _plateMask.Value = mask;
        }

        // ------------------------------------------------------------------ spawn / slots

        /// <summary>Spawn pose for a slot (falls back to the first spawn point, then this transform).</summary>
        public void GetSpawnPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            Transform t = slot >= 0 && slot < spawnPoints.Length && spawnPoints[slot] != null ? spawnPoints[slot]
                : spawnPoints.Length > 0 && spawnPoints[0] != null ? spawnPoints[0] : transform;
            position = t.position;
            rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
        }

        private void OnClientConnected(ulong clientId) => SpawnAvatars(clientId);

        private void OnClientDisconnected(ulong clientId)
        {
            // Their stand-ins are owned by them and despawn with them; just free the slot.
            _slots?.Release(clientId);
        }

        private void SpawnAvatars(ulong clientId)
        {
            if (_slots.SlotOf(clientId) >= 0) return; // already spawned
            int slot = _slots.Assign(clientId);
            if (slot < 0)
            {
                Debug.LogWarning($"[Echo Run] No free co-op slot for client {clientId}; disconnecting it.");
                NetworkManager.DisconnectClient(clientId, "The game is full.");
                return;
            }
            if (playerAvatarPrefab == null || echoAvatarPrefab == null)
            {
                Debug.LogError($"{nameof(CoopLevelManager)}: avatar prefabs are not assigned.", this);
                return;
            }

            GetSpawnPose(slot, out Vector3 position, out Quaternion rotation);

            NetworkObject player = Instantiate(playerAvatarPrefab, position, rotation);
            player.GetComponent<NetworkPlayerAvatar>().SetSlotOnServer(slot);
            player.SpawnAsPlayerObject(clientId, destroyWithScene: true);

            NetworkObject echo = Instantiate(echoAvatarPrefab, position, rotation);
            echo.SpawnWithOwnership(clientId, destroyWithScene: true);
        }

        // ------------------------------------------------------------------ plates

        private void OnPlateMaskChanged(int previous, int current)
        {
            int count = Mathf.Min(plates.Length, BitMask32.MaxBits);
            for (int i = 0; i < count; i++)
            {
                if (plates[i] != null) plates[i].SetPressedExternally(BitMask32.Get(current, i));
            }
        }

        // ------------------------------------------------------------------ finish / restart

        /// <summary>Called on the device whose player reached the goal.</summary>
        public void ReportGoalReached(float time)
        {
            if (IsSpawned) GoalReachedRpc(time);
        }

        /// <summary>Any player may ask; the host restarts the level for everyone.</summary>
        public void RequestRestart()
        {
            if (IsSpawned) RestartRequestRpc();
        }

        [Rpc(SendTo.Server)]
        private void GoalReachedRpc(float time)
        {
            if (_completed) return; // the first player to arrive finishes the level for the team
            _completed = true;
            LevelCompletedRpc(Mathf.Max(0f, time));
        }

        [Rpc(SendTo.Everyone)]
        private void LevelCompletedRpc(float time)
        {
            if (level != null) level.CompleteFromNetwork(time);
        }

        [Rpc(SendTo.Server)]
        private void RestartRequestRpc()
        {
            _completed = false;
            RestartRpc();
        }

        [Rpc(SendTo.Everyone)]
        private void RestartRpc()
        {
            if (level == null) return;
            if (IsServer)
            {
                // Latched plates would otherwise stay down after a restart (offline, a restart reloads the scene).
                for (int i = 0; i < plates.Length; i++)
                {
                    if (plates[i] != null) plates[i].ResetLatch();
                }
            }
            NetworkPlayerAvatar local = NetworkPlayerAvatar.Local;
            int slot = local != null ? local.Slot : 0;
            GetSpawnPose(slot, out Vector3 position, out Quaternion rotation);
            level.ResetRun(position, rotation);
        }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }
    }
}
