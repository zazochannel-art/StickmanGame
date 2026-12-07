using System;
using System.IO;
using EchoRun.Levels;
using EchoRun.SaveSystem;
using EchoRun.UI;
using NUnit.Framework;

namespace EchoRun.Tests
{
    /// <summary>Tests for save rules, load fallback, file writing, the level catalog and time formatting.</summary>
    public class SaveSystemTests
    {
        // ------------------------------------------------------------------ SaveData: completion

        [Test]
        public void Completion_First_IsNewBestAndFirst()
        {
            var data = new SaveData();
            CompletionResult r = data.RecordCompletion("L1", 42.5f);
            Assert.That(r.IsFirstCompletion, Is.True);
            Assert.That(r.IsNewBest, Is.True);
            Assert.That(r.BestTime, Is.EqualTo(42.5f));
            Assert.That(data.IsLevelCompleted("L1"), Is.True);
        }

        [Test]
        public void Completion_Slower_KeepsBest()
        {
            var data = new SaveData();
            data.RecordCompletion("L1", 30f);
            CompletionResult r = data.RecordCompletion("L1", 35f);
            Assert.That(r.IsNewBest, Is.False);
            Assert.That(r.IsFirstCompletion, Is.False);
            Assert.That(r.BestTime, Is.EqualTo(30f));
            Assert.That(r.Time, Is.EqualTo(35f));
        }

        [Test]
        public void Completion_Faster_ReplacesBest()
        {
            var data = new SaveData();
            data.RecordCompletion("L1", 30f);
            CompletionResult r = data.RecordCompletion("L1", 25f);
            Assert.That(r.IsNewBest, Is.True);
            Assert.That(data.FindLevel("L1").bestTime, Is.EqualTo(25f));
            Assert.That(data.levels.Count, Is.EqualTo(1));
        }

        [Test]
        public void Completion_ClearsThatLevelsCheckpoint_Only()
        {
            var data = new SaveData();
            data.TrySetCheckpoint("L1", 1, 10f);
            data.RecordCompletion("L2", 5f);
            Assert.That(data.GetCheckpoint("L1"), Is.EqualTo(1), "another level's completion must not clear it");
            data.RecordCompletion("L1", 20f);
            Assert.That(data.GetCheckpoint("L1"), Is.EqualTo(-1));
        }

