using UnityEngine;

namespace Rowbanic.Core
{
    /// <summary>
    /// Central registry of placeholder asset keys under Assets/Rowbanic/GameAssets/Resources/.
    /// When another agent replaces placeholder files in-place, these paths stay valid automatically.
    /// </summary>
    public static class AssetCatalog
    {
        public static class Sprites
        {
            public const string Protagonist = "Art/Characters/char_protagonist_placeholder";
            public const string ElderNpc = "Art/Characters/char_elder_npc_placeholder";
            public const string GroundTile = "Art/Environment/env_ground_tile_placeholder";
            public const string WallTile = "Art/Environment/env_wall_tile_placeholder";
            public const string ChapterPortal = "Art/Environment/env_chapter_portal_placeholder";
            public const string PortraitProtagonist = "Art/Portraits/portrait_protagonist_neutral_placeholder";
            public const string PortraitElder = "Art/Portraits/portrait_elder_neutral_placeholder";
            public const string UiLogo = "Art/UI/ui_logo_placeholder";
            public const string UiPanelFrame = "Art/UI/ui_panel_frame_placeholder";
            public const string UiJoystickBase = "Art/UI/ui_joystick_base_placeholder";
            public const string UiJoystickKnob = "Art/UI/ui_joystick_knob_placeholder";
            public const string UiActionButton = "Art/UI/ui_action_button_placeholder";
        }

        public static class PixelArt
        {
            public const string PlayerMenu = "Art/Characters/char_rowbanic_menu";
            public const string LunaMenu = "Art/Characters/char_luna_menu";
            public const string SunMenu = "Art/Characters/char_sun_menu";
            public const string FriendMenu = "Art/Characters/char_friend_menu";

            public const string DialoguePanel = "Art/UI/Dialogue/ui_dialogue_panel";
            public const string DialogueChoiceNormal = "Art/UI/Dialogue/ui_dialogue_choice_normal";
            public const string DialogueChoiceHover = "Art/UI/Dialogue/ui_dialogue_choice_hover";
            public const string DialogueChoiceDisabled = "Art/UI/Dialogue/ui_dialogue_choice_disabled";

            public const string JoystickBase = "Art/UI/Controls/ui_joystick_base";
            public const string JoystickKnob = "Art/UI/Controls/ui_joystick_knob";
            public const string InteractButton = "Art/UI/Controls/ui_interact_button";
            public const string ActionButton = "Art/UI/Controls/ui_action_button";
            public const string SprintButton = "Art/UI/Controls/ui_sprint_button";
        }

        public static class Audio
        {
            public const string BgmMainMenu = "Audio/BGM/bgm_main_menu_placeholder";
            public const string BgmChapter01 = "Audio/BGM/bgm_chapter01_placeholder";
            public const string SfxUiClick = "Audio/SFX/sfx_ui_click_placeholder";
            public const string SfxDialogueBlip = "Audio/SFX/sfx_dialogue_blip_placeholder";
            public const string SfxInteract = "Audio/SFX/sfx_interact_placeholder";
            public const string SfxChapterClear = "Audio/SFX/sfx_chapter_clear_placeholder";
        }

        public static class Data
        {
            public const string ChaptersFolder = "Data/Chapters";
            public const string DialogueFolder = "Data/Dialogue";
            public const string CustomFontPath = "Fonts/font_body";
        }

        private static Sprite _fallbackSolidSprite;

        /// <summary>
        /// Returns the Inspector override if assigned, otherwise loads from Resources,
        /// falling back to a procedural white sprite so missing assets never crash gameplay.
        /// </summary>
        public static Sprite LoadSprite(string resourceKey, Sprite inspectorOverride = null)
        {
            if (inspectorOverride != null)
                return inspectorOverride;

            if (!string.IsNullOrEmpty(resourceKey))
            {
                Sprite loaded = Resources.Load<Sprite>(resourceKey) ?? PackArtCatalog.TryGetSprite(resourceKey);
                if (loaded != null)
                    return loaded;
            }

            return GetFallbackSolidSprite();
        }

        /// <summary>
        /// Returns an optional portrait sprite without falling back to a solid white square.
        /// </summary>
        public static Sprite LoadOptionalSprite(string resourceKey, Sprite inspectorOverride = null)
        {
            if (inspectorOverride != null)
                return inspectorOverride;

            if (string.IsNullOrEmpty(resourceKey))
                return null;

            return Resources.Load<Sprite>(resourceKey) ?? PackArtCatalog.TryGetSprite(resourceKey);
        }

        /// <summary>
        /// Returns the Inspector override if assigned, otherwise loads an AudioClip from Resources.
        /// </summary>
        public static AudioClip LoadAudioClip(string resourceKey, AudioClip inspectorOverride = null)
        {
            if (inspectorOverride != null)
                return inspectorOverride;

            if (string.IsNullOrEmpty(resourceKey))
                return null;

            return Resources.Load<AudioClip>(resourceKey);
        }

        /// <summary>
        /// Loads all TextAssets inside a Resources subfolder.
        /// </summary>
        public static TextAsset[] LoadAllDataAssets(string resourcesFolder)
        {
            return Resources.LoadAll<TextAsset>(resourcesFolder);
        }

        /// <summary>
        /// Loads a custom UI font from Resources/Fonts if available, otherwise Unity's built-in font.
        /// </summary>
        public static Font LoadUiFont(Font inspectorOverride = null)
        {
            if (inspectorOverride != null)
                return inspectorOverride;

            Font customFont = Resources.Load<Font>("Fonts/Rowbanic-UI");
            if (customFont == null)
                customFont = Resources.Load<Font>(Data.CustomFontPath);
            if (customFont != null)
                return customFont;

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>
        /// Creates or returns a cached 4x4 white sprite used as an emergency fallback.
        /// </summary>
        public static Sprite GetFallbackSolidSprite()
        {
            if (_fallbackSolidSprite != null)
                return _fallbackSolidSprite;

            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);

            texture.SetPixels32(pixels);
            texture.Apply();

            _fallbackSolidSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 4f, 4f),
                new Vector2(0.5f, 0.5f),
                4f);
            _fallbackSolidSprite.hideFlags = HideFlags.HideAndDontSave;
            return _fallbackSolidSprite;
        }
    }
}
