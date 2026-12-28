using System.IO;
using System.Linq;
using System.Collections.Generic;
using PixelSoul.Core;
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
        private const string Duelist = "AshDuelist";

        [MenuItem("PixelSoul/Phase 1C/Configure ash duelist assets")]
        public static void ConfigureDuelist()
        {
            // Isolate AddState undo records from the next editor operation (including EditMode tests).
            Undo.IncrementCurrentGroup();
            var manifest = Default;
            var c = manifest.character;
            int layer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            c.outputFbxPath = Models + Duelist + ".fbx";
            c.prefabPath = Prefabs + Duelist + ".prefab";
            ConfigureHumanoidModel(c.outputFbxPath, false, null);
            var avatar = LoadAvatar(c.outputFbxPath);
            if (!avatar || !avatar.isValid || !avatar.isHuman) throw new InvalidDataException(Duelist);
            var palette = Required<Material>(manifest.weaponMaterialPath);
            string mask = Prefabs + "BoneMask.prefab";
            BuildPropPrefab(Models + "BoneMask.fbx", mask, palette, layer);
            c.sockets.Single(x => x.name == "HeadSocket").defaultChildPrefab = mask;
            BuildHeroPrefab(c, new Dictionary<string, Material>
            {
                ["base"] = Required<Material>(c.baseMaterialPath),
                ["eyes"] = Required<Material>(c.eyesMaterialPath),
                ["outfit"] = palette
            }, EnemyController(Duelist, avatar), layer);

            var opener = DuelistStep("Lunge", "Attack_Light_01", 6, 3, 6f, .65f);
            var finish = DuelistStep("Cut", "Attack_Light_02", 4, 8, 2f, .85f);
            string path = Enemies + "Enemy_" + Duelist + ".asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies + "Enemy_HollowGuard.asset", path))
                throw new IOException(path);
            Set(Required<EnemyConfigSO>(path), ("id", "enemy.ash_duelist"), ("displayName", "亡灵剑士"),
                ("attackPatterns", new Object[] { opener, finish }), ("chainAttackPatterns", true),
                ("maxHealth", 95f), ("maxPoise", 55f), ("moveSpeed", 3.15f), ("detectRange", 6.5f),
                ("attackRange", 2.35f), ("preferredSpacing", .95f), ("antiCheeseMode", 2));
            AssetDatabase.SaveAssets();
            Undo.FlushUndoRecordObjects();
            Undo.IncrementCurrentGroup();
        }

        private static AttackStepSO DuelistStep(string label, string state, int windup, int recovery,
            float lunge, float damage)
        {
            string path = Enemies + "Step_" + Duelist + "_" + label + ".asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies + "Step_HollowGuard_Slash.asset", path))
                throw new IOException(path);
            var step = Required<AttackStepSO>(path);
            int end = windup + 2 + recovery;
            Set(step, ("animationStateName", state), ("windupFrames", windup), ("activeFrames", 2),
                ("recoveryFrames", recovery), ("comboCancelFromFrame", end), ("rollCancelFromFrame", end),
                ("forwardLungeSpeed", lunge), ("damageMultiplier", damage), ("poiseDamageMultiplier", damage),
                ("knockbackImpulse", 1.2f));
            return step;
        }

        internal static void PlaceDuelist(GameObject guard, GameObject archer)
        {
            var roots = guard.scene.GetRootGameObjects();
            var actor = roots.SingleOrDefault(x => x.name == "Enemy_AshDuelist");
            if (!actor) actor = Object.Instantiate(guard);
            actor.name = "Enemy_AshDuelist";
            actor.transform.position = new Vector3(2.5f, 5f, 0f);
            var enemy = actor.GetComponent<EnemyCombatController>();
            Set(enemy, ("enemyConfig", Required<EnemyConfigSO>(Enemies + "Enemy_" + Duelist + ".asset")),
                ("initialFacingSign", -1), ("recoverDuration", .25f));
            Set(actor.GetComponent<Rig3DPixelPresenter>(), ("rigPrefab", Required<GameObject>(Prefabs + Duelist + ".prefab")));
            var hud = roots.SelectMany(x => x.GetComponentsInChildren<CombatDebugHud>(true)).Single();
            Set(hud, ("enemies", new Object[] { guard.GetComponent<EnemyCombatController>(),
                archer.GetComponent<EnemyCombatController>(), enemy }));
        }
    }
}
