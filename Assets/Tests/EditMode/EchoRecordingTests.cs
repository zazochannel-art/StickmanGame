using EchoRun.Echo;
using NUnit.Framework;
using UnityEngine;

namespace EchoRun.Tests
{
    /// <summary>Tests for the Echo sample buffer: ordering, capacity, interpolation and jump events.</summary>
    public class EchoRecordingTests
    {
        private static EchoFrame Frame(float time, float x, EchoFrameFlags flags = EchoFrameFlags.Grounded, float speed = 0f)
        {
            return new EchoFrame
            {
                Time = time,
                Position = new Vector3(x, 0f, 0f),
                Rotation = Quaternion.identity,
                HorizontalSpeed = speed,
                Flags = flags,
            };
        }

        [Test]
        public void Settings_CapacityCoversMaxDuration()
        {
            var settings = ScriptableObject.CreateInstance<EchoSettings>();
            int expectedSamples = Mathf.CeilToInt(settings.maxRecordDuration * settings.sampleRate) + 1; // t=0 .. t=max
            Assert.That(settings.FrameCapacity, Is.GreaterThanOrEqualTo(expectedSamples));
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void TryAdd_RejectsWhenFull_AndNeverGrows()
        {
            var rec = new EchoRecording(3);
            Assert.That(rec.TryAdd(Frame(0f, 0f)), Is.True);
            Assert.That(rec.TryAdd(Frame(0.1f, 1f)), Is.True);
            Assert.That(rec.TryAdd(Frame(0.2f, 2f)), Is.True);
            Assert.That(rec.TryAdd(Frame(0.3f, 3f)), Is.False);
            Assert.That(rec.Count, Is.EqualTo(3));
            Assert.That(rec.Capacity, Is.EqualTo(3));
        }

        [Test]
        public void TryAdd_RejectsTimeGoingBackwards()
        {
            var rec = new EchoRecording(8);
            rec.TryAdd(Frame(0.5f, 0f));
            Assert.That(rec.TryAdd(Frame(0.4f, 1f)), Is.False);
            Assert.That(rec.Count, Is.EqualTo(1));
        }

        [Test]
        public void TryAdd_SameTimeReplacesButKeepsJumpEvent()
        {
            var rec = new EchoRecording(8);
            rec.TryAdd(Frame(0f, 0f));
            rec.TryAdd(Frame(0.1f, 1f, EchoFrameFlags.Jumped));
            rec.TryAdd(Frame(0.1f, 2f, EchoFrameFlags.None));
            Assert.That(rec.Count, Is.EqualTo(2));
            Assert.That(rec[1].Position.x, Is.EqualTo(2f));
            Assert.That(rec[1].Has(EchoFrameFlags.Jumped), Is.True);
        }

        [Test]
        public void Evaluate_InterpolatesBetweenSamples()
        {
            var rec = new EchoRecording(8);
            rec.TryAdd(Frame(0f, 0f, EchoFrameFlags.Grounded, 0f));
            rec.TryAdd(Frame(1f, 10f, EchoFrameFlags.Dashing, 4f));
            int cursor = 0;

            rec.Evaluate(0.25f, ref cursor, out Vector3 p, out _, out float speed, out EchoFrameFlags state);
            Assert.That(p.x, Is.EqualTo(2.5f).Within(1e-4f));
            Assert.That(speed, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(state, Is.EqualTo(EchoFrameFlags.Grounded), "state comes from the earlier sample");
        }

        [Test]
        public void Evaluate_ClampsOutsideRecording()
        {
            var rec = new EchoRecording(8);
            rec.TryAdd(Frame(0f, 1f));
            rec.TryAdd(Frame(1f, 5f));
            int cursor = 0;
            rec.Evaluate(-3f, ref cursor, out Vector3 before, out _, out _, out _);
            rec.Evaluate(42f, ref cursor, out Vector3 after, out _, out _, out _);
            Assert.That(before.x, Is.EqualTo(1f));
            Assert.That(after.x, Is.EqualTo(5f));
        }

        [Test]
        public void Evaluate_SequentialAndBackwardsLookupsAgree()
        {
            var rec = new EchoRecording(64);
            for (int i = 0; i <= 50; i++) rec.TryAdd(Frame(i * 0.02f, i * 0.02f * 3f)); // x = 3 * t
            int cursor = 0;
            for (float t = 0f; t <= 1f; t += 0.013f)
            {
                rec.Evaluate(t, ref cursor, out Vector3 p, out _, out _, out _);
                Assert.That(p.x, Is.EqualTo(3f * t).Within(1e-3f), $"forward t={t}");
            }
            // Jumping back (loop restart) must still give the right answer.
            rec.Evaluate(0.1f, ref cursor, out Vector3 back, out _, out _, out _);
            Assert.That(back.x, Is.EqualTo(0.3f).Within(1e-3f));
        }

        [Test]
        public void CollectEvents_ReturnsJumpsInHalfOpenRange()
        {
            var rec = new EchoRecording(8);
            rec.TryAdd(Frame(0f, 0f));
            rec.TryAdd(Frame(0.2f, 0f, EchoFrameFlags.Jumped));
            rec.TryAdd(Frame(0.4f, 0f, EchoFrameFlags.AirJumped));
            rec.TryAdd(Frame(0.6f, 0f));

            Assert.That(rec.CollectEvents(0f, 0.19f), Is.EqualTo(EchoFrameFlags.None));
            Assert.That(rec.CollectEvents(0.1f, 0.2f), Is.EqualTo(EchoFrameFlags.Jumped));
            Assert.That(rec.CollectEvents(0.2f, 0.3f), Is.EqualTo(EchoFrameFlags.None), "lower bound is exclusive: no double firing");
            Assert.That(rec.CollectEvents(0f, 1f), Is.EqualTo(EchoFrameFlags.Jumped | EchoFrameFlags.AirJumped));
        }

        [Test]
        public void CopyFrom_CopiesSamplesAndRunSpeed()
        {
            var a = new EchoRecording(8) { ReferenceRunSpeed = 7.5f };
            a.TryAdd(Frame(0f, 1f));
            a.TryAdd(Frame(0.5f, 2f));
            var b = new EchoRecording(8);
            b.CopyFrom(a);
            a.Clear();
            Assert.That(b.Count, Is.EqualTo(2));
            Assert.That(b.Duration, Is.EqualTo(0.5f));
            Assert.That(b.ReferenceRunSpeed, Is.EqualTo(7.5f));
            Assert.That(b[1].Position.x, Is.EqualTo(2f));
        }
    }
}
