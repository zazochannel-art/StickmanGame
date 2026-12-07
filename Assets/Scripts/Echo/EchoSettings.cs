using UnityEngine;

namespace EchoRun.Echo
{
    /// <summary>
    /// Tuning for the Echo Clone mechanic.
    /// Create via: Assets > Create > Echo Run > Echo Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "EchoSettings", menuName = "Echo Run/Echo Settings")]
    public sealed class EchoSettings : ScriptableObject
    {
        [Tooltip("Longest recording in seconds. Recording stops automatically at this length.")]
        [Min(0.1f)] public float maxRecordDuration = 5f;

        [Tooltip("Recorded samples per second. Playback interpolates between samples, so 30-60 is plenty.")]
        [Range(10, 120)] public int sampleRate = 50;

        [Tooltip("Recordings shorter than this are discarded (accidental double taps).")]
        [Min(0f)] public float minRecordDuration = 0.25f;

        [Tooltip("When recording stops, move the player back to where the recording started, so the Echo and the player start together.")]
        public bool returnPlayerToRecordStart = true;

        [Tooltip("Replay the recording again from the start when it ends. If off, the Echo holds its final pose (keeps standing on a plate).")]
        public bool loopPlayback = false;

        [Tooltip("Delay in seconds between the end of recording and the start of the Echo's playback.")]
        [Min(0f)] public float playbackStartDelay = 0.15f;

        /// <summary>Buffer size needed for the longest recording, including the first and final samples.</summary>
        public int FrameCapacity => Mathf.CeilToInt(maxRecordDuration * sampleRate) + 2;

        public float SampleInterval => 1f / Mathf.Max(1, sampleRate);
    }
}
