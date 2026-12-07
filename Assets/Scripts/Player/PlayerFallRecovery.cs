using UnityEngine;

namespace EchoRun.Player
{
    /// <summary>
    /// Returns the player to a respawn point after falling below a height. Milestone 4 replaces the
    /// fixed respawn point with the checkpoint system by calling <see cref="SetRespawnPoint"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    [DisallowMultipleComponent]
    public sealed class PlayerFallRecovery : MonoBehaviour
    {
        [Tooltip("Falling below this world Y triggers a respawn.")]
        [SerializeField] private float killHeight = -15f;

        [Tooltip("Optional respawn transform. If empty, the player's position at start is used.")]
        [SerializeField] private Transform respawnPoint;

        private PlayerMotor _motor;
        private Vector3 _respawnPosition;
        private Quaternion _respawnRotation;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            if (respawnPoint != null)
                SetRespawnPoint(respawnPoint.position, respawnPoint.rotation);
            else
                SetRespawnPoint(transform.position, transform.rotation);
        }

        private void LateUpdate()
        {
            if (transform.position.y < killHeight) Respawn();
        }

        public void SetRespawnPoint(Vector3 position, Quaternion rotation)
        {
            _respawnPosition = position;
            _respawnRotation = rotation;
        }

        public Vector3 RespawnPosition => _respawnPosition;
        public Quaternion RespawnRotation => _respawnRotation;

        public void Respawn() => _motor.Teleport(_respawnPosition, _respawnRotation);
    }
}
