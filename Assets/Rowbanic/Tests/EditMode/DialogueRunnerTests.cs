using NUnit.Framework;
using Rowbanic.Dialogue;
using Rowbanic.Story;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class DialogueRunnerTests
    {
        private StoryDirector _story;
        private DialogueRunner _runner;

        [SetUp]
        public void SetUp()
        {
            _story = new StoryDirector();
            _story.RegisterChapter(new StoryChapterData
            {
                chapterId = "ch1",
                chapterNumber = 1,
                title = "Prologue",
                objectives =
                {
                    new StoryObjectiveData
                    {
                        objectiveId = "obj_greet",
                        title = "Speak to Elder",
                        completionFlag = "spoke_elder"
                    }
                }
            });
            _story.StartChapter("ch1");

            _runner = new DialogueRunner(_story);
            _runner.RegisterSequence(new DialogueSequenceData
            {
                sequenceId = "seq_main",
                lines =
                {
                    new DialogueLineData
                    {
                        lineId = "l1",
                        speakerName = "Elder",
                        text = "Welcome.",
                        setFlagOnDisplay = "saw_greeting"
                    },
                    new DialogueLineData
                    {
                        lineId = "l2",
                        speakerName = "Elder",
                        text = "Choose wisely.",
                        choices =
                        {
                            new DialogueChoiceData
                            {
                                choiceText = "Secret Option",
                                requiredFlag = "has_key",
                                setFlagOnSelect = "opened_secret"
                            },
                            new DialogueChoiceData
                            {
                                choiceText = "Proceed",
                                setFlagOnSelect = "spoke_elder",
                                nextSequenceId = "seq_followup"
                            }
                        }
                    }
                }
            });

            _runner.RegisterSequence(new DialogueSequenceData
            {
                sequenceId = "seq_followup",
                lines =
                {
                    new DialogueLineData
                    {
                        lineId = "f1",
                        speakerName = "Aria",
                        text = "Onward!"
                    }
                }
            });
        }

        [Test]
        public void LinearAndBranchingDialogue_UpdatesStoryFlagsAndObjectives()
        {
            bool ended = false;
            _runner.OnDialogueEnded += () => ended = true;

            Assert.IsTrue(_runner.StartDialogue("seq_main"));
            Assert.IsTrue(_runner.IsRunning);
            Assert.IsTrue(_story.HasFlag("saw_greeting"));
            Assert.AreEqual("l1", _runner.CurrentLine.lineId);

            // Advance to choice line
            Assert.IsTrue(_runner.Advance());
            Assert.AreEqual("l2", _runner.CurrentLine.lineId);

            // Cannot auto-advance when choices exist
            Assert.IsFalse(_runner.Advance());

            // Secret option is filtered out because has_key is false
            var available = _runner.GetAvailableChoices(_runner.CurrentLine);
            Assert.AreEqual(1, available.Count);
            Assert.AreEqual("Proceed", available[0].choiceText);

            // Select choice -> sets flag, completes objective, chains into seq_followup
            Assert.IsTrue(_runner.SelectChoice(0));
            Assert.IsTrue(_story.HasFlag("spoke_elder"));
            Assert.IsTrue(_story.IsObjectiveComplete("obj_greet"));
            Assert.AreEqual("f1", _runner.CurrentLine.lineId);

            // Advance past end -> ends dialogue
            Assert.IsTrue(_runner.Advance());
            Assert.IsFalse(_runner.IsRunning);
            Assert.IsTrue(ended);
        }

        [Test]
        public void InSequenceNodeBranching_JumpsToNextLineIdAndMerges()
        {
            _runner.RegisterSequence(new DialogueSequenceData
            {
                sequenceId = "seq_branch_merge",
                lines =
                {
                    new DialogueLineData
                    {
                        lineId = "n1",
                        text = "Pick a path.",
                        choices =
                        {
                            new DialogueChoiceData { choiceText = "Left", nextLineId = "n2", setFlagOnSelect = "took_left" },
                            new DialogueChoiceData { choiceText = "Right", nextLineId = "n3", setFlagOnSelect = "took_right" }
                        }
                    },
                    new DialogueLineData { lineId = "n2", text = "Left branch.", nextLineId = "n4" },
                    new DialogueLineData { lineId = "n3", text = "Right branch.", nextLineId = "n4" },
                    new DialogueLineData { lineId = "n4", text = "Merged ending.", nextLineId = "__END__" }
                }
            });

            Assert.IsTrue(_runner.StartDialogue("seq_branch_merge"));
            Assert.AreEqual("n1", _runner.CurrentLine.lineId);

            Assert.IsTrue(_runner.SelectChoice(0));
            Assert.IsTrue(_story.HasFlag("took_left"));
            Assert.AreEqual("n2", _runner.CurrentLine.lineId);

            Assert.IsTrue(_runner.Advance());
            Assert.AreEqual("n4", _runner.CurrentLine.lineId);

            Assert.IsTrue(_runner.Advance());
            Assert.IsFalse(_runner.IsRunning);
        }
    }
}
