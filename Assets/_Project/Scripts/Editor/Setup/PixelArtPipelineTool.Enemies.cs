using System.IO;
using System.Linq;
using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Presentation.PixelRig;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static PixelSoul.Editor.Setup.Phase1ACombatDataGenerator;

namespace PixelSoul.Editor.Setup
{
    public static partial class PixelArtPipelineTool
    {
        private const string Models = "Assets/_Project/Art/Models/Enemies/";
        private const string Prefabs = "Assets/_Project/Prefabs/Actors/PF_";
        private const string Enemies = "Assets/_Project/Data/Enemies/";
        private const string Archer = "KeepArcher";
        private const string Guard = "HollowGuard";

        private static T Required<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        [MenuItem("PixelSoul/Phase 1C/Configure guard and archer assets")]
        public static void ConfigureDungeonEnemies()
        {
            var manifest = Default;
            var rig = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            ConfigureHumanoidModel(Models+"Longbow/Arissa.fbx", false, null);
            var avatar = LoadAvatar(Models+"Longbow/Arissa.fbx");
            if (!avatar || !avatar.isValid) throw new InvalidDataException("Longbow source avatar");
            string helmPath = Prefabs+"GuardHelm.prefab";
            BuildPropPrefab(Models+"GuardHelm.fbx",helmPath,Required<Material>(manifest.weaponMaterialPath),rig);
            foreach (var role in new[] { Guard, Archer })
            {
                bool bow = role == Archer;
                var c = Default.character;
                c.outputFbxPath = Models+role+".fbx";
                c.prefabPath = Prefabs+role+".prefab";
                ConfigureHumanoidModel(c.outputFbxPath, false, null);
                if (!LoadAvatar(c.outputFbxPath).isHuman) throw new InvalidDataException(role);
                c.sockets.Single(x=>x.name=="HeadSocket").defaultChildPrefab = bow ? "" : helmPath;
                c.meshMaterialRules = c.meshMaterialRules.Concat(new[] { new Rule { match="Male_Peasant", slot="outfit" } }).ToArray();
                var mats = new Dictionary<string,Material>
                {
                    ["base"]=Required<Material>(c.baseMaterialPath),
                    ["eyes"]=Required<Material>(c.eyesMaterialPath),
                    ["outfit"]=Required<Material>(manifest.weaponMaterialPath)
                };
                BuildHeroPrefab(c, mats, EnemyController(role, avatar), rig);
                if (bow) EquipLongbow(c.prefabPath, mats["outfit"], rig);
                ConfigureEnemyData(role);
            }
            AssetDatabase.SaveAssets();
        }

