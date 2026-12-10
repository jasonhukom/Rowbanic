using System;
using System.Collections.Generic;
using Rowbanic.Core;
using Rowbanic.Story;
using UnityEngine;

namespace Rowbanic.Dialogue
{
    /// <summary>
    /// Pure C# dialogue state machine supporting linear progression, branching choices,
    /// flag conditions, and StoryDirector flag/objective integration.
    /// </summary>
    public sealed class DialogueRunner
    {
        private readonly StoryDirector _storyDirector;
        private readonly Dictionary<string, DialogueSequenceData> _sequences =
            new Dictionary<string, DialogueSequenceData>(StringComparer.Ordinal);

        private DialogueSequenceData _activeSequence;
        private int _currentLineIndex = -1;

        public bool IsRunning => _activeSequence != null && _currentLineIndex >= 0;

        public DialogueSequenceData ActiveSequence => _activeSequence;

        public DialogueLineData CurrentLine =>
            IsRunning && _currentLineIndex < _activeSequence.lines.Count
                ? _activeSequence.lines[_currentLineIndex]
                : null;

        public event Action<DialogueSequenceData> OnDialogueStarted;
        public event Action<DialogueLineData, IReadOnlyList<DialogueChoiceData>> OnLinePresented;
        public event Action<DialogueLineData> OnLineEffectsRequested;
        public event Action OnDialogueEnded;

        public DialogueRunner(StoryDirector storyDirector)
        {
            _storyDirector = storyDirector ?? throw new ArgumentNullException(nameof(storyDirector));
        }

        public void LoadSequencesFromResources()
        {
            TextAsset[] assets = AssetCatalog.LoadAllDataAssets(AssetCatalog.Data.DialogueFolder);
            if (assets == null)
                return;

            foreach (TextAsset asset in assets)
            {
                if (asset == null || string.IsNullOrWhiteSpace(asset.text))
                    continue;

                try
                {
                    DialogueSequenceData parsed = JsonUtility.FromJson<DialogueSequenceData>(asset.text);
                    if (parsed != null && !string.IsNullOrWhiteSpace(parsed.sequenceId))
                        RegisterSequence(parsed);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Rowbanic] Failed to parse dialogue JSON '{asset.name}': {ex.Message}");
                }
            }
        }

        public void RegisterSequence(DialogueSequenceData sequence)
        {
            if (sequence == null || string.IsNullOrWhiteSpace(sequence.sequenceId))
                throw new ArgumentException("Dialogue sequence must have a non-empty sequenceId.", nameof(sequence));

            sequence.lines ??= new List<DialogueLineData>();
            foreach (DialogueLineData line in sequence.lines)
            {
                line.choices ??= new List<DialogueChoiceData>();
                line.branches ??= new List<DialogueBranchData>();
                line.setFlagsOnDisplay ??= new List<string>();
                line.clearFlagsOnDisplay ??= new List<string>();
                line.statsOnDisplay ??= new List<DialogueStatDelta>();
                foreach (DialogueChoiceData choice in line.choices)
                {
                    choice.requireFlags ??= new List<string>();
                    choice.hideIfFlags ??= new List<string>();
                    choice.setFlags ??= new List<string>();
                    choice.stats ??= new List<DialogueStatDelta>();
                }
            }

            _sequences[sequence.sequenceId] = sequence;
        }

        public bool StartDialogue(string sequenceId)
        {
            return StartDialogue(sequenceId, null);
        }

