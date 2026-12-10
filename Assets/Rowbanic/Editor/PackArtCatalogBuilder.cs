#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Rowbanic.Core;
using UnityEditor;
using UnityEngine;

namespace Rowbanic.PackTools.Editor
{
    /// <summary>
    /// Populates Assets/Rowbanic/GameAssets/Resources/PackArtCatalog.asset from sprites under Assets/Rowbanic/GameAssets/Art/.
    /// </summary>
    public static class PackArtCatalogBuilder
    {
        private const string ArtRoot = "Assets/Rowbanic/GameAssets/Art";
        private const string CatalogAssetPath = "Assets/Rowbanic/GameAssets/Resources/PackArtCatalog.asset";

        [MenuItem("Rowbanic/Rebuild Pack Art Catalog")]
        public static void RebuildCatalog()
        {
            PackArtCatalog catalog = AssetDatabase.LoadAssetAtPath<PackArtCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PackArtCatalog>();
                string dir = Path.GetDirectoryName(CatalogAssetPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            var list = new List<PackArtCatalog.Entry>();
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            Array.Sort(textureGuids, StringComparer.Ordinal);

            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.StartsWith("_preview", StringComparison.Ordinal) ||
                    fileName.StartsWith("_safe_area", StringComparison.Ordinal))
                {
                    continue;
                }

                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Sprite>()
                    .OrderBy(s =>
                    {
                        int idx = s.name.LastIndexOf('_');
                        return idx >= 0 && int.TryParse(s.name.Substring(idx + 1), out int n) ? n : -1;
                    })
                    .ToArray();

                if (sprites.Length == 0)
                    continue;

                // Relative key under GameAssets/, e.g. "Art/Sprites/Portraits/rowbanic_sad"
                const string prefix = "Assets/Rowbanic/GameAssets/";
                string noExt = path.StartsWith(prefix, StringComparison.Ordinal)
                    ? Path.ChangeExtension(path.Substring(prefix.Length), null).Replace('\\', '/')
                    : Path.ChangeExtension(path, null).Replace('\\', '/');

                if (sprites.Length == 1)
                {
                    list.Add(new PackArtCatalog.Entry { key = noExt, sprite = sprites[0] });
                    list.Add(new PackArtCatalog.Entry { key = fileName, sprite = sprites[0] });
                }
                else
                {
                    list.Add(new PackArtCatalog.Entry { key = noExt, sprite = sprites[0] });
                    for (int i = 0; i < sprites.Length; i++)
                    {
                        list.Add(new PackArtCatalog.Entry { key = noExt + "/" + sprites[i].name, sprite = sprites[i] });
                        list.Add(new PackArtCatalog.Entry { key = sprites[i].name, sprite = sprites[i] });
                    }
                }
            }

            catalog.SetEntries(list);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Rowbanic] PackArtCatalog rebuilt with {list.Count} entries.");
        }
    }
}
#endif
