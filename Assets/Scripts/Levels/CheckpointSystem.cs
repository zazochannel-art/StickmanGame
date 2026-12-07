using System;
using EchoRun.Player;
using EchoRun.SaveSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace EchoRun.Levels
{
    /// <summary>
    /// Tracks the furthest checkpoint reached in this level, moves the player's respawn point there,
    /// and stores it in the save so "Continue" (or a restart from the pause menu) starts there.
    /// The stored checkpoint is cleared when the level is completed or restarted from the beginning.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CheckpointSystem : MonoBehaviour
    {
        [SerializeField] private LevelController level;
        [SerializeField] private PlayerMotor player;
        [Tooltip("Optional. Snaps the camera instead of letting it fly across the level after a restore.")]
        [SerializeField] private CinemachineCamera followCamera;
        [Tooltip("All checkpoints of the level. Indices should be unique.")]
        [SerializeField] private Checkpoint[] checkpoints = new Checkpoint[0];

        /// <summary>Raised when a new checkpoint is reached during play (not when restored on load).</summary>
        public event Action<Checkpoint> CheckpointReached;

        /// <summary>Index of the current checkpoint, or -1 if none was reached.</summary>
        public int CurrentIndex { get; private set; } = -1;

        private PlayerFallRecovery _fallRecovery;
        private bool _configured;

        private void Awake()
        {
            if (level == null) level = FindFirstObjectByType<LevelController>();
            if (player == null) player = FindFirstObjectByType<PlayerMotor>();
            if (level == null || player == null)
            {
                Debug.LogError($"{nameof(CheckpointSystem)} '{name}': Level and Player are required.", this);
                return;
            }

            _fallRecovery = player.GetComponent<PlayerFallRecovery>();
            if (_fallRecovery == null)
                Debug.LogWarning($"{nameof(CheckpointSystem)}: the player has no {nameof(PlayerFallRecovery)}; checkpoints will only be saved, not used for falls.", this);

            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] == null) continue;
                checkpoints[i].Bind(this);
                checkpoints[i].SetVisualActive(false);
            }
            _configured = true;
        }

        private void Start()
        {
            // Online co-op starts every player at their assigned spawn; saved single-player checkpoints do not apply.
            if (!_configured || NetworkSessionBridge.IsOnline) return;
            int saved = SaveService.Data.GetCheckpoint(level.LevelId);
            if (saved < 0) return;

            Checkpoint checkpoint = FindByIndex(saved);
            if (checkpoint == null)
            {
                // The level changed since the save was written; start from the beginning.
                SaveService.Data.ClearCheckpoint(level.LevelId);
                SaveService.MarkDirty();
                return;
            }

            Activate(checkpoint);
            level.RestoreElapsedTime(SaveService.Data.GetCheckpointTime(level.LevelId));
            Transform spawn = checkpoint.SpawnPoint;
            Vector3 delta = spawn.position - player.transform.position;
            player.Teleport(spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
            if (followCamera != null) followCamera.OnTargetObjectWarped(player.transform, delta);
        }

        /// <summary>Called by a <see cref="Checkpoint"/> trigger.</summary>
        internal void Reach(Checkpoint checkpoint)
        {
            if (!_configured || checkpoint == null || level.IsCompleted) return;
            if (checkpoint.Index <= CurrentIndex) return;

            Activate(checkpoint);
            if (!NetworkSessionBridge.IsOnline && SaveService.Data.TrySetCheckpoint(level.LevelId, checkpoint.Index, level.ElapsedTime))
            {
                SaveService.MarkDirty();
                SaveService.Save();
            }
            CheckpointReached?.Invoke(checkpoint);
        }

        /// <summary>
        /// Forgets the checkpoint reached in this run (flags back to idle). The caller sets the new
        /// respawn point. Used by the online co-op restart, which does not reload the scene.
        /// </summary>
        public void ResetProgress()
        {
            CurrentIndex = -1;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] != null) checkpoints[i].SetVisualActive(false);
            }
        }

        /// <summary>Forgets the stored checkpoint so the next load starts at the level start.</summary>
        public void ClearSavedCheckpoint()
        {
            if (level != null && SaveService.Data.ClearCheckpoint(level.LevelId)) SaveService.MarkDirty();
        }

        private void Activate(Checkpoint checkpoint)
        {
            CurrentIndex = checkpoint.Index;
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] != null) checkpoints[i].SetVisualActive(checkpoints[i].Index <= CurrentIndex);
            }
            if (_fallRecovery != null)
            {
                Transform spawn = checkpoint.SpawnPoint;
                _fallRecovery.SetRespawnPoint(spawn.position, Quaternion.Euler(0f, spawn.eulerAngles.y, 0f));
            }
        }

        private Checkpoint FindByIndex(int index)
        {
            for (int i = 0; i < checkpoints.Length; i++)
            {
                if (checkpoints[i] != null && checkpoints[i].Index == index) return checkpoints[i];
            }
            return null;
        }
    }
}
