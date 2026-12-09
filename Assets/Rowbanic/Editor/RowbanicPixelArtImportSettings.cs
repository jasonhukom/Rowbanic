#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class RowbanicPixelArtImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Assets/Rowbanic/GameAssets/Resources/Art/"))
            return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        bool isHiResRowbanic = assetPath.Contains("char_rowbanic_menu")
            || assetPath.Contains("char_rowbanic_sheet")
            || assetPath.Contains("char_rowbanic_idle_sheet")
            || assetPath.Contains("char_rowbanic_walk_sheet");

        importer.spritePixelsPerUnit = isHiResRowbanic
            ? 32
            : (assetPath.Contains("/Tiles/") || assetPath.Contains("/Props/") || assetPath.Contains("/Characters/") || assetPath.Contains("/Adventure/") ? 16 : 100);

        if (assetPath.Contains("ui_button_") || assetPath.Contains("ui_dialogue_panel") || assetPath.Contains("ui_dialogue_choice_"))
        {
            importer.spriteBorder = new Vector4(8f, 8f, 8f, 8f);
        }
        else if (assetPath.Contains("ui_panel_large") || assetPath.Contains("ui_panel_frame") || assetPath.Contains("ui_save_slot_"))
        {
            importer.spriteBorder = new Vector4(9f, 9f, 9f, 9f);
        }

        if (assetPath.EndsWith(".jpg") || assetPath.EndsWith(".jpeg"))
        {
            // The menu and chapter screens load background JPGs with Resources.Load<Sprite>().
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = false;
            importer.spritePixelsPerUnit = 100;
        }

        if (assetPath.Contains("_sheet"))
            importer.spriteImportMode = SpriteImportMode.Multiple;
    }
}
#endif
