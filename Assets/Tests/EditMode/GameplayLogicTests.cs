using EchoRun.Gameplay;
using NUnit.Framework;

namespace EchoRun.Tests
{
    /// <summary>Tests for the pure parts of pressure plates and activatable objects.</summary>
    public class GameplayLogicTests
    {
        private sealed class Occupant { }

        // ------------------------------------------------------------------ PlateOccupancy

        [Test]
        public void Occupancy_SameObjectTwice_CountsOnce()
        {
            var occ = new PlateOccupancy<Occupant>(4);
            var a = new Occupant();
            Assert.That(occ.Add(a), Is.True);
            Assert.That(occ.Add(a), Is.False);
            Assert.That(occ.Count, Is.EqualTo(1));
        }

        [Test]
        public void Occupancy_PlayerAndEcho_StaysOccupiedUntilBothLeave()
        {
            var occ = new PlateOccupancy<Occupant>(4);
            var player = new Occupant();
            var echo = new Occupant();
            occ.Add(player);
            occ.Add(echo);
            occ.Remove(player);
            Assert.That(occ.IsOccupied, Is.True);
            occ.Remove(echo);
            Assert.That(occ.IsOccupied, Is.False);
        }

        [Test]
        public void Occupancy_RemovingUnknown_IsIgnored()
        {
            var occ = new PlateOccupancy<Occupant>(4);
            occ.Add(new Occupant());
            Assert.That(occ.Remove(new Occupant()), Is.False);
            Assert.That(occ.Count, Is.EqualTo(1));
        }

        [Test]
        public void Occupancy_RespectsCapacity()
        {
            var occ = new PlateOccupancy<Occupant>(2);
            Assert.That(occ.Add(new Occupant()), Is.True);
            Assert.That(occ.Add(new Occupant()), Is.True);
            Assert.That(occ.Add(new Occupant()), Is.False);
            Assert.That(occ.Count, Is.EqualTo(2));
        }

        [Test]
        public void Occupancy_RemoveAtWhileIteratingBackwards_RemovesExactlyTheMarkedOnes()
        {
            var occ = new PlateOccupancy<Occupant>(8);
            var keep1 = new Occupant();
            var drop1 = new Occupant();
            var keep2 = new Occupant();
            var drop2 = new Occupant();
            occ.Add(keep1); occ.Add(drop1); occ.Add(keep2); occ.Add(drop2);

            for (int i = occ.Count - 1; i >= 0; i--)
            {
                Occupant o = occ.ItemAt(i);
                if (o == drop1 || o == drop2) occ.RemoveAt(i);
            }

            Assert.That(occ.Count, Is.EqualTo(2));
            Assert.That(occ.Contains(keep1) && occ.Contains(keep2), Is.True);
            Assert.That(occ.Contains(drop1) || occ.Contains(drop2), Is.False);
        }

        [Test]
        public void Occupancy_NullIsRejected()
        {
            var occ = new PlateOccupancy<Occupant>(2);
            Assert.That(occ.Add(null), Is.False);
            Assert.That(occ.IsOccupied, Is.False);
        }

        // ------------------------------------------------------------------ ActivationProgress

        [Test]
        public void Progress_ReachesOneAfterActivateTime()
        {
            var p = new ActivationProgress();
            for (int i = 0; i < 30; i++) p.Tick(true, 1f / 60f, 0.5f, 0.25f);
            Assert.That(p.IsFullyOn, Is.True);
        }

        [Test]
        public void Progress_IsHalfwayAtHalfTime()
        {
            var p = new ActivationProgress();
            for (int i = 0; i < 15; i++) p.Tick(true, 1f / 60f, 0.5f, 0.25f);
            Assert.That(p.Value, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void Progress_RetractsAtItsOwnSpeed()
        {
            var p = new ActivationProgress { Value = 1f };
            for (int i = 0; i < 15; i++) p.Tick(false, 1f / 60f, 0.5f, 0.25f);
            Assert.That(p.IsFullyOff, Is.True);
        }

        [Test]
        public void Progress_ZeroTimeIsInstant_AndClamps()
        {
            var p = new ActivationProgress();
            p.Tick(true, 0.016f, 0f, 0f);
            Assert.That(p.Value, Is.EqualTo(1f));
            Assert.That(p.Tick(true, 10f, 0.5f, 0.5f), Is.False, "already full: no change reported");
            p.Tick(false, 0.016f, 0f, 0f);
            Assert.That(p.Value, Is.EqualTo(0f));
        }
    }
}
