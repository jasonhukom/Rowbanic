using System.Collections.Generic;
using Rowbanic.Core;
using UnityEditor;
using UnityEngine;

namespace Rowbanic.Editor
{
    /// <summary>
    /// Editor helper utilities for validating placeholder assets and syncing Build Settings scenes.
    /// </summary>
    public static class RowbanicTemplateSetup
    {
        private static readonly string[] RequiredScenePaths =
        {
            "Assets/Rowbanic/Scenes/Boot.unity",
            "Assets/Rowbanic/Scenes/MainMenu.unity",
            "Assets/Rowbanic/Scenes/Chapter01_Prologue.unity",
            "Assets/Rowbanic/Scenes/Chapter02_SunHostage.unity",
            "Assets/Rowbanic/Scenes/Chapter03_Confrontation.unity",
            "Assets/Rowbanic/Scenes/Chapter04_DepressionFinale.unity"
        };

        [MenuItem("Rowbanic/Setup/Sync Build Settings Scenes")]
        public static void SyncBuildSettingsScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in RequiredScenePaths)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                else
                    Debug.LogWarning($"[Rowbanic] Expected scene not found at {path}");
            }

            if (scenes.Count > 0)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log($"[Rowbanic] Synced {scenes.Count} scenes to EditorBuildSettings.");
            }
        }

        [MenuItem("Rowbanic/Setup/Validate Placeholder Assets")]
        public static void ValidatePlaceholderAssets()
        {
            string[] spriteKeys =
            {
                AssetCatalog.Sprites.Protagonist,
                AssetCatalog.Sprites.ElderNpc,
                AssetCatalog.Sprites.GroundTile,
                AssetCatalog.Sprites.WallTile,
                AssetCatalog.Sprites.ChapterPortal,
                AssetCatalog.Sprites.PortraitProtagonist,
                AssetCatalog.Sprites.PortraitElder,
                AssetCatalog.Sprites.UiLogo,
                AssetCatalog.Sprites.UiPanelFrame,
                AssetCatalog.Sprites.UiJoystickBase,
                AssetCatalog.Sprites.UiJoystickKnob,
                AssetCatalog.Sprites.UiActionButton
            };

            int missingCount = 0;
            foreach (string key in spriteKeys)
            {
                if (Resources.Load<Sprite>(key) == null)
                {
                    Debug.LogWarning($"[Rowbanic] Missing Sprite at Resources/{key}");
                    missingCount++;
                }
            }

            string[] audioKeys =
            {
                AssetCatalog.Audio.BgmMainMenu,
                AssetCatalog.Audio.BgmChapter01,
                AssetCatalog.Audio.SfxUiClick,
                AssetCatalog.Audio.SfxDialogueBlip,
                AssetCatalog.Audio.SfxInteract,
                AssetCatalog.Audio.SfxChapterClear
            };

            foreach (string key in audioKeys)
            {
                if (Resources.Load<AudioClip>(key) == null)
                {
                    Debug.LogWarning($"[Rowbanic] Missing AudioClip at Resources/{key}");
                    missingCount++;
                }
            }

            if (missingCount == 0)
                Debug.Log("[Rowbanic] All placeholder Sprites and AudioClips validated successfully.");
            else
                Debug.LogWarning($"[Rowbanic] Asset validation found {missingCount} missing item(s).");
        }
    }
}
