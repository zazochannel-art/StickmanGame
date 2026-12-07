using System;
using EchoRun.Echo;
using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.Player;
using Unity.Netcode;
using UnityEngine;

namespace EchoRun.Multiplayer
{
    /// <summary>
    /// Mirrors a player's Echo clone for the other players, like <see cref="NetworkPlayerAvatar"/>
    /// does for the player. The owner copies its local clone's pose while the clone exists; other
    /// devices show a blue clone and the host's plates count it as an Echo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetworkEchoAvatar : NetworkBehaviour, IStickmanMotionSource, IPlateOccupant
    {
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Collider plateCollider;
        [SerializeField] private float runSpeed = 6f;

        // Owner-written: is the clone currently in the world.
        private readonly NetworkVariable<bool> _active = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> _grounded = new NetworkVariable<bool>(
            true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private EchoManager _localEchoManager;
        private AvatarMotion _motion;
        private bool _shownActive;

        public float HorizontalSpeed => _motion.Speed;
        public bool IsGrounded => _grounded.Value;
        public bool IsDashing => false;
        public float RunSpeed => runSpeed;
        // Echo jumps are not sent over the network (the clone's pose already shows them), so this event never fires.
        public event Action<bool> Jumped { add { } remove { } }

        public bool CanPressPlates => IsSpawned && !IsOwner && _active.Value;
        public bool IsEchoOccupant => true;

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                LevelController level = CoopLevelManager.Instance != null ? CoopLevelManager.Instance.Level : FindFirstObjectByType<LevelController>();
                _localEchoManager = level != null ? level.EchoManager : FindFirstObjectByType<EchoManager>();
                ShowRemote(false);
            }
            else
            {
                _active.OnValueChanged += OnActiveChanged;
                ShowRemote(_active.Value);
                _motion.Reset(transform.position);
            }
        }

        public override void OnNetworkDespawn()
        {
            _active.OnValueChanged -= OnActiveChanged;
        }

        private void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsOwner)
            {
                EchoPlayback echo = _localEchoManager != null ? _localEchoManager.ActiveEcho : null;
                bool active = echo != null && echo.gameObject.activeInHierarchy;
                if (active)
                {
                    transform.SetPositionAndRotation(echo.transform.position, echo.transform.rotation);
                    if (_grounded.Value != echo.IsGrounded) _grounded.Value = echo.IsGrounded;
                }
                if (_active.Value != active) _active.Value = active;
            }
            else if (_shownActive)
            {
                _motion.Update(transform.position, Time.deltaTime);
            }
        }

        private void OnActiveChanged(bool previous, bool current)
        {
            ShowRemote(current);
            if (current) _motion.Reset(transform.position);
        }

        private void ShowRemote(bool visible)
        {
            _shownActive = visible && !IsOwner;
            if (visualRoot != null) visualRoot.SetActive(_shownActive);
            if (plateCollider != null) plateCollider.enabled = _shownActive;
        }
    }
}
