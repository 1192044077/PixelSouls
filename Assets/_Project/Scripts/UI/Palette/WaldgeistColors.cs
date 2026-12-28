using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.UI.Palette
{
    /// <summary>
    /// Waldgeist UI 配色集中访问入口，严格取自 docs/specs/palette_waldgeist.md 39 色表。
    /// </summary>
    public static class WaldgeistColors
    {
        public static Color OutlineAndFog => PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog); // #0B1016
        public static Color PanelBackground => PixelConstants.ParseHex(PixelConstants.HexShadowMidnight); // #141F25
        public static Color IronMid => PixelConstants.ParseHex("#1F2D36");
        public static Color IronEdge => PixelConstants.ParseHex("#323B42");
        public static Color IronLight => PixelConstants.ParseHex("#4B4E4F");
        public static Color StoneDark => PixelConstants.ParseHex("#323230");
        public static Color WoodDark => PixelConstants.ParseHex("#46332C");
        public static Color Leather => PixelConstants.ParseHex("#825337");
        public static Color PrimaryText => PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight); // #E3DDD1
        public static Color SecondaryText => PixelConstants.ParseHex("#BDBBAE");
        public static Color TrailGhost => PixelConstants.ParseHex("#AF9E94");
        public static Color GoldAccent => PixelConstants.ParseHex(PixelConstants.HexAntiqueGold); // #A6884A
        public static Color GoldDark => PixelConstants.ParseHex("#906C30");
        public static Color BloodAccent => PixelConstants.ParseHex(PixelConstants.HexHeroCloakMid); // #83473D
        public static Color BloodMid => PixelConstants.ParseHex("#66352E");
        public static Color BloodDark => PixelConstants.ParseHex("#562923");
        public static Color ExhaustedAccent => PixelConstants.ParseHex("#612638");
        public static Color SoulFireAccent => PixelConstants.ParseHex(PixelConstants.HexSoulFireTeal); // #3B6D62
        public static Color SoulFireDark => PixelConstants.ParseHex("#32534A");
        public static Color SteelLight => PixelConstants.ParseHex("#879EA3");
        public static Color SteelMid => PixelConstants.ParseHex("#5E7E8B");
        public static Color SteelDark => PixelConstants.ParseHex("#4E7499");
    }
}
