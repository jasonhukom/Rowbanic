using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Rowbanic.Persistence
{
    /// <summary>
    /// Cross-platform JSON save/load manager supporting multiple slots and resilient parsing.
    /// </summary>
    public sealed class SaveSystem
    {
        private readonly string _saveDirectory;

        public string SaveDirectory => _saveDirectory;

        public SaveSystem(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
                throw new ArgumentException("Save directory cannot be empty.", nameof(saveDirectory));

            _saveDirectory = saveDirectory;
        }

        public string GetSlotPath(int slotIndex)
        {
            if (slotIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(slotIndex), "Slot index must be non-negative.");

            return Path.Combine(_saveDirectory, $"rowbanic_slot_{slotIndex}.json");
        }

        public bool HasSave(int slotIndex)
        {
            return slotIndex >= 0 && File.Exists(GetSlotPath(slotIndex));
        }

        public bool Save(int slotIndex, SaveData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            try
            {
                Directory.CreateDirectory(_saveDirectory);
                data.schemaVersion = Math.Max(1, data.schemaVersion);
                data.saveTimestampUtc = DateTime.UtcNow.ToString("o");

                string targetPath = GetSlotPath(slotIndex);
                string tempPath = targetPath + ".tmp";
                string json = JsonUtility.ToJson(data, prettyPrint: true);

                File.WriteAllText(tempPath, json);
                if (File.Exists(targetPath))
                    File.Delete(targetPath);

                File.Move(tempPath, targetPath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Rowbanic] Failed to save slot {slotIndex}: {ex.Message}");
                return false;
            }
        }

        public bool TryLoad(int slotIndex, out SaveData data)
        {
            data = null;
            if (slotIndex < 0)
                return false;

            string targetPath = GetSlotPath(slotIndex);
            if (!File.Exists(targetPath))
                return false;

            try
            {
                string json = File.ReadAllText(targetPath);
                if (string.IsNullOrWhiteSpace(json))
                    return false;

                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null || parsed.schemaVersion <= 0)
                    return false;

                parsed.completedChapterIds ??= new List<string>();
                parsed.completedObjectiveIds ??= new List<string>();
                parsed.storyFlags ??= new List<StoryFlagEntry>();
                parsed.inventoryItems ??= new List<InventoryItemEntry>();
                parsed.collectedWorldObjectIds ??= new List<string>();
                parsed.stats ??= new List<StoryStatEntry>();

                data = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Rowbanic] Corrupted or unreadable save slot {slotIndex}: {ex.Message}");
                return false;
            }
        }

        public bool DeleteSave(int slotIndex)
        {
            if (slotIndex < 0)
                return false;

            string targetPath = GetSlotPath(slotIndex);
            if (!File.Exists(targetPath))
                return false;

            try
            {
                File.Delete(targetPath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Rowbanic] Failed to delete slot {slotIndex}: {ex.Message}");
                return false;
            }
        }

        public List<int> GetExistingSlots(int maxSlotCount = 5)
        {
            var result = new List<int>();
            for (int i = 0; i < maxSlotCount; i++)
            {
                if (HasSave(i))
                    result.Add(i);
            }

            return result;
        }
    }
}
