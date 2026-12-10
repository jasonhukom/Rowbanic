#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Rowbanic.PackTools.Editor
{
    /// <summary>
    /// Configures textures under Assets/Rowbanic/GameAssets/Art on first import, driven by folder + filename conventions:
    ///   name_s32x32.png  -> sprite sheet sliced into 32x32 cells, row-major from top-left, named name_0, name_1, ...
    ///   name_nine16.png  -> single sprite with a 16px 9-slice border on all sides
    ///   Sprites/Characters, Props, Items, Icons, Effects, Tilemaps -> Point filter, 32 PPU, no compression
    ///   Sprites/UI, MobileControls, Portraits -> Bilinear, 100 PPU
    ///   Backgrounds/*.jpg -> Sprite (Point), Skyboxes/*.jpg -> default texture (panoramic use)
    /// Menu: Rowbanic/Reimport Art With Rowbanic Settings forces it again.
    /// </summary>
    public class RowbanicAssetImporter : AssetPostprocessor
    {
        const string ArtRoot = "Assets/Rowbanic/GameAssets/Art/";
        static readonly Regex SheetRx = new Regex(@"^(.*)_s(\d+)x(\d+)$");
        static readonly Regex NineRx = new Regex(@"_nine(\d+)$");
        static bool force;

        [MenuItem("Rowbanic/Reimport Art With Rowbanic Settings")]
        public static void ReimportAll()
        {
            force = true;
            try { AssetDatabase.ImportAsset(ArtRoot.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); }
            finally { force = false; }
        }

#pragma warning disable CS0618 // TextureImporter.spritesheet is obsolete but needs no extra package
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var ti = (TextureImporter)assetImporter;
            if (!force && !ti.importSettingsMissing) return;
            string rel = assetPath.Substring(ArtRoot.Length);
            string file = Path.GetFileNameWithoutExtension(assetPath);
            if (file.StartsWith("_preview") || file.StartsWith("_safe_area")) { ti.textureType = TextureImporterType.Default; return; }

            bool isJpg = assetPath.EndsWith(".jpg") || assetPath.EndsWith(".jpeg");
            bool pixel = rel.StartsWith("Sprites/Characters") || rel.StartsWith("Sprites/Props") || rel.StartsWith("Sprites/Items") ||
                         rel.StartsWith("Sprites/Icons") || rel.StartsWith("Sprites/Effects") || rel.StartsWith("Tilemaps");
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = !isJpg;
            ti.maxTextureSize = 4096;

            if (rel.StartsWith("Skyboxes"))
            {
                ti.textureType = TextureImporterType.Default; ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Bilinear; ti.mipmapEnabled = true; return;
            }

            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = pixel ? 32 : 100;
            ti.filterMode = (pixel || rel.StartsWith("Backgrounds")) ? FilterMode.Point : FilterMode.Bilinear;
            ti.textureCompression = (pixel || rel.StartsWith("Sprites")) ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
            ti.wrapMode = rel.StartsWith("Backgrounds/Parallax") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;

            var m = SheetRx.Match(file);
            if (m.Success)
            {
                string baseName = m.Groups[1].Value; int cw = int.Parse(m.Groups[2].Value), ch = int.Parse(m.Groups[3].Value);
                ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                int cols = Mathf.Max(1, w / cw), rows = Mathf.Max(1, h / ch);
                ti.spriteImportMode = SpriteImportMode.Multiple;
                var metas = new SpriteMetaData[cols * rows]; int i = 0;
                bool isChar = rel.StartsWith("Sprites/Characters");
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++, i++)
                        metas[i] = new SpriteMetaData
                        {
                            name = baseName + "_" + i,
                            rect = new Rect(c * cw, h - (r + 1) * ch, cw, ch),
                            alignment = isChar ? (int)SpriteAlignment.Custom : (int)SpriteAlignment.Center,
                            pivot = isChar ? new Vector2(0.5f, 0.1f) : new Vector2(0.5f, 0.5f)
                        };
                ti.spritesheet = metas;
                settings.spriteMode = (int)SpriteImportMode.Multiple;
            }
            else
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                bool feet = rel.StartsWith("Sprites/Props");
                bool charSingle = rel.StartsWith("Sprites/Characters");
                settings.spriteAlignment = (int)(feet || charSingle ? SpriteAlignment.Custom : SpriteAlignment.Center);
                settings.spritePivot = feet ? new Vector2(0.5f, 0f) : charSingle ? new Vector2(0.5f, 0.1f) : new Vector2(0.5f, 0.5f);
                var n = NineRx.Match(file);
                settings.spriteMode = (int)SpriteImportMode.Single;
                if (n.Success) { int b = int.Parse(n.Groups[1].Value); settings.spriteBorder = new Vector4(b, b, b, b); ti.spriteBorder = settings.spriteBorder; }
            }
            ti.SetTextureSettings(settings);
        }
#pragma warning restore CS0618
    }
}
#endif
