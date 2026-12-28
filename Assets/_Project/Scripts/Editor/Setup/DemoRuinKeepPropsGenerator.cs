using System.Collections.Generic;
using System.IO;
using PixelSoul.Core;
using PixelSoul.UI.Palette;
using UnityEditor;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// 生成 Demo_RuinKeep 专用 Waldgeist 39 色像素场景道具（魂火篝火、魂火苗、Boss 雾门）。
    /// </summary>
    public static partial class DemoRuinKeepPropsGenerator
    {
        public const string ArtRoot = DungeonArtImporter.Art;

        public static void GenerateAll()
        {
            Directory.CreateDirectory(ArtRoot);
            var palette = BuildPalette();
            SavePattern("BonfireBase.png", BonfireBasePattern(), palette, new Vector2(0.5f, 0f));
            SavePattern("BonfireSoulFlame.png", BonfireFlamePattern(), palette, new Vector2(0.5f, 0f));
            SaveFogGate("BossFogGate.png");
            ClimbArt();
            new DungeonArtImporter().KeepBackdrop();
            AssetDatabase.Refresh();
            foreach (string name in new[] { "BonfireBase.png", "BonfireSoulFlame.png", "BossFogGate.png", "ChainGrate.png", "ChainAnchor.png", "ForgedChain.png", "BoundChain.png" })
                ConfigureSprite(ArtRoot + name, new Vector2(0.5f, 0f));
        }

        private static Dictionary<char, Color> BuildPalette() => new Dictionary<char, Color>
        {
            ['.'] = Color.clear,
            ['o'] = WaldgeistColors.OutlineAndFog,
            ['p'] = WaldgeistColors.PanelBackground,
            ['i'] = WaldgeistColors.IronMid,
            ['e'] = WaldgeistColors.IronEdge,
            ['l'] = WaldgeistColors.IronLight,
            ['d'] = WaldgeistColors.StoneDark,
            ['w'] = WaldgeistColors.WoodDark,
            ['r'] = WaldgeistColors.Leather,
            ['g'] = WaldgeistColors.GoldAccent,
            ['u'] = WaldgeistColors.GoldDark,
            ['s'] = WaldgeistColors.SoulFireAccent,
            ['t'] = WaldgeistColors.SoulFireDark,
            ['c'] = WaldgeistColors.SteelLight,
            ['a'] = WaldgeistColors.SteelMid,
            ['h'] = WaldgeistColors.PrimaryText,
            ['y'] = WaldgeistColors.SecondaryText
        };

        private static void SavePattern(string fileName, string[] rows, Dictionary<char, Color> palette, Vector2 pivot)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                if (row.Length != w) throw new InvalidDataException($"{fileName} row {y} length {row.Length} != {w}");
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, palette[row[x]]);
            }
            tex.Apply();
            File.WriteAllBytes(ArtRoot + fileName, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void SaveFogGate(string fileName)
        {
            const int w = 48, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color o = WaldgeistColors.OutlineAndFog;
            Color t = WaldgeistColors.SoulFireDark;
            Color s = WaldgeistColors.SoulFireAccent;
            Color m = WaldgeistColors.SteelMid;
            Color l = WaldgeistColors.SteelLight;
            Color hCol = WaldgeistColors.PrimaryText;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dist = Mathf.Abs(x - w / 2);
                    int wave = Mathf.RoundToInt(Mathf.Sin(y * 0.09f + x * 0.15f) * 3f);
                    int edge = dist + wave;
                    if (edge > 21)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    bool verticalBand = ((x + (y / 8)) % 7 == 0) || ((x * 2 - y / 6) % 11 == 0);
                    Color c;
                    if (edge >= 20) c = new Color(o.r, o.g, o.b, 0.55f);
                    else if (edge >= 15) c = new Color(t.r, t.g, t.b, 0.62f);
                    else if (edge >= 9) c = verticalBand ? new Color(m.r, m.g, m.b, 0.72f) : new Color(s.r, s.g, s.b, 0.68f);
                    else if (edge >= 4) c = verticalBand ? new Color(l.r, l.g, l.b, 0.78f) : new Color(s.r, s.g, s.b, 0.75f);
                    else c = verticalBand ? new Color(hCol.r, hCol.g, hCol.b, 0.85f) : new Color(l.r, l.g, l.b, 0.80f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(ArtRoot + fileName, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureSprite(string path, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelConstants.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static string[] BonfireBasePattern() => new[]
        {
            "...............oo...............",
            "..............oguo..............",
            "...............oo...............",
            "..............orro..............",
            "..............orwo..............",
            "...........ooogggooo............",
            "...........oouuguuoo............",
            "..............ohco..............",
            "..............ocao..............",
            ".............oocao..............",
            "..............ocao..............",
            "..............ocaoo.............",
            ".............oocao..............",
            "..............ocao..............",
            "..............ocaoo.............",
            ".............oocao..............",
            "..............ocao..............",
            "...........oo.ocao.oo...........",
            "..........oyyoocaooyyo..........",
            "........ooyyddocaoddyyoo........",
            ".......ooeeedddccdddeeeoo.......",
            "......ooeeiiiddddddiieeeeoo.....",
            ".....ooeiiidddyyyydddiiieeoo....",
            "....ooeeeiiiddddddddiiieeeeoo...",
            "...oooddeeeiiiiiiiiiieeeeddooo..",
            "..oooddddeeeeeeeeeeeeeeeddddooo.",
            "..oooodddddddddddddddddddddoooo.",
            ".ooooooodddddddddddddddddoooooo.",
            ".oooooooooooooooooooooooooooooo.",
            "................................",
            "................................",
            "................................"
        };

        private static string[] BonfireFlamePattern() => new[]
        {
            "...........oo...........",
            "..........osso..........",
            ".........oshso..........",
            ".........oshso..........",
            "........oshhso..........",
            "........oshhhso.........",
            ".......osshhhso.........",
            ".......osshhhcso........",
            "......ossshhhccso.......",
            "......osshhhhccso.......",
            ".....otsshhhhhcsso......",
            ".....otsshhhhhcsso......",
            "....ottsshhhhhcssso.....",
            "....ottsshhhhhcssto.....",
            "....ottsshhhhhcssto.....",
            "...oottsshhhhhcsstoo....",
            "...oottsshhhhhcsstoo....",
            "...oottssshhhccsstoo....",
            "...oottssshhhccsstoo....",
            "....ootttsshhcsstoo.....",
            "....ootttssssssttoo.....",
            ".....ootttssssttoo......",
            "......ooottttttoo.......",
            "........ooooooo........."
        };
    }
}
