using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rowbanic.Core
{
    /// <summary>
    /// Lookup catalog stored in Resources so textures outside Resources/ (Assets/Rowbanic/GameAssets/Art/)
    /// resolve cleanly at runtime in both Editor Play Mode and Standalone/Mobile builds.
    /// </summary>
    public sealed class PackArtCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            public Sprite sprite;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private static PackArtCatalog _cachedInstance;
        private static Dictionary<string, Sprite> _cachedMap;

        public IReadOnlyList<Entry> Entries => entries;

        public void SetEntries(List<Entry> nextEntries)
        {
            entries = nextEntries ?? new List<Entry>();
            InvalidateCache();
        }

        public static void InvalidateCache()
        {
            _cachedInstance = null;
            _cachedMap = null;
        }

        public static Sprite TryGetSprite(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return null;

            EnsureCache();
            if (_cachedMap != null && _cachedMap.TryGetValue(key, out Sprite sprite) && sprite != null)
                return sprite;

            return null;
        }

        private static void EnsureCache()
        {
            if (_cachedMap != null)
                return;

            _cachedMap = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            _cachedInstance = Resources.Load<PackArtCatalog>("PackArtCatalog");
            if (_cachedInstance == null || _cachedInstance.entries == null)
                return;

            foreach (Entry entry in _cachedInstance.entries)
            {
                if (!string.IsNullOrWhiteSpace(entry.key) && entry.sprite != null)
                    _cachedMap[entry.key] = entry.sprite;
            }
        }
    }
}
