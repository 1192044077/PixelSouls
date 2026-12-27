using System.Collections.Generic;
using System.IO;
using System.Linq;
using PixelSoul.Core;
using PixelSoul.Presentation.PixelRig;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static PixelSoul.Editor.Setup.Phase1ACombatDataGenerator;

namespace PixelSoul.Editor.Setup
{
    public static partial class PixelArtPipelineTool
    {
        private const string Warden = "IronWarden";
        private const string Knight = "CinderKnight";
        private const string PreviewName = "Armour Preview";

        [MenuItem("PixelSoul/Phase 1C/Configure armoured enemy art")]
        public static void ConfigureArmour()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Configure armour in Edit Mode.");
            int layer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            var palette = Required<Material>(Default.weaponMaterialPath);
            foreach (string prop in new[] { Warden+"Helm", Knight+"Helm", "IronKite", "CinderBlade" })
                BuildPropPrefab(Models+prop+".fbx", Prefabs+prop+".prefab", palette, layer);

            foreach (string role in new[] { Warden, Knight })
            {
                var manifest = Default;
                var c = manifest.character;
                c.outputFbxPath = Models+role+".fbx";
                c.prefabPath = Prefabs+role+".prefab";
                ConfigureHumanoidModel(c.outputFbxPath, false, null);
                var avatar = LoadAvatar(c.outputFbxPath);
                if (!avatar || !avatar.isValid || !avatar.isHuman) throw new InvalidDataException(role);
                c.sockets.Single(x => x.name == "HeadSocket").defaultChildPrefab = Prefabs+role+"Helm.prefab";
                var controller = role == Warden ? AssetDatabase.LoadAssetAtPath<AnimatorController>(Models+Warden+".controller") : null;
                BuildHeroPrefab(c, new Dictionary<string,Material>
                {
                    ["base"] = Required<Material>(c.baseMaterialPath),
                    ["eyes"] = Required<Material>(c.eyesMaterialPath),
                    ["outfit"] = palette
                }, controller ? controller : Required<AnimatorController>(manifest.baseControllerPath), layer);
                var root = PrefabUtility.LoadPrefabContents(c.prefabPath);
                try
                {
                    root.transform.localScale = Vector3.one * (role == Knight ? 1.16f : 1.065f);
                    PrefabUtility.SaveAsPrefabAsset(root, c.prefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        private const string PreviewMenu = "PixelSoul/Phase 1C/Preview armour in running dungeon";

        [MenuItem(PreviewMenu, true)]
        private static bool CanPreviewArmour() => Application.isPlaying &&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Sandbox_Dungeon";

        // Visuals only. Play Mode owns the render slots and discards these objects on exit.
        [MenuItem(PreviewMenu)]
        public static void PreviewArmour()
        {
            if (!CanPreviewArmour()) throw new System.InvalidOperationException("Play Sandbox_Dungeon first.");
            if (GameObject.Find(PreviewName)) return;
            var pool = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .Select(x => x.GetComponent<RigStudioPool>()).Single(x => x);
            var parent = new GameObject(PreviewName).transform;
            foreach (string role in new[] { Warden, Knight })
            {
                bool boss = role == Knight;
                var actor = new GameObject(role);
                actor.SetActive(false);
                actor.transform.SetParent(parent, false);
                actor.transform.localPosition = new Vector3(boss ? 2.125f : -.125f, 0, 0);
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "VisualQuad";
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(actor.transform, false);
                quad.transform.localPosition = new Vector3(0, 1.0625f, 0);
                quad.GetComponent<MeshRenderer>().sortingOrder = 10;
                var controller = quad.AddComponent<PixelQuadController>();
                controller.Configure(quad.transform, quad.GetComponent<MeshRenderer>());
                var presenter = actor.AddComponent<Rig3DPixelPresenter>();
                Set(presenter, ("quadController", controller), ("pool", pool), ("isPlayerRig", false),
                    ("rigPrefab", Required<GameObject>(Prefabs+role+".prefab")),
                    ("initialWeaponPrefab", Required<GameObject>(boss ? Prefabs+"CinderBlade.prefab" : SwordPrefabPath)),
                    ("initialOverride", boss ? Required<AnimatorOverrideController>(Default.overrideControllerPath) : null),
                    ("initialShieldPrefab", boss ? null : Required<GameObject>(Prefabs+"IronKite.prefab")));
                actor.SetActive(true);
                presenter.SetFacing(-1);
                presenter.PlayAction(boss ? "Idle" : "Guard_Shield", true);
            }
        }
    }
}
