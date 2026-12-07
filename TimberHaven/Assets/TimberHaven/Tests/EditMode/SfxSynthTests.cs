using System;
using NUnit.Framework;
using TimberHaven.Audio;

namespace TimberHaven.Tests
{
    public class SfxSynthTests
    {
        [Test]
        public void EverySound_IsShort_NotSilent_AndNotClipping()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                var s = SfxSynth.Make(id);
                float seconds = s.Length / (float)SfxSynth.SampleRate;
                Assert.That(seconds, Is.InRange(0.02f, 1f), id + " length");

                float peak = 0f;
                foreach (var v in s)
                {
                    Assert.That(float.IsNaN(v), Is.False, id + " has NaN");
                    peak = Math.Max(peak, Math.Abs(v));
                }
                Assert.That(peak, Is.InRange(0.2f, 1f), id + " peak");
            }
        }

        [Test]
        public void Sounds_AreTheSameEveryTime()
        {
            Assert.That(SfxSynth.Make(SfxId.Chop), Is.EqualTo(SfxSynth.Make(SfxId.Chop)));
        }
    }
}
