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
            ConfigureKnightClips();
            var rush = CinderStep("Rush", "Cinder_Rush", 10, 4, 12, 32, 33, 1.5f);
            var thrust = CinderStep("Thrust", "Cinder_Thrust", 14, 3, 14, 38, 40, 1f);
            Set(thrust, ("hitboxOffset", new Vector2(.98f,1.234375f)), ("hitboxSize", new Vector2(1.86f,.44f)));
            var open = CinderStep("Stride", "Cinder_Sweep", 8, 3, 3, 18, 17, 2f);
            var cut = CinderStep("Return", "Cinder_Return", 5, 3, 4, 20, 22, 2f);
            var slam = CinderStep("Slam", "Cinder_Slam", 12, 3, 18, 36, 47, 0f);
            Set(slam, ("canBeParried", false), ("hyperArmorStartFrame", 4),
                ("hitboxOffset", new Vector2(1.07f,.68f)), ("hitboxSize", new Vector2(2.04f,1.36f)),
                ("hitstopDuration", .12f), ("knockbackImpulse", 4f));
            var awaken = CinderStep("Awaken", "Cinder_Awaken", 18, 2, 13, 30, 35, 0);
            var forward = CinderStep("Forward", "Cinder_Forward", 5, 3, 11, 22, 24, 2);
            var counter = CinderStep("Counter", "Cinder_Counter", 6, 3, 12, 22, 24, 2);
            var rise = CinderStep("Rise", "Cinder_Rise", 5, 3, 13, 24, 28, 4.8f);
            var wave = CinderStep("Wave", "Cinder_Wave", 4, 14, 1, 16, 18, 6);
            Set(forward, ("canBeParried", true), ("hitstopDuration", .08f));
            Set(awaken, ("hyperArmorStartFrame", 0), ("hyperArmorEndFrameExclusive", 33));
            Set(awaken, ("hitboxOffset", new Vector2(0,.85f)), ("hitboxSize", new Vector2(5,1.7f)),
                ("canBeParried", false), ("hitstopDuration", .1f));
            Set(wave, ("hitboxOffset", new Vector2(1.5f,.2f)), ("hitboxSize", new Vector2(.72f,.4f)),
                ("canBeParried", false), ("hitstopDuration", .04f));
            string path = Enemies+"Enemy_CinderKnight.asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies+"Enemy_HollowGuard.asset", path))
                throw new IOException(path);
            Set(Required<EnemyConfigSO>(path), ("id", "enemy.cinder_knight"), ("displayName", "灰烬骑士"),
                ("attackPatterns", new Object[] { rush, thrust, open }), ("comboOpener", open),
                ("rushAttack", rush), ("thrustAttack", thrust), ("comboMiddle", cut),
                ("awakening", awaken), ("forwardCut", forward), ("counterCut", counter), ("risingCut", rise),
                ("groundWave", wave), ("comboFinisher", slam), ("maxHealth", 480f), ("maxPoise", 145f),
                ("poiseRegenDelay", 2.8f), ("poiseRegenPerSecond", 18f), ("moveSpeed", 1.12f),
                ("detectRange", 15f), ("crouchFrontDetectRange", 15f), ("crouchBackDetectRange", 15f),
                ("attackRange", 5.8f), ("preferredSpacing", 1.1f), ("staggerDuration", 1.8f),
                ("parriedStaggerDuration", 1.8f), ("isBossFlatArenaOnly", true), ("antiCheeseMode", 0));
            AssetDatabase.SaveAssets();
        }

        private const string KnightArt = "Assets/_Project/Art/Models/Enemies/";
        private const string KnightController = KnightArt + "AOC_CinderKnight.overrideController";

        private static void ConfigureKnightClips()
        {
            var manifest = Default;
            var hero = Required<AnimatorOverrideController>(manifest.overrideControllerPath);
            var knight = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(KnightController);
            if (!knight)
            {
                knight = new AnimatorOverrideController(hero.runtimeAnimatorController);
                AssetDatabase.CreateAsset(knight, KnightController);
            }
            var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            hero.GetOverrides(pairs);
            knight.ApplyOverrides(pairs);
            AnimationClip Source(string state) => LoadClip(manifest.clips.Single(c => c.state == state).overrideFbxPath);
            knight["Idle"] = Source("Idle");
            knight["Run"] = Source("Walk");
            foreach (var (state, name) in new[] { ("Attack_Light_01","Combo"), ("Attack_Light_02","Rush"),
                         ("Attack_Heavy","Thrust"), ("Attack_Light_03","Cast") })
            {
                string path = KnightArt+"Cinder"+name+".fbx";
                ConfigureClipFbx(path, null, new Clip { state = state, ownAvatar = true });
                knight[state] = LoadClip(path);
            }
            EditorUtility.SetDirty(knight);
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
                ("initialOverride", Required<AnimatorOverrideController>(KnightController)),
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
