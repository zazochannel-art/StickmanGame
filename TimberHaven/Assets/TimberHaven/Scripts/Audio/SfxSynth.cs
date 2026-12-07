using System;

namespace TimberHaven.Audio
{
    public enum SfxId
    {
        Chop,
        Clack,
        Pick,
        Coin,
        Pay,
        Upgrade,
        Unlock,
        Click,
    }

    /// <summary>
    /// Makes the placeholder sound effects from maths, so the game has sound without audio files.
    /// Pure C#: returns mono samples in [-1, 1]. Swap for recorded sounds later in <see cref="AudioManager"/>.
    /// </summary>
    public static class SfxSynth
    {
        public const int SampleRate = 22050;

        public static float[] Make(SfxId id)
        {
            switch (id)
            {
                case SfxId.Chop: return Chop();
                case SfxId.Clack: return Clack();
                case SfxId.Pick: return Sweep(0.07f, 620f, 980f, 0.5f);
                case SfxId.Coin: return Coin();
                case SfxId.Pay: return Sweep(0.04f, 900f, 700f, 0.35f);
                case SfxId.Upgrade: return Arpeggio(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.075f);
                case SfxId.Unlock: return Unlock();
                case SfxId.Click: return Sweep(0.03f, 1500f, 1200f, 0.4f);
                default: return new float[1];
            }
        }

        /// <summary>Wood: a dull thump with a short burst of filtered noise.</summary>
        private static float[] Chop()
        {
            var s = Buffer(0.16f);
            var rng = new Random(11);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * 0.25f; // soften the noise
                float thump = (float)Math.Sin(2 * Math.PI * (90 - 120 * t) * t);
                s[i] = (lp * 0.9f * Env(t, 0.002f, 25f)) + thump * 0.8f * Env(t, 0.001f, 30f);
            }
            return Normalize(s, 0.85f);
        }

        /// <summary>Stone: brighter, shorter crack.</summary>
        private static float[] Clack()
        {
            var s = Buffer(0.1f);
            var rng = new Random(23);
            float prev = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float hp = noise - prev; // keep the high part
                prev = noise;
                float ring = (float)Math.Sin(2 * Math.PI * 1800 * t) * 0.4f;
                s[i] = (hp * 0.7f + ring) * Env(t, 0.001f, 45f);
            }
            return Normalize(s, 0.8f);
        }

        private static float[] Coin()
        {
            var s = Buffer(0.18f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float f = t < 0.05f ? 1318.5f : 1760f;
                float tone = (float)(Math.Sin(2 * Math.PI * f * t) + 0.3 * Math.Sin(2 * Math.PI * f * 2 * t));
                float env = t < 0.05f ? Env(t, 0.002f, 20f) : Env(t - 0.05f, 0.002f, 18f);
                s[i] = tone * env;
            }
            return Normalize(s, 0.6f);
        }

        private static float[] Unlock()
        {
            var s = Buffer(0.7f);
            float[] chord = { 392f, 493.88f, 587.33f, 783.99f };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                float v = 0f;
                for (int n = 0; n < chord.Length; n++)
                {
                    float start = n * 0.06f;
                    if (t < start) continue;
                    v += (float)Math.Sin(2 * Math.PI * chord[n] * t) * Env(t - start, 0.01f, 4f);
                }
                s[i] = v;
            }
            return Normalize(s, 0.7f);
        }

        private static float[] Sweep(float seconds, float from, float to, float peak)
        {
            var s = Buffer(seconds);
            double phase = 0;
            for (int i = 0; i < s.Length; i++)
            {
                float k = i / (float)s.Length;
                float f = from + (to - from) * k;
                phase += 2 * Math.PI * f / SampleRate;
                s[i] = (float)Math.Sin(phase) * (1f - k) * Math.Min(1f, i / 40f);
            }
            return Normalize(s, peak);
        }

        private static float[] Arpeggio(float[] notes, float noteSeconds)
        {
            var s = Buffer(noteSeconds * notes.Length + 0.15f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)SampleRate;
                int n = Math.Min(notes.Length - 1, (int)(t / noteSeconds));
                float local = t - n * noteSeconds;
                float f = notes[n];
                s[i] = (float)(Math.Sin(2 * Math.PI * f * t) + 0.25 * Math.Sin(2 * Math.PI * f * 3 * t)) * Env(local, 0.003f, 9f);
            }
            return Normalize(s, 0.6f);
        }

        /// <summary>Fast attack, exponential decay.</summary>
        private static float Env(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            float a = t < attack ? t / attack : 1f;
            return a * (float)Math.Exp(-decay * t);
        }

        private static float[] Buffer(float seconds) => new float[Math.Max(1, (int)(seconds * SampleRate))];

        public static float[] Normalize(float[] s, float peak)
        {
            float max = 0f;
            foreach (var v in s) max = Math.Max(max, Math.Abs(v));
            if (max <= 0f) return s;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
            return s;
        }
    }
}
