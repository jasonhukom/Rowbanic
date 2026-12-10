using System;
using System.Collections.Generic;
using System.Linq;
using Rowbanic.Core;
using Rowbanic.Persistence;
using UnityEngine;

namespace Rowbanic.Story
{
    /// <summary>
    /// Coordinates chapters, story flags, quest objectives, and save-state snapshots.
    /// </summary>
    public sealed class StoryDirector
    {
        private readonly Dictionary<string, StoryChapterData> _chaptersById =
            new Dictionary<string, StoryChapterData>(StringComparer.Ordinal);
        private readonly List<StoryChapterData> _orderedChapters = new List<StoryChapterData>();

        public StoryProgressState Progress { get; } = new StoryProgressState();

        public StoryChapterData ActiveChapter =>
            !string.IsNullOrEmpty(Progress.ActiveChapterId) &&
            _chaptersById.TryGetValue(Progress.ActiveChapterId, out StoryChapterData chapter)
                ? chapter
                : null;

        public IReadOnlyList<StoryChapterData> Chapters => _orderedChapters;

        public event Action<StoryChapterData> OnChapterStarted;
        public event Action<StoryChapterData> OnChapterCompleted;
        public event Action<string, bool> OnFlagChanged;
        public event Action<string> OnObjectiveAdded;
        public event Action<string> OnObjectiveCompleted;
        public event Action<string, int> OnInventoryChanged;
        public event Action<string, int> OnStatChanged;

        public void LoadChaptersFromResources()
        {
            TextAsset[] assets = AssetCatalog.LoadAllDataAssets(AssetCatalog.Data.ChaptersFolder);
            if (assets == null)
                return;

            foreach (TextAsset asset in assets)
            {
                if (asset == null || string.IsNullOrWhiteSpace(asset.text))
                    continue;

                try
                {
                    StoryChapterData parsed = JsonUtility.FromJson<StoryChapterData>(asset.text);
                    if (parsed != null && !string.IsNullOrWhiteSpace(parsed.chapterId))
                        RegisterChapter(parsed);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Rowbanic] Failed to parse chapter JSON '{asset.name}': {ex.Message}");
                }
            }
        }

        public void RegisterChapter(StoryChapterData chapter)
        {
            if (chapter == null || string.IsNullOrWhiteSpace(chapter.chapterId))
                throw new ArgumentException("Chapter must have a non-empty chapterId.", nameof(chapter));

            chapter.objectives ??= new List<StoryObjectiveData>();
            chapter.flagDefaultsList ??= new List<StoryFlagDefaultEntry>();
            chapter.statDefaultsList ??= new List<StoryStatDefaultEntry>();
            _chaptersById[chapter.chapterId] = chapter;

            _orderedChapters.RemoveAll(c => c.chapterId == chapter.chapterId);
            _orderedChapters.Add(chapter);
            _orderedChapters.Sort((a, b) => a.chapterNumber.CompareTo(b.chapterNumber));
        }

        public StoryChapterData GetFirstChapter() => _orderedChapters.Count > 0 ? _orderedChapters[0] : null;

        public bool TryGetChapter(string chapterId, out StoryChapterData chapter)
        {
            if (string.IsNullOrWhiteSpace(chapterId))
            {
                chapter = null;
                return false;
            }

            return _chaptersById.TryGetValue(chapterId, out chapter);
        }

        public bool IsChapterUnlocked(StoryChapterData chapter)
        {
            if (chapter == null)
                return false;

            if (string.IsNullOrWhiteSpace(chapter.requiredFlagToUnlock))
                return true;

            return HasFlag(chapter.requiredFlagToUnlock);
        }

        public bool IsChapterCompleted(string chapterId) =>
            !string.IsNullOrEmpty(chapterId) && Progress.CompletedChapterIds.Contains(chapterId);

        public void ResetProgress()
        {
            Progress.Clear();
        }

        public bool StartChapter(string chapterId)
        {
            if (!TryGetChapter(chapterId, out StoryChapterData chapter))
            {
                Debug.LogWarning($"[Rowbanic] Chapter '{chapterId}' not found.");
                return false;
            }

            Progress.ActiveChapterId = chapter.chapterId;

            if (chapter.flagDefaultsList != null)
            {
                foreach (StoryFlagDefaultEntry entry in chapter.flagDefaultsList)
                {
                    if (!string.IsNullOrWhiteSpace(entry.key) && !Progress.Flags.ContainsKey(entry.key))
                        Progress.Flags[entry.key] = entry.value;
                }
            }

            if (chapter.statDefaultsList != null)
            {
                foreach (StoryStatDefaultEntry entry in chapter.statDefaultsList)
                {
                    if (!string.IsNullOrWhiteSpace(entry.key) && !Progress.Stats.ContainsKey(entry.key))
                        Progress.Stats[entry.key] = entry.value;
                }
            }

            OnChapterStarted?.Invoke(chapter);
            return true;
        }

