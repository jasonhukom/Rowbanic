using System;
using System.Collections.Generic;

namespace Rowbanic.Dialogue
{
    /// <summary>
    /// Serializable stat change or minimum threshold key-value pair.
    /// </summary>
    [Serializable]
    public sealed class DialogueStatDelta
    {
        public string key = string.Empty;
        public int value;
    }

    /// <summary>
    /// Conditional automatic branch evaluated after presenting a dialogue node (first matching wins).
    /// </summary>
    [Serializable]
    public sealed class DialogueBranchData
    {
        public string nextLineId = string.Empty;
        public List<string> requireFlags = new List<string>();
        public List<string> hideIfFlags = new List<string>();
        public List<DialogueStatDelta> minStats = new List<DialogueStatDelta>();
    }

    /// <summary>
    /// Branching choice displayed at the end of a dialogue line.
    /// </summary>
    [Serializable]
    public sealed class DialogueChoiceData
    {
        public string choiceText = string.Empty;
        public string nextLineId = string.Empty;
        public string nextSequenceId = string.Empty;
        public string requiredFlag = string.Empty;
        public string setFlagOnSelect = string.Empty;
        public string completeObjectiveId = string.Empty;
        public List<string> requireFlags = new List<string>();
        public List<string> hideIfFlags = new List<string>();
        public List<string> setFlags = new List<string>();
        public List<DialogueStatDelta> stats = new List<DialogueStatDelta>();
    }

    /// <summary>
    /// Single spoken or narrative line inside a dialogue sequence.
    /// </summary>
    [Serializable]
    public sealed class DialogueLineData
    {
        public string lineId = string.Empty;
        public string speakerId = string.Empty;
        public string speakerName = string.Empty;
        public string portraitResourceKey = string.Empty;
        public string text = string.Empty;
        public string voiceCueKey = string.Empty;
        public string setFlagOnDisplay = string.Empty;
        public string nextLineId = string.Empty;
        public List<DialogueChoiceData> choices = new List<DialogueChoiceData>();
        public List<DialogueBranchData> branches = new List<DialogueBranchData>();
        public List<string> setFlagsOnDisplay = new List<string>();
        public List<string> clearFlagsOnDisplay = new List<string>();
        public List<DialogueStatDelta> statsOnDisplay = new List<DialogueStatDelta>();
        public string objectiveAdd = string.Empty;
        public string objectiveComplete = string.Empty;
        public string giveItem = string.Empty;
        public string fx = string.Empty;
        public string music = string.Empty;
        public string background = string.Empty;
    }

    /// <summary>
    /// Complete dialogue sequence loaded from JSON or a ScriptableObject.
    /// </summary>
    [Serializable]
    public sealed class DialogueSequenceData
    {
        public string sequenceId = string.Empty;
        public string title = string.Empty;
        public List<DialogueLineData> lines = new List<DialogueLineData>();
    }
}
