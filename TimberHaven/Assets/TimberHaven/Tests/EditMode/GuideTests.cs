using System.Collections.Generic;
using TimberHaven.Economy;
using TimberHaven.Guide;
using NUnit.Framework;

namespace TimberHaven.Tests
{
    public class GuideTests
    {
        [Test]
        public void Decide_PaysWhenCoinsCoverTheRest()
        {
            Assert.AreEqual(GuideAction.Pay, GuidePlanner.Decide(coins: 15, remaining: 15, carried: 3, capacity: 8, carriedValue: 6));
        }

        [Test]
        public void Decide_SellsWhenFull_OrWhenTheLoadIsEnough()
        {
            Assert.AreEqual(GuideAction.Sell, GuidePlanner.Decide(0, 100, 8, 8, 16));
            Assert.AreEqual(GuideAction.Sell, GuidePlanner.Decide(10, 15, 3, 8, 6));
        }

        [Test]
        public void Decide_GathersOtherwise()
        {
            Assert.AreEqual(GuideAction.Gather, GuidePlanner.Decide(0, 15, 0, 8, 0));
            Assert.AreEqual(GuideAction.Gather, GuidePlanner.Decide(0, 15, 2, 8, 4));
        }

        [Test]
        public void Decide_DoneWhenNothingRemains()
        {
            Assert.AreEqual(GuideAction.Done, GuidePlanner.Decide(0, 0, 0, 8, 0));
        }

        [Test]
        public void Goals_FollowProgress_InOrder()
        {
            var levels = new Dictionary<string, int>();
            var unlocked = new HashSet<string>();
            int Level(string id) => levels.TryGetValue(id, out int l) ? l : 0;

            Assert.AreEqual(0, GuidePlanner.CurrentGoal(Level, unlocked.Contains));
            levels[UpgradeIds.Capacity] = 1;
            Assert.AreEqual(1, GuidePlanner.CurrentGoal(Level, unlocked.Contains));
            unlocked.Add(UnlockIds.Quarry);
            unlocked.Add(UnlockIds.Sawmill);
            Assert.AreEqual(3, GuidePlanner.CurrentGoal(Level, unlocked.Contains));
            levels[UpgradeIds.Helpers] = 2;
            unlocked.Add(UnlockIds.PineGrove);
            Assert.AreEqual(5, GuidePlanner.CurrentGoal(Level, unlocked.Contains));
            unlocked.Add(UnlockIds.AutumnForest);
            unlocked.Add(UnlockIds.StoneCliffs);
            Assert.AreEqual(GuidePlanner.Goals.Length, GuidePlanner.CurrentGoal(Level, unlocked.Contains));
        }

        [Test]
        public void Goals_SkipStepsDoneOutOfOrder()
        {
            // An old save that already bought the grove but not the sawmill still points to the sawmill.
            var unlocked = new HashSet<string> { UnlockIds.Quarry, UnlockIds.PineGrove };
            int Level(string id) => 1;
            Assert.AreEqual(2, GuidePlanner.CurrentGoal(Level, unlocked.Contains));
        }

        [Test]
        public void Goals_UseIdsThatExistInTheDefaultBalance()
        {
            var upgrades = GameBalance.CreateDefaultUpgrades();
            var unlocks = GameBalance.CreateDefaultUnlocks();
            foreach (GuideGoal g in GuidePlanner.Goals)
            {
                bool found = g.Kind == GuideGoalKind.Upgrade
                    ? upgrades.Exists(u => u.id == g.Id)
                    : unlocks.Exists(u => u.id == g.Id);
                Assert.IsTrue(found, g.Id);
            }
        }
    }
}
