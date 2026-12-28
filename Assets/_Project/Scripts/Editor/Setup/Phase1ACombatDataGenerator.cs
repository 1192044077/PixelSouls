using System.IO;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PixelSoul.Editor.Setup
{
    public static class Phase1ACombatDataGenerator
    {
        internal const string Root = "Assets/_Project/Data/";
        private const string Straight = "vfx.slash.straight";
        private const string Great = "vfx.slash.greatsword";
        private const string Plunge = "vfx.slash.plunge";
        private const string Enemy = "vfx.slash.enemy";

        [MenuItem("PixelSoul/Phase 1A/1. Generate Phase 1A Combat Data Assets", priority = 50)]
        public static void GenerateAll()
        {
            foreach (string folder in new[] { "Config", "Weapons", "Enemies" })
                Directory.CreateDirectory(Root + folder);
            AssetDatabase.Refresh();
            ActorAndLoad();
            Weapons();
            Sentinel();
            Slash("Straight", Straight, PixelConstants.HexBoneWhiteHighlight, .85f, .8f);
            Slash("Greatsword", Great, PixelConstants.HexAntiqueGold, 1.15f, .85f);
            Slash("Plunge", Plunge, "#E3DDD1", .4f, .5f);
            Slash("Enemy", Enemy, "#879EA3", .95f, .8f);
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase 1A] Combat data generated in " + Root);
        }

        private static void ActorAndLoad()
        {
            Asset<CombatActorConfigSO>("Config/CombatActorConfig_Player",
                ("jumpVelocity", 9.2f), ("gravity", 24f), ("fallGravityMultiplier", 1.45f), ("maxFallSpeed", 16f),
                ("coyoteTimeSeconds", .08f), ("dropThroughDuration", .25f),
                ("plungeMinAirHeight", .35f), ("plungeWindupFrames", 2),
                ("plungeFallSpeed", 14.5f), ("plungeStaminaCost", 20f), ("crouchMoveSpeedMultiplier", .45f),
                ("swapSheathFrames", 3), ("swapDrawFrames", 3), ("airAttackStaminaCost", 14f),
                ("maxHealth", 100f), ("maxStamina", 100f), ("staminaRegenPerSecond", 32f),
                ("staminaRegenDelay", .6f), ("exhaustedRegenDelay", 1f), ("maxStaminaDebt", -25f),
                ("guardStaminaRegenMultiplier", .25f), ("guardStaminaDrainFactor", .85f),
                ("maxPoise", 30f), ("poiseRegenDelay", 3f), ("poiseRegenPerSecond", 15f),
                ("moveSpeed", 4.2f), ("guardMoveSpeedMultiplier", .45f), ("healMoveSpeedMultiplier", .25f),
                ("knockbackDamping", 18f), ("maxCarryWeight", 40f), ("maxFlasks", 3),
                ("flaskHealAmount", 45f), ("healTotalFrames", 15), ("healApplyFrame", 9),
                ("parryWindowFrames", 2), ("parryCooldownSeconds", .25f), ("parryHitstopDuration", .12f),
                ("staggerDuration", .65f), ("guardBreakStaggerDuration", 1.1f));

            var load = Asset<LoadTierConfigSO>("Config/LoadTierConfig_Phase1A");
            using var serialized = new SerializedObject(load);
            var tiers = serialized.FindProperty("tiers");
            tiers.arraySize = 3;
            var defaults = RollTierTable.CreatePhase1ADefault();
            int index = 0;
            foreach (var t in new[] { defaults.Light, defaults.Medium, defaults.Heavy })
            {
                var row = tiers.GetArrayElementAtIndex(index++);
                row.FindPropertyRelative("Tier").intValue = (int)t.Tier;
                row.FindPropertyRelative("MaxLoadRatio").floatValue = t.MaxLoadRatio;
                row.FindPropertyRelative("TotalFrames").intValue = t.TotalFrames;
                row.FindPropertyRelative("IFrameStartFrame").intValue = t.IFrameStartFrame;
                row.FindPropertyRelative("IFrameEndFrame").intValue = t.IFrameEndFrame;
                row.FindPropertyRelative("RollSpeed").floatValue = t.RollSpeed;
                row.FindPropertyRelative("StaminaCost").floatValue = t.StaminaCost;
                row.FindPropertyRelative("StaminaRegenMultiplier").floatValue = t.StaminaRegenMultiplier;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Weapons()
        {
            var sp = Step("Straight_Plunge", Plunge, "PlungeLand", 0,3,6, 9,6,
                1.8f,1.75f,20,.10f,0,4, .35f,.5f,1.65f,1.25f, canBeParried: false);
            var gp = Step("Greatsword_Plunge", Plunge, "PlungeLand", 0,3,8, 11,8,
                1.95f,1.85f,24,.13f,0,6, .4f,.55f,2.1f,1.4f, canBeParried: false);
            var s1 = Step("Straight_L1", Straight, "Attack_Light_01", 2,2,4, 4,5,
                1,1,16,.045f,3.2f,2.4f, .85f,.8f,1.25f,.9f);
            var s2 = Step("Straight_L2", Straight, "Attack_Light_02", 2,2,4, 4,5,
                1.05f,1.05f,16,.045f,3.5f,2.6f, .9f,.8f,1.3f,.9f);
            var s3 = Step("Straight_L3", Straight, "Attack_Light_03", 4,2,6, 12,8,
                1.25f,1.3f,20,.065f,4.2f,3.8f, 1,.8f,1.45f,.95f);
            var sh = Step("Straight_Heavy", Straight, "Attack_Heavy", 6,3,6, 15,10,
                1.65f,1.65f,30,.085f,4.8f,5, 1.05f,.8f,1.55f,1.05f);
            var g1 = Step("Greatsword_L1", Great, "Attack_Light_01", 5,3,7, 9,11,
                1,1,28,.095f,3,4.8f, 1.15f,.85f,1.85f,1.15f, 3,8);
            var g2 = Step("Greatsword_L2", Great, "Attack_Light_02", 7,3,8, 18,13,
                1.2f,1.2f,32,.11f,3.6f,5.5f, 1.2f,.85f,1.95f,1.2f, 5,10);
            var gh = Step("Greatsword_Heavy", Great, "Attack_Heavy", 9,3,10, 22,16,
                1.8f,1.75f,42,.13f,4.5f,7.2f, 1.25f,.9f,2.1f,1.35f, 5,12);

            Asset<WeaponDataSO>("Weapons/Weapon_StraightSword",
                ("id", "weapon.straight_sword"), ("displayName", "直剑"),
                ("archetype", (int)WeaponArchetype.StraightSword), ("allowsOffhand", true),
                ("baseDamage", 22f), ("poiseDamage", 14f), ("equipWeight", 6f),
                ("guardDamageReduction", .85f), ("lightComboSteps", new[] { s1, s2, s3 }),
                ("heavyAttackStep", sh), ("plungeAttackStep", sp), ("rigOverrideController", null),
                ("weapon3DPrefab", Load<GameObject>(PixelArtPipelineTool.SwordPrefabPath)));
            Asset<WeaponDataSO>("Weapons/Weapon_Greatsword",
                ("id", "weapon.greatsword"), ("displayName", "大剑"),
                ("archetype", (int)WeaponArchetype.Greatsword), ("allowsOffhand", false),
                ("baseDamage", 42f), ("poiseDamage", 28f), ("equipWeight", 16f),
                ("guardDamageReduction", .9f), ("lightComboSteps", new[] { g1, g2 }),
                ("heavyAttackStep", gh), ("plungeAttackStep", gp),
                ("rigOverrideController", Load<AnimatorOverrideController>(PixelArtPipelineTool.GsOverridePath)),
                ("weapon3DPrefab", Load<GameObject>(PixelArtPipelineTool.GreatswordPrefabPath)));
            Asset<ShieldDataSO>("Weapons/Shield_WoodenRound", ("id", "shield.wooden_round"),
                ("displayName", "木圆盾"), ("equipWeight", 4f), ("guardDamageReduction", .95f),
                ("guardStaminaDrainMultiplier", .65f),
                ("shield3DPrefab", Load<GameObject>(PixelArtPipelineTool.ShieldPrefabPath)));
        }

        private static void Sentinel()
        {
            // Match EnemyCombatBrain.SentinelStep for the shared hitbox and knockback.
            var fast = Step("Enemy_SlashFast", Enemy, "Attack_Light_01", 5,2,6, 13,13,
                .9f,1,0,.06f,2.6f,2.5f, .9f,.8f,1.6f,1);
            var slow = Step("Enemy_CleaveSlow", Enemy, "Attack_Heavy", 9,3,8, 20,20,
                1.7f,1.9f,0,.1f,3.4f,2.5f, .9f,.8f,1.6f,1);
            const string path = "Enemies/Enemy_RuinSentinel";
            Asset<EnemyConfigSO>(path,
                ("antiCheeseMode", (int)EnemyAntiCheeseMode.RangedThrow),
                ("id", "enemy.ruin_sentinel"), ("displayName", "废墟哨兵"),
                ("attackPatterns", new[] { fast, slow }), ("maxHealth", 125f), ("maxPoise", 65f),
                ("poiseRegenDelay", 3.5f), ("poiseRegenPerSecond", 12f), ("moveSpeed", 2.4f),
                ("detectRange", 7.5f), ("attackRange", 1.65f), ("preferredSpacing", 1.35f),
                ("baseDamage", 20f), ("basePoiseDamage", 20f), ("staggerDuration", 2.2f),
                ("parriedStaggerDuration", 2.4f), ("parriedDamageMultiplier", 1.5f),
                ("poiseBreakDamageMultiplier", 1.25f), ("backstabDamageMultiplier", 1.75f),
                ("backstabPoiseMultiplier", 1.6f), ("knockdownDuration", 1.9f), ("getUpDuration", 2.2f), ("canBeExecuted", true),
                ("crouchFrontDetectRange", 3.6f), ("crouchBackDetectRange", .95f));
            Asset<EnemyConfigSO>(path + "_Throw",
                ("id", "enemy.ruin_sentinel.throw"), ("displayName", "Ruin Sentinel [Throw]"),
                ("attackPatterns", new[] { fast, slow }), ("maxHealth", 125f), ("maxPoise", 65f), ("staggerDuration", 2.2f),
                ("parriedStaggerDuration", 2.4f), ("poiseBreakDamageMultiplier", 1.25f), ("backstabDamageMultiplier", 1.75f),
                ("backstabPoiseMultiplier", 1.6f), ("knockdownDuration", 1.9f), ("getUpDuration", 2.2f), ("canBeExecuted", true),
                ("antiCheeseMode", (int)EnemyAntiCheeseMode.RangedThrow),
                ("verticalCheeseThreshold", 1.15f), ("verticalCheeseGraceSeconds", .65f),
                ("throwRange", 9.5f), ("throwCooldownSeconds", 2f),
                ("crouchFrontDetectRange", 3.6f), ("crouchBackDetectRange", .95f));
            Asset<EnemyConfigSO>(path + "_Retreat",
                ("id", "enemy.ruin_sentinel.retreat"), ("displayName", "Ruin Sentinel [Retreat]"),
                ("attackPatterns", new[] { fast, slow }), ("maxHealth", 125f), ("maxPoise", 65f), ("staggerDuration", 2.2f),
                ("parriedStaggerDuration", 2.4f), ("poiseBreakDamageMultiplier", 1.25f), ("backstabDamageMultiplier", 1.75f),
                ("backstabPoiseMultiplier", 1.6f), ("knockdownDuration", 1.9f), ("getUpDuration", 2.2f), ("canBeExecuted", true),
                ("antiCheeseMode", (int)EnemyAntiCheeseMode.RetreatToAnchor),
                ("verticalCheeseThreshold", 1.15f), ("verticalCheeseGraceSeconds", .65f),
                ("retreatArriveTolerance", .25f), ("crouchFrontDetectRange", 3.6f), ("crouchBackDetectRange", .95f));
        }

        private static AttackStepSO Step(string name, string vfx, string state, int windup, int active,
            int recovery, int combo, int roll, float damage, float poise, float cost, float stop,
            float lunge, float knockback, float x, float y, float width, float height, int start = 0, int end = 0,
            bool canBeParried = true)
        {
            return Asset<AttackStepSO>((vfx == Enemy ? "Enemies/" : "Weapons/") + "Step_" + name,
                ("animationStateName", state), ("windupFrames", windup), ("activeFrames", active),
                ("recoveryFrames", recovery), ("comboCancelFromFrame", combo), ("rollCancelFromFrame", roll),
                ("damageMultiplier", damage), ("poiseDamageMultiplier", poise), ("staminaCost", cost),
                ("hitstopDuration", stop), ("forwardLungeSpeed", lunge), ("knockbackImpulse", knockback),
                ("hitboxOffset", new Vector2(x, y)), ("hitboxSize", new Vector2(width, height)),
                ("hyperArmorStartFrame", start), ("hyperArmorEndFrameExclusive", end),
                ("canBeParried", canBeParried), ("slashVfxId", vfx));
        }

        private static void Slash(string name, string id, string tint, float x, float y) =>
            Asset<SlashVfxDataSO>("Config/SlashVfx_" + name, ("vfxId", id), ("tintHex", tint),
                ("fps", PixelConstants.CombatTargetFps), ("localOffset", new Vector2(x, y)));

        internal static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        private static T Asset<T>(string name, params (string, object)[] fields) where T : ScriptableObject
        {
            string path = Root + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                if (File.Exists(path)) throw new InvalidDataException(path);
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            Set(asset, fields);
            return asset;
        }

        internal static void Set(Object target, params (string, object)[] fields)
        {
            using var serialized = new SerializedObject(target);
            foreach (var (name, value) in fields)
            {
                var p = serialized.FindProperty(name) ?? throw new InvalidDataException(target.name + "." + name);
                switch (value)
                {
                    case string text: p.stringValue = text; break;
                    case int i: p.intValue = i; break;
                    case float number: p.floatValue = number; break;
                    case bool flag: p.boolValue = flag; break;
                    case Vector2 v: p.vector2Value = v; break;
                    case Color color: p.colorValue = color; break;
                    case Object[] items:
                        p.arraySize = items.Length;
                        for (int j = 0; j < items.Length; j++)
                            p.GetArrayElementAtIndex(j).objectReferenceValue = items[j];
                        break;
                    default: p.objectReferenceValue = (Object)value; break;
                }
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
