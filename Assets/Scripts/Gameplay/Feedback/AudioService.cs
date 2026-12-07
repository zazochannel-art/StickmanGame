using System;
using UnityEngine;

namespace EchoRun.Gameplay.Feedback
{
    /// <summary>
    /// Plays sound effects through a small fixed pool of AudioSources (no AudioSource is created or
    /// destroyed during play). Placeholder sounds are synthesized once at startup from the
    /// <see cref="SoundLibrary"/>. Volume follows the player's settings through AudioListener.volume.
    ///
    /// Put one in the first scene (the setup tool puts one in every scene); the first one survives
    /// scene loads and later copies remove themselves.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioService : MonoBehaviour
    {
        [SerializeField] private SoundLibrary library;
        [Tooltip("How many sounds can play at the same time. The oldest is cut when all are busy.")]
        [SerializeField, Range(2, 16)] private int voices = 8;

        private static AudioService _instance;

        private AudioSource[] _sources;
        private float[] _startedAt;
        private AudioClip[] _clips;
        private float[] _volumes;
        private float[] _jitter;
        private float[] _cooldowns;
        private float[] _lastPlayed;

        public static bool Exists => _instance != null;

        /// <summary>Plays a sound if an AudioService exists. Safe to call from anywhere.</summary>
        public static void Play(SfxId id, float volumeScale = 1f)
        {
            if (_instance != null) _instance.PlayInternal(id, volumeScale);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);

            BuildClips();
            _sources = new AudioSource[voices];
            _startedAt = new float[voices];
            for (int i = 0; i < voices; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f; // 2D: these are feedback sounds for the local player
                s.loop = false;
                _sources[i] = s;
            }
        }

        private void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
            if (_clips == null) return;
            // Synthesized clips are runtime objects: free their memory.
            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] != null && _clips[i].name.StartsWith(SynthPrefix, StringComparison.Ordinal)) Destroy(_clips[i]);
            }
        }

        private const string SynthPrefix = "sfx_";

        private void BuildClips()
        {
            int count = 0;
            foreach (SfxId id in Enum.GetValues(typeof(SfxId))) count = Math.Max(count, (int)id + 1);
            _clips = new AudioClip[count];
            _volumes = new float[count];
            _jitter = new float[count];
            _cooldowns = new float[count];
            _lastPlayed = new float[count];
            for (int i = 0; i < count; i++) _lastPlayed[i] = float.NegativeInfinity;

            SoundLibrary.Entry[] entries = library != null && library.entries != null && library.entries.Length > 0
                ? library.entries
                : SoundLibrary.CreateDefaults();
            if (library == null) Debug.LogWarning($"{nameof(AudioService)}: no Sound Library assigned; using built-in placeholder sounds.", this);
            int sampleRate = library != null && library.sampleRate > 0 ? library.sampleRate : 22050;

            foreach (SoundLibrary.Entry e in entries)
            {
                if (e == null) continue;
                int index = (int)e.id;
                if (index < 0 || index >= count) continue;
                AudioClip clip = e.clip;
                if (clip == null)
                {
                    float[] samples = ProceduralSfx.Generate(e.recipe, sampleRate);
                    clip = AudioClip.Create(SynthPrefix + e.id, samples.Length, 1, sampleRate, false);
                    clip.SetData(samples, 0);
                }
                _clips[index] = clip;
                _volumes[index] = e.volume;
                _jitter[index] = e.pitchJitter;
                _cooldowns[index] = e.cooldown;
            }
        }

        private void PlayInternal(SfxId id, float volumeScale)
        {
            int index = (int)id;
            if (index < 0 || index >= _clips.Length || _clips[index] == null) return;

            float now = Time.unscaledTime;
            if (now - _lastPlayed[index] < _cooldowns[index]) return;
            _lastPlayed[index] = now;

            AudioSource source = PickVoice();
            source.clip = _clips[index];
            source.volume = Mathf.Clamp01(_volumes[index] * volumeScale);
            float j = _jitter[index];
            source.pitch = j > 0f ? 1f + UnityEngine.Random.Range(-j, j) : 1f;
            source.Play();
        }

        /// <summary>A free voice, or the one that started longest ago.</summary>
        private AudioSource PickVoice()
        {
            int oldest = 0;
            for (int i = 0; i < _sources.Length; i++)
            {
                if (!_sources[i].isPlaying)
                {
                    _startedAt[i] = Time.unscaledTime;
                    return _sources[i];
                }
                if (_startedAt[i] < _startedAt[oldest]) oldest = i;
            }
            _startedAt[oldest] = Time.unscaledTime;
            return _sources[oldest];
        }
    }
}
