using EchoRun.Player;
using UnityEngine;

namespace EchoRun.Levels
{
    /// <summary>
    /// Trigger volume that becomes the player's respawn point when the player (not the Echo) walks
    /// through it. Checkpoints only move forward: <see cref="index"/> must increase along the level.
    /// The respawn pose is <see cref="spawnPoint"/> (or this transform), so place it on solid ground.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [DisallowMultipleComponent]
    public sealed class Checkpoint : MonoBehaviour
    {
        [Tooltip("Order along the level, starting at 0. Reaching a lower index than the current one does nothing.")]
        [SerializeField, Min(0)] private int index;

        [Tooltip("Where the player respawns. Its forward direction is the facing after respawn. Empty = this transform.")]
        [SerializeField] private Transform spawnPoint;

        [Tooltip("Optional renderer that switches to Active Material once reached (e.g. a flag).")]
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material inactiveMaterial;
        [SerializeField] private Material activeMaterial;

        private CheckpointSystem _system;

        public int Index => index;
        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

        private void Awake()
        {
            Collider c = GetComponent<Collider>();
            if (!c.isTrigger) c.isTrigger = true;
        }

        /// <summary>Called by <see cref="CheckpointSystem"/> when it registers this checkpoint.</summary>
        internal void Bind(CheckpointSystem system) => _system = system;

        public void SetVisualActive(bool active)
        {
            if (indicator == null) return;
            Material m = active ? activeMaterial : inactiveMaterial;
            if (m != null) indicator.sharedMaterial = m;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_system == null) return;
            if (other.GetComponentInParent<PlayerMotor>() == null) return;
            _system.Reach(this);
        }
    }
}
