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
                line.choices ??= new List<DialogueChoiceData>();

            _sequences[sequence.sequenceId] = sequence;
        }

        public bool StartDialogue(string sequenceId)
        {
            if (string.IsNullOrWhiteSpace(sequenceId) ||
                !_sequences.TryGetValue(sequenceId, out DialogueSequenceData sequence) ||
                sequence.lines == null ||
                sequence.lines.Count == 0)
            {
                Debug.LogWarning($"[Rowbanic] Dialogue sequence '{sequenceId}' missing or empty.");
                return false;
            }

            _activeSequence = sequence;
            _currentLineIndex = 0;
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

            _currentLineIndex++;
            if (_currentLineIndex >= _activeSequence.lines.Count)
            {
                EndDialogue();
                return true;
            }

            PresentCurrentLine();
            return true;
        }

        /// <summary>
        /// Applies a player's dialogue choice and either chains into nextSequenceId or continues/ends.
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

            if (!string.IsNullOrWhiteSpace(choice.completeObjectiveId))
                _storyDirector.CompleteObjective(choice.completeObjectiveId);

            if (!string.IsNullOrWhiteSpace(choice.nextSequenceId))
                return StartDialogue(choice.nextSequenceId);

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

                if (string.IsNullOrWhiteSpace(choice.requiredFlag) || _storyDirector.HasFlag(choice.requiredFlag))
                    available.Add(choice);
            }

            return available;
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

            IReadOnlyList<DialogueChoiceData> choices = GetAvailableChoices(line);
            OnLinePresented?.Invoke(line, choices);
        }
    }
}
