using System.IO;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.World;
using PixelSoul.Gameplay.Movement;
using PixelSoul.Presentation.Cameras;
using PixelSoul.Presentation.PixelRig;
using PixelSoul.Presentation.Vfx;
using PixelSoul.UI.DebugHud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering.Universal;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static PixelSoul.Editor.Setup.Phase1ACombatDataGenerator;

namespace PixelSoul.Editor.Setup
{
    public static class SandboxVerticalSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandbox_Vertical.scene";
        private const string Materials = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";

        [MenuItem("PixelSoul/Phase 1B/1. Build Sandbox Vertical Scene", priority = 60)]
        public static void BuildSandboxScene()
        {
            if (!Application.isBatchMode && File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("PixelSoul Phase 1B", "Overwrite " + ScenePath + "?", "Build", "Cancel"))
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        [MenuItem("PixelSoul/Phase 1B/1. Build Sandbox Vertical Scene (Silent)", priority = 61)]
        public static void BuildSandboxSceneSilent()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new System.InvalidOperationException("Save modified scenes before silent rebuild.");
            Build();
        }

        private static void Build()
        {
            if (!M0PipelineSetup.Prepare(true, false, out int rigRendererIndex)) return;
            Phase1ACombatDataGenerator.GenerateAll();
            var material = Load<Material>(M0PipelineSetup.QuadOutlineMatPath);
            var tile = Load<Sprite>(M0PipelineSetup.PlaceholderTilePath);
            var hero = Load<GameObject>(PixelArtPipelineTool.HeroPrefabPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var pool = new GameObject("RigStudioPool").AddComponent<RigStudioPool>();
            pool.transform.position = new Vector3(0, -500, 0);
            Set(pool, ("rigRendererIndex", rigRendererIndex), ("quadOutlineTemplateMat", material));

            var player = Actor("PlayerRoot", -4.5f, pool, hero, material, null).GetComponent<PlayerCombatController>();
            var enemies = new[]
            {
                Actor("Enemy_RuinSentinel_Throw", 3.2f, pool, hero, material, player.transform)
                    .GetComponent<EnemyCombatController>(),
                Actor("Enemy_RuinSentinel_Retreat", 8.2f, pool, hero, material, player.transform, "#7A6A58")
                    .GetComponent<EnemyCombatController>()
            };
            Set(new GameObject("ProjectileVisualBridge").AddComponent<ProjectileVisualBridge>(),
                ("enemies", enemies), ("spriteMaterial", Load<Material>(Materials + "Sprite-Unlit-Default.mat")));
            CameraAndArena(player.transform, tile, enemies);
            var hud = new GameObject("CombatDebugHud").AddComponent<CombatDebugHud>();
            var hudAssets = AssetDatabase.LoadAssetAtPath<PixelSoul.UI.GameHud.GameHudAssets>(GameHudArtGenerator.AssetPath);
            Set(hud, ("player", player), ("input", player.GetComponent<UnityInputSource>()),
                ("enemies", enemies), ("hudAssets", hudAssets));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Failed to save " + ScenePath);
            Debug.Log("[Phase 1B] Built vertical sandbox at " + ScenePath);
        }

        private static T DataAsset<T>(string name) where T : ScriptableObject => Load<T>(Root + name + ".asset");

        private static GameObject Child(Transform parent, string name, float x = 0, float y = 0)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(x, y, 0);
            return child;
        }

