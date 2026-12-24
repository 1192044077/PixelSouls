using UnityEngine;

namespace PixelSoul.Core
{
    /// <summary>
    /// 全局视觉、像素网格、图层与 Waldgeist 关键色号唯一常量源。
    /// 详见 docs/specs/pixel_pipeline.md 与 docs/specs/palette_waldgeist.md。
    /// </summary>
    public static class PixelConstants
    {
        public const int VirtualWidth = 640;
        public const int VirtualHeight = 360;
        public const int PixelsPerUnit = 32;

        public const int RigRenderTextureSize = 128;
        public const float RigOrthoSize = 2.0f;
        public const float QuadProjectionScale = 4.0f;
        public const float CombatTargetFps = 12f;
        public const float DefaultInputBufferSeconds = 0.15f;

        // 自定义 Unity 图层名称（由 M0PipelineSetup 自动创建）
        public const string LayerPixelRig = "PixelRig";
        public const string LayerGround = "Ground";
        public const string LayerOneWayPlatform = "OneWayPlatform";
        public const string LayerPlayer = "Player";
        public const string LayerPlayerRolling = "PlayerRolling";
        public const string LayerEnemy = "Enemy";
        public const string LayerHitbox = "Hitbox";
        public const string LayerHurtbox = "Hurtbox";

        // Waldgeist 关键功能色（HEX，严格对齐 docs/specs/palette_waldgeist.md）
        public const string HexOutlineAndFog = "#0B1016";
        public const string HexShadowMidnight = "#141F25";
        public const string HexRuinStoneMid = "#78735D";
        public const string HexRuinStoneDark = "#4F493B";
        public const string HexHeroCloakMid = "#83473D";
        public const string HexBoneWhiteHighlight = "#E3DDD1";
        public const string HexAntiqueGold = "#A6884A";
        public const string HexSoulFireTeal = "#3B6D62";

        public static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.magenta;
        }
    }
}
