using EchoRun.Gameplay;
using EchoRun.Gameplay.Feedback;
using NUnit.Framework;

namespace EchoRun.Tests
{
    /// <summary>Tests for moving platform timing and the synthesized placeholder sounds.</summary>
    public class FeedbackAndPlatformTests
    {
        // ------------------------------------------------------------------ PlatformPath (travel 3 s, wait 1 s -> cycle 8 s)

        [Test]
        public void Path_CycleLength_IsTwoTravelsAndTwoWaits()
        {
            Assert.That(PlatformPath.CycleLength(3f, 1f), Is.EqualTo(8.0).Within(1e-6));
        }

        [Test]
        public void Path_WaitsAtStart_ThenTravels_ThenWaitsAtEnd()
        {
            Assert.That(PlatformPath.Evaluate(0.0, 3f, 1f), Is.EqualTo(0f));
            Assert.That(PlatformPath.Evaluate(0.99, 3f, 1f), Is.EqualTo(0f));
            Assert.That(PlatformPath.Evaluate(2.5, 3f, 1f), Is.EqualTo(0.5f).Within(1e-4)); // middle of the trip out
            Assert.That(PlatformPath.Evaluate(4.0, 3f, 1f), Is.EqualTo(1f));
            Assert.That(PlatformPath.Evaluate(4.99, 3f, 1f), Is.EqualTo(1f));
            Assert.That(PlatformPath.Evaluate(6.5, 3f, 1f), Is.EqualTo(0.5f).Within(1e-4)); // middle of the trip back
        }

        [Test]
        public void Path_RepeatsEveryCycle()
        {
            for (double t = 0; t < 8; t += 0.37)
                Assert.That(PlatformPath.Evaluate(t + 80.0, 3f, 1f), Is.EqualTo(PlatformPath.Evaluate(t, 3f, 1f)).Within(1e-4));
        }

        [Test]
        public void Path_IsContinuous_NoJumpsBetweenFrames()
        {
            // At 60 FPS a platform must never move more than a smooth step allows (max speed of smoothstep = 1.5 x average).
            const double dt = 1.0 / 60.0;
            float maxStep = (float)(1.5 * dt / 3.0) + 1e-4f;
            float previous = PlatformPath.Evaluate(0.0, 3f, 1f);
            for (double t = dt; t < 16.0; t += dt)
            {
                float current = PlatformPath.Evaluate(t, 3f, 1f);
                Assert.That(System.Math.Abs(current - previous), Is.LessThanOrEqualTo(maxStep), $"jump at t={t}");
                previous = current;
            }
        }

        [Test]
        public void Path_PhaseOffset_ShiftsByFractionOfCycle()
        {
            // Half a cycle later the platform is at the opposite end.
            Assert.That(PlatformPath.Evaluate(0.5, 3f, 1f, 0.5f), Is.EqualTo(1f));
        }

        [Test]
        public void Path_NegativeTimeAndZeroWait_AreSafe()
        {
            float v = PlatformPath.Evaluate(-3.7, 2f, 0f);
            Assert.That(v, Is.InRange(0f, 1f));
            Assert.That(PlatformPath.Evaluate(1.0, 2f, 0f), Is.EqualTo(0.5f).Within(1e-4));
        }

        // ------------------------------------------------------------------ ProceduralSfx

        [Test]
        public void Sfx_LengthMatchesDuration()
        {
            var r = SfxRecipe.Make(SfxWave.Sine, 440f, 440f, 0.5f);
            Assert.That(ProceduralSfx.Generate(r, 22050).Length, Is.EqualTo(11025));
        }

        [Test]
        public void Sfx_SamplesStayInRange_ForEveryDefaultSound()
        {
            foreach (SoundLibrary.Entry e in SoundLibrary.CreateDefaults())
            {
                float[] s = ProceduralSfx.Generate(e.recipe, 22050);
                float peak = 0f;
                foreach (float x in s)
                {
                    Assert.That(float.IsNaN(x), Is.False, e.id.ToString());
                    peak = System.Math.Max(peak, System.Math.Abs(x));
                }
                Assert.That(peak, Is.LessThanOrEqualTo(1f), e.id.ToString());
                Assert.That(peak, Is.GreaterThan(0.05f), $"{e.id} is silent");
            }
        }

        [Test]
        public void Sfx_StartsAndEndsNearSilence_NoClicks()
        {
            var r = SfxRecipe.Make(SfxWave.Square, 300f, 600f, 0.2f, gain: 1f);
            float[] s = ProceduralSfx.Generate(r, 22050);
            Assert.That(System.Math.Abs(s[0]), Is.LessThan(0.01f));
            Assert.That(System.Math.Abs(s[s.Length - 1]), Is.LessThan(0.02f));
        }

        [Test]
        public void Sfx_IsDeterministic()
        {
            var r = SfxRecipe.Make(SfxWave.Noise, 1f, 1f, 0.1f);
            Assert.That(ProceduralSfx.Generate(r, 22050), Is.EqualTo(ProceduralSfx.Generate(r, 22050)));
        }

        [Test]
        public void Sfx_DurationIsCapped()
        {
            var r = SfxRecipe.Make(SfxWave.Sine, 440f, 440f, 100f);
            Assert.That(ProceduralSfx.Generate(r, 8000).Length, Is.EqualTo(ProceduralSfx.MaxDurationSeconds * 8000));
        }

        [Test]
        public void Sfx_EveryIdHasADefault()
        {
            SoundLibrary.Entry[] lib = SoundLibrary.CreateDefaults();
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
                Assert.That(System.Array.Exists(lib, e => e.id == id), Is.True, id.ToString());
        }
    }
}