        private static GameObject Actor(string name, float x, RigStudioPool pool, GameObject rig,
            Material material, Transform target, string tint = "#5E7E8B")
        {
            bool isPlayer = !target;
            var root = new GameObject(name);
            root.layer = LayerMask.NameToLayer(isPlayer ? PixelConstants.LayerPlayer : PixelConstants.LayerEnemy);
            root.transform.position = Vector3.right * x;
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            if (isPlayer) body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            else body.constraints |= RigidbodyConstraints2D.FreezePositionY;
            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(.65f, 1.55f);
            capsule.offset = new Vector2(0, .775f);
            var motor = root.AddComponent<ActorMotor2D>();
            var health = root.AddComponent<HealthComponent>();
            var poise = root.AddComponent<PoiseComponent>();
            var hit = Child(root.transform, "HitboxPivot").AddComponent<CombatHitbox2D>();
            hit.gameObject.layer = LayerMask.NameToLayer(PixelConstants.LayerHitbox);
            Set(hit, ("anchorRoot", root.transform), ("targetLayers", LayerMask.GetMask(PixelConstants.LayerHurtbox)));
            var hurt = Child(root.transform, "Hurtbox");
            hurt.layer = LayerMask.NameToLayer(PixelConstants.LayerHurtbox);
            var trigger = hurt.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(.75f, 1.55f);
            trigger.offset = capsule.offset;
            var hurtbox = hurt.AddComponent<CombatHurtbox2D>();

            var sword = DataAsset<WeaponDataSO>("Weapons/Weapon_StraightSword");
            PlayerCombatController player = null;
            EnemyCombatController enemy = null;
            if (isPlayer)
            {
                var shield = DataAsset<ShieldDataSO>("Weapons/Shield_WoodenRound");
                var stamina = root.AddComponent<StaminaComponent>();
                var equipment = root.AddComponent<PlayerEquipment>();
                Set(equipment, ("primaryWeapon", sword), ("offhandShield", shield),
                    ("secondaryWeapon", DataAsset<WeaponDataSO>("Weapons/Weapon_Greatsword")),
                    ("loadTierConfig", DataAsset<LoadTierConfigSO>("Config/LoadTierConfig_Phase1A")));
                var input = root.AddComponent<UnityInputSource>();
                player = root.AddComponent<PlayerCombatController>();
                Set(player, ("enableVerticalPhysics", true),
                    ("actorConfig", DataAsset<CombatActorConfigSO>("Config/CombatActorConfig_Player")),
                    ("debugShield", shield), ("equipment", equipment), ("inputSourceBehaviour", input),
                    ("motor", motor), ("health", health), ("poise", poise), ("stamina", stamina),
                    ("bodyCollider", capsule), ("hitbox", hit), ("hurtbox", hurtbox));
            }
            else
            {
                enemy = root.AddComponent<EnemyCombatController>();
                int initFacing = name == "Enemy_RuinSentinel_Throw" ? 1 : -1;
                Set(enemy, ("enemyConfig", DataAsset<EnemyConfigSO>("Enemies/" + name)),
                    ("target", target), ("hitbox", hit), ("hurtbox", hurtbox), ("initialFacingSign", initFacing));
            }

            var visual = Child(root.transform, "VisualRoot");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "VisualQuad";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(visual.transform, false);
            quad.transform.localPosition = new Vector3(0, 1.0625f, 0);
            var mesh = quad.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = material;
            mesh.sortingOrder = isPlayer ? 20 : 10;
            var controller = quad.AddComponent<PixelQuadController>();
            controller.Configure(quad.transform, mesh);
            controller.SetFacing(isPlayer ? 1 : -1);

            var slash = Child(root.transform, "SlashVfx").AddComponent<SlashVfxPresenter>();
            var arc = Child(slash.transform, "Arc").AddComponent<SpriteRenderer>();
            arc.sharedMaterial = Load<Material>(Materials + "Sprite-Unlit-Default.mat");
            arc.sortingOrder = 30;
            Set(slash, ("arc", arc), ("vfxLibrary", new[]
            {
                DataAsset<SlashVfxDataSO>("Config/SlashVfx_Straight"),
                DataAsset<SlashVfxDataSO>("Config/SlashVfx_Greatsword"),
                DataAsset<SlashVfxDataSO>("Config/SlashVfx_Plunge"),
                DataAsset<SlashVfxDataSO>("Config/SlashVfx_Enemy")
            }));
            var presenter = root.AddComponent<Rig3DPixelPresenter>();
            Set(presenter, ("quadController", controller), ("pool", pool), ("rigPrefab", rig),
                ("isPlayerRig", isPlayer), ("useTint", !isPlayer), ("tintOverride", PixelConstants.ParseHex(tint)),
                ("initialWeaponPrefab", isPlayer ? null : sword.Weapon3DPrefab));
            SandboxCombatSceneBuilder.AttachCombatAudio(root);
            Set(root.AddComponent<ActorVisualBridge>(), ("player", player), ("enemy", enemy),
                ("presenter", presenter), ("slashVfxPresenter", slash));
            return root;
        }

        private static void CameraAndArena(Transform target, Sprite tile, params EnemyCombatController[] enemies)
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(target.position.x, 1.6f, -10);
            camera.orthographic = true;
            camera.orthographicSize = PixelConstants.VirtualHeight / (2f * PixelConstants.PixelsPerUnit);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PixelConstants.ParseHex(PixelConstants.HexShadowMidnight);
            camera.allowMSAA = camera.allowHDR = false;
            camera.cullingMask = ~LayerMask.GetMask(PixelConstants.LayerPixelRig);
            camera.GetUniversalAdditionalCameraData().SetRenderer(0);
            camera.gameObject.AddComponent<AudioListener>();
            var pixels = camera.gameObject.AddComponent<PixelPerfectCamera>();
            pixels.assetsPPU = PixelConstants.PixelsPerUnit;
            pixels.refResolutionX = PixelConstants.VirtualWidth;
            pixels.refResolutionY = PixelConstants.VirtualHeight;
            pixels.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            var view = camera.gameObject.AddComponent<PixelCameraFollow2D>();
            Set(target.GetComponent<ActorVisualBridge>(), ("view", view));
            foreach (var enemy in enemies)
                Set(enemy.GetComponent<ActorVisualBridge>(), ("view", view));
            Set(view, ("target", target),
                ("minX", -6.5f), ("maxX", 6.5f), ("followY", true), ("minY", 1.6f), ("maxY", 6.5f),
                ("offsetY", 1.6f), ("teleportSource", target.GetComponent<PlayerCombatController>()));

