using NUnit.Framework;
using TimberHaven.Player;

namespace TimberHaven.Tests
{
    public sealed class ToolLookTests
    {
        [Test]
        public void Trees_UseTheAxe_UntilTheUpgradeLevel()
        {
            Assert.AreEqual(0, ToolChoice.Pick(false, 0, 2));
            Assert.AreEqual(0, ToolChoice.Pick(false, 1, 2));
            Assert.AreEqual(1, ToolChoice.Pick(false, 2, 2));
            Assert.AreEqual(1, ToolChoice.Pick(false, 4, 2));
        }

        [Test]
        public void Rocks_UseThePickaxe_UntilTheUpgradeLevel()
        {
            Assert.AreEqual(2, ToolChoice.Pick(true, 0, 2));
            Assert.AreEqual(3, ToolChoice.Pick(true, 3, 2));
        }
    }
}
