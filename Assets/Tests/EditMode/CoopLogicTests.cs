using EchoRun.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EchoRun.Tests
{
    /// <summary>Tests for the pure parts of online co-op: player slots, plate bit mask, remote motion.</summary>
    public class CoopLogicTests
    {
        // ------------------------------------------------------------------ CoopSlots

        [Test]
        public void Slots_AssignLowestFree_InJoinOrder()
        {
            var slots = new CoopSlots(4);
            Assert.That(slots.Assign(0), Is.EqualTo(0)); // host
            Assert.That(slots.Assign(7), Is.EqualTo(1));
            Assert.That(slots.Assign(9), Is.EqualTo(2));
        }

        [Test]
        public void Slots_SameClientTwice_KeepsItsSlot()
        {
            var slots = new CoopSlots(4);
            slots.Assign(0);
            int first = slots.Assign(5);
            Assert.That(slots.Assign(5), Is.EqualTo(first));
            Assert.That(slots.Assign(6), Is.EqualTo(2));
        }

        [Test]
        public void Slots_ReleasedSlot_IsReusedByNextPlayer()
        {
            var slots = new CoopSlots(4);
            slots.Assign(0);
            slots.Assign(1);
            slots.Assign(2);
            Assert.That(slots.Release(1), Is.EqualTo(1));
            Assert.That(slots.SlotOf(1), Is.EqualTo(-1));
            Assert.That(slots.Assign(3), Is.EqualTo(1));
        }

        [Test]
        public void Slots_Full_ReturnsMinusOne()
        {
            var slots = new CoopSlots(2);
            slots.Assign(0);
            slots.Assign(1);
            Assert.That(slots.Assign(2), Is.EqualTo(-1));
            Assert.That(slots.SlotOf(2), Is.EqualTo(-1));
        }

        [Test]
        public void Slots_ReleaseUnknown_ReturnsMinusOne()
        {
            var slots = new CoopSlots(2);
            Assert.That(slots.Release(42), Is.EqualTo(-1));
        }

        [Test]
        public void Slots_ZeroCapacity_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new CoopSlots(0));
        }

        // ------------------------------------------------------------------ BitMask32

        [Test]
        public void Mask_SetAndClear_OnlyTouchesThatBit()
        {
            int mask = 0;
            mask = BitMask32.Set(mask, 0, true);
            mask = BitMask32.Set(mask, 3, true);
            Assert.That(BitMask32.Get(mask, 0), Is.True);
            Assert.That(BitMask32.Get(mask, 1), Is.False);
            Assert.That(BitMask32.Get(mask, 3), Is.True);
            mask = BitMask32.Set(mask, 0, false);
            Assert.That(BitMask32.Get(mask, 0), Is.False);
            Assert.That(BitMask32.Get(mask, 3), Is.True);
        }

        [Test]
        public void Mask_Bit31_Works()
        {
            int mask = BitMask32.Set(0, 31, true);
            Assert.That(BitMask32.Get(mask, 31), Is.True);
            Assert.That(BitMask32.Get(mask, 30), Is.False);
            Assert.That(BitMask32.Get(BitMask32.Set(mask, 31, false), 31), Is.False);
        }

        [Test]
        public void Mask_OutOfRange_GetIsFalse_SetThrows()
        {
            Assert.That(BitMask32.Get(-1, 32), Is.False);
            Assert.That(BitMask32.Get(-1, -1), Is.False);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => BitMask32.Set(0, 32, true));
        }

        // ------------------------------------------------------------------ AvatarMotion

        [Test]
        public void Motion_SteadyRun_ConvergesToRealSpeed()
        {
            var motion = new AvatarMotion();
            motion.Reset(Vector3.zero);
            var p = Vector3.zero;
            const float dt = 1f / 60f;
            for (int i = 0; i < 120; i++)
            {
                p = p + new Vector3(6f * dt, 0f, 0f);
                motion.Update(p, dt);
            }
            Assert.That(motion.Speed, Is.EqualTo(6f).Within(0.05f));
        }

        [Test]
        public void Motion_VerticalMovement_IsIgnored()
        {
            var motion = new AvatarMotion();
            motion.Reset(Vector3.zero);
            motion.Update(new Vector3(0f, 2f, 0f), 0.1f);
            Assert.That(motion.Speed, Is.EqualTo(0f));
        }

        [Test]
        public void Motion_Teleport_DoesNotSpike()
        {
            var motion = new AvatarMotion();
            motion.Reset(Vector3.zero);
            motion.Update(new Vector3(0f, 0f, 30f), 1f / 60f); // respawn jump of 30 m in one frame
            Assert.That(motion.Speed, Is.EqualTo(0f));
        }

        [Test]
        public void Motion_FirstUpdateWithoutReset_StartsAtZero()
        {
            var motion = new AvatarMotion();
            motion.Update(new Vector3(5f, 0f, 5f), 1f / 60f);
            Assert.That(motion.Speed, Is.EqualTo(0f));
        }
    }
}