            var arena = new GameObject("Environment2D").transform;
            var ambient = Child(arena, "Global Light 2D").AddComponent<Light2D>();
            ambient.lightType = Light2D.LightType.Global;
            ambient.color = PixelConstants.ParseHex("#879EA3");
            ambient.intensity = .6f;
            Surface("GroundFloor", 0, -.5f, 26, 1);
            Surface("Platform_OneWay_Throw", -2, 1.25f, 3.6f, .25f, true);
            Surface("Platform_OneWay_Retreat", 5, 1.25f, 3.4f, .25f, true);
            Surface("UpperFloor", 1.5f, 4.5f, 17, 1);
            Surface("LeftWall", -12, 5.5f, .25f, 13);
            Surface("RightWall", 12, 5.5f, .25f, 13);

            var lower = Portal("StairPortal_Lower", -8.5f, 0);
            var upper = Portal("StairPortal_Upper", -5.8f, 5);
            lower.Configure(upper, "[E] Upper Floor", Vector2.zero);
            upper.Configure(lower, "[E] Lower Floor", Vector2.zero);
            foreach (float y in new[] { 1.75f, 6.75f })
                foreach (int x in new[] { -3, 3, 8 })
                    Torch(arena, x, y, "#A6884A", 4f);

            void Surface(string name, float x, float y, float width, float height, bool oneWay = false)
            {
                var block = Child(arena, name, x, y);
                block.layer = LayerMask.NameToLayer(oneWay ? PixelConstants.LayerOneWayPlatform : PixelConstants.LayerGround);
                var box = block.AddComponent<BoxCollider2D>();
                box.size = new Vector2(width, height);
                var stone = block.AddComponent<SpriteRenderer>();
                stone.sharedMaterial = Load<Material>(Materials + "Sprite-Lit-Default.mat");
                stone.sprite = tile;
                stone.drawMode = SpriteDrawMode.Tiled;
                stone.size = box.size;
                if (!oneWay) return;
                stone.color = PixelConstants.ParseHex("#A6884A");
                box.usedByEffector = true;
                var platform = block.AddComponent<PlatformEffector2D>();
                platform.useOneWay = true;
                platform.surfaceArc = 160f;
                platform.useColliderMask = false;
                Trim(block.transform, "Lip", 0, .09375f, width, .0625f, "#A6884A");
            }

            StairPortalInteractable Portal(string name, float x, float y)
            {
                var door = Child(arena, name, x, y);
                door.layer = LayerMask.NameToLayer("Default");
                var trigger = door.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(1.2f, 2);
                trigger.offset = Vector2.up;
                foreach (int side in new[] { -1, 1 })
                {
                    Trim(door.transform, "Post", side * .625f, 1, .125f, 2, "#A6884A");
                    Trim(door.transform, "Base", side * .625f, .125f, .25f, .25f, "#A6884A");
                }
                Trim(door.transform, "Lintel", 0, 2, 1.5f, .15625f, "#A6884A");
                Trim(door.transform, "Lantern", 0, 1.8125f, .1875f, .25f, "#3B6D62");
                Torch(door.transform, 0, 1.8125f, "#3B6D62", 3);
                return door.AddComponent<StairPortalInteractable>();
            }

            void Trim(Transform parent, string name, float x, float y, float width, float height, string hex)
            {
                var detail = Child(parent, name, x, y).AddComponent<SpriteRenderer>();
                detail.sharedMaterial = Load<Material>(Materials + "Sprite-Unlit-Default.mat");
                detail.sprite = tile;
                detail.drawMode = SpriteDrawMode.Tiled;
                detail.size = new Vector2(width, height);
                detail.color = PixelConstants.ParseHex(hex);
                detail.sortingOrder = 1;
            }
        }

        private static void Torch(Transform parent, float x, float y, string hex, float radius)
        {
            var torch = Child(parent, "Torch", x, y).AddComponent<Light2D>();
            torch.lightType = Light2D.LightType.Point;
            torch.color = PixelConstants.ParseHex(hex);
            torch.intensity = 1.4f;
            torch.pointLightOuterRadius = radius;
            torch.pointLightInnerRadius = .6f;
        }
    }
}
