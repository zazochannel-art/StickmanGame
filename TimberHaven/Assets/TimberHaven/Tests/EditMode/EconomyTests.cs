using NUnit.Framework;
using TimberHaven.Economy;
using UnityEngine;

namespace TimberHaven.Tests
{
    public class WalletTests
    {
        [Test]
        public void AddAndSpend_UpdateBalanceAndRaiseEvent()
        {
            var w = new Wallet(10);
            int events = 0;
            w.Changed += _ => events++;
            w.Add(5);
            Assert.That(w.Coins, Is.EqualTo(15));
            Assert.That(w.TrySpend(15), Is.True);
            Assert.That(w.Coins, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(2));
        }

        [Test]
        public void TrySpend_MoreThanBalance_Fails_AndKeepsCoins()
        {
            var w = new Wallet(3);
            Assert.That(w.TrySpend(4), Is.False);
            Assert.That(w.Coins, Is.EqualTo(3));
        }

        [Test]
        public void Add_DoesNotOverflow()
        {
            var w = new Wallet(int.MaxValue - 1);
            w.Add(10);
            Assert.That(w.Coins, Is.EqualTo(int.MaxValue));
        }
    }

    public class UpgradeTests
    {
        private static UpgradeDefinition Def() => new UpgradeDefinition
        {
            id = "x", displayName = "X", baseCost = 10, costGrowth = 2f, maxLevel = 3, baseValue = 5f, valuePerLevel = 2f,
        };

        [Test]
        public void Cost_GrowsPerLevel_AndIsZeroWhenMaxed()
        {
            var d = Def();
            Assert.That(d.CostForLevel(0), Is.EqualTo(10));
            Assert.That(d.CostForLevel(1), Is.EqualTo(20));
            Assert.That(d.CostForLevel(2), Is.EqualTo(40));
            Assert.That(d.CostForLevel(3), Is.EqualTo(0));
        }

        [Test]
        public void Value_IsClampedToMaxLevel()
        {
            var d = Def();
            Assert.That(d.ValueAt(0), Is.EqualTo(5f));
            Assert.That(d.ValueAt(3), Is.EqualTo(11f));
            Assert.That(d.ValueAt(99), Is.EqualTo(11f));
        }

        [Test]
        public void Contribute_InChunks_LevelsUpOnce_AndReturnsOnlyWhatWasUsed()
        {
            var d = Def();
            var s = new UpgradeState();
            int levelUps = 0;
            s.LevelChanged += (_, __) => levelUps++;

            Assert.That(s.Contribute(d, 6), Is.EqualTo(6));
            Assert.That(s.GetLevel("x"), Is.EqualTo(0));
            Assert.That(s.Remaining(d), Is.EqualTo(4));

            Assert.That(s.Contribute(d, 6), Is.EqualTo(4), "only the missing 4 coins are used");
            Assert.That(s.GetLevel("x"), Is.EqualTo(1));
            Assert.That(s.GetPaid("x"), Is.EqualTo(0));
            Assert.That(levelUps, Is.EqualTo(1));
        }

        [Test]
        public void Contribute_WhenMaxed_UsesNothing()
        {
            var d = Def();
            var s = new UpgradeState();
            s.Restore("x", 3, 0, d);
            Assert.That(s.IsMaxed(d), Is.True);
            Assert.That(s.Contribute(d, 100), Is.EqualTo(0));
        }

        [Test]
        public void Restore_ClampsBadValues()
        {
            var d = Def();
            var s = new UpgradeState();
            s.Restore("x", 50, 999, d);
            Assert.That(s.GetLevel("x"), Is.EqualTo(3));
            Assert.That(s.GetPaid("x"), Is.EqualTo(0));

            s.Restore("x", 1, 999, d);
            Assert.That(s.GetPaid("x"), Is.EqualTo(19), "paid stays below the level cost");
        }

        [Test]
        public void DefaultBalance_HasAllUpgradeIds()
        {
            var b = ScriptableObject.CreateInstance<GameBalance>();
            try
            {
                Assert.That(b.Find(UpgradeIds.Capacity), Is.Not.Null);
                Assert.That(b.Find(UpgradeIds.Speed), Is.Not.Null);
                Assert.That(b.Find(UpgradeIds.Tool), Is.Not.Null);
                Assert.That(b.PriceOf(ResourceType.Stone), Is.GreaterThan(b.PriceOf(ResourceType.Wood)));
                Assert.That(b.PriceOf(ResourceType.Plank), Is.GreaterThan(b.PriceOf(ResourceType.Wood)), "the sawmill must be worth it");
                Assert.That(b.FindUnlock(UnlockIds.Quarry), Is.Not.Null);
                Assert.That(b.FindUnlock(UnlockIds.Sawmill), Is.Not.Null);
                Assert.That(b.FindUnlock(UnlockIds.PineGrove), Is.Not.Null);
            }
            finally
            {
                Object.DestroyImmediate(b);
            }
        }
    }
}
