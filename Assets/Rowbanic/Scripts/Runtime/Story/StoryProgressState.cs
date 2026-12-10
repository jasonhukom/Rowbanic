using System;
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
        public List<string> ActiveObjectiveOrder { get; } = new List<string>();
        public Dictionary<string, bool> Flags { get; } = new Dictionary<string, bool>();
        public Dictionary<string, int> Stats { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, int> InventoryCounts { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public Dictionary<string, string> InventoryDisplayNames { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public HashSet<string> CollectedWorldObjectIds { get; } = new HashSet<string>(StringComparer.Ordinal);

        public void Clear()
        {
            ActiveChapterId = string.Empty;
            CompletedChapterIds.Clear();
            CompletedObjectiveIds.Clear();
            ActiveObjectiveOrder.Clear();
            Flags.Clear();
            Stats.Clear();
            InventoryCounts.Clear();
            InventoryDisplayNames.Clear();
            CollectedWorldObjectIds.Clear();
        }
    }
}