        public bool StartDialogue(string sequenceId, string entryLineId)
        {
            if (string.IsNullOrWhiteSpace(sequenceId) ||
                !_sequences.TryGetValue(sequenceId, out DialogueSequenceData sequence) ||
                sequence.lines == null ||
                sequence.lines.Count == 0)
            {
                Debug.LogWarning($"[Rowbanic] Dialogue sequence '{sequenceId}' missing or empty.");
                return false;
            }

            int startIndex = 0;
            if (!string.IsNullOrWhiteSpace(entryLineId))
            {
                bool found = false;
                for (int i = 0; i < sequence.lines.Count; i++)
                {
                    if (string.Equals(sequence.lines[i].lineId, entryLineId, StringComparison.Ordinal))
                    {
                        startIndex = i;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    Debug.LogWarning($"[Rowbanic] Entry line '{entryLineId}' not found in sequence '{sequenceId}'.");
                    return false;
                }
            }

            _activeSequence = sequence;
            _currentLineIndex = startIndex;
            OnDialogueStarted?.Invoke(sequence);
            PresentCurrentLine();
            return true;
        }

        /// <summary>
        /// Advances to the next line if no branching choices are pending.
        /// </summary>
        public bool Advance()
        {
            if (!IsRunning)
                return false;

            IReadOnlyList<DialogueChoiceData> availableChoices = GetAvailableChoices(CurrentLine);
            if (availableChoices.Count > 0)
                return false;

            DialogueLineData line = CurrentLine;
            if (line?.branches != null && line.branches.Count > 0)
            {
                string branchTarget = EvaluateBranches(line.branches);
                return AdvanceToLineOrNext(branchTarget);
            }

            return AdvanceToLineOrNext(line?.nextLineId);
        }

        /// <summary>
        /// Applies a player's dialogue choice and either jumps to nextLineId, chains into nextSequenceId, or continues/ends.
        /// </summary>
        public bool SelectChoice(int availableChoiceIndex)
        {
            if (!IsRunning)
                return false;

            IReadOnlyList<DialogueChoiceData> availableChoices = GetAvailableChoices(CurrentLine);
            if (availableChoiceIndex < 0 || availableChoiceIndex >= availableChoices.Count)
                return false;

            DialogueChoiceData choice = availableChoices[availableChoiceIndex];

            if (!string.IsNullOrWhiteSpace(choice.setFlagOnSelect))
                _storyDirector.SetFlag(choice.setFlagOnSelect, true);

            if (choice.setFlags != null)
            {
                foreach (string flag in choice.setFlags)
                {
                    if (!string.IsNullOrWhiteSpace(flag))
                        _storyDirector.SetFlag(flag, true);
                }
            }

            if (choice.stats != null)
            {
                foreach (DialogueStatDelta delta in choice.stats)
                {
                    if (!string.IsNullOrWhiteSpace(delta.key))
                        _storyDirector.AddStat(delta.key, delta.value);
                }
            }

            if (!string.IsNullOrWhiteSpace(choice.completeObjectiveId))
                _storyDirector.CompleteObjective(choice.completeObjectiveId);

            if (!string.IsNullOrWhiteSpace(choice.nextSequenceId))
                return StartDialogue(choice.nextSequenceId);

            return AdvanceToLineOrNext(choice.nextLineId);
        }

        private bool AdvanceToLineOrNext(string targetLineId)
        {
            if (!string.IsNullOrWhiteSpace(targetLineId))
            {
                if (string.Equals(targetLineId, "__END__", StringComparison.Ordinal))
                {
                    EndDialogue();
                    return true;
                }

                for (int i = 0; i < _activeSequence.lines.Count; i++)
                {
                    if (string.Equals(_activeSequence.lines[i].lineId, targetLineId, StringComparison.Ordinal))
                    {
                        _currentLineIndex = i;
                        PresentCurrentLine();
                        return true;
                    }
                }

                Debug.LogWarning($"[Rowbanic] Dialogue target line '{targetLineId}' not found in '{_activeSequence.sequenceId}'. Ending dialogue.");
                EndDialogue();
                return true;
            }

            _currentLineIndex++;
            if (_currentLineIndex >= _activeSequence.lines.Count)
            {
                EndDialogue();
                return true;
            }

            PresentCurrentLine();
            return true;
        }

        public void EndDialogue()
        {
            if (!IsRunning)
                return;

            _activeSequence = null;
            _currentLineIndex = -1;
            OnDialogueEnded?.Invoke();
        }

        public IReadOnlyList<DialogueChoiceData> GetAvailableChoices(DialogueLineData line)
        {
            var available = new List<DialogueChoiceData>();
            if (line == null || line.choices == null)
                return available;

            foreach (DialogueChoiceData choice in line.choices)
            {
                if (choice == null)
                    continue;

                if (!string.IsNullOrWhiteSpace(choice.requiredFlag) && !_storyDirector.HasFlag(choice.requiredFlag))
                    continue;

                if (!AreConditionsMet(choice.requireFlags, choice.hideIfFlags, null))
                    continue;

                available.Add(choice);
            }

            return available;
        }

        private string EvaluateBranches(List<DialogueBranchData> branches)
        {
            foreach (DialogueBranchData branch in branches)
            {
                if (branch == null)
                    continue;

                if (AreConditionsMet(branch.requireFlags, branch.hideIfFlags, branch.minStats))
                    return branch.nextLineId;
            }

            return "__END__";
        }

        private bool AreConditionsMet(
            List<string> requireFlags,
            List<string> hideIfFlags,
            List<DialogueStatDelta> minStats)
        {
            if (requireFlags != null)
            {
                foreach (string flag in requireFlags)
                {
                    if (!string.IsNullOrWhiteSpace(flag) && !_storyDirector.HasFlag(flag))
                        return false;
                }
            }

            if (hideIfFlags != null)
            {
                foreach (string flag in hideIfFlags)
                {
                    if (!string.IsNullOrWhiteSpace(flag) && _storyDirector.HasFlag(flag))
                        return false;
                }
            }

            if (minStats != null)
            {
                foreach (DialogueStatDelta min in minStats)
                {
                    if (!string.IsNullOrWhiteSpace(min.key) && _storyDirector.GetStat(min.key) < min.value)
                        return false;
                }
            }

            return true;
        }

        private void PresentCurrentLine()
        {
            DialogueLineData line = CurrentLine;
            if (line == null)
            {
                EndDialogue();
                return;
            }

            if (!string.IsNullOrWhiteSpace(line.setFlagOnDisplay))
                _storyDirector.SetFlag(line.setFlagOnDisplay, true);

            if (line.setFlagsOnDisplay != null)
            {
                foreach (string flag in line.setFlagsOnDisplay)
                {
                    if (!string.IsNullOrWhiteSpace(flag))
                        _storyDirector.SetFlag(flag, true);
                }
            }

            if (line.clearFlagsOnDisplay != null)
            {
                foreach (string flag in line.clearFlagsOnDisplay)
                {
                    if (!string.IsNullOrWhiteSpace(flag))
                        _storyDirector.SetFlag(flag, false);
                }
            }

            if (line.statsOnDisplay != null)
            {
                foreach (DialogueStatDelta statDelta in line.statsOnDisplay)
                {
                    if (!string.IsNullOrWhiteSpace(statDelta.key))
                        _storyDirector.AddStat(statDelta.key, statDelta.value);
                }
            }

            if (!string.IsNullOrWhiteSpace(line.objectiveAdd))
                _storyDirector.AddObjective(line.objectiveAdd);

            if (!string.IsNullOrWhiteSpace(line.objectiveComplete))
                _storyDirector.CompleteObjective(line.objectiveComplete);

            if (!string.IsNullOrWhiteSpace(line.giveItem))
            {
                string displayName = FormatItemDisplayName(line.giveItem);
                _storyDirector.CollectWorldItem("dialogue_item_" + line.giveItem, line.giveItem, displayName, 1);
            }

            OnLineEffectsRequested?.Invoke(line);

            IReadOnlyList<DialogueChoiceData> choices = GetAvailableChoices(line);
            OnLinePresented?.Invoke(line, choices);
        }

        private static string FormatItemDisplayName(string itemId)
        {
            string trimmed = itemId.StartsWith("item_", StringComparison.Ordinal) ? itemId.Substring(5) : itemId;
            return trimmed.Replace('_', ' ').ToUpperInvariant();
        }
    }
}
