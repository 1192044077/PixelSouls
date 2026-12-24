using System.IO;
using PixelSoul.Core;
using PixelSoul.Presentation.PixelRig;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering.Universal;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// 一键构建 M0 像素管线验收场景（Assets/_Project/Scenes/M0_PipelineVerify.scene）：
    /// 同时验证 URP 双渲染器、2D Light、离屏 128×128 3D→2D 抽帧、Quad(±4,4,1) 翻转、1px 外描边与武器换装。
    /// </summary>
    public static class M0VerifySceneBuilder
    {
        public const string VerifyScenePath = "Assets/_Project/Scenes/M0_PipelineVerify.scene";

        [MenuItem("PixelSoul/M0/2. Create M0 Verification Scene", priority = 21)]
        public static void CreateM0VerifyScene() => Build(false, false);

        private const float ProjectionAnchorY = 1.0625f;

        internal static void Build(bool createAssets, bool forceWeapons)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if ((forceWeapons || File.Exists(VerifyScenePath)) &&
                !EditorUtility.DisplayDialog("PixelSoul M0",
                    forceWeapons ? "覆盖两把占位武器及验收场景？人工调整将丢失。" : $"覆盖已有验收场景？\n{VerifyScenePath}",
                    "覆盖", "取消")) return;
            if (!M0PipelineSetup.Prepare(createAssets, forceWeapons, out int rendererIndex)) return;

            int pixelRigLayer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            int groundLayer = LayerMask.NameToLayer(PixelConstants.LayerGround);
            RenderTexture playerRt = AssetDatabase.LoadAssetAtPath<RenderTexture>(M0PipelineSetup.PlayerRtPath)
                                     ?? M0PipelineSetup.CreateOrUpdatePlayerRenderTexture();
            Material quadMat = AssetDatabase.LoadAssetAtPath<Material>(M0PipelineSetup.QuadOutlineMatPath);
            Material cloakMat = AssetDatabase.LoadAssetAtPath<Material>(M0PipelineSetup.CloakToonMatPath);
            Material steelMat = AssetDatabase.LoadAssetAtPath<Material>(M0PipelineSetup.SteelToonMatPath);
            Material goldMat = AssetDatabase.LoadAssetAtPath<Material>(M0PipelineSetup.GoldToonMatPath);
            GameObject straightSword = AssetDatabase.LoadAssetAtPath<GameObject>(M0PipelineSetup.StraightSwordPrefabPath);
            GameObject greatsword = AssetDatabase.LoadAssetAtPath<GameObject>(M0PipelineSetup.GreatswordPrefabPath);
            Sprite tileSprite = AssetDatabase.LoadAssetAtPath<Sprite>(M0PipelineSetup.PlaceholderTilePath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildMainCamera(pixelRigLayer);
            Build2DEnvironmentAndLights(tileSprite, groundLayer);
            (PixelAnimatorStepper stepper, WeaponVisualEquiper equiper, Transform rightArmPivot) =
                BuildOffscreenRigStudio(rendererIndex, pixelRigLayer, playerRt, cloakMat, steelMat, goldMat);
            Build2DPlayerProjection(quadMat, stepper, equiper, rightArmPivot, straightSword, greatsword);

            if (!EditorSceneManager.SaveScene(scene, VerifyScenePath))
            {
                Debug.LogError($"[M0] 保存场景失败 {VerifyScenePath}");
                return;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[PixelSoul M0] 验收场景已生成：{VerifyScenePath}（Play 后按 A/D 移动翻转、1/2 切直剑/大剑、Space 挥砍刷新、H 测试顿帧闪白）");
        }

        private static void BuildMainCamera(int pixelRigLayer)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 1.5f, -10f);

            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = PixelConstants.VirtualHeight / (2f * PixelConstants.PixelsPerUnit);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PixelConstants.ParseHex(PixelConstants.HexShadowMidnight);
            cam.allowMSAA = false;
            if (pixelRigLayer >= 0)
                cam.cullingMask = ~(1 << pixelRigLayer);

            var urpData = cam.GetUniversalAdditionalCameraData();
            urpData.SetRenderer(0);

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PixelConstants.PixelsPerUnit;
            ppc.refResolutionX = PixelConstants.VirtualWidth;
            ppc.refResolutionY = PixelConstants.VirtualHeight;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;

            camGo.AddComponent<AudioListener>();
        }

        private static void Build2DEnvironmentAndLights(Sprite tileSprite, int groundLayer)
        {
            var envRoot = new GameObject("Environment2D");

            var globalLightGo = new GameObject("Global Light 2D");
            globalLightGo.transform.SetParent(envRoot.transform, false);
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = PixelConstants.ParseHex("#879EA3");
            globalLight.intensity = 0.55f;

            var torchGo = new GameObject("Torch Point Light 2D");
            torchGo.transform.SetParent(envRoot.transform, false);
            torchGo.transform.position = new Vector3(2.2f, 2.0f, 0f);
            var torchLight = torchGo.AddComponent<Light2D>();
            torchLight.lightType = Light2D.LightType.Point;
            torchLight.color = PixelConstants.ParseHex(PixelConstants.HexAntiqueGold);
            torchLight.intensity = 1.6f;
            torchLight.pointLightInnerRadius = 0.4f;
            torchLight.pointLightOuterRadius = 5.5f;

            var floorGo = new GameObject("GroundFloor_Placeholder");
            floorGo.transform.SetParent(envRoot.transform, false);
            floorGo.transform.position = new Vector3(0f, -0.5f, 0f);
            if (groundLayer >= 0)
                floorGo.layer = groundLayer;

            var sr = floorGo.AddComponent<SpriteRenderer>();
            Shader lit2DShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (lit2DShader != null)
            {
                const string floorMatPath = "Assets/_Project/Art/Materials/MAT_M0_FloorLit2D.mat";
                var floorMat = AssetDatabase.LoadAssetAtPath<Material>(floorMatPath);
                if (floorMat == null && !File.Exists(floorMatPath))
                {
                    floorMat = new Material(lit2DShader);
                    AssetDatabase.CreateAsset(floorMat, floorMatPath);
                }

                sr.sharedMaterial = floorMat;
            }

            if (tileSprite != null)
            {
                sr.sprite = tileSprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(20f, 1f);
            }

            var floorCol = floorGo.AddComponent<BoxCollider2D>();
            floorCol.size = new Vector2(20f, 1f);
        }

        private static (PixelAnimatorStepper, WeaponVisualEquiper, Transform) BuildOffscreenRigStudio(
            int rendererIndex,
            int pixelRigLayer,
            RenderTexture playerRt,
            Material cloakMat,
            Material steelMat,
            Material goldMat)
        {
            var studio = new GameObject("RigStudio");
            studio.transform.position = new Vector3(0f, -500f, 0f);

            // 3D 占位主角（身高约 1.6 米，侧面朝 +X）
            var rigRoot = new GameObject("HeroRig3D_Placeholder");
            rigRoot.transform.SetParent(studio.transform, false);
            Animator rigAnimator = rigRoot.AddComponent<Animator>();

            CreatePrimitivePart("Torso", PrimitiveType.Capsule, rigRoot.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.46f, 0.52f, 0.36f), cloakMat);
            CreatePrimitivePart("Head", PrimitiveType.Sphere, rigRoot.transform, new Vector3(0.04f, 1.44f, 0f), new Vector3(0.32f, 0.34f, 0.32f), steelMat);
            CreatePrimitivePart("Visor", PrimitiveType.Cube, rigRoot.transform, new Vector3(0.18f, 1.46f, 0f), new Vector3(0.14f, 0.08f, 0.24f), goldMat);
            CreatePrimitivePart("CloakTail", PrimitiveType.Cube, rigRoot.transform, new Vector3(-0.24f, 0.65f, 0f), new Vector3(0.16f, 0.85f, 0.34f), cloakMat);

            var rightArmPivot = new GameObject("RightArmPivot");
            rightArmPivot.transform.SetParent(rigRoot.transform, false);
            rightArmPivot.transform.localPosition = new Vector3(0.14f, 1.06f, -0.18f);

            CreatePrimitivePart("ArmMesh", PrimitiveType.Cube, rightArmPivot.transform, new Vector3(0.18f, -0.04f, 0f), new Vector3(0.38f, 0.14f, 0.14f), steelMat);

            var weaponSocket = new GameObject("WeaponSocket_R");
            weaponSocket.transform.SetParent(rightArmPivot.transform, false);
            weaponSocket.transform.localPosition = new Vector3(0.38f, -0.04f, 0f);
            weaponSocket.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);

            // 离屏正交相机（Size = 2.0，使用 1 号 URP_3D_RigRenderer）
            var rigCamGo = new GameObject("RigCamera");
            rigCamGo.transform.SetParent(studio.transform, false);
            rigCamGo.transform.localPosition = new Vector3(0.15f, ProjectionAnchorY, -5f);

            var rigCam = rigCamGo.AddComponent<Camera>();
            rigCam.orthographic = true;
            rigCam.orthographicSize = PixelConstants.RigOrthoSize;
            rigCam.clearFlags = CameraClearFlags.SolidColor;
            rigCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            rigCam.cullingMask = pixelRigLayer >= 0 ? (1 << pixelRigLayer) : 0;
            rigCam.targetTexture = playerRt;
            rigCam.allowMSAA = false;

            var rigCamUrp = rigCam.GetUniversalAdditionalCameraData();
            rigCamUrp.SetRenderer(rendererIndex);

            // 专属 3D 方向光（仅照亮 PixelRig 层）
            var dirLightGo = new GameObject("RigDirectionalLight3D");
            dirLightGo.transform.SetParent(studio.transform, false);
            dirLightGo.transform.localPosition = new Vector3(0f, 3f, -2f);
            dirLightGo.transform.localRotation = Quaternion.Euler(35f, -35f, 0f);

            var dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            dirLight.intensity = 1.25f;
            dirLight.cullingMask = pixelRigLayer >= 0 ? (1 << pixelRigLayer) : 0;

            var stepper = studio.AddComponent<PixelAnimatorStepper>();
            stepper.Configure(rigAnimator, rigCam, PixelConstants.CombatTargetFps);

            var equiper = studio.AddComponent<WeaponVisualEquiper>();
            equiper.Configure(weaponSocket.transform, rigAnimator, stepper, PixelConstants.LayerPixelRig);

            if (pixelRigLayer >= 0)
                SetLayerRecursively(studio, pixelRigLayer);

            return (stepper, equiper, rightArmPivot.transform);
        }

        private static void Build2DPlayerProjection(
            Material quadMat,
            PixelAnimatorStepper stepper,
            WeaponVisualEquiper equiper,
            Transform rightArmPivot,
            GameObject straightSword,
            GameObject greatsword)
        {
            var playerRoot = new GameObject("Player2D_Root");
            playerRoot.transform.position = new Vector3(0f, 0f, 0f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "VisualQuad";
            Object.DestroyImmediate(quad.GetComponent<MeshCollider>());
            quad.transform.SetParent(playerRoot.transform, false);
            quad.transform.localPosition = new Vector3(0f, ProjectionAnchorY, 0f);
            quad.transform.localScale = new Vector3(PixelConstants.QuadProjectionScale, PixelConstants.QuadProjectionScale, 1f);

            var mr = quad.GetComponent<MeshRenderer>();
            if (quadMat != null)
                mr.sharedMaterial = quadMat;

            var quadController = playerRoot.AddComponent<PixelQuadController>();
            quadController.Configure(quad.transform, mr);

            var driver = playerRoot.AddComponent<M0PipelineSandboxDriver>();
            driver.Configure(quadController, stepper, equiper, rightArmPivot, straightSword, greatsword);
        }

        private static GameObject CreatePrimitivePart(
            string partName,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material)
        {
            var go = GameObject.CreatePrimitive(primitiveType);
            go.name = partName;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (material != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = material;

            return go;
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            Transform t = obj.transform;
            for (int i = 0; i < t.childCount; i++)
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }
    }
}
