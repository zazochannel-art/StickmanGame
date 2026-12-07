using System;
using System.Collections.Generic;

namespace EchoRun.SaveSystem
{
    /// <summary>When the on-screen touch controls are shown.</summary>
    public enum TouchControlsMode
    {
        /// <summary>Shown on phones and tablets, hidden on desktop and in the Editor.</summary>
        Auto = 0,
        AlwaysOn = 1,
        AlwaysOff = 2,
    }

    /// <summary>Player-facing options. Plain fields so JsonUtility can serialize them.</summary>
    [Serializable]
    public sealed class GameSettingsData
    {
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        /// <summary>Multiplier for camera rotation speed (mouse, gamepad and touch).</summary>
        public float cameraSensitivity = 1f;
        public bool invertCameraY;
        /// <summary>0..1, applied to AudioListener.volume.</summary>
        public float masterVolume = 1f;
        public TouchControlsMode touchControls = TouchControlsMode.Auto;
        /// <summary>30 or 60. Android defaults to 30 FPS if this is not set.</summary>
        public int targetFrameRate = 60;

        public void Sanitize()
        {
            if (float.IsNaN(cameraSensitivity)) cameraSensitivity = 1f;
            cameraSensitivity = Math.Clamp(cameraSensitivity, MinSensitivity, MaxSensitivity);
            if (float.IsNaN(masterVolume)) masterVolume = 1f;
            masterVolume = Math.Clamp(masterVolume, 0f, 1f);
            if (!Enum.IsDefined(typeof(TouchControlsMode), touchControls)) touchControls = TouchControlsMode.Auto;
            targetFrameRate = targetFrameRate <= 30 ? 30 : 60;
        }
    }

    /// <summary>Progress for one level.</summary>
    [Serializable]
    public sealed class LevelRecord
    {
        public string levelId;
        public bool completed;
        /// <summary>Best completion time in seconds, or a negative value if never completed.</summary>
        public float bestTime = -1f;

        public bool HasBestTime => completed && bestTime >= 0f;
    }

    /// <summary>The checkpoint the player last reached in an unfinished level.</summary>
    [Serializable]
    public sealed class CheckpointRecord
    {
        public string levelId = string.Empty;
        /// <summary>Checkpoint order index inside the level, or -1 for none.</summary>
        public int checkpointIndex = -1;
        /// <summary>Level timer value when the checkpoint was reached, so restarting there cannot shorten the run time.</summary>
        public float elapsedTime;

        public bool IsSet => !string.IsNullOrEmpty(levelId) && checkpointIndex >= 0;
    }

    /// <summary>Result of <see cref="SaveData.RecordCompletion"/>.</summary>
    public readonly struct CompletionResult
    {
        public readonly float Time;
        public readonly float BestTime;
        public readonly bool IsNewBest;
        public readonly bool IsFirstCompletion;

        public CompletionResult(float time, float bestTime, bool isNewBest, bool isFirstCompletion)
        {
            Time = time;
            BestTime = bestTime;
            IsNewBest = isNewBest;
            IsFirstCompletion = isFirstCompletion;
        }
    }

    /// <summary>
    /// Everything the game stores between sessions. Pure data plus rules; reading and writing the
    /// file is done by <see cref="SaveService"/>, so this class can be unit-tested.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public GameSettingsData settings = new GameSettingsData();
        public List<LevelRecord> levels = new List<LevelRecord>();
        public CheckpointRecord checkpoint = new CheckpointRecord();
        /// <summary>Level the player last started; the main menu's Continue button loads it.</summary>
        public string lastPlayedLevelId = string.Empty;

        /// <summary>Repairs missing or invalid values (old or hand-edited files). Call after loading.</summary>
        public void Sanitize()
        {
            if (settings == null) settings = new GameSettingsData();
            settings.Sanitize();
            if (levels == null) levels = new List<LevelRecord>();
            levels.RemoveAll(l => l == null || string.IsNullOrEmpty(l.levelId));
            for (int i = 0; i < levels.Count; i++)
            {
                LevelRecord l = levels[i];
                if (float.IsNaN(l.bestTime) || float.IsInfinity(l.bestTime) || !l.completed) l.bestTime = -1f;
            }
            if (checkpoint == null) checkpoint = new CheckpointRecord();
            if (checkpoint.levelId == null) checkpoint.levelId = string.Empty;
            if (checkpoint.checkpointIndex < 0) checkpoint.checkpointIndex = -1;
            if (float.IsNaN(checkpoint.elapsedTime) || float.IsInfinity(checkpoint.elapsedTime) || checkpoint.elapsedTime < 0f) checkpoint.elapsedTime = 0f;
            if (lastPlayedLevelId == null) lastPlayedLevelId = string.Empty;
            version = CurrentVersion;
        }

        public LevelRecord FindLevel(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return null;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].levelId == levelId) return levels[i];
            }
            return null;
        }

        public bool IsLevelCompleted(string levelId)
        {
            LevelRecord record = FindLevel(levelId);
            return record != null && record.completed;
        }

        /// <summary>
        /// Marks the level completed, keeps the fastest time and clears that level's checkpoint
        /// (the next run starts from the beginning).
        /// </summary>
        public CompletionResult RecordCompletion(string levelId, float time)
        {
            if (string.IsNullOrEmpty(levelId)) throw new ArgumentException("Level id is required.", nameof(levelId));
            if (float.IsNaN(time) || time < 0f) time = 0f;

            LevelRecord record = FindLevel(levelId);
            if (record == null)
            {
                record = new LevelRecord { levelId = levelId };
                levels.Add(record);
            }

            bool first = !record.completed;
            bool newBest = first || record.bestTime < 0f || time < record.bestTime;
            record.completed = true;
            if (newBest) record.bestTime = time;

            ClearCheckpoint(levelId);
            return new CompletionResult(time, record.bestTime, newBest, first);
        }

        /// <summary>
        /// Stores the checkpoint if it is further than the one already stored for this level.
        /// Returns true if the stored checkpoint changed.
        /// </summary>
        public bool TrySetCheckpoint(string levelId, int checkpointIndex, float elapsedTime)
        {
            if (string.IsNullOrEmpty(levelId) || checkpointIndex < 0) return false;
            if (checkpoint.levelId == levelId && checkpoint.checkpointIndex >= checkpointIndex) return false;
            checkpoint.levelId = levelId;
            checkpoint.checkpointIndex = checkpointIndex;
            checkpoint.elapsedTime = float.IsNaN(elapsedTime) || elapsedTime < 0f ? 0f : elapsedTime;
            return true;
        }

        /// <summary>Level time stored with the checkpoint, or 0 if the level has no stored checkpoint.</summary>
        public float GetCheckpointTime(string levelId) => GetCheckpoint(levelId) >= 0 ? checkpoint.elapsedTime : 0f;

        /// <summary>Returns the stored checkpoint index for the level, or -1.</summary>
        public int GetCheckpoint(string levelId)
        {
            return checkpoint.IsSet && checkpoint.levelId == levelId ? checkpoint.checkpointIndex : -1;
        }

        /// <summary>Clears the stored checkpoint if it belongs to this level. Returns true if something was cleared.</summary>
        public bool ClearCheckpoint(string levelId)
        {
            if (checkpoint.levelId != levelId || !checkpoint.IsSet) return false;
            checkpoint.levelId = string.Empty;
            checkpoint.checkpointIndex = -1;
            checkpoint.elapsedTime = 0f;
            return true;
        }
    }
}
