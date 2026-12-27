using System.IO;
using System.Linq;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Presentation.Cameras;
using PixelSoul.Presentation.PixelRig;
using PixelSoul.UI.DebugHud;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static PixelSoul.Editor.Setup.Phase1ACombatDataGenerator;

namespace PixelSoul.Editor.Setup
{
    public static partial class PixelArtPipelineTool
    {
        public const string CinderScene = "Assets/_Project/Scenes/Sandbox_CinderKnight.scene";

        [MenuItem("PixelSoul/Phase 1C/Configure Cinder Knight combat")]
        public static void ConfigureCinder()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException();
            var sweep = CinderStep("Sweep", "Attack_Light_01", 6, 3, 8, 24, 24, 1.8f);
            var cleave = CinderStep("Cleave", "Attack_Heavy", 12, 3, 11, 36, 39, 2.3f);
            var open = CinderStep("Stride", "Attack_Light_01", 8, 2, 3, 18, 17, 3.5f);
            var cut = CinderStep("Return", "Attack_Light_02", 5, 2, 10, 24, 26, 1.6f);
            var slam = CinderStep("Slam", "Cinder_Slam", 18, 3, 20, 45, 52, 0f);
            Set(slam, ("canBeParried", false), ("hyperArmorStartFrame", 4),
                ("hitboxOffset", new Vector2(1.07f,.68f)), ("hitboxSize", new Vector2(2.04f,1.36f)),
                ("hitstopDuration", .12f), ("knockbackImpulse", 4f));
            string path = Enemies+"Enemy_CinderKnight.asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies+"Enemy_HollowGuard.asset", path))
                throw new IOException(path);
            Set(Required<EnemyConfigSO>(path), ("id", "enemy.cinder_knight"), ("displayName", "灰烬骑士"),
                ("attackPatterns", new Object[] { sweep, cleave, open, slam }), ("comboOpener", open),
                ("comboFinisher", cut), ("maxHealth", 420f), ("maxPoise", 100f), ("moveSpeed", 2.6f),
                ("detectRange", 15f), ("crouchFrontDetectRange", 15f), ("crouchBackDetectRange", 15f),
                ("attackRange", 1.98f), ("preferredSpacing", 1.55f), ("staggerDuration", 1.8f),
                ("parriedStaggerDuration", 1.8f), ("isBossFlatArenaOnly", true), ("antiCheeseMode", 0));
            AssetDatabase.SaveAssets();
        }

        private static AttackStepSO CinderStep(string label, string state, int windup, int active,
            int recovery, float damage, float poise, float lunge)
        {
            string path = Enemies+"Step_CinderKnight_"+label+".asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies+"Step_HollowGuard_Slash.asset", path))
                throw new IOException(path);
            var step = Required<AttackStepSO>(path);
            int total = windup + active + recovery;
            Set(step, ("animationStateName", state), ("windupFrames", windup), ("activeFrames", active),
                ("recoveryFrames", recovery), ("comboCancelFromFrame", total), ("rollCancelFromFrame", total),
                ("damageMultiplier", damage/20f), ("poiseDamageMultiplier", poise/20f), ("forwardLungeSpeed", lunge),
                ("hitboxOffset", new Vector2(1.02f,.89f)), ("hitboxSize", new Vector2(1.95f,1.2f)),
                ("hyperArmorStartFrame", windup-3), ("hyperArmorEndFrameExclusive", windup+active),
                ("slashVfxId", "vfx.slash.greatsword"), ("hitstopDuration", .08f));
            return step;
        }

        [MenuItem("PixelSoul/Phase 1C/Build Cinder Knight arena")]
        private static void BuildCinderMenu()
        {
            if (!File.Exists(CinderScene) || EditorUtility.DisplayDialog("Cinder Knight",
                "Rebuild "+CinderScene+"?", "Rebuild", "Cancel")) BuildCinder();
        }

