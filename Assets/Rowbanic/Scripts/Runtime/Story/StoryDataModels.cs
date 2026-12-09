using System;
using System.Collections.Generic;

namespace Rowbanic.Story
{
    /// <summary>
    /// Individual quest or milestone objective inside a Story Mode chapter.
    /// </summary>
    [Serializable]
    public sealed class StoryObjectiveData
    {
        public string objectiveId = string.Empty;
        public string title = string.Empty;
        public string description = string.Empty;
        public string completionFlag = string.Empty;
        public bool isOptional;
    }

    /// <summary>
    /// Serializable Story Mode chapter definition (loaded from JSON or ScriptableObject).
    /// </summary>
    [Serializable]
    public sealed class StoryChapterData
    {
        public string chapterId = string.Empty;
        public int chapterNumber = 1;
        public string title = string.Empty;
        public string subtitle = string.Empty;
        public string description = string.Empty;
        public string sceneName = string.Empty;
        public string openingDialogueId = string.Empty;
        public string completionDialogueId = string.Empty;
        public string bgmKey = string.Empty;
        public string thumbnailResourceKey = string.Empty;
        public string requiredFlagToUnlock = string.Empty;
        public string completionFlag = string.Empty;
        public List<StoryObjectiveData> objectives = new List<StoryObjectiveData>();
    }
}
