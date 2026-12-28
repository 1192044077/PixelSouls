using System.Collections.Generic;
using System.IO;
using PixelSoul.UI.DebugHud;
using PixelSoul.UI.GameHud;
using PixelSoul.UI.Palette;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// 生成原创 Waldgeist 39 色像素风 HUD 图标与装饰纹章并自动绑定到场景。
    /// </summary>
    public static partial class GameHudArtGenerator
    {
        public const string ArtRoot = "Assets/_Project/Art/UI/";
        public const string AssetPath = "Assets/_Project/Data/Config/GameHudAssets.asset";

        private static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/Sandbox_Combat.scene",
            "Assets/_Project/Scenes/Sandbox_Vertical.scene",
            "Assets/_Project/Scenes/Sandbox_Dungeon.scene",
            "Assets/_Project/Scenes/Sandbox_CinderKnight.scene"
        };

        [MenuItem("PixelSoul/Phase 1C/Generate Game HUD Art and Bind Scenes", priority = 65)]
        public static void GenerateAndBindAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode before generating HUD art.");

            Directory.CreateDirectory(ArtRoot);
            Directory.CreateDirectory("Assets/_Project/Data/Config");

            var palette = BuildKeyPalette();
            var generated = new Dictionary<string, string>
            {
                ["straightSwordIcon"] = SavePixelArt("Icon_StraightSword.png", StraightSwordPattern(), palette),
                ["greatswordIcon"] = SavePixelArt("Icon_Greatsword.png", GreatswordPattern(), palette),
                ["woodenShieldIcon"] = SavePixelArt("Icon_WoodenShield.png", WoodenShieldPattern(), palette),
                ["flaskFullIcon"] = SavePixelArt("Icon_FlaskFull.png", FlaskPattern(true), palette),
                ["flaskEmptyIcon"] = SavePixelArt("Icon_FlaskEmpty.png", FlaskPattern(false), palette),
                ["slotFrame"] = SaveSlotFrame("Hud_SlotFrame.png"),
                ["diamondCrest"] = SavePixelArt("Hud_DiamondCrest.png", DiamondCrestPattern(false), palette),
                ["soulFireCrest"] = SavePixelArt("Hud_SoulFireCrest.png", DiamondCrestPattern(true), palette)
            };

            AssetDatabase.Refresh();
            var loaded = new Dictionary<string, Texture2D>();
            foreach (var kv in generated)
            {
                ConfigureHudTexture(kv.Value);
                loaded[kv.Key] = AssetDatabase.LoadAssetAtPath<Texture2D>(kv.Value);
            }

            var assets = AssetDatabase.LoadAssetAtPath<GameHudAssets>(AssetPath);
            if (!assets)
            {
                assets = ScriptableObject.CreateInstance<GameHudAssets>();
                AssetDatabase.CreateAsset(assets, AssetPath);
            }

            using (var so = new SerializedObject(assets))
            {
                foreach (var kv in loaded)
                    so.FindProperty(kv.Key).objectReferenceValue = kv.Value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();

            BindScenes(assets);
            Debug.Log("[Phase 1C-6C] Generated Waldgeist HUD pixel art and bound scenes.");
        }

        private static void BindScenes(GameHudAssets assets)
        {
            string previousScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            foreach (string path in ScenePaths)
            {
                if (!File.Exists(path)) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool changed = false;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var hud in root.GetComponentsInChildren<CombatDebugHud>(true))
                    {
                        using var so = new SerializedObject(hud);
                        var prop = so.FindProperty("hudAssets");
                        if (prop != null && prop.objectReferenceValue != assets)
                        {
                            prop.objectReferenceValue = assets;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(hud);
                            EditorSceneManager.MarkSceneDirty(scene);
                            changed = true;
                        }
                    }
                }
                if (changed) EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(previousScene) && File.Exists(previousScene))
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
        }

        private static void ConfigureHudTexture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) return;
            importer.textureType = TextureImporterType.GUI;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static Dictionary<char, Color> BuildKeyPalette() => new Dictionary<char, Color>
        {
            ['.'] = Color.clear,
            ['o'] = WaldgeistColors.OutlineAndFog,
            ['p'] = WaldgeistColors.PanelBackground,
            ['i'] = WaldgeistColors.IronMid,
            ['e'] = WaldgeistColors.IronEdge,
            ['l'] = WaldgeistColors.IronLight,
            ['w'] = WaldgeistColors.WoodDark,
            ['r'] = WaldgeistColors.Leather,
            ['g'] = WaldgeistColors.GoldAccent,
            ['d'] = WaldgeistColors.GoldDark,
            ['b'] = WaldgeistColors.BloodAccent,
            ['m'] = WaldgeistColors.BloodMid,
            ['k'] = WaldgeistColors.BloodDark,
            ['s'] = WaldgeistColors.SoulFireAccent,
            ['t'] = WaldgeistColors.SoulFireDark,
            ['c'] = WaldgeistColors.SteelLight,
            ['a'] = WaldgeistColors.SteelMid,
            ['n'] = WaldgeistColors.SteelDark,
            ['h'] = WaldgeistColors.PrimaryText,
            ['y'] = WaldgeistColors.SecondaryText
        };

        private static string SavePixelArt(string fileName, string[] rows, Dictionary<char, Color> palette)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                string row = rows[y];
                if (row.Length != w)
                    throw new InvalidDataException($"{fileName} row {y} length {row.Length} != {w}");
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, palette[row[x]]);
            }
            tex.Apply();
            string path = ArtRoot + fileName;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }
    }
}
