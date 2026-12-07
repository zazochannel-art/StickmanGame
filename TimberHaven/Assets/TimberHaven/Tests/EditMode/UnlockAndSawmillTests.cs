using NUnit.Framework;
using TimberHaven.Economy;

namespace TimberHaven.Tests
{
    public class UnlockTests
    {
        private static UnlockDefinition Def() => new UnlockDefinition { id = "area", displayName = "Area", cost = 50 };

        [Test]
        public void Contribute_UnlocksOnce_WhenFullyPaid()
        {
            var d = Def();
            var s = new UnlockState();
            int unlocks = 0;
            s.Unlocked += _ => unlocks++;

            Assert.That(s.Contribute(d, 30), Is.EqualTo(30));
            Assert.That(s.IsUnlocked("area"), Is.False);
            Assert.That(s.Remaining(d), Is.EqualTo(20));

            Assert.That(s.Contribute(d, 100), Is.EqualTo(20));
            Assert.That(s.IsUnlocked("area"), Is.True);
            Assert.That(s.Remaining(d), Is.EqualTo(0));
            Assert.That(s.Contribute(d, 100), Is.EqualTo(0));
            Assert.That(unlocks, Is.EqualTo(1));
        }

        [Test]
        public void Restore_KeepsPartialPayment_BelowCost()
        {
            var d = Def();
            var s = new UnlockState();
            s.Restore("area", false, 999, d);
            Assert.That(s.IsUnlocked("area"), Is.False);
            Assert.That(s.GetPaid("area"), Is.EqualTo(49));
        }
    }

    public class ChunkPaymentTests
    {
        [TestCase(100, 100, 1000, 40, 3)]
        [TestCase(100, 2, 1000, 40, 2)]   // never more than what's missing
        [TestCase(100, 100, 1, 40, 1)]    // never more than the coins you have
        [TestCase(10, 10, 1000, 40, 1)]   // at least one coin per tick
        [TestCase(100, 100, 0, 40, 0)]
        [TestCase(100, 0, 1000, 40, 0)]
        public void Amount(int cost, int remaining, int coins, int chunks, int expected)
        {
            Assert.That(ChunkPayment.Amount(cost, remaining, coins, chunks), Is.EqualTo(expected));
        }
    }

    public class ProcessorTests
    {
        [Test]
        public void Tick_MakesOneItemPerInterval()
        {
            var p = new ProcessorState(10, 10, 1f);
            p.TryAddInput();
            p.TryAddInput();
            Assert.That(p.Tick(0.6f), Is.EqualTo(0));
            Assert.That(p.Tick(0.6f), Is.EqualTo(1));
            Assert.That(p.Input, Is.EqualTo(1));
            Assert.That(p.Output, Is.EqualTo(1));
            Assert.That(p.Tick(5f), Is.EqualTo(1), "stops when input runs out");
            Assert.That(p.IsWorking, Is.False);
        }

        [Test]
        public void Tick_StopsWhenOutputIsFull()
        {
            var p = new ProcessorState(10, 2, 0.5f, input: 5);
            Assert.That(p.Tick(10f), Is.EqualTo(2));
            Assert.That(p.Input, Is.EqualTo(3));
            Assert.That(p.TryTakeOutput(), Is.True);
            Assert.That(p.Tick(0.5f), Is.EqualTo(1));
        }

        [Test]
        public void Input_IsLimited()
        {
            var p = new ProcessorState(2, 5, 1f);
            Assert.That(p.TryAddInput(), Is.True);
            Assert.That(p.TryAddInput(), Is.True);
            Assert.That(p.TryAddInput(), Is.False);
        }

        [Test]
        public void SavedCounts_AreClamped()
        {
            var p = new ProcessorState(5, 5, 1f, input: 99, output: -3);
            Assert.That(p.Input, Is.EqualTo(5));
            Assert.That(p.Output, Is.EqualTo(0));
        }
    }
}
