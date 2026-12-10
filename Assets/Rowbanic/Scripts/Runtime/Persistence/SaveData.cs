using System;
using System.Collections.Generic;

namespace Rowbanic.Persistence
{
    /// <summary>
    /// Serializable key-value pair for story state flags compatible with Unity JsonUtility.
    /// </summary>
    [Serializable]
    public struct StoryFlagEntry
    {
        public string key;
        public bool value;
    }

    /// <summary>
    /// Serializable inventory item counter compatible with Unity JsonUtility.
    /// </summary>
    [Serializable]
    public struct InventoryItemEntry
    {
        public string itemId;
        public string displayName;
        public int count;
    }

    /// <summary>
    /// Serializable integer stat entry (e.g. aura, cringe) compatible with Unity JsonUtility.
    /// </summary>
    [Serializable]
    public struct StoryStatEntry
    {
        public string key;
        public int value;
    }

    /// <summary>
    /// Versioned Story Mode save-slot payload serialized to JSON on both PC and Mobile.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int schemaVersion = 1;
        public string saveTimestampUtc = string.Empty;
        public string activeChapterId = string.Empty;
        public string sceneName = string.Empty;
        public float playerPosX;
        public float playerPosY;
        public float playerPosZ;
        public List<string> completedChapterIds = new List<string>();
        public List<string> completedObjectiveIds = new List<string>();
        public List<StoryFlagEntry> storyFlags = new List<StoryFlagEntry>();
        public List<InventoryItemEntry> inventoryItems = new List<InventoryItemEntry>();
        public List<string> collectedWorldObjectIds = new List<string>();
        public List<StoryStatEntry> stats = new List<StoryStatEntry>();
    }
}
