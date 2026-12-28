using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.World;
using PixelSoul.Presentation.Cameras;
using PixelSoul.Presentation.Environment;
using PixelSoul.Presentation.PixelRig;
using PixelSoul.Presentation.Vfx;
using PixelSoul.UI.DebugHud;
using PixelSoul.UI.GameHud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;
using PixelPerfectCamera = UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera;

namespace PixelSoul.Editor.Setup
{
    /// <summary>
    /// 一键构建 Phase 1C-7A 多层可玩 Demo 关卡（Assets/_Project/Scenes/Demo_RuinKeep.scene）。
    /// </summary>
    public static partial class DemoRuinKeepSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Demo_RuinKeep.scene";
        private const string Materials = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";
        private const string Enemies = "Assets/_Project/Data/Enemies/";
        private const string Prefabs = "Assets/_Project/Prefabs/Actors/PF_";

        private static T Get<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
        private static Sprite Art(string name) => Get<Sprite>(DungeonArtImporter.Art + name + ".png");
        private static Material Mat(bool lit) => Get<Material>(Materials + (lit ? "Sprite-Lit-Default.mat" : "Sprite-Unlit-Default.mat"));

        [MenuItem("PixelSoul/Phase 1C/Build Demo Ruin Keep", priority = 70)]
        public static void BuildDemoMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode before building Demo_RuinKeep.");
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Demo Ruin Keep",
                "Rebuild " + ScenePath + "?", "Rebuild", "Cancel")) return;
            BuildDemo();
        }

        public static void BuildDemo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Exit Play Mode before building Demo_RuinKeep.");

            DemoRuinKeepPropsGenerator.GenerateAll();

            // Clone Sandbox_Dungeon as clean self-contained template (keeps all verified player/rig/enemy/audio prefabs).
            var template = EditorSceneManager.OpenScene(SandboxDungeonSceneBuilder.ScenePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(template, ScenePath, true))
                throw new IOException("Failed to save " + ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var roots = scene.GetRootGameObjects();
            GameObject Root(string name) => roots.Single(x => x.name == name);

            var playerObj = Root("PlayerRoot");
            var player = playerObj.GetComponent<PlayerCombatController>();
            var cameraObj = Root("Main Camera");
            var camFollow = cameraObj.GetComponent<PixelCameraFollow2D>();
            var arena = Root("Environment2D").transform;
            var hud = roots.SelectMany(x => x.GetComponentsInChildren<CombatDebugHud>(true)).Single();
            var projBridge = Root("ProjectileVisualBridge").GetComponent<ProjectileVisualBridge>();

            var guardTemplate = Root("Enemy_RuinSentinel_Throw");
            var archerTemplate = Root("Enemy_RuinSentinel_Retreat");
            var duelistTemplate = Root("Enemy_AshDuelist");
            var wardenTemplate = Root("Enemy_IronWarden");

            RebuildEnvironment(arena, out var entryBonfire, out var preBossBonfire, out var fogGate,
                out var portcullis);
            // 2. Position Player at Entry Bonfire
            playerObj.transform.position = new Vector3(-8.5f, 0f, 0f);
            cameraObj.GetComponent<PixelPerfectCamera>().cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
            cameraObj.transform.position = new Vector3(-4.5f, KeepLayout.LookAheadY, -10f);
            Phase1ACombatDataGenerator.Set(camFollow,
                ("target", playerObj.transform), ("teleportSource", player), ("minX", -4.5f), ("maxX", 60f),
                ("followY", true), ("minY", -3.75f), ("maxY", 11.25f), ("offsetY", KeepLayout.LookAheadY));

            // 3. Configure & place the 5 field enemies + 1 dormant Arena Boss
            guardTemplate.name = "Enemy_HollowGuard_Entry";
            PlaceEnemy(guardTemplate, 1.5f, 0f, 1, false); // Beyond 7.5u aggro from entry bonfire; back-turned stealth opener!

            var guardCourtyard = Object.Instantiate(guardTemplate);
            guardCourtyard.name = "Enemy_HollowGuard_Prison";
            PlaceEnemy(guardCourtyard, 22f, -5f, -1, false);

            archerTemplate.name = "Enemy_KeepArcher_Rampart";
            PlaceEnemy(archerTemplate, 16f, 5f, -1, false);

            duelistTemplate.name = "Enemy_AshDuelist_Belfry";
            PlaceEnemy(duelistTemplate, 30f, 10f, -1, false);

            wardenTemplate.name = "Enemy_IronWarden_Armory";
            PlaceEnemy(wardenTemplate, 41f, -5f, -1, false);

            var bossObj = Object.Instantiate(guardTemplate);
            bossObj.name = "Enemy_CinderKnight_Boss";
            ConfigureBossObject(bossObj, 80f, 0f, camFollow);

            var fieldEnemies = new[]
            {
                guardTemplate.GetComponent<EnemyCombatController>(),
                guardCourtyard.GetComponent<EnemyCombatController>(),
                archerTemplate.GetComponent<EnemyCombatController>(),
                duelistTemplate.GetComponent<EnemyCombatController>(),
                wardenTemplate.GetComponent<EnemyCombatController>()
            };
            var bossCtrl = bossObj.GetComponent<EnemyCombatController>();
            var allEnemies = fieldEnemies.Concat(new[] { bossCtrl }).ToArray();

            foreach (var e in allEnemies)
            {
                Phase1ACombatDataGenerator.Set(e, ("target", playerObj.transform));
                Phase1ACombatDataGenerator.Set(e.GetComponent<ActorVisualBridge>(), ("view", camFollow));
            }
            Phase1ACombatDataGenerator.Set(projBridge, ("enemies", allEnemies.Cast<Object>().ToArray()));

            // 4. Wire DemoLevelCoordinator + DemoCameraZoneBridge + CombatDebugHud
            var coordObj = new GameObject("DemoLevelCoordinator");
            var coordinator = coordObj.AddComponent<DemoLevelCoordinator>();
            Phase1ACombatDataGenerator.Set(coordinator,
                ("player", player),
                ("fieldEnemies", fieldEnemies.Cast<Object>().ToArray()),
                ("arenaBoss", bossCtrl),
                ("bonfires", new Object[] { entryBonfire, preBossBonfire }),
                ("shortcuts", arena.GetComponentsInChildren<ClimbRoute>().Cast<Object>().ToArray()),
                ("portcullis", portcullis),
                ("bossGate", fogGate),
                ("exploreBoundsX", new Vector2(-4.5f, 60f)),
                ("exploreBoundsY", new Vector2(-3.75f, 11.25f)),
                ("exploreOffsetY", KeepLayout.LookAheadY),
                ("bossArenaCenterX", KeepLayout.BossCenter),
                ("bossArenaY", 1.75f));

            var camBridge = coordObj.AddComponent<DemoCameraZoneBridge>();
            Phase1ACombatDataGenerator.Set(camBridge, ("coordinator", coordinator), ("cameraFollow", camFollow));

            var hudAssets = Get<GameHudAssets>(GameHudArtGenerator.AssetPath);
            Phase1ACombatDataGenerator.Set(hud,
                ("player", player),
                ("input", playerObj.GetComponent<UnityInputSource>()),
                ("enemies", allEnemies.Cast<Object>().ToArray()),
                ("hudAssets", hudAssets),
                ("demoCoordinator", coordinator));

            DemoAudioGenerator.AttachAudioAndMenuInActiveScene();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Failed to save " + ScenePath);
            EditorApplication.QueuePlayerLoopUpdate();
            Debug.Log("[Phase 1C-7A] Built playable demo level at " + ScenePath);
        }

        private static void PlaceEnemy(GameObject obj, float x, float y, int facing, bool dormant)
        {
            obj.transform.position = new Vector3(x, y, 0f);
            var ctrl = obj.GetComponent<EnemyCombatController>();
            Phase1ACombatDataGenerator.Set(ctrl, ("initialFacingSign", facing), ("startsDormant", dormant));
        }

        private static void ConfigureBossObject(GameObject actor, float x, float y, PixelCameraFollow2D camFollow)
        {
            actor.transform.position = new Vector3(x, y, 0f);
            var body = actor.GetComponent<CapsuleCollider2D>();
            var hurt = actor.GetComponentInChildren<BoxCollider2D>(true);
            body.size = new Vector2(0.75f, 1.8f);
            hurt.size = new Vector2(0.87f, 1.8f);
            body.offset = hurt.offset = new Vector2(0f, 0.9f);
            var boss = actor.GetComponent<EnemyCombatController>();
            Phase1ACombatDataGenerator.Set(boss,
                ("enemyConfig", Get<EnemyConfigSO>(Enemies + "Enemy_CinderKnight.asset")),
                ("initialFacingSign", -1), ("recoverDuration", 0.25f), ("attackCooldown", 0.25f),
                ("startsDormant", true));
            Phase1ACombatDataGenerator.Set(actor.GetComponent<Rig3DPixelPresenter>(),
                ("rigPrefab", Get<GameObject>(Prefabs + "CinderKnight.prefab")),
                ("initialWeaponPrefab", Get<GameObject>(Prefabs + "CinderBlade.prefab")),
                ("initialOverride", Get<AnimatorOverrideController>("Assets/_Project/Art/Models/Enemies/AOC_CinderKnight.overrideController")),
                ("initialShieldPrefab", null));
            Phase1ACombatDataGenerator.Set(actor.GetComponent<ActorVisualBridge>(), ("view", camFollow));
        }

        private static void Surface(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.layer = LayerMask.NameToLayer(PixelConstants.LayerGround);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, h);
        }

        private static void OneWayBridge(Transform parent, string name, float x, float y, string spriteName)
        {
            var bridge = Art(spriteName);
            int wPx = (int)bridge.rect.width;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.layer = LayerMask.NameToLayer(PixelConstants.LayerOneWayPlatform);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(wPx / (float)PixelConstants.PixelsPerUnit, 0.25f);
            box.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            PlaceSprite(go.transform, bridge, -wPx / 2, -56, 2);
        }

        private static BonfireCheckpointInteractable CreateBonfire(Transform parent, string name, float x, float y,
            string id, bool startsLit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(Mathf.Round(x * 64f) / 64f, y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.8f, 2f);
            box.offset = new Vector2(0f, 1f);

            var baseSr = PlaceSprite(go.transform, Art("BonfireBase"), 0, 0, 1, true);
            baseSr.transform.localScale = new Vector3(2f, 2f, 1f);
            var flameSr = PlaceSprite(go.transform, Art("BonfireSoulFlame"), 0, 14, 2, false);
            flameSr.transform.localScale = Vector3.one;
            var light = Lamp(go.transform, 0, 36, "#3B6D62", 4.0f, startsLit ? 3.0f : 0f, 0.68f);

            var interactable = go.AddComponent<BonfireCheckpointInteractable>();
            interactable.Configure(id, startsLit, new Vector2(0.85f, 0f));
            var presenter = go.AddComponent<BonfireVisualPresenter>();
            presenter.Configure(interactable, flameSr.gameObject, light);
            return interactable;
        }

        private static BossArenaGateInteractable CreateFogGate(Transform parent, float triggerX, float wallX, Vector2 entryPos)
        {
            var go = new GameObject("BossFogGate");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(triggerX, 0f, 0f);
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.8f, 2.4f);
            trigger.offset = new Vector2(0f, 1.2f);

            var blockerObj = new GameObject("FogWallBlocker");
            blockerObj.transform.SetParent(go.transform, false);
            blockerObj.transform.localPosition = new Vector3(wallX - triggerX, 2f, 0f);
            blockerObj.layer = LayerMask.NameToLayer(PixelConstants.LayerGround);
            var blocker = blockerObj.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(0.6f, 4f);

            var visualRoot = new GameObject("FogVisual");
            visualRoot.transform.SetParent(go.transform, false);
            visualRoot.transform.localPosition = new Vector3(wallX - triggerX, 0f, 0f);
            PlaceSprite(visualRoot.transform, Art("BossFogGate"), 0, 0, 15, false);
            Lamp(visualRoot.transform, 0, 96, "#3B6D62", 4.0f, 2.6f, 0.68f);

            var gate = go.AddComponent<BossArenaGateInteractable>();
            gate.Configure(entryPos, blocker, visualRoot, -1f);
            return gate;
        }

        private static void AddTorch(Transform arena, float x, float floorY, Sprite[] frames, Sprite mote, ref int phase)
        {
            int px = Mathf.RoundToInt(x * 64f);
            int py = Mathf.RoundToInt(floorY * 64f) + 149;
            var light = Lamp(arena, px, py, "#A6884A", 3.8f, 2.6f, 0.68f);
            PlaceSprite(light.transform, Art("TorchStandard"), -8, -149, -11, true);
            var fire = PlaceSprite(light.transform, frames[0], -18, -33, -10);
            var particles = new SpriteRenderer[12];
            for (int j = 0; j < particles.Length; j++)
            {
                var p = PlaceSprite(light.transform, mote, 0, 0, -8);
                p.color = PixelConstants.ParseHex(j < 4 ? "#A6884A" : "#879EA3");
                particles[j] = p;
            }
            light.gameObject.AddComponent<DungeonHearth>().Configure(light, fire, frames, particles, phase);
            phase += 13;
        }

        private static GameObject Child(Transform parent, string name, int px, int py)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(px, py, 0) / PixelConstants.PixelsPerUnit;
            return obj;
        }

        private static SpriteRenderer PlaceSprite(Transform parent, Sprite sprite, int x, int y, int order, bool lit = false)
        {
            var sr = Child(parent, sprite.name, x, y).AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = Mat(lit);
            sr.sortingOrder = order;
            return sr;
        }

        private static Light2D Lamp(Transform parent, int x, int y, string hex, float radius, float intensity,
            float falloff = 0.86f)
        {
            var light = Child(parent, "Sconce", x, y).AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = PixelConstants.ParseHex(hex);
            light.blendStyleIndex = 0;
            light.intensity = intensity;
            light.pointLightInnerRadius = 0f;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = falloff;
            return light;
        }
    }
}
