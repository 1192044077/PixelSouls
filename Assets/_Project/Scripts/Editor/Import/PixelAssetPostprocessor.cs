using PixelSoul.Core;
using UnityEditor;
using UnityEngine;

namespace PixelSoul.Editor.Import
{
    /// <summary>
    /// 像素资产自动导入守护：
    /// 强制锁定调色板与 2D 像素资源的 PixelConstants.PixelsPerUnit = 64、Point 过滤、无压缩与关闭 MipMaps，防止像素发虚。
    /// </summary>
    public sealed class PixelAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string normalizedPath = assetPath.Replace('\\', '/');
            bool isPalette = normalizedPath.StartsWith("Assets/Art/Palettes/")
                             || normalizedPath.StartsWith("Assets/_Project/Art/Palettes/");
            bool isPixel2D = normalizedPath.StartsWith("Assets/_Project/Art/2D/");

            bool isCharacterTexture = normalizedPath.StartsWith("Assets/_Project/Art/Textures/");
            if (!isPalette && !isPixel2D && !isCharacterTexture)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;

            if (isPalette || isCharacterTexture)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.isReadable = false;
            }
            else if (isPixel2D)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = PixelConstants.PixelsPerUnit;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
            }
        }
    }
}
