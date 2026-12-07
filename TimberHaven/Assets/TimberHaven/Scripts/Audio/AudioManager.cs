using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Audio
{
    /// <summary>
    /// Plays the short sound effects through a few reused AudioSources. Sounds come from
    /// <see cref="SfxSynth"/> unless a recorded clip is assigned in the Inspector.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [System.Serializable]
        public struct ClipOverride
        {
            public SfxId id;
            public AudioClip clip;
        }

        public static AudioManager Instance { get; private set; }

        [SerializeField, Range(1, 16)] private int voices = 8;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
        [Tooltip("Same sound can't start again sooner than this, so fast selling doesn't become noise.")]
        [SerializeField, Min(0f)] private float minRepeatSeconds = 0.045f;
        [SerializeField] private ClipOverride[] overrides = new ClipOverride[0];

        private readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>();
        private readonly Dictionary<SfxId, float> _lastPlayed = new Dictionary<SfxId, float>();
        private AudioSource[] _sources;
        private int _next;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
            {
                var data = SfxSynth.Make(id);
                var clip = AudioClip.Create("sfx_" + id, data.Length, 1, SfxSynth.SampleRate, false);
                clip.SetData(data, 0);
                _clips[id] = clip;
            }
            foreach (var o in overrides)
                if (o.clip) _clips[o.id] = o.clip;

            _sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sources[i] = src;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(SfxId id, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (!GameSettings.SoundOn || volume <= 0.01f || _sources == null) return;
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out var last) && now - last < minRepeatSeconds) return;
            _lastPlayed[id] = now;

            var src = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.PlayOneShot(_clips[id], Mathf.Clamp01(volume) * masterVolume);
        }
    }
}
