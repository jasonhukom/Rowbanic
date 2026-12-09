using System;
using System.IO;
using NUnit.Framework;
using Rowbanic.Persistence;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class SaveSystemTests
    {
        private string _tempDir;
        private SaveSystem _saveSystem;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "RowbanicTests_" + Guid.NewGuid().ToString("N"));
            _saveSystem = new SaveSystem(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Test]
        public void SaveAndLoad_RoundTripsProgressAndFlags()
        {
            var payload = new SaveData
            {
                activeChapterId = "chapter_01_prologue",
                sceneName = "Chapter01_Prologue",
                playerPosX = 1.5f,
                playerPosY = -2.25f,
                playerPosZ = 0f
            };
            payload.completedChapterIds.Add("chapter_00");
            payload.completedObjectiveIds.Add("obj_talk_elder");
            payload.storyFlags.Add(new StoryFlagEntry { key = "met_elder_rowan", value = true });

            Assert.IsTrue(_saveSystem.Save(0, payload));
            Assert.IsTrue(_saveSystem.HasSave(0));

            Assert.IsTrue(_saveSystem.TryLoad(0, out SaveData loaded));
            Assert.IsNotNull(loaded);
            Assert.AreEqual("chapter_01_prologue", loaded.activeChapterId);
            Assert.AreEqual("Chapter01_Prologue", loaded.sceneName);
            Assert.AreEqual(1.5f, loaded.playerPosX, 0.001f);
            Assert.AreEqual(-2.25f, loaded.playerPosY, 0.001f);
            Assert.Contains("chapter_00", loaded.completedChapterIds);
            Assert.Contains("obj_talk_elder", loaded.completedObjectiveIds);
            Assert.AreEqual(1, loaded.storyFlags.Count);
            Assert.AreEqual("met_elder_rowan", loaded.storyFlags[0].key);
            Assert.IsTrue(loaded.storyFlags[0].value);
        }

        [Test]
        public void TryLoad_ReturnsFalse_WhenJsonCorrupted()
        {
            Directory.CreateDirectory(_tempDir);
            File.WriteAllText(_saveSystem.GetSlotPath(1), "{corrupted_json");

            bool ok = _saveSystem.TryLoad(1, out SaveData loaded);

            Assert.IsFalse(ok);
            Assert.IsNull(loaded);
        }

        [Test]
        public void DeleteSave_RemovesSlotFile()
        {
            _saveSystem.Save(2, new SaveData { activeChapterId = "ch1" });
            Assert.IsTrue(_saveSystem.HasSave(2));

            Assert.IsTrue(_saveSystem.DeleteSave(2));
            Assert.IsFalse(_saveSystem.HasSave(2));
            Assert.IsFalse(_saveSystem.DeleteSave(2));
        }

        [Test]
        public void GetExistingSlots_ReturnsSortedSavedSlots()
        {
            _saveSystem.Save(0, new SaveData { activeChapterId = "ch1" });
            _saveSystem.Save(3, new SaveData { activeChapterId = "ch2" });

            var slots = _saveSystem.GetExistingSlots(5);

            Assert.AreEqual(2, slots.Count);
            Assert.AreEqual(0, slots[0]);
            Assert.AreEqual(3, slots[1]);
        }
    }
}
