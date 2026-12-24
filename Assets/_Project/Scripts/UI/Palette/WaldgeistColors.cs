using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.UI.Palette
{
    /// <summary>
    /// Waldgeist UI 配色集中访问入口，禁止 UI 组件硬编码色板外颜色。
    /// </summary>
    public static class WaldgeistColors
    {
        public static Color OutlineAndFog => PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog);
        public static Color PanelBackground => PixelConstants.ParseHex(PixelConstants.HexShadowMidnight);
        public static Color PrimaryText => PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
        public static Color GoldAccent => PixelConstants.ParseHex(PixelConstants.HexAntiqueGold);
        public static Color BloodAccent => PixelConstants.ParseHex(PixelConstants.HexHeroCloakMid);
        public static Color SoulFireAccent => PixelConstants.ParseHex(PixelConstants.HexSoulFireTeal);
    }
}
