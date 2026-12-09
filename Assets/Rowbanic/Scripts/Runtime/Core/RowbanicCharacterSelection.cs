using UnityEngine;

namespace Rowbanic.Core
{
    public enum RowbanicCharacterVariant
    {
        Default = 0,
        Minecraft = 1,
        Roblox = 2
    }

    /// <summary>
    /// Stores the selected Rowbanic look and resolves its shared 2D sprite for the menu and game.
    /// </summary>
    public static class RowbanicCharacterSelection
    {
        private const string PreferenceKey = "Rowbanic_Character_Style_v2";
        private const string DefaultMenuSpritePath = "Art/Characters/char_rowbanic_menu";
        private const string MinecraftSpritePath = "Art/Characters/char_rowbanic_minecraft";
        private const string RobloxSpritePath = "Art/Characters/char_rowbanic_roblox";

        public static RowbanicCharacterVariant Current
        {
            get
            {
                int stored = PlayerPrefs.GetInt(PreferenceKey, (int)RowbanicCharacterVariant.Default);
                if (stored == (int)RowbanicCharacterVariant.Minecraft)
                    return RowbanicCharacterVariant.Minecraft;
                if (stored == (int)RowbanicCharacterVariant.Roblox)
                    return RowbanicCharacterVariant.Roblox;
                return RowbanicCharacterVariant.Default;
            }
        }

        public static bool UsesAnimatedSheet => Current == RowbanicCharacterVariant.Default;

        public static string DisplayName(RowbanicCharacterVariant variant)
        {
            switch (variant)
            {
                case RowbanicCharacterVariant.Minecraft:
                    return "MINECRAFT";
                case RowbanicCharacterVariant.Roblox:
                    return "ROBLOX";
                default:
                    return "ROWBANIC";
            }
        }

        public static void Select(RowbanicCharacterVariant variant)
        {
            PlayerPrefs.SetInt(PreferenceKey, (int)variant);
            PlayerPrefs.Save();
        }

        public static Sprite LoadCurrentSprite()
        {
            string path;
            switch (Current)
            {
                case RowbanicCharacterVariant.Minecraft:
                    path = MinecraftSpritePath;
                    break;
                case RowbanicCharacterVariant.Roblox:
                    path = RobloxSpritePath;
                    break;
                default:
                    path = DefaultMenuSpritePath;
                    break;
            }

            Sprite selected = Resources.Load<Sprite>(path);
            if (selected != null)
                return selected;

            return Resources.Load<Sprite>(DefaultMenuSpritePath);
        }
    }
}
