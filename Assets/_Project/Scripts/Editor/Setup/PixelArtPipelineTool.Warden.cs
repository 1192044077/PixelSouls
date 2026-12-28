using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Presentation.PixelRig;
using PixelSoul.UI.DebugHud;
using UnityEditor;
using UnityEngine;
using static PixelSoul.Editor.Setup.Phase1ACombatDataGenerator;

namespace PixelSoul.Editor.Setup
{
    public static partial class PixelArtPipelineTool
    {
        [MenuItem("PixelSoul/Phase 1C/Configure Iron Warden combat")]
        public static void ConfigureWarden()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException();
            Undo.IncrementCurrentGroup();
            EnemyController(Warden, null);
            ConfigureArmour();
            var slash = WardenStep("Slash", "Attack_Light_01", 6, 7, .95f, 1f, 2f);
            var heavy = WardenStep("Cleave", "Attack_Heavy", 10, 10, 1.6f, 1.8f, 2.75f);
            var bash = WardenStep("Bash", "Shield_Bash", 7, 8, .5f, 1.4f, 2.4f);
            Set(bash, ("hitboxOffset", new Vector2(.71f, .91f)), ("hitboxSize", new Vector2(1.14f, 1f)),
                ("knockbackImpulse", 5f), ("slashVfxId", ""), ("canBeParried", false));
            string path = Enemies+"Enemy_IronWarden.asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies+"Enemy_HollowGuard.asset", path))
                throw new IOException(path);
            Set(Required<EnemyConfigSO>(path), ("id", "enemy.iron_warden"), ("displayName", "铁壁禁卫"),
                ("attackPatterns", new Object[] { slash, heavy }), ("shieldBash", bash),
                ("shieldReduction", .85f), ("shieldPoiseMultiplier", .65f), ("bashRange", 1.15f), ("maxHealth", 170f),
                ("maxPoise", 90f), ("moveSpeed", 1.45f), ("detectRange", 4.5f),
                ("attackRange", 1.65f), ("preferredSpacing", 1.25f), ("antiCheeseMode", 2));
            AssetDatabase.SaveAssets();
            Undo.FlushUndoRecordObjects();
            Undo.IncrementCurrentGroup();
        }

        private static AttackStepSO WardenStep(string label, string state, int windup, int recovery,
            float damage, float poise, float lunge)
        {
            string path = Enemies+"Step_IronWarden_"+label+".asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies+"Step_HollowGuard_Slash.asset", path))
                throw new IOException(path);
            var step = Required<AttackStepSO>(path);
            int total = windup + 2 + recovery;
            Set(step, ("animationStateName", state), ("windupFrames", windup), ("activeFrames", 2),
                ("recoveryFrames", recovery), ("comboCancelFromFrame", total), ("rollCancelFromFrame", total),
                ("damageMultiplier", damage), ("poiseDamageMultiplier", poise), ("forwardLungeSpeed", lunge));
            return step;
        }

        // Bake the upper body onto a walking cycle, or wind back and thrust from the shield stance.
        private static AnimationClip ShieldMotion(AnimationClip guard, AnimationClip walk)
        {
            var clip = Object.Instantiate(walk ? walk : guard);
            clip.name = walk ? "Shield_Walk" : "Shield_Bash";
            var keys = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            foreach (var binding in AnimationUtility.GetCurveBindings(guard))
            {
                var name = binding.propertyName;
                if (walk && !name.Contains(" Arm ") && !name.Contains(" Shoulder ") &&
                    !name.Contains(" Forearm ") && !name.Contains(" Hand ") && !name.StartsWith("Chest ") &&
                    !name.StartsWith("Spine ")) continue;
                float pose = AnimationUtility.GetEditorCurve(guard, binding).Evaluate(.3f);
                float delta = name switch
                {
                    "Left Forearm Stretch" => .55f,
                    "Left Shoulder Front-Back" => -.16f,
                    "Spine Front-Back" => -.24f,
                    "Chest Front-Back" => -.18f,
                    "Left Hand Down-Up" => -.52f,
                    "Right Arm Front-Back" => .22f,
                    _ => 0f
                };
                if (walk && name == "Left Hand Down-Up") pose -= .69f;
                if (walk && name == "Left Arm Down-Up") pose -= .16f;
                keys.Add(binding);
                float t = clip.length / 17f;
                curves.Add(walk || delta == 0f ? AnimationCurve.Constant(0, clip.length, pose) :
                    new AnimationCurve(new Keyframe(0, pose), new Keyframe(5*t, name == "Left Hand Down-Up" ? pose : pose - delta*.65f),
                        new Keyframe(7*t, pose + delta), new Keyframe(8*t, pose + delta),
                        new Keyframe(14*t, pose), new Keyframe(clip.length, pose)));
            }
            AnimationUtility.SetEditorCurves(clip, keys.ToArray(), curves.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = walk;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            string path = Models + clip.name + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(clip, path);
                return clip;
            }
            EditorUtility.CopySerializedIfDifferent(clip, existing);
            Object.DestroyImmediate(clip);
            return existing;
        }

        internal static void PlaceWarden(GameObject guard)
        {
            var roots = guard.scene.GetRootGameObjects();
            var actor = roots.SingleOrDefault(x => x.name == "Enemy_IronWarden");
            if (!actor) actor = Object.Instantiate(guard);
            actor.name = "Enemy_IronWarden";
            actor.transform.position = new Vector3(8f, 5f, 0);
            var enemy = actor.GetComponent<EnemyCombatController>();
            Set(enemy, ("enemyConfig", Required<EnemyConfigSO>(Enemies+"Enemy_IronWarden.asset")),
                ("initialFacingSign", -1), ("recoverDuration", .25f));
            Set(actor.GetComponent<Rig3DPixelPresenter>(), ("rigPrefab", Required<GameObject>(Prefabs+Warden+".prefab")),
                ("initialShieldPrefab", Required<GameObject>(Prefabs+"IronKite.prefab")));
            var hud = roots.SelectMany(x => x.GetComponentsInChildren<CombatDebugHud>(true)).Single();
            using var serialized = new SerializedObject(hud);
            var enemies = serialized.FindProperty("enemies");
            for (int i = 0; i < enemies.arraySize; i++)
                if (enemies.GetArrayElementAtIndex(i).objectReferenceValue == enemy) return;
            int index = enemies.arraySize++;
            enemies.GetArrayElementAtIndex(index).objectReferenceValue = enemy;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