        public static void BuildCinder()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
                SceneManager.GetActiveScene().isDirty)
                throw new System.InvalidOperationException("Save and close other scenes before rebuilding.");
            ConfigureCinder();
            var dungeon = EditorSceneManager.OpenScene(SandboxDungeonSceneBuilder.ScenePath);
            if (!EditorSceneManager.SaveScene(dungeon, CinderScene, true)) throw new IOException(CinderScene);
            var scene = EditorSceneManager.OpenScene(CinderScene);
            var roots = scene.GetRootGameObjects();
            GameObject Root(string name) => roots.Single(x => x.name == name);
            var arena = Root("Environment2D").transform;
            var actor = Root("Enemy_RuinSentinel_Throw");
            var boss = actor.GetComponent<EnemyCombatController>();
            var camera = Root("Main Camera");
            var player = Root("PlayerRoot");
            var hud = roots.SelectMany(x => x.GetComponentsInChildren<CombatDebugHud>(true)).Single();
            var enemies = roots.Where(x => x != actor && x.GetComponent<EnemyCombatController>()).ToArray();
            Object.DestroyImmediate(Root("ProjectileVisualBridge"));
            foreach (var obj in enemies) Object.DestroyImmediate(obj);
            foreach (var name in new[] { "Platform_OneWay_Throw", "Platform_OneWay_Retreat",
                         "StairPortal_Lower", "StairPortal_Upper", "UpperFloor" })
                Object.DestroyImmediate(arena.Find(name).gameObject);
            var deck = arena.GetComponentInChildren<Tilemap>();
            for (int x = -7; x < 10; x++) deck.SetTile(new Vector3Int(x, 4, 0), null);
            deck.CompressBounds();
            foreach (Transform t in arena.Cast<Transform>().ToArray())
            {
                if (t.name == "Sconce" && (t.localPosition.y > 5 || Mathf.Abs(t.localPosition.x) > 7))
                    Object.DestroyImmediate(t.gameObject);
                else if (t.name == "Buttress")
                    t.localPosition = new Vector3(t.localPosition.x < 0 ? -7.875f : 6.875f,0,0);
            }
            arena.Find("LeftWall").localPosition = new Vector3(-7f,5.5f,0);
            arena.Find("RightWall").localPosition = new Vector3(7f,5.5f,0);
            player.transform.position = new Vector3(-4,0,0);
            actor.name = "Enemy_CinderKnight";
            actor.transform.position = new Vector3(4,0,0);
            var body = actor.GetComponent<CapsuleCollider2D>();
            var hurt = actor.GetComponentInChildren<BoxCollider2D>(true);
            body.size = new Vector2(.75f, 1.8f);
            hurt.size = new Vector2(.87f, 1.8f);
            body.offset = hurt.offset = new Vector2(0, .9f);
            Set(boss, ("enemyConfig", Required<EnemyConfigSO>(Enemies+"Enemy_CinderKnight.asset")),
                ("initialFacingSign", -1), ("recoverDuration", .25f), ("attackCooldown", .25f));
            Set(actor.GetComponent<Rig3DPixelPresenter>(), ("rigPrefab", Required<GameObject>(Prefabs+Knight+".prefab")),
                ("initialWeaponPrefab", Required<GameObject>(Prefabs+"CinderBlade.prefab")),
                ("initialOverride", Required<AnimatorOverrideController>(Default.overrideControllerPath)),
                ("initialShieldPrefab", null));
            Set(hud, ("enemies", new Object[] { boss }));
            Set(camera.GetComponent<PixelCameraFollow2D>(), ("minX", 0f), ("maxX", 0f), ("followY", false),
                ("minY", 1.75f), ("maxY", 1.75f), ("offsetY", 1.75f));
            camera.transform.position = new Vector3(0,1.75f,-10);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(CinderScene);
            EditorSceneManager.OpenScene(CinderScene);
        }
    }
}
