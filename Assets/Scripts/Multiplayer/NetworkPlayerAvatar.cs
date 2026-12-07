using System;
using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.Player;
using Unity.Netcode;
using UnityEngine;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// A player's presence in the network game. Every device keeps controlling its own local
    /// stickman exactly as in single-player; this object mirrors it for everybody else:
    /// - on the owner it copies the local player's position and state every frame (an
    ///   owner-authority NetworkTransform sends it) and stays invisible;
    /// - on other devices it shows a coloured stickman and has a trigger capsule, so the host's
    ///   pressure plates feel it (<see cref="IPlateOccupant"/>).
    /// Owner-authoritative movement is acceptable here because co-op is played between friends
    /// (no anti-cheat requirement) and it keeps your own controls instant on any connection.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetworkPlayerAvatar : NetworkBehaviour, IStickmanMotionSource, IPlateOccupant
    {
        [Tooltip("Root of the stickman visual (hidden on the owner's device).")]
        [SerializeField] private GameObject visualRoot;
        [Tooltip("Trigger capsule used by pressure plates on the host.")]
        [SerializeField] private Collider plateCollider;
        [Tooltip("Stickman material per slot (player 1..4).")]
        [SerializeField] private Material[] slotMaterials = new Material[0];
        [SerializeField] private float runSpeed = 6f;

        [Flags]
        private enum StateFlags : byte
        {
            None = 0,
            Grounded = 1,
            Dashing = 2,
        }

        /// <summary>The local player's avatar (owned by this device), or null.</summary>
        public static NetworkPlayerAvatar Local { get; private set; }

        public int Slot => _slot.Value;

        // Written by the host before spawn, read by everyone.
        private readonly NetworkVariable<int> _slot = new NetworkVariable<int>(0);
        // Written by the owner: grounded / dashing, for remote animation.
        private readonly NetworkVariable<byte> _flags = new NetworkVariable<byte>(
            (byte)StateFlags.Grounded, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private PlayerMotor _localMotor;
        private AvatarMotion _motion;

        // ------------------------------------------------------------------ IStickmanMotionSource (remote animation)

        public float HorizontalSpeed => _motion.Speed;
        public bool IsGrounded => (_flags.Value & (byte)StateFlags.Grounded) != 0;
        public bool IsDashing => (_flags.Value & (byte)StateFlags.Dashing) != 0;
        public float RunSpeed => runSpeed;
        public event Action<bool> Jumped;

        // ------------------------------------------------------------------ IPlateOccupant

        public bool CanPressPlates => IsSpawned && !IsOwner;
        public bool IsEchoOccupant => false;

        /// <summary>Host only, before spawning.</summary>
        public void SetSlotOnServer(int slot) => _slot.Value = slot;

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                Local = this;
                SetVisible(false);
                BindLocalPlayer();
            }
            else
            {
                SetVisible(true);
                ApplySlotMaterial(visualRoot);
                _motion.Reset(transform.position);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Local == this) Local = null;
            if (_localMotor != null) _localMotor.Jumped -= OnLocalJumped;
            _localMotor = null;
        }

        private void BindLocalPlayer()
        {
            LevelController level = CoopLevelManager.Instance != null ? CoopLevelManager.Instance.Level : FindFirstObjectByType<LevelController>();
            _localMotor = level != null && level.PlayerInput != null ? level.PlayerInput.GetComponent<PlayerMotor>() : FindFirstObjectByType<PlayerMotor>();
            if (_localMotor == null)
            {
                Debug.LogError("[Echo Run] Co-op: no local player found in the level.", this);
                return;
            }
            _localMotor.Jumped += OnLocalJumped;

            // Move the local stickman to the start position the host assigned to this slot.
            if (CoopLevelManager.Instance != null)
            {
                CoopLevelManager.Instance.GetSpawnPose(Slot, out Vector3 position, out Quaternion rotation);
                var fall = _localMotor.GetComponent<PlayerFallRecovery>();
                if (fall != null) fall.SetRespawnPoint(position, rotation);
                _localMotor.Teleport(position, rotation);
            }
            // Your own stickman uses your slot colour too, so everyone sees the same colours.
            ApplySlotMaterial(_localMotor.gameObject);
            transform.SetPositionAndRotation(_localMotor.transform.position, _localMotor.transform.rotation);
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsOwner)
            {
                if (_localMotor == null) return;
                Transform source = _localMotor.transform;
                transform.SetPositionAndRotation(source.position, source.rotation);
                var flags = StateFlags.None;
                if (_localMotor.IsGrounded) flags |= StateFlags.Grounded;
                if (_localMotor.IsDashing) flags |= StateFlags.Dashing;
                if (_flags.Value != (byte)flags) _flags.Value = (byte)flags;
            }
            else
            {
                _motion.Update(transform.position, Time.deltaTime);
            }
        }

        private void OnLocalJumped(bool airJump)
        {
            if (IsSpawned && IsOwner) JumpedRpc(airJump);
        }

        // One-shot cosmetic event: sent to the others, not stored as state.
        [Rpc(SendTo.NotOwner, Delivery = RpcDelivery.Unreliable)]
        private void JumpedRpc(bool airJump) => Jumped?.Invoke(airJump);

        private void SetVisible(bool visible)
        {
            if (visualRoot != null) visualRoot.SetActive(visible);
            if (plateCollider != null) plateCollider.enabled = visible;
        }

        private void ApplySlotMaterial(GameObject root)
        {
            int slot = Slot;
            if (root == null || slot <= 0 || slot >= slotMaterials.Length || slotMaterials[slot] == null) return;
            Material material = slotMaterials[slot];
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                // Only recolour the stickman body, not effects that use other materials.
                if (r.sharedMaterial == slotMaterials[0]) r.sharedMaterial = material;
            }
        }
    }
}
