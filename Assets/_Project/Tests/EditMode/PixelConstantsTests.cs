using NUnit.Framework;
using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    public sealed class PixelConstantsTests
    {
        [Test]
        public void PipelineScaleConstants_MatchOffscreenMathSpec()
        {
            float expectedOrthoSize = PixelConstants.RigRenderTextureSize / (2f * PixelConstants.PixelsPerUnit);
            float expectedQuadScale = expectedOrthoSize * 2f;

            Assert.AreEqual(640, PixelConstants.VirtualWidth);
            Assert.AreEqual(360, PixelConstants.VirtualHeight);
            Assert.AreEqual(32, PixelConstants.PixelsPerUnit);
            Assert.AreEqual(128, PixelConstants.RigRenderTextureSize);
            Assert.AreEqual(expectedOrthoSize, PixelConstants.RigOrthoSize, 0.0001f);
            Assert.AreEqual(expectedQuadScale, PixelConstants.QuadProjectionScale, 0.0001f);
            Assert.AreEqual(12f, PixelConstants.CombatTargetFps, 0.0001f);
        }

        [Test]
        public void WaldgeistPaletteHexConstants_ParseWithoutFallbackMagenta()
        {
            string[] keys =
            {
                PixelConstants.HexOutlineAndFog,
                PixelConstants.HexShadowMidnight,
                PixelConstants.HexRuinStoneMid,
                PixelConstants.HexRuinStoneDark,
                PixelConstants.HexHeroCloakMid,
                PixelConstants.HexBoneWhiteHighlight,
                PixelConstants.HexAntiqueGold,
                PixelConstants.HexSoulFireTeal
            };

            foreach (string hex in keys)
            {
                Color c = PixelConstants.ParseHex(hex);
                Assert.AreNotEqual(Color.magenta, c, $"Failed to parse Waldgeist color {hex}");
            }
        }
    }
}
