using UnityEngine;

namespace Rowbanic.Core
{
    public enum RowbanicCharacterVariant
    {
        Minecraft = 0,
        Roblox = 1
    }

    /// <summary>
    /// Stores the selected Rowbanic look and resolves its shared 2D sprite for the menu and game.
    /// </summary>
    public static class RowbanicCharacterSelection
    {
        private const string PreferenceKey = "Rowbanic_Character_Variant";
        private const string MinecraftSpritePath = "Art/Characters/char_rowbanic_minecraft";
        private const string RobloxSpritePath = "Art/Characters/char_rowbanic_roblox";
        private const string LegacyMenuSpritePath = "Art/Characters/char_rowbanic_menu";

        public static RowbanicCharacterVariant Current
        {
            get => PlayerPrefs.GetInt(PreferenceKey, (int)RowbanicCharacterVariant.Minecraft) ==
                   (int)RowbanicCharacterVariant.Roblox
                ? RowbanicCharacterVariant.Roblox
                : RowbanicCharacterVariant.Minecraft;
        }

        public static string DisplayName(RowbanicCharacterVariant variant)
        {
            return variant == RowbanicCharacterVariant.Roblox ? "ROBLOX" : "MINECRAFT";
        }

        public static void Select(RowbanicCharacterVariant variant)
        {
            PlayerPrefs.SetInt(PreferenceKey, (int)variant);
            PlayerPrefs.Save();
        }

        public static Sprite LoadCurrentSprite()
        {
            string path = Current == RowbanicCharacterVariant.Roblox
                ? RobloxSpritePath
                : MinecraftSpritePath;
            Sprite selected = Resources.Load<Sprite>(path);
            if (selected != null)
                return selected;

            Sprite minecraft = Resources.Load<Sprite>(MinecraftSpritePath);
            return minecraft != null ? minecraft : Resources.Load<Sprite>(LegacyMenuSpritePath);
        }
    }
}
