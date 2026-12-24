using System.IO;
using PixelSoul.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// M0 像素管线工程配置器（幂等）：
    /// 1. 强制重导 Waldgeist 调色板；
    /// 2. 写入自定义图层与翻滚穿身碰撞矩阵；
    /// 3. 创建 URP_3D_RigRenderer 并复用已有槽位或注册至空闲的 1 号槽位；
    /// 4. 创建 256×256 RT_PlayerPixel、描边/硬边卡通材质与占位 3D 武器 Prefab。
    /// </summary>
    public static class M0PipelineSetup
    {
        public const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        public const string RigRendererPath = "Assets/Settings/URP_3D_RigRenderer.asset";
        public const string PalettePngPath = "Assets/Art/Palettes/waldgeist.png";
        public const string PlayerRtPath = "Assets/_Project/RenderTextures/RT_PlayerPixel.renderTexture";
        public const string QuadOutlineMatPath = "Assets/_Project/Art/Materials/MAT_PixelQuadOutline.mat";
        public const string RigToonMatPath = "Assets/_Project/Art/Materials/MAT_RigSteppedToon.mat";
        public const string CloakToonMatPath = "Assets/_Project/Art/Materials/MAT_RigHeroCloak.mat";
        public const string SteelToonMatPath = "Assets/_Project/Art/Materials/MAT_RigSteel.mat";
        public const string GoldToonMatPath = "Assets/_Project/Art/Materials/MAT_RigAntiqueGold.mat";
        public const string StraightSwordPrefabPath = "Assets/_Project/Prefabs/Actors/PF_Weapon_StraightSword_Placeholder.prefab";
        public const string GreatswordPrefabPath = "Assets/_Project/Prefabs/Actors/PF_Weapon_Greatsword_Placeholder.prefab";
        public const string PlaceholderTilePath = "Assets/_Project/Art/2D/T_M0_PlaceholderRuinTile.png";

        private static readonly (int index, string name)[] RequiredLayers =
        {
            (8, PixelConstants.LayerPixelRig),
            (9, PixelConstants.LayerGround),
            (10, PixelConstants.LayerOneWayPlatform),
            (11, PixelConstants.LayerPlayer),
            (12, PixelConstants.LayerPlayerRolling),
            (13, PixelConstants.LayerEnemy),
            (14, PixelConstants.LayerHitbox),
            (15, PixelConstants.LayerHurtbox)
        };

        [MenuItem("PixelSoul/M0/Run All M0 Pipeline Setup", priority = 1)]
        public static void RunAllM0Setup() => M0VerifySceneBuilder.Build(true, false);

        [MenuItem("PixelSoul/M0/Force Rebuild Placeholder Weapons & Verify Scene", priority = 30)]
        private static void ForceRebuild() => M0VerifySceneBuilder.Build(true, true);

        [MenuItem("PixelSoul/M0/1. Configure Layers & URP Dual Renderer", priority = 20)]
        public static void ConfigurePipelineAssetsOnly()
        {
            if (Prepare(true, false, out _))
                Debug.Log("[PixelSoul M0] 管线配置完成。");
        }

        internal static bool Prepare(bool createAssets, bool forceWeapons, out int rendererIndex)
        {
            rendererIndex = -1;
            if (!ConfigureLayersAndPhysics2D() || ConfigureUrpDualRenderer(out rendererIndex) == null)
                return false;
            EnsureCoreDirectories();
            if (createAssets)
            {
                ReimportPaletteTexture();
                CreateOrUpdateMaterials(CreateOrUpdatePlayerRenderTexture());
                CreatePlaceholderWeapons(forceWeapons);
                CreatePlaceholderRuinTile();
            }
            AssetDatabase.SaveAssets();
            return true;
        }

        public static void EnsureCoreDirectories()
        {
            string[] folders =
            {
                "Assets/_Project/Art/2D",
                "Assets/_Project/Art/3D",
                "Assets/_Project/Art/Materials",
                "Assets/_Project/Audio",
                "Assets/_Project/Data/Weapons",
                "Assets/_Project/Data/Relics",
                "Assets/_Project/Data/Enemies",
                "Assets/_Project/Data/Market",
                "Assets/_Project/Data/Config",
                "Assets/_Project/Data/Events",
                "Assets/_Project/Prefabs/Actors",
                "Assets/_Project/Prefabs/World",
                "Assets/_Project/Prefabs/VFX",
                "Assets/_Project/Prefabs/UI",
                "Assets/_Project/RenderTextures",
                "Assets/_Project/Scenes"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);
            }
        }

        public static void ReimportPaletteTexture()
        {
            if (File.Exists(PalettePngPath))
                AssetDatabase.ImportAsset(PalettePngPath, ImportAssetOptions.ForceUpdate);
        }

        private static bool Error(string message)
        {
            Debug.LogError("[PixelSoul M0] " + message);
            return false;
        }

        public static bool ConfigureLayersAndPhysics2D()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return Error("无法加载 TagManager");
            var tagManager = new SerializedObject(assets[0]);
            var layers = tagManager.FindProperty("layers");
            foreach (var (index, name) in RequiredLayers)
            {
                if (layers == null || index >= layers.arraySize) return Error($"缺少 Layer {index}");
                string current = layers.GetArrayElementAtIndex(index).stringValue;
                if (!string.IsNullOrEmpty(current) && current != name)
                    return Error($"Layer {index} 已被 {current} 占用，无法设置 {name}");
            }
            foreach (var (index, name) in RequiredLayers)
                layers.GetArrayElementAtIndex(index).stringValue = name;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            foreach (var (index, name) in RequiredLayers)
                if (LayerMask.NameToLayer(name) != index) return Error($"Layer {name} 未生效或重名");

            Physics2D.IgnoreLayerCollision(LayerMask.NameToLayer(PixelConstants.LayerPlayerRolling),
                LayerMask.NameToLayer(PixelConstants.LayerEnemy), true);
            return true;
        }

        public static UniversalRendererData ConfigureUrpDualRenderer() => ConfigureUrpDualRenderer(out _);

        private static UniversalRendererData ConfigureUrpDualRenderer(out int index)
        {
            index = -1;
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                Debug.LogError($"[PixelSoul M0] 未找到 URP 资产：{UrpAssetPath}");
                return null;
            }
            var rigRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RigRendererPath);
            var serializedUrp = new SerializedObject(urpAsset);
            var list = serializedUrp.FindProperty("m_RendererDataList");
            if (list == null || list.arraySize == 0 || list.GetArrayElementAtIndex(0).objectReferenceValue == null)
            {
                Error("缺少主 Renderer");
                return null;
            }
            for (int i = 0; i < list.arraySize && rigRenderer != null; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == rigRenderer)
                {
                    index = i;
                    break;
                }
            if (index == 0 || (index < 0 && list.arraySize > 1 && list.GetArrayElementAtIndex(1).objectReferenceValue != null))
            {
                Error("Renderer 槽位冲突，请保留 0 为主相机并为 Rig 提供空闲槽位 1");
                return null;
            }
            if (rigRenderer == null)
            {
                rigRenderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                rigRenderer.name = "URP_3D_RigRenderer";
                rigRenderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(rigRenderer, RigRendererPath);
                ResourceReloader.ReloadAllNullIn(rigRenderer, UniversalRenderPipelineAsset.packagePath);
            }

            int pixelRigLayer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            if (pixelRigLayer >= 0)
            {
                LayerMask rigMask = 1 << pixelRigLayer;
                rigRenderer.opaqueLayerMask = rigMask;
                rigRenderer.transparentLayerMask = rigMask;
            }
            EditorUtility.SetDirty(rigRenderer);
            if (index < 0)
            {
                index = 1;
                if (list.arraySize < 2) list.arraySize = 2;
                list.GetArrayElementAtIndex(index).objectReferenceValue = rigRenderer;
                serializedUrp.ApplyModifiedPropertiesWithoutUndo();
            }
            return rigRenderer;
        }

        public static RenderTexture CreateOrUpdatePlayerRenderTexture()
        {
            var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(PlayerRtPath);
            if (rt == null)
            {
                var desc = new RenderTextureDescriptor(
                    PixelConstants.RigRenderTextureSize,
                    PixelConstants.RigRenderTextureSize,
                    GraphicsFormat.R8G8B8A8_UNorm,
                    16)
                {
                    msaaSamples = 1,
                    useMipMap = false,
                    autoGenerateMips = false
                };

                rt = new RenderTexture(desc)
                {
                    name = "RT_PlayerPixel",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    antiAliasing = 1
                };
                AssetDatabase.CreateAsset(rt, PlayerRtPath);
            }
            else
            {
                const int size = PixelConstants.RigRenderTextureSize;
                if (rt.width != size || rt.height != size || rt.antiAliasing != 1 || rt.useMipMap || rt.autoGenerateMips)
                {
                    if (rt.IsCreated()) rt.Release();
                    rt.width = size;
                    rt.height = size;
                    rt.antiAliasing = 1;
                    rt.useMipMap = false;
                    rt.autoGenerateMips = false;
                }
                rt.filterMode = FilterMode.Point;
                rt.wrapMode = TextureWrapMode.Clamp;
                EditorUtility.SetDirty(rt);
            }
            return rt;
        }

        public static void CreateOrUpdateMaterials(RenderTexture playerRt)
        {
            Shader outlineShader = Shader.Find("PixelSoul/URP/PixelQuadOutline");
            if (outlineShader != null && !File.Exists(QuadOutlineMatPath))
            {
                Material quadMat = new Material(outlineShader);
                quadMat.SetTexture("_BaseMap", playerRt);
                quadMat.SetColor("_OutlineColor", PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog));
                quadMat.SetColor("_HitFlashColor", PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight));
                quadMat.SetFloat("_HitFlashAmount", 0f);
                quadMat.SetFloat("_Cutoff", 0.5f);
                quadMat.SetFloat("_OutlineEnabled", 1f);
                AssetDatabase.CreateAsset(quadMat, QuadOutlineMatPath);
            }
            Shader toonShader = Shader.Find("PixelSoul/URP/SteppedToonPalette3D");
            if (toonShader == null) return;
            void Create(string path, Color color)
            {
                if (File.Exists(path)) return;
                var mat = new Material(toonShader);
                if (path == RigToonMatPath)
                    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePngPath));
                mat.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(mat, path);
            }
            Create(RigToonMatPath, Color.white);
            Create(CloakToonMatPath, PixelConstants.ParseHex(PixelConstants.HexHeroCloakMid));
            Create(SteelToonMatPath, PixelConstants.ParseHex("#798A92"));
            Create(GoldToonMatPath, PixelConstants.ParseHex(PixelConstants.HexAntiqueGold));
        }

        public static void CreatePlaceholderWeapons() => CreatePlaceholderWeapons(false);

        private static void CreatePlaceholderWeapons(bool force)
        {
            Material steelMat = AssetDatabase.LoadAssetAtPath<Material>(SteelToonMatPath);
            Material goldMat = AssetDatabase.LoadAssetAtPath<Material>(GoldToonMatPath);
            CreateWeaponPrefab(StraightSwordPrefabPath, "StraightSword_Placeholder", 0.95f, 0.08f, 0.28f, steelMat, goldMat, force);
            CreateWeaponPrefab(GreatswordPrefabPath, "Greatsword_Placeholder", 1.55f, 0.16f, 0.44f, steelMat, goldMat, force);
        }

        private static void CreateWeaponPrefab(string path, string rootName, float bladeLength,
            float bladeWidth, float guardWidth, Material bladeMat, Material guardMat, bool force)
        {
            bool exists = File.Exists(path);
            if (!force && exists) return;
            var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(rootName);
            try
            {
                void Part(string name, float y, Vector3 scale, Material material)
                {
                    var part = root.transform.Find(name)?.gameObject ?? GameObject.CreatePrimitive(PrimitiveType.Cube);
                    part.transform.SetParent(root.transform, false);
                    part.name = name;
                    Object.DestroyImmediate(part.GetComponent<Collider>());
                    part.transform.localPosition = new Vector3(0f, y, 0f);
                    part.transform.localScale = scale;
                    if (material != null) part.GetComponent<MeshRenderer>().sharedMaterial = material;
                }

                Part("Grip", 0f, new Vector3(0.06f, 0.24f, 0.06f), guardMat);
                Part("Crossguard", 0.14f, new Vector3(guardWidth, 0.07f, 0.09f), guardMat);
                Part("Blade", 0.18f + bladeLength * 0.5f, new Vector3(bladeWidth, bladeLength, 0.04f), bladeMat);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root); else Object.DestroyImmediate(root);
            }
        }

        public static void CreatePlaceholderRuinTile()
        {
            const int size = PixelConstants.PixelsPerUnit;
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(PlaceholderTilePath);
            if (existing != null && existing.width == size && existing.height == size) return;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            try
            {
                Color mortar = PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog);
                Color stoneDark = PixelConstants.ParseHex(PixelConstants.HexRuinStoneDark);
                Color stoneMid = PixelConstants.ParseHex(PixelConstants.HexRuinStoneMid);
                Color stoneLight = PixelConstants.ParseHex("#969372");

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int u = x * 32 / size, v = y * 32 / size;
                        bool isBorder = v == 0 || v == 31 || v == 16 || u == (v > 16 ? 0 : 16);
                        bool edge = v == 30 || v == 15;
                        Color stone = (u + v) % 5 == 0 ? stoneDark : stoneMid;
                        tex.SetPixel(x, y, isBorder ? mortar : edge ? stoneLight : stone);
                    }
                }

                tex.Apply();
                File.WriteAllBytes(PlaceholderTilePath, tex.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
            AssetDatabase.ImportAsset(PlaceholderTilePath, ImportAssetOptions.ForceUpdate);
        }
    }
}
