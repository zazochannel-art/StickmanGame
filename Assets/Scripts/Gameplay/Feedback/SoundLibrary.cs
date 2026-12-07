using System;
using UnityEngine;

namespace EchoRun.Gameplay.Feedback
{
    /// <summary>
    /// Every sound effect: either a real <see cref="AudioClip"/> (when you have one) or a synthesized
    /// placeholder made from <see cref="SfxRecipe"/>. Create via Assets > Create > Echo Run > Sound Library
    /// (the Milestone 6 setup creates one with defaults).
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Echo Run/Sound Library")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SfxId id;
            [Tooltip("Optional real sound. If empty, the recipe below is synthesized at startup.")]
            public AudioClip clip;
            public SfxRecipe recipe;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Random pitch variation (+/-) so repeated sounds do not feel mechanical.")]
            [Range(0f, 0.3f)] public float pitchJitter = 0.05f;
            [Tooltip("Minimum seconds between two plays of this sound.")]
            [Min(0f)] public float cooldown = 0.03f;
        }

        [Tooltip("Sample rate for synthesized sounds. 22050 Hz is plenty for effects and halves memory.")]
        public int sampleRate = 22050;
        public Entry[] entries = new Entry[0];

        public Entry Find(SfxId id)
        {
            if (entries == null) return null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && entries[i].id == id) return entries[i];
            }
            return null;
        }

        /// <summary>The placeholder sound set used by the setup tool and as a fallback.</summary>
        public static Entry[] CreateDefaults()
        {
            return new[]
            {
                E(SfxId.Jump, SfxRecipe.Make(SfxWave.Square, 280f, 560f, 0.12f, 0.35f, 2f)),
                E(SfxId.DoubleJump, SfxRecipe.Make(SfxWave.Square, 420f, 900f, 0.14f, 0.35f, 2f)),
                E(SfxId.Dash, SfxRecipe.Make(SfxWave.Noise, 1f, 1f, 0.2f, 0.45f, 2.5f, attack: 0.02f)),
                E(SfxId.Land, SfxRecipe.Make(SfxWave.Sine, 140f, 60f, 0.1f, 0.6f, 2f, noiseMix: 0.5f), 0.8f),
                E(SfxId.EchoRecordStart, SfxRecipe.Make(SfxWave.Sine, 600f, 1000f, 0.18f, 0.5f, 1.2f)),
                E(SfxId.EchoRelease, SfxRecipe.Make(SfxWave.Triangle, 900f, 450f, 0.35f, 0.55f, 1.2f)),
                E(SfxId.EchoDelete, SfxRecipe.Make(SfxWave.Triangle, 500f, 150f, 0.2f, 0.5f, 1.5f, noiseMix: 0.3f)),
                E(SfxId.PlatePress, SfxRecipe.Make(SfxWave.Square, 220f, 330f, 0.1f, 0.3f, 1.5f)),
                E(SfxId.PlateRelease, SfxRecipe.Make(SfxWave.Square, 330f, 200f, 0.1f, 0.25f, 1.5f)),
                E(SfxId.Checkpoint, SfxRecipe.Make(SfxWave.Triangle, 660f, 1320f, 0.35f, 0.55f, 1f)),
                E(SfxId.LevelComplete, SfxRecipe.Make(SfxWave.Triangle, 520f, 1560f, 0.8f, 0.6f, 0.8f)),
                E(SfxId.UiClick, SfxRecipe.Make(SfxWave.Sine, 1200f, 900f, 0.04f, 0.35f, 1.5f), 0.7f, 0f),
            };
        }

        private static Entry E(SfxId id, SfxRecipe recipe, float volume = 1f, float jitter = 0.05f)
        {
            return new Entry { id = id, recipe = recipe, volume = volume, pitchJitter = jitter };
        }
    }
}