        public bool CompleteActiveChapter()
        {
            StoryChapterData active = ActiveChapter;
            if (active == null)
                return false;

            Progress.CompletedChapterIds.Add(active.chapterId);
            if (!string.IsNullOrWhiteSpace(active.completionFlag))
                SetFlag(active.completionFlag, true);

            OnChapterCompleted?.Invoke(active);
            return true;
        }

        public bool HasFlag(string flagKey)
        {
            if (string.IsNullOrWhiteSpace(flagKey))
                return false;

            return Progress.Flags.TryGetValue(flagKey, out bool val) && val;
        }

        public void SetFlag(string flagKey, bool value)
        {
            if (string.IsNullOrWhiteSpace(flagKey))
                return;

            Progress.Flags[flagKey] = value;
            OnFlagChanged?.Invoke(flagKey, value);

            if (value)
                SyncObjectivesForFlag(flagKey);
        }

        public bool AddObjective(string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId))
                return false;

            if (Progress.CompletedObjectiveIds.Contains(objectiveId))
                return false;

            if (!Progress.ActiveObjectiveOrder.Contains(objectiveId))
                Progress.ActiveObjectiveOrder.Add(objectiveId);

            OnObjectiveAdded?.Invoke(objectiveId);
            return true;
        }

        public bool CompleteObjective(string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId))
                return false;

            Progress.ActiveObjectiveOrder.Remove(objectiveId);
            if (!Progress.CompletedObjectiveIds.Add(objectiveId))
                return false;

            OnObjectiveCompleted?.Invoke(objectiveId);
            return true;
        }

        public int GetStat(string statKey, int defaultValue = 0)
        {
            if (string.IsNullOrWhiteSpace(statKey))
                return defaultValue;

            return Progress.Stats.TryGetValue(statKey, out int val) ? val : defaultValue;
        }

        public void SetStat(string statKey, int value)
        {
            if (string.IsNullOrWhiteSpace(statKey))
                return;

            Progress.Stats[statKey] = value;
            OnStatChanged?.Invoke(statKey, value);
        }

        public int AddStat(string statKey, int delta)
        {
            if (string.IsNullOrWhiteSpace(statKey))
                return 0;

            int next = GetStat(statKey) + delta;
            SetStat(statKey, next);
            return next;
        }

        public bool IsObjectiveComplete(string objectiveId) =>
            !string.IsNullOrEmpty(objectiveId) && Progress.CompletedObjectiveIds.Contains(objectiveId);

        public bool HasCollectedWorldItem(string worldObjectId) =>
            !string.IsNullOrWhiteSpace(worldObjectId) && Progress.CollectedWorldObjectIds.Contains(worldObjectId);

        public bool CollectWorldItem(string worldObjectId, string itemId, string displayName = "", int amount = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
                return false;

            if (!string.IsNullOrWhiteSpace(worldObjectId) && !Progress.CollectedWorldObjectIds.Add(worldObjectId))
                return false;

            Progress.InventoryCounts.TryGetValue(itemId, out int existing);
            int updated = existing + amount;
            Progress.InventoryCounts[itemId] = updated;

            if (!string.IsNullOrWhiteSpace(displayName))
                Progress.InventoryDisplayNames[itemId] = displayName;
            else if (!Progress.InventoryDisplayNames.ContainsKey(itemId))
                Progress.InventoryDisplayNames[itemId] = itemId;

            OnInventoryChanged?.Invoke(itemId, updated);
            return true;
        }

        public int GetInventoryCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            return Progress.InventoryCounts.TryGetValue(itemId, out int count) ? count : 0;
        }

        public int GetTotalInventoryCount()
        {
            int total = 0;
            foreach (int count in Progress.InventoryCounts.Values)
                total += count;
            return total;
        }

        public string GetItemDisplayName(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return string.Empty;

            return Progress.InventoryDisplayNames.TryGetValue(itemId, out string label) && !string.IsNullOrWhiteSpace(label)
                ? label
                : itemId;
        }

        public StoryObjectiveData GetCurrentActiveObjective()
        {
            StoryChapterData active = ActiveChapter;
            if (active == null || active.objectives == null)
                return null;

            for (int i = Progress.ActiveObjectiveOrder.Count - 1; i >= 0; i--)
            {
                string id = Progress.ActiveObjectiveOrder[i];
                if (IsObjectiveComplete(id))
                    continue;

                StoryObjectiveData match = active.objectives.FirstOrDefault(o =>
                    string.Equals(o.objectiveId, id, StringComparison.Ordinal));
                if (match != null)
                    return match;
            }

            return active.objectives.FirstOrDefault(obj => !IsObjectiveComplete(obj.objectiveId));
        }

        public SaveData CreateSaveSnapshot(string sceneName, Vector3 playerPosition)
        {
            var data = new SaveData
            {
                schemaVersion = 1,
                activeChapterId = Progress.ActiveChapterId ?? string.Empty,
                sceneName = sceneName ?? string.Empty,
                playerPosX = playerPosition.x,
                playerPosY = playerPosition.y,
                playerPosZ = playerPosition.z,
                completedChapterIds = new List<string>(Progress.CompletedChapterIds),
                completedObjectiveIds = new List<string>(Progress.CompletedObjectiveIds),
                storyFlags = new List<StoryFlagEntry>()
            };

            foreach (KeyValuePair<string, bool> pair in Progress.Flags)
            {
                data.storyFlags.Add(new StoryFlagEntry
                {
                    key = pair.Key,
                    value = pair.Value
                });
            }

            foreach (KeyValuePair<string, int> pair in Progress.InventoryCounts)
            {
                data.inventoryItems.Add(new InventoryItemEntry
                {
                    itemId = pair.Key,
                    displayName = GetItemDisplayName(pair.Key),
                    count = pair.Value
                });
            }

            data.collectedWorldObjectIds.AddRange(Progress.CollectedWorldObjectIds);

            foreach (KeyValuePair<string, int> pair in Progress.Stats)
            {
                data.stats.Add(new StoryStatEntry
                {
                    key = pair.Key,
                    value = pair.Value
                });
            }

            return data;
        }

        public void ApplySaveSnapshot(SaveData saveData)
        {
            if (saveData == null)
                throw new ArgumentNullException(nameof(saveData));

            Progress.Clear();
            Progress.ActiveChapterId = saveData.activeChapterId ?? string.Empty;

            if (saveData.completedChapterIds != null)
            {
                foreach (string id in saveData.completedChapterIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        Progress.CompletedChapterIds.Add(id);
                }
            }

            if (saveData.completedObjectiveIds != null)
            {
                foreach (string objId in saveData.completedObjectiveIds)
                {
                    if (!string.IsNullOrWhiteSpace(objId))
                        Progress.CompletedObjectiveIds.Add(objId);
                }
            }

            if (saveData.storyFlags != null)
            {
                foreach (StoryFlagEntry entry in saveData.storyFlags)
                {
                    if (!string.IsNullOrWhiteSpace(entry.key))
                        Progress.Flags[entry.key] = entry.value;
                }
            }

            if (saveData.inventoryItems != null)
            {
                foreach (InventoryItemEntry entry in saveData.inventoryItems)
                {
                    if (!string.IsNullOrWhiteSpace(entry.itemId) && entry.count > 0)
                    {
                        Progress.InventoryCounts[entry.itemId] = entry.count;
                        if (!string.IsNullOrWhiteSpace(entry.displayName))
                            Progress.InventoryDisplayNames[entry.itemId] = entry.displayName;
                    }
                }
            }

            if (saveData.collectedWorldObjectIds != null)
            {
                foreach (string worldId in saveData.collectedWorldObjectIds)
                {
                    if (!string.IsNullOrWhiteSpace(worldId))
                        Progress.CollectedWorldObjectIds.Add(worldId);
                }
            }

            if (saveData.stats != null)
            {
                foreach (StoryStatEntry stat in saveData.stats)
                {
                    if (!string.IsNullOrWhiteSpace(stat.key))
                        Progress.Stats[stat.key] = stat.value;
                }
            }
        }

        private void SyncObjectivesForFlag(string flagKey)
        {
            StoryChapterData active = ActiveChapter;
            if (active == null || active.objectives == null)
                return;

            foreach (StoryObjectiveData objective in active.objectives)
            {
                if (!string.IsNullOrWhiteSpace(objective.completionFlag) &&
                    string.Equals(objective.completionFlag, flagKey, StringComparison.Ordinal))
                {
                    CompleteObjective(objective.objectiveId);
                }
            }
        }
    }
}
