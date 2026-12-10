using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Rowbanic.Core;
using Rowbanic.Dialogue;
using Rowbanic.PackTools;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class PackSchemaIntegrationTests
    {
        private string _tempDir;
        private readonly List<GameObject> _created = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "RowbanicPackTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
            {
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
            }
            _created.Clear();

            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Test]
        public void ConvertedChaptersAndDialogues_LoadCleanlyAndDeclareDefaults()
        {
            var story = new StoryDirector();
            story.LoadChaptersFromResources();

            Assert.IsTrue(story.TryGetChapter("ch00_prologue", out StoryChapterData ch00));
            Assert.IsTrue(story.TryGetChapter("ch01_girlfriend_quest", out StoryChapterData ch01));
            Assert.IsTrue(story.TryGetChapter("ch02_sun_hostage", out StoryChapterData ch02));
            Assert.IsTrue(story.TryGetChapter("ch03_confrontation", out StoryChapterData ch03));
            Assert.IsTrue(story.TryGetChapter("ch04_depression_finale", out StoryChapterData ch04));

            Assert.AreEqual("Ch00_Prologue", ch00.sceneName);
            Assert.AreEqual("Ch01_GirlfriendQuest", ch01.sceneName);
            Assert.AreEqual("Ch02_SunHostage", ch02.sceneName);
            Assert.AreEqual("Ch03_Confrontation", ch03.sceneName);
            Assert.AreEqual("Ch04_DepressionFinale", ch04.sceneName);

            Assert.IsTrue(story.StartChapter("ch01_girlfriend_quest"));
            Assert.AreEqual(30, story.GetStat("aura"));
            Assert.AreEqual(0, story.GetStat("cringe"));
            Assert.IsFalse(story.HasFlag("got_tie"));

            var runner = new DialogueRunner(story);
            runner.LoadSequencesFromResources();

            Assert.IsTrue(runner.StartDialogue("pack_ch01_girlfriend_quest", "n1_irl"));
            Assert.AreEqual("n1_irl", runner.CurrentLine.lineId);
            Assert.AreEqual("Art/Sprites/Portraits/rowbanic_irl", runner.CurrentLine.portraitResourceKey);
            Assert.IsTrue(runner.Advance());
            Assert.AreEqual("n1_intro", runner.CurrentLine.lineId);

            // Verify PackArtCatalog resolves portraits, items, backgrounds, and empty portraits at runtime.
            PackArtCatalog.InvalidateCache();
            Assert.IsNotNull(AssetCatalog.LoadOptionalSprite("Art/Sprites/Portraits/rowbanic_sad"));
            Assert.IsNotNull(AssetCatalog.LoadOptionalSprite("Art/Sprites/Portraits/rowbanic_irl"));
            Assert.IsNotNull(AssetCatalog.LoadOptionalSprite("Art/Sprites/Items/item_red_tie"));
            Assert.IsNotNull(AssetCatalog.LoadOptionalSprite("Art/Backgrounds/bg_ch04_sunrise_glowup"));
            Assert.IsNotNull(AssetCatalog.LoadOptionalSprite("rowbanic_suit_walk_0"));
            Assert.IsNull(AssetCatalog.LoadOptionalSprite(string.Empty));
        }

        [Test]
        public void ChoicesStatsItemsFxAndBranches_ResolveInDialogueRunner()
        {
            var story = new StoryDirector();
            story.LoadChaptersFromResources();
            story.StartChapter("ch01_girlfriend_quest");

            var fxTriggered = new List<string>();
            var runner = new DialogueRunner(story);
            runner.LoadSequencesFromResources();
            runner.OnLineEffectsRequested += line =>
            {
                if (!string.IsNullOrEmpty(line.fx))
                    fxTriggered.Add(line.fx);
            };

            // Play Slap Noob trade to test screenshake fx, giveItem, setFlags, stats
            Assert.IsTrue(runner.StartDialogue("pack_ch01_girlfriend_quest", "n1_noob_choice"));
            IReadOnlyList<DialogueChoiceData> choices = runner.GetAvailableChoices(runner.CurrentLine);
            Assert.AreEqual(3, choices.Count);
            Assert.IsTrue(runner.SelectChoice(1)); // "Let me negotiate."
            Assert.IsTrue(runner.Advance()); // n1_noob_neg2 sets noob_negotiated +5 aura
            Assert.IsTrue(story.HasFlag("noob_negotiated"));
            Assert.AreEqual(35, story.GetStat("aura"));
            Assert.IsTrue(runner.Advance()); // n1_noob_deal triggers screenshake fx
            Assert.Contains("screenshake", fxTriggered);
            Assert.IsTrue(runner.Advance()); // n1_noob_deal2
            Assert.IsTrue(runner.Advance()); // n1_noob_deal3 grants item_red_tie + got_tie
            Assert.IsTrue(story.HasFlag("got_tie"));
            Assert.AreEqual(1, story.GetInventoryCount("item_red_tie"));

            // Check Ch02 carry-over flag (sun_ally) into Ch04 StartChapter + branch evaluation
            story.SetFlag("sun_ally", true);
            story.StartChapter("ch04_depression_finale");
            Assert.IsTrue(story.HasFlag("sun_ally"), "Prior chapter flag must carry over into Ch04.");
            story.SetFlag("told_rob", true);
            story.SetFlag("opened_up", true);
            story.SetStat("aura", 75);

            Assert.IsTrue(runner.StartDialogue("pack_ch04_depression_finale", "n4_ending_pick"));
            Assert.IsTrue(runner.Advance());
            Assert.AreEqual("n4_ending_full", runner.CurrentLine.lineId);
            Assert.IsTrue(story.HasFlag("ending_full_glowup"));
            Assert.IsTrue(story.HasFlag("finale_done"));
        }

        [Test]
        public void BindingAltStartsVisibilityAndStats_RoundTripThroughSaveSystem()
        {
            var go = new GameObject("TestNpcBinding");
            _created.Add(go);
            RowbanicStoryBinding binding = go.AddComponent<RowbanicStoryBinding>();
            binding.startNode = "n1_rob_1";
            binding.requireFlags = new[] { "plan_style" };
            binding.hideIfFlags = new[] { "ch01_complete" };
            binding.altStarts = new[]
            {
                new AltStart { requireFlags = new[] { "met_rob" }, startNode = "n1_rob_repeat" }
            };

            var story = new StoryDirector();
            story.LoadChaptersFromResources();
            story.StartChapter("ch01_girlfriend_quest");

            Assert.IsFalse(binding.IsVisible(story.HasFlag));
            story.SetFlag("plan_style", true);
            Assert.IsTrue(binding.IsVisible(story.HasFlag));
            Assert.AreEqual("n1_rob_1", binding.ResolveStartNode(story.HasFlag));

            story.SetFlag("met_rob", true);
            Assert.AreEqual("n1_rob_repeat", binding.ResolveStartNode(story.HasFlag));

            story.SetStat("aura", 72);
            story.SetStat("cringe", 2);
            story.CollectWorldItem("item_1", "item_sunglasses", "SUNGLASSES", 1);

            var saveSystem = new SaveSystem(_tempDir);
            SaveData snapshot = story.CreateSaveSnapshot("Ch04_DepressionFinale", new Vector3(4f, 8f, 0f));
            Assert.IsTrue(saveSystem.Save(0, snapshot));

            Assert.IsTrue(saveSystem.TryLoad(0, out SaveData loaded));
            var restored = new StoryDirector();
            restored.LoadChaptersFromResources();
            restored.ApplySaveSnapshot(loaded);

            Assert.AreEqual("ch01_girlfriend_quest", restored.Progress.ActiveChapterId);
            Assert.AreEqual(72, restored.GetStat("aura"));
            Assert.AreEqual(2, restored.GetStat("cringe"));
            Assert.IsTrue(restored.HasFlag("met_rob"));
            Assert.AreEqual(1, restored.GetInventoryCount("item_sunglasses"));
        }
    }
}