        private static AnimatorController EnemyController(string role, Avatar avatar)
        {
            string path=Models+role+".controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller) controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm=controller.layers[0].stateMachine;
            var baseCtrl=Required<AnimatorController>(Default.baseControllerPath);
            void Add(string name, Motion motion)
            {
                if (!motion) throw new InvalidDataException(name);
                var st=sm.states.FirstOrDefault(k=>k.state.name==name).state;
                if (!st) st=sm.AddState(name,new Vector3(300, 60*sm.states.Length));
                st.motion=motion;
                if (name=="Idle") sm.defaultState=st;
                EditorUtility.SetDirty(st);
            }
            var shared = role == Warden
                ? new[] { "Idle","Guard_Shield","Attack_Light_01","Attack_Heavy","Stagger","Dead","Executed","GetUp","Stagger_Break" }
                : role == Duelist
                ? new[] { "Idle","Run","Attack_Light_01","Attack_Light_02","Stagger","Dead","Executed","GetUp","Stagger_Break" }
                : role == Guard
                ? new[] { "Idle","Attack_Light_01","Stagger","Dead","Executed","GetUp","Stagger_Break" }
                : new[] { "Executed","GetUp","Stagger_Break" };
            foreach (string name in shared)
                Add(name,baseCtrl.layers[0].stateMachine.states.Single(x=>x.state.name==name).state.motion);
            if (role==Warden)
            {
                var guard = (AnimationClip)sm.states.Single(x => x.state.name=="Guard_Shield").state.motion;
                var walk = LoadClip(Models+"GuardWalk.fbx");
                Add("Run", walk);
                Add("Shield_Walk", ShieldMotion(guard, walk));
                Add("Shield_Bash", ShieldMotion(guard, null));
            }
            else if (role==Guard)
            {
                var walk=Models+"GuardWalk.fbx";
                ConfigureClipFbx(walk,LoadAvatar(Default.sharedAvatarFbxPath),new Clip {state="Run",loop=true});
                Add("Run",LoadClip(walk));
            }
            else if (role==Archer)
            {
                foreach (string name in new[] {"Idle","Run","Bow_Back","Bow_Draw","Bow_Aim","Bow_Release","Stagger","Dead"})
                {
                    string fbx=Models+"Longbow/"+name+".fbx";
                    ConfigureClipFbx(fbx,avatar,new Clip {state=name,loop=name is "Idle" or "Run" or "Bow_Back"});
                    Add(name,LoadClip(fbx));
                }
            }
            EditorUtility.SetDirty(sm);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void EquipLongbow(string path, Material palette, int layer)
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var bow=root.transform.Find("Longbow");
                if (!bow)
                {
                    var source=Required<GameObject>(Models+"Longbow.fbx");
                    bow=((GameObject)PrefabUtility.InstantiatePrefab(source,root.transform)).transform;
                    bow.name="Longbow";
                }
                foreach(var r in bow.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial=palette;
                Transform Strip(string name, int color)
                {
                    string file=Models+name+".asset";
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
                    if (!mesh)
                    {
                        mesh=Object.Instantiate(Resources.GetBuiltinResource<Mesh>("Cube.fbx"));
                        mesh.name=name;
                        mesh.uv=Enumerable.Repeat(new Vector2((color-.5f)/39,.5f),mesh.vertexCount).ToArray();
                        AssetDatabase.CreateAsset(mesh,file);
                    }
                    var t=root.transform.Find(name);
                    if (!t)
                    {
                        t=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
                        t.SetParent(root.transform,false);
                    }
                    t.GetComponent<MeshFilter>().sharedMesh=mesh;
                    t.GetComponent<MeshRenderer>().sharedMaterial=palette;
                    return t;
                }
                var rig=root.GetComponent<LongbowRig>() ?? root.AddComponent<LongbowRig>();
                Set(rig,("bow",bow),("upper",Strip("UpperString",22)),("lower",Strip("LowerString",22)),
                    ("shaft",Strip("ArrowShaft",1)));
                SetLayerRecursively(root,layer);
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void ConfigureEnemyData(string role)
        {
            bool archer=role==Archer;
            string path=Enemies+"Enemy_"+role+".asset";
            if (!File.Exists(path) && !AssetDatabase.CopyAsset(Enemies+"Enemy_RuinSentinel_Throw.asset",path))
                throw new IOException(path);
            var cfg=Required<EnemyConfigSO>(path);
            Set(cfg,("id",archer?"enemy.keep_archer":"enemy.hollow_guard"),
                ("displayName",archer?"遗迹弓手":"腐朽卫兵"),("maxHealth",archer?68f:105f),
                ("maxPoise",archer?50f:55f),("usesLongbow",archer),("moveSpeed",archer?1.45f:1.65f),
                ("detectRange",archer?7f:7.5f),("attackRange",archer?6.8f:1.55f),
                ("preferredSpacing",archer?3.7f:1.25f),("antiCheeseMode",archer?1:2),
                ("throwRange",6.8f),("throwCooldownSeconds",1.55f),("throwProjectileSpeed",10f),
                ("throwDamage",13f),("throwPoiseDamage",11f),("drawFrames",11),
                ("throwWindupFrames",17),("throwRecoveryFrames",9));
            if (archer) Set(cfg,("attackPatterns",System.Array.Empty<Object>()));
            else
            {
                string stepPath=Enemies+"Step_HollowGuard_Slash.asset";
                if (!File.Exists(stepPath) && !AssetDatabase.CopyAsset(Enemies+"Step_Enemy_SlashFast.asset",stepPath))
                    throw new IOException(stepPath);
                var step=Required<AttackStepSO>(stepPath);
                Set(step,("windupFrames",8),("activeFrames",2),("recoveryFrames",9),
                    ("comboCancelFromFrame",19),("rollCancelFromFrame",19),("forwardLungeSpeed",1.7f));
                Set(cfg,("attackPatterns",new Object[]{step}));
            }
        }

        internal static void BindDungeonEnemy(GameObject actor, bool archer)
        {
            string role=archer?Archer:Guard;
            var config=Required<EnemyConfigSO>(Enemies+"Enemy_"+role+".asset");
            Set(actor.GetComponent<EnemyCombatController>(),("enemyConfig",config));
            Set(actor.GetComponent<Rig3DPixelPresenter>(),("rigPrefab",Required<GameObject>(Prefabs+role+".prefab")),
                ("useTint",false),("initialWeaponPrefab",archer?null:Required<GameObject>(SwordPrefabPath)),
                ("initialShieldPrefab",null),("initialOverride",null));
        }
    }
}