        [Test]
        public void Completion_EmptyId_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SaveData().RecordCompletion("", 1f));
        }

        // ------------------------------------------------------------------ SaveData: checkpoints

        [Test]
        public void Checkpoint_OnlyMovesForward()
        {
            var data = new SaveData();
            Assert.That(data.TrySetCheckpoint("L1", 1, 12f), Is.True);
            Assert.That(data.TrySetCheckpoint("L1", 0, 20f), Is.False);
            Assert.That(data.TrySetCheckpoint("L1", 1, 20f), Is.False);
            Assert.That(data.GetCheckpoint("L1"), Is.EqualTo(1));
            Assert.That(data.GetCheckpointTime("L1"), Is.EqualTo(12f));
        }

        [Test]
        public void Checkpoint_AnotherLevel_Replaces()
        {
            var data = new SaveData();
            data.TrySetCheckpoint("L1", 3, 12f);
            Assert.That(data.TrySetCheckpoint("L2", 0, 4f), Is.True);
            Assert.That(data.GetCheckpoint("L1"), Is.EqualTo(-1));
            Assert.That(data.GetCheckpoint("L2"), Is.EqualTo(0));
        }

        [Test]
        public void Checkpoint_ClearOtherLevel_DoesNothing()
        {
            var data = new SaveData();
            data.TrySetCheckpoint("L1", 0, 1f);
            Assert.That(data.ClearCheckpoint("L2"), Is.False);
            Assert.That(data.ClearCheckpoint("L1"), Is.True);
            Assert.That(data.GetCheckpointTime("L1"), Is.EqualTo(0f));
        }

        // ------------------------------------------------------------------ SaveData: sanitize

        [Test]
        public void Sanitize_RepairsNullsAndClamps()
        {
            var data = new SaveData
            {
                settings = null,
                levels = null,
                checkpoint = null,
                lastPlayedLevelId = null,
            };
            data.Sanitize();
            Assert.That(data.settings, Is.Not.Null);
            Assert.That(data.levels, Is.Not.Null);
            Assert.That(data.checkpoint, Is.Not.Null);
            Assert.That(data.lastPlayedLevelId, Is.EqualTo(string.Empty));

            data.settings.cameraSensitivity = 50f;
            data.settings.masterVolume = -1f;
            data.settings.targetFrameRate = 144;
            data.settings.touchControls = (TouchControlsMode)99;
            data.levels.Add(null);
            data.levels.Add(new LevelRecord { levelId = "L1", completed = false, bestTime = 3f });
            data.Sanitize();
            Assert.That(data.settings.cameraSensitivity, Is.EqualTo(GameSettingsData.MaxSensitivity));
            Assert.That(data.settings.masterVolume, Is.EqualTo(0f));
            Assert.That(data.settings.targetFrameRate, Is.EqualTo(60));
            Assert.That(data.settings.touchControls, Is.EqualTo(TouchControlsMode.Auto));
            Assert.That(data.levels.Count, Is.EqualTo(1));
            Assert.That(data.levels[0].bestTime, Is.EqualTo(-1f), "a best time without completion is invalid");
        }

        // ------------------------------------------------------------------ SaveLoader

        private sealed class FakeStorage : ISaveStorage
        {
            public string Primary, Backup, Written;
            public string ReadPrimary() => Primary;
            public string ReadBackup() => Backup;
            public bool Write(string contents) { Written = contents; return true; }
        }

        // Stand-in for JsonUtility: "ok:<levelId>" parses, anything else throws.
        private static SaveData FakeParse(string text)
        {
            if (!text.StartsWith("ok:")) throw new FormatException("corrupt");
            var data = new SaveData();
            data.lastPlayedLevelId = text.Substring(3);
            return data;
        }

        [Test]
        public void Loader_UsesPrimary()
        {
            var s = new FakeStorage { Primary = "ok:A", Backup = "ok:B" };
            SaveData d = SaveLoader.Load(s, FakeParse, out SaveSource src);
            Assert.That(src, Is.EqualTo(SaveSource.Primary));
            Assert.That(d.lastPlayedLevelId, Is.EqualTo("A"));
        }

        [Test]
        public void Loader_CorruptPrimary_FallsBackToBackup()
        {
            var s = new FakeStorage { Primary = "garbage{", Backup = "ok:B" };
            SaveData d = SaveLoader.Load(s, FakeParse, out SaveSource src);
            Assert.That(src, Is.EqualTo(SaveSource.Backup));
            Assert.That(d.lastPlayedLevelId, Is.EqualTo("B"));
        }

        [Test]
        public void Loader_NothingUsable_ReturnsDefaults()
        {
            var s = new FakeStorage { Primary = "  ", Backup = null };
            SaveData d = SaveLoader.Load(s, FakeParse, out SaveSource src);
            Assert.That(src, Is.EqualTo(SaveSource.Defaults));
            Assert.That(d.settings, Is.Not.Null);
            Assert.That(d.levels, Is.Empty);
        }

        [Test]
        public void Loader_ParserReturnsNull_TreatedAsMissing()
        {
            var s = new FakeStorage { Primary = "ok:A", Backup = "ok:B" };
            int calls = 0;
            SaveData d = SaveLoader.Load(s, t => ++calls == 1 ? null : FakeParse(t), out SaveSource src);
            Assert.That(src, Is.EqualTo(SaveSource.Backup));
            Assert.That(d.lastPlayedLevelId, Is.EqualTo("B"));
        }

        // ------------------------------------------------------------------ FileSaveStorage

        private string _dir;

        [SetUp]
        public void CreateTempDir()
        {
            _dir = Path.Combine(Path.GetTempPath(), "echorun_tests_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void DeleteTempDir()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
        }

        [Test]
        public void File_NoFile_ReadsNull()
        {
            var storage = new FileSaveStorage(Path.Combine(_dir, "save.json"));
            Assert.That(storage.ReadPrimary(), Is.Null);
            Assert.That(storage.ReadBackup(), Is.Null);
        }

        [Test]
        public void File_WriteCreatesFolderAndFile_NoTempLeft()
        {
            string path = Path.Combine(_dir, "sub", "save.json");
            var storage = new FileSaveStorage(path);
            Assert.That(storage.Write("one"), Is.True);
            Assert.That(storage.ReadPrimary(), Is.EqualTo("one"));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test]
        public void File_SecondWrite_KeepsPreviousAsBackup()
        {
            var storage = new FileSaveStorage(Path.Combine(_dir, "save.json"));
            storage.Write("one");
            storage.Write("two");
            Assert.That(storage.ReadPrimary(), Is.EqualTo("two"));
            Assert.That(storage.ReadBackup(), Is.EqualTo("one"));
        }

        [Test]
        public void File_CorruptPrimary_LoaderRecoversFromBackup()
        {
            string path = Path.Combine(_dir, "save.json");
            var storage = new FileSaveStorage(path);
            storage.Write("ok:first");
            storage.Write("ok:second");
            File.WriteAllText(path, "\0\0broken");
            SaveData d = SaveLoader.Load(storage, FakeParse, out SaveSource src);
            Assert.That(src, Is.EqualTo(SaveSource.Backup));
            Assert.That(d.lastPlayedLevelId, Is.EqualTo("first"));
        }

        // ------------------------------------------------------------------ LevelCatalog

        private static LevelCatalog MakeCatalog()
        {
            var c = UnityEngine.ScriptableObject.CreateInstance<LevelCatalog>();
            c.levels = new[]
            {
                new LevelEntry { levelId = "A", displayName = "One", sceneName = "S1" },
                new LevelEntry { levelId = "B", displayName = "Two", sceneName = "S2" },
                new LevelEntry { levelId = "C", displayName = "Three", sceneName = "S3" },
            };
            return c;
        }

        [Test]
        public void Catalog_NextAndIndex()
        {
            LevelCatalog c = MakeCatalog();
            Assert.That(c.IndexOf("B"), Is.EqualTo(1));
            Assert.That(c.GetNext("A").levelId, Is.EqualTo("B"));
            Assert.That(c.GetNext("C"), Is.Null);
            Assert.That(c.GetNext("missing"), Is.Null);
            Assert.That(c.IndexOf(null), Is.EqualTo(-1));
        }

        [Test]
        public void Catalog_UnlockFollowsPreviousCompletion()
        {
            LevelCatalog c = MakeCatalog();
            var data = new SaveData();
            Assert.That(c.IsUnlocked(0, data.IsLevelCompleted), Is.True);
            Assert.That(c.IsUnlocked(1, data.IsLevelCompleted), Is.False);
            data.RecordCompletion("A", 10f);
            Assert.That(c.IsUnlocked(1, data.IsLevelCompleted), Is.True);
            Assert.That(c.IsUnlocked(2, data.IsLevelCompleted), Is.False);
            Assert.That(c.IsUnlocked(3, data.IsLevelCompleted), Is.False);
            Assert.That(c.IsUnlocked(-1, data.IsLevelCompleted), Is.False);
        }

        // ------------------------------------------------------------------ UiTime

        [TestCase(0f, "0:00.00")]
        [TestCase(5.5f, "0:05.50")]
        [TestCase(83.456f, "1:23.45")]
        [TestCase(600f, "10:00.00")]
        [TestCase(-1f, "--:--.--")]
        public void TimeFormat(float seconds, string expected)
        {
            Assert.That(UiTime.Format(seconds), Is.EqualTo(expected));
        }
    }
}
