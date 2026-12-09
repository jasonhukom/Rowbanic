using System.Collections.Generic;

namespace Rowbanic.Story
{
    /// <summary>
    /// Mutable runtime progress state for the active Story Mode playthrough.
    /// </summary>
    public sealed class StoryProgressState
    {
        public string ActiveChapterId { get; set; } = string.Empty;
        public HashSet<string> CompletedChapterIds { get; } = new HashSet<string>();
        public HashSet<string> CompletedObjectiveIds { get; } = new HashSet<string>();
        public Dictionary<string, bool> Flags { get; } = new Dictionary<string, bool>();

        public void Clear()
        {
            ActiveChapterId = string.Empty;
            CompletedChapterIds.Clear();
            CompletedObjectiveIds.Clear();
            Flags.Clear();
        }
    }
}
