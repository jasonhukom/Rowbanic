using NUnit.Framework;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class StoryDirectorTests
    {
        [Test]
        public void ChapterProgression_UnlocksNextChapterAndRoundTripsSnapshot()
        {
            var director = new StoryDirector();
            director.RegisterChapter(new StoryChapterData
            {
                chapterId = "ch2",
                chapterNumber = 2,
                title = "Chapter 2",
                requiredFlagToUnlock = "ch1_done",
                completionFlag = "ch2_done"
            });
            director.RegisterChapter(new StoryChapterData
            {
                chapterId = "ch1",
                chapterNumber = 1,
                title = "Chapter 1",
                completionFlag = "ch1_done",
                objectives =
                {
                    new StoryObjectiveData { objectiveId = "o1", title = "First", completionFlag = "f1" },
                    new StoryObjectiveData { objectiveId = "o2", title = "Second", completionFlag = "f2" }
                }
            });

            Assert.AreEqual("ch1", director.GetFirstChapter().chapterId);
            Assert.IsTrue(director.IsChapterUnlocked(director.Chapters[0]));
            Assert.IsFalse(director.IsChapterUnlocked(director.Chapters[1]));

            Assert.IsTrue(director.StartChapter("ch1"));
            Assert.AreEqual("o1", director.GetCurrentActiveObjective().objectiveId);

            director.SetFlag("f1", true);
            Assert.IsTrue(director.IsObjectiveComplete("o1"));
            Assert.AreEqual("o2", director.GetCurrentActiveObjective().objectiveId);

            Assert.IsTrue(director.CompleteActiveChapter());
            Assert.IsTrue(director.IsChapterCompleted("ch1"));
            Assert.IsTrue(director.IsChapterUnlocked(director.Chapters[1]));

            SaveData snapshot = director.CreateSaveSnapshot("Chapter01_Prologue", new Vector3(3f, 4f, 0f));

            var restored = new StoryDirector();
            restored.RegisterChapter(director.Chapters[0]);
            restored.RegisterChapter(director.Chapters[1]);
            restored.ApplySaveSnapshot(snapshot);

            Assert.AreEqual("ch1", restored.Progress.ActiveChapterId);
            Assert.IsTrue(restored.IsChapterCompleted("ch1"));
            Assert.IsTrue(restored.IsObjectiveComplete("o1"));
            Assert.IsTrue(restored.IsChapterUnlocked(restored.Chapters[1]));
        }
    }
}
