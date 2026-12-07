using System;

namespace EchoRun.Gameplay.Feedback
{
    public enum SfxWave
    {
        Sine,
        Square,
        Triangle,
        Noise,
    }

    /// <summary>Parameters of one synthesized sound (a pitch sweep with a short fade in and a decaying tail).</summary>
    [Serializable]
    public struct SfxRecipe
    {
        public SfxWave wave;
        public float startFrequency;
        public float endFrequency;
        public float duration;
        /// <summary>Fade-in seconds (avoids a click at the start).</summary>
        public float attack;
        /// <summary>Higher = the sound dies away faster. 1 = linear fade.</summary>
        public float decayPower;
        /// <summary>0..1 noise blended into tonal waves (gives "air" to dashes and landings).</summary>
        public float noiseMix;
        /// <summary>0..1 peak level.</summary>
        public float gain;

        public static SfxRecipe Make(SfxWave wave, float startHz, float endHz, float duration, float gain = 0.6f,
            float decayPower = 1.5f, float noiseMix = 0f, float attack = 0.005f)
        {
            return new SfxRecipe
            {
                wave = wave, startFrequency = startHz, endFrequency = endHz, duration = duration,
                attack = attack, decayPower = decayPower, noiseMix = noiseMix, gain = gain,
            };
        }
    }

    /// <summary>
    /// Generates sound effect samples from a <see cref="SfxRecipe"/>, so the game has placeholder sounds
    /// without any audio files. Runs once per sound at startup (never during gameplay).
    /// Deterministic: the same recipe always gives the same samples. Pure logic, unit-tested.
    /// </summary>
    public static class ProceduralSfx
    {
        public const int MaxDurationSeconds = 3;

        public static int SampleCount(SfxRecipe r, int sampleRate)
        {
            float d = Clamp(r.duration, 0.01f, MaxDurationSeconds);
            return Math.Max(1, (int)(d * sampleRate));
        }

        /// <summary>Mono samples in -1..1.</summary>
        public static float[] Generate(SfxRecipe r, int sampleRate)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            int count = SampleCount(r, sampleRate);
            var samples = new float[count];

            float gain = Clamp(r.gain, 0f, 1f);
            float noiseMix = Clamp(r.noiseMix, 0f, 1f);
            float decayPower = Math.Max(0.1f, r.decayPower);
            int attackSamples = Math.Max(1, (int)(Math.Max(0f, r.attack) * sampleRate));
            float f0 = Math.Max(1f, r.startFrequency);
            float f1 = Math.Max(1f, r.endFrequency);

            double phase = 0.0; // in cycles; integrating frequency keeps the sweep smooth
            uint noiseState = 0x9E3779B9u;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                // Exponential sweep sounds natural (equal steps per octave).
                double freq = f0 * Math.Pow(f1 / f0, t);
                phase += freq / sampleRate;
                double p = phase - Math.Floor(phase);

                float noise = NextNoise(ref noiseState);
                float tone;
                switch (r.wave)
                {
                    case SfxWave.Square: tone = p < 0.5 ? 0.7f : -0.7f; break; // quieter: square is loud
                    case SfxWave.Triangle: tone = (float)(p < 0.5 ? 4.0 * p - 1.0 : 3.0 - 4.0 * p); break;
                    case SfxWave.Noise: tone = noise; break;
                    default: tone = (float)Math.Sin(2.0 * Math.PI * p); break;
                }
                float value = r.wave == SfxWave.Noise ? tone : tone * (1f - noiseMix) + noise * noiseMix;

                float envelope = (float)Math.Pow(1.0 - t, decayPower);
                if (i < attackSamples) envelope *= (float)i / attackSamples;
                samples[i] = Clamp(value * envelope * gain, -1f, 1f);
            }
            return samples;
        }

        // xorshift32 -> -1..1
        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state / (float)uint.MaxValue) * 2f - 1f;
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}
