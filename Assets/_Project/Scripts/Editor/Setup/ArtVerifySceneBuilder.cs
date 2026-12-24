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
    /// 一键搭建非破坏性真角色 3D→2D 像素验收场景（ArtPipeline_HeroVerify.scene）。
    /// 不覆盖 M0_PipelineVerify.scene，用于实机检查 Humanoid 动作、WeaponSocket_R / ShieldSocket_L 独立换装、HeadSocket 骑士盔与 256×256 裁切。
    /// </summary>
    public static class ArtVerifySceneBuilder
    {
        public const string VerifyScenePath = "Assets/_Project/Scenes/ArtPipeline_HeroVerify.scene";
        private const float ProjectionAnchorY = 1.0625f;

        [MenuItem("PixelSoul/Art Pipeline/2. Create Real Hero Verify Scene", priority = 41)]
        public static void CreateRealHeroVerifyScene()
        {
            if (Application.isBatchMode) { BuildRealHeroVerifySceneSilent(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(VerifyScenePath) && !EditorUtility.DisplayDialog("PixelSoul Art Pipeline",
                    $"覆盖真角色验证场景？\n{VerifyScenePath}", "覆盖", "取消")) return;
            BuildRealHeroVerifySceneSilent();
        }

        [MenuItem("PixelSoul/Art Pipeline/2. Rebuild Real Hero Verify Scene (Silent)", priority = 42)]
        public static void BuildRealHeroVerifySceneSilent()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new System.InvalidOperationException("Save dirty scenes before rebuilding.");
            if (!M0PipelineSetup.Prepare(true, false, out int rendererIndex)) return;

            GameObject heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtPipelineTool.HeroPrefabPath);
            if (heroPrefab == null)
            {
                PixelArtPipelineTool.ConfigureArtAndBuildPrefabs();
                heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtPipelineTool.HeroPrefabPath);
            }
            if (heroPrefab == null)
            {
                Debug.LogError($"[ArtPipeline] 未能加载主角 Prefab：{PixelArtPipelineTool.HeroPrefabPath}");
                return;
            }

            int rigLayer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            int groundLayer = LayerMask.NameToLayer(PixelConstants.LayerGround);
            RenderTexture rt = M0PipelineSetup.CreateOrUpdatePlayerRenderTexture();
            Material quadMat = AssetDatabase.LoadAssetAtPath<Material>(M0PipelineSetup.QuadOutlineMatPath);
            Sprite tileSprite = AssetDatabase.LoadAssetAtPath<Sprite>(M0PipelineSetup.PlaceholderTilePath);
            GameObject swordPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtPipelineTool.SwordPrefabPath);
            GameObject gsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtPipelineTool.GreatswordPrefabPath);
            AnimatorOverrideController gsOverride = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(
                PixelArtPipelineTool.GsOverridePath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneCameraAndFloor(rigLayer, groundLayer, tileSprite);

            var studio = new GameObject("RigStudio_RealHero");
            studio.transform.position = new Vector3(0f, -500f, 0f);
            GameObject heroInst = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab, studio.transform);
            heroInst.transform.localPosition = Vector3.zero;
            Animator anim = heroInst.GetComponentInChildren<Animator>(true);
            Transform weaponSocket = PixelArtPipelineTool.FindDescendant(heroInst.transform, "WeaponSocket_R");
            Transform helmTransform = PixelArtPipelineTool.FindDescendant(heroInst.transform, "PF_Headgear_Knight_Helm");

            Camera rigCam = BuildRigCameraAndLight(studio.transform, rendererIndex, rigLayer, rt);
            var stepper = studio.AddComponent<PixelAnimatorStepper>();
            stepper.Configure(anim, rigCam, PixelConstants.CombatTargetFps);
            var equiper = studio.AddComponent<WeaponVisualEquiper>();
            equiper.ConfigureOffhand(PixelArtPipelineTool.FindDescendant(heroInst.transform, "ShieldSocket_L"));
            equiper.Configure(weaponSocket, anim, stepper, PixelConstants.LayerPixelRig);
            if (rigLayer >= 0) PixelArtPipelineTool.SetLayerRecursively(studio, rigLayer);

            var playerRoot = new GameObject("Player2D_RealHeroVerify");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "VisualQuad";
            Object.DestroyImmediate(quad.GetComponent<MeshCollider>());
            quad.transform.SetParent(playerRoot.transform, false);
            quad.transform.localPosition = new Vector3(0f, ProjectionAnchorY, 0f);
            quad.transform.localScale = new Vector3(PixelConstants.QuadProjectionScale, PixelConstants.QuadProjectionScale, 1f);
            var mr = quad.GetComponent<MeshRenderer>();
            if (quadMat != null) mr.sharedMaterial = quadMat;

            var quadCtrl = playerRoot.AddComponent<PixelQuadController>();
            quadCtrl.Configure(quad.transform, mr);
            var driver = playerRoot.AddComponent<M0PipelineSandboxDriver>();
            driver.ConfigureOffhandShield(AssetDatabase.LoadAssetAtPath<GameObject>(PixelArtPipelineTool.ShieldPrefabPath));
            driver.ConfigureRealRig(quadCtrl, stepper, equiper, anim, swordPrefab, gsPrefab, null, gsOverride,
                helmTransform != null ? helmTransform.gameObject : null);

            if (!EditorSceneManager.SaveScene(scene, VerifyScenePath))
            {
                Debug.LogError($"[ArtPipeline] 保存场景失败：{VerifyScenePath}");
                return;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[ArtPipeline] 真角色验证场景已生成：{VerifyScenePath}（Play 后 A/D 跑动翻转、1/2 切直剑/大剑与动作模组、Space 轻击连段、F 重击、G 格挡、3 装卸木盾、T 开关骑士盔、H 顿帧闪白）");
        }

        private static void BuildSceneCameraAndFloor(int rigLayer, int groundLayer, Sprite tileSprite)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 1.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = PixelConstants.VirtualHeight / (2f * PixelConstants.PixelsPerUnit);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = PixelConstants.ParseHex(PixelConstants.HexShadowMidnight);
            cam.allowMSAA = false;
            if (rigLayer >= 0) cam.cullingMask = ~(1 << rigLayer);
            cam.GetUniversalAdditionalCameraData().SetRenderer(0);
            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PixelConstants.PixelsPerUnit;
            ppc.refResolutionX = PixelConstants.VirtualWidth;
            ppc.refResolutionY = PixelConstants.VirtualHeight;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            camGo.AddComponent<AudioListener>();

            var gl = new GameObject("Global Light 2D").AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Global;
            gl.color = PixelConstants.ParseHex("#879EA3");
            gl.intensity = 0.65f;

            var floor = new GameObject("GroundFloor");
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            if (groundLayer >= 0) floor.layer = groundLayer;
            var sr = floor.AddComponent<SpriteRenderer>();
            if (tileSprite != null) { sr.sprite = tileSprite; sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(20f, 1f); }
            floor.AddComponent<BoxCollider2D>().size = new Vector2(20f, 1f);
        }

        private static Camera BuildRigCameraAndLight(Transform studio, int rendererIndex, int rigLayer, RenderTexture rt)
        {
            var camGo = new GameObject("RigCamera");
            camGo.transform.SetParent(studio, false);
            camGo.transform.localPosition = new Vector3(0.15f, ProjectionAnchorY, -5f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = PixelConstants.RigOrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = rigLayer >= 0 ? (1 << rigLayer) : 0;
            cam.targetTexture = rt;
            cam.allowMSAA = false;
            cam.GetUniversalAdditionalCameraData().SetRenderer(rendererIndex);

            var lightGo = new GameObject("RigDirectionalLight3D");
            lightGo.transform.SetParent(studio, false);
            lightGo.transform.localRotation = Quaternion.Euler(35f, -35f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            light.intensity = 1.25f;
            light.cullingMask = rigLayer >= 0 ? (1 << rigLayer) : 0;
            return cam;
        }
    }
}
