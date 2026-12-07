using NUnit.Framework;
using TimberHaven.Save;

namespace TimberHaven.Tests
{
    public class SaveTests
    {
        [Test]
        public void RoundTrip_KeepsCoinsUpgradesAndBackpack()
        {
            var data = new SaveData { coins = 123 };
            data.upgrades.Add(new UpgradeEntry { id = "speed", level = 2, paid = 7 });
            data.carried.Add((int)ResourceType.Wood);
            data.carried.Add((int)ResourceType.Stone);

            var back = SaveSerializer.FromJson(SaveSerializer.ToJson(data));

            Assert.That(back.coins, Is.EqualTo(123));
            Assert.That(back.upgrades.Count, Is.EqualTo(1));
            Assert.That(back.upgrades[0].id, Is.EqualTo("speed"));
            Assert.That(back.upgrades[0].level, Is.EqualTo(2));
            Assert.That(back.upgrades[0].paid, Is.EqualTo(7));
            Assert.That(back.carried, Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void RoundTrip_KeepsUnlocksAndSawmill()
        {
            var data = new SaveData();
            data.unlocks.Add(new UnlockEntry { id = "quarry", unlocked = true });
            data.unlocks.Add(new UnlockEntry { id = "sawmill", paid = 40 });
            data.processors.Add(new ProcessorEntry { id = "sawmill", input = 5, output = 3 });

            var back = SaveSerializer.FromJson(SaveSerializer.ToJson(data));

            Assert.That(back.unlocks.Count, Is.EqualTo(2));
            Assert.That(back.unlocks[0].unlocked, Is.True);
            Assert.That(back.unlocks[1].paid, Is.EqualTo(40));
            Assert.That(back.FindProcessor("sawmill").input, Is.EqualTo(5));
            Assert.That(back.FindProcessor("sawmill").output, Is.EqualTo(3));
        }

        [Test]
        public void Version1Save_LoadsWithEmptyNewLists()
        {
            var d = SaveSerializer.FromJson("{\"version\":1,\"coins\":40,\"upgrades\":[],\"carried\":[0]}");
            Assert.That(d.coins, Is.EqualTo(40));
            Assert.That(d.unlocks, Is.Not.Null.And.Empty);
            Assert.That(d.processors, Is.Not.Null.And.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void EmptySave_GivesFreshData(string json)
        {
            var d = SaveSerializer.FromJson(json);
            Assert.That(d.coins, Is.EqualTo(0));
            Assert.That(d.upgrades, Is.Empty);
            Assert.That(d.carried, Is.Empty);
        }

        [Test]
        public void BadValues_AreCleaned()
        {
            var d = SaveSerializer.FromJson("{\"coins\":-5,\"carried\":[0,1,42]}");
            Assert.That(d.coins, Is.EqualTo(0));
            Assert.That(d.carried, Is.EqualTo(new[] { 0, 1 }));
        }
    }
}
