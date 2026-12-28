using System.IO;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.Movement;
using PixelSoul.Presentation.Cameras;
using PixelSoul.Presentation.Audio;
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
    public static class SandboxCombatSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Sandbox_Combat.scene";
        private const string Materials = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";

        [MenuItem("PixelSoul/Phase 1A/2. Build Sandbox Combat Scene", priority = 51)]
        public static void BuildSandboxScene()
        {
            if (!Application.isBatchMode && File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("PixelSoul Phase 1A", "Overwrite " + ScenePath + "?", "Build", "Cancel"))
                return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        [MenuItem("PixelSoul/Phase 1A/2. Build Sandbox Combat Scene (Silent)", priority = 52)]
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

            var player = Actor(true, pool, hero, material, null).GetComponent<PlayerCombatController>();
            var enemy = Actor(false, pool, hero, material, player.transform).GetComponent<EnemyCombatController>();
            CameraAndArena(player.transform, tile, enemy);
            var hud = new GameObject("CombatDebugHud").AddComponent<CombatDebugHud>();
            var hudAssets = AssetDatabase.LoadAssetAtPath<PixelSoul.UI.GameHud.GameHudAssets>(GameHudArtGenerator.AssetPath);
            Set(hud, ("player", player), ("input", player.GetComponent<UnityInputSource>()),
                ("enemies", new[] { enemy }), ("hudAssets", hudAssets));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Failed to save " + ScenePath);
            Debug.Log("[Phase 1A] Built playable combat sandbox at " + ScenePath);
        }

        private static T DataAsset<T>(string name) where T : ScriptableObject => Load<T>(Root + name + ".asset");

        private static GameObject Child(Transform parent, string name, float x = 0, float y = 0)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(x, y, 0);
            return child;
        }

        private static GameObject Actor(bool isPlayer, RigStudioPool pool, GameObject rig,
            Material material, Transform target)
        {
            var root = new GameObject(isPlayer ? "PlayerRoot" : "Enemy_RuinSentinel_01");
            root.layer = LayerMask.NameToLayer(isPlayer ? PixelConstants.LayerPlayer : PixelConstants.LayerEnemy);
            root.transform.position = Vector3.right * (isPlayer ? -3.5f : 3.5f);
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionY;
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
                Set(player, ("actorConfig", DataAsset<CombatActorConfigSO>("Config/CombatActorConfig_Player")),
                    ("debugShield", shield), ("equipment", equipment), ("inputSourceBehaviour", input),
                    ("motor", motor), ("health", health), ("poise", poise), ("stamina", stamina),
                    ("bodyCollider", capsule), ("hitbox", hit), ("hurtbox", hurtbox));
            }
            else
            {
                enemy = root.AddComponent<EnemyCombatController>();
                Set(enemy, ("enemyConfig", DataAsset<EnemyConfigSO>("Enemies/Enemy_RuinSentinel")),
                    ("target", target), ("hitbox", hit), ("hurtbox", hurtbox));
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
                ("isPlayerRig", isPlayer), ("useTint", !isPlayer), ("tintOverride", PixelConstants.ParseHex("#5E7E8B")),
                ("initialWeaponPrefab", isPlayer ? null : sword.Weapon3DPrefab));
            SandboxCombatSceneBuilder.AttachCombatAudio(root);
            Set(root.AddComponent<ActorVisualBridge>(), ("player", player), ("enemy", enemy),
                ("presenter", presenter), ("slashVfxPresenter", slash));
            return root;
        }

        internal static void AttachCombatAudio(GameObject root)
        {
            const string folder = "Assets/_Project/Audio/";
            const string path = folder + "CombatSfx.asset";
            var bank = AssetDatabase.LoadAssetAtPath<CombatSfxLibrary>(path);
            if (!bank || !bank.IsComplete())
            {
                var names = System.Enum.GetNames(typeof(CombatCue));
                var clips = new AudioClip[names.Length];
                for (int i = 0; i < names.Length; i++)
                    clips[i] = Load<AudioClip>(folder + "SFX/" + names[i] + ".wav");
                if (!bank)
                {
                    bank = ScriptableObject.CreateInstance<CombatSfxLibrary>();
                    AssetDatabase.CreateAsset(bank, path);
                }
                Set(bank, ("clips", clips));
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssets();
            }
            if (!root.TryGetComponent<CombatAudioPresenter>(out var sound))
                sound = root.AddComponent<CombatAudioPresenter>();
            Set(sound, ("library", bank));
        }

        private static void CameraAndArena(Transform target, Sprite tile, params EnemyCombatController[] enemies)
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 1.5f, -10);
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
                ("minX", -6.5f), ("maxX", 6.5f), ("teleportSource", target.GetComponent<PlayerCombatController>()));

            var arena = new GameObject("Environment2D").transform;
            var ambient = Child(arena, "Global Light 2D").AddComponent<Light2D>();
            ambient.lightType = Light2D.LightType.Global;
            ambient.color = PixelConstants.ParseHex("#879EA3");
            ambient.intensity = .6f;
            int ground = LayerMask.NameToLayer(PixelConstants.LayerGround);
            var floor = Child(arena, "GroundFloor", 0, -.5f);
            floor.layer = ground;
            var tiles = floor.AddComponent<SpriteRenderer>();
            tiles.sharedMaterial = Load<Material>(Materials + "Sprite-Lit-Default.mat");
            tiles.sprite = tile;
            tiles.drawMode = SpriteDrawMode.Tiled;
            tiles.size = new Vector2(28, 1);
            floor.AddComponent<BoxCollider2D>().size = tiles.size;
            foreach (int sign in new[] { -1, 1 })
            {
                var wall = Child(arena, sign < 0 ? "LeftWall" : "RightWall", sign * 12, 2);
                wall.layer = ground;
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.25f, 6);
                var torch = Child(arena, sign < 0 ? "TorchLeft" : "TorchRight", sign * 5, 1.3f)
                    .AddComponent<Light2D>();
                torch.lightType = Light2D.LightType.Point;
                torch.color = PixelConstants.ParseHex(PixelConstants.HexAntiqueGold);
                torch.intensity = 1.4f;
                torch.pointLightOuterRadius = 4;
                torch.pointLightInnerRadius = .6f;
            }
        }
    }
}
