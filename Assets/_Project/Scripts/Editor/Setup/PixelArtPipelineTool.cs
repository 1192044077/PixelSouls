using System.Collections.Generic;
using System.IO;
using PixelSoul.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    public static partial class PixelArtPipelineTool
    {
        public const string DefaultManifestPath = ".agents/skills/pixelsoul-3d-art-pipeline/examples/male_knight_manifest.json";

#pragma warning disable CS0649 // Fields populated by JsonUtility.
        [System.Serializable] private class ArtPipelineManifest
        {
            public int version;
            public string characterId, rawRoot, paletteHexPath, palettePngPath, weaponMaterialPath;
            public string sharedAvatarFbxSource, sharedAvatarFbxPath, baseControllerPath, overrideControllerPath;
            public Character character;
            public Prop[] props;
            public Clip[] clips;
        }
        [System.Serializable] private class Character
        {
            public float heightM;
            public string baseFbxSource, outfitFbxSource, bodyMesh, torsoMesh, outputFbxPath, prefabPath;
            public string[] excludeMeshes, protectedBones;
            public string skinTextureSource, skinTexturePath, eyesTextureSource, eyesTexturePath;
            public string outfitTextureDirSource, outfitTexturePath, baseMaterialPath, eyesMaterialPath, outfitMaterialPath;
            public int[] skinSwatches, iron, cloth, leather, legs;
            public int trim;
            public Rule[] meshMaterialRules;
            public Socket[] sockets;
        }
        [System.Serializable] private class Rule { public string match, slot; }
        [System.Serializable] private class Socket
        {
            public string name, bone, defaultChildPrefab;
            public float[] localPos, localEuler;
        }
        [System.Serializable] private class Prop
        {
            public string name, kind, source, fbxPath, prefabPath;
            public float sizeM;
            public Swatch[] swatches;
        }
        [System.Serializable] private class Swatch { public string material; public int swatch; }
        [System.Serializable] private class Clip
        {
            public string state, qaKind, overrideQaKind, baseSource, baseFbxPath, overrideSource, overrideFbxPath;
            public bool loop;
            public bool ownAvatar;
            public int startOffset, endOffset;
            public float maxJumpM;
        }
#pragma warning restore CS0649

        private static ArtPipelineManifest ReadManifest(string path)
        {
            var m = JsonUtility.FromJson<ArtPipelineManifest>(File.ReadAllText(path));
            if (m?.version != 1 || m.character == null || m.clips == null || m.clips.Length == 0 || m.props == null)
                throw new InvalidDataException(path);
            return m;
        }
        private static ArtPipelineManifest Default => ReadManifest(DefaultManifestPath);
        internal static string HeroPrefabPath => Default.character.prefabPath;
        internal static string GsOverridePath => Default.overrideControllerPath;
        private static string PropPath(string name) => System.Array.Find(Default.props, p => p.name == name).prefabPath;
        internal static string SwordPrefabPath => PropPath("Weapon_StraightSword");
        internal static string GreatswordPrefabPath => PropPath("Weapon_Greatsword");
        internal static string ShieldPrefabPath => PropPath("Weapon_WoodenShield");

        [MenuItem("PixelSoul/Art Pipeline/1. Configure Imported Art & Build Hero Prefabs", priority = 40)]
        public static void ConfigureArtAndBuildPrefabs() => ConfigureFromManifest(DefaultManifestPath);

        public static void ConfigureFromManifest(string manifestPath)
        {
            var m = ReadManifest(manifestPath);
            var c = m.character;
            foreach (var path in new[] { c.prefabPath, c.baseMaterialPath, c.eyesMaterialPath, c.outfitMaterialPath,
                m.weaponMaterialPath, m.baseControllerPath, m.overrideControllerPath })
                Directory.CreateDirectory(Path.GetDirectoryName(path));
            foreach (var prop in m.props) Directory.CreateDirectory(Path.GetDirectoryName(prop.prefabPath));
            AssetDatabase.Refresh();
            ConfigurePixelTexture(c.skinTexturePath);
            ConfigurePixelTexture(c.eyesTexturePath);
            ConfigurePixelTexture(c.outfitTexturePath);
            ConfigureHumanoidModel(c.outputFbxPath, false, null);
            ConfigureHumanoidModel(m.sharedAvatarFbxPath, false, null);
            var avatar = LoadAvatar(m.sharedAvatarFbxPath);
            if (avatar == null || !avatar.isValid || !avatar.isHuman) throw new InvalidDataException(m.sharedAvatarFbxPath);
            var configured = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var clip in m.clips)
                foreach (var path in new[] { clip.baseFbxPath, clip.overrideFbxPath })
                    if (configured.Add(path)) ConfigureClipFbx(path, avatar, clip);

            var shader = Shader.Find("PixelSoul/URP/SteppedToonPalette3D");
            if (shader == null) throw new InvalidDataException("Missing SteppedToonPalette3D shader");
            var materials = new Dictionary<string, Material>
            {
                ["base"] = CreateOrUpdateToonMat(c.baseMaterialPath, shader, c.skinTexturePath),
                ["eyes"] = CreateOrUpdateToonMat(c.eyesMaterialPath, shader, c.eyesTexturePath),
                ["outfit"] = CreateOrUpdateToonMat(c.outfitMaterialPath, shader, c.outfitTexturePath)
            };
            var weapons = CreateOrUpdateToonMat(m.weaponMaterialPath, shader, m.palettePngPath);
            int layer = LayerMask.NameToLayer(PixelConstants.LayerPixelRig);
            foreach (var prop in m.props) BuildPropPrefab(prop.fbxPath, prop.prefabPath, weapons, layer);
            BuildHeroPrefab(c, materials, BuildAnimators(m), layer);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ArtPipeline] Configured {m.characterId}, {configured.Count} animation files");
        }

        private static void ConfigurePixelTexture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static void ConfigureHumanoidModel(string path, bool importAnim, Avatar sourceAvatar)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = sourceAvatar == null
                ? ModelImporterAvatarSetup.CreateFromThisModel
                : ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
            importer.importAnimation = importAnim;
            importer.SaveAndReimport();
        }

        private static void ConfigureClipFbx(string path, Avatar sourceAvatar, Clip spec)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new FileNotFoundException(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = spec.ownAvatar
                ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = spec.ownAvatar ? null : sourceAvatar;
            importer.importAnimation = true;
            // A mismatched shared/own skeleton can leave the replacement FBX with no readable take until reimported.
            if (importer.defaultClipAnimations.Length == 0)
            {
                importer.SaveAndReimport();
                importer = (ModelImporter)AssetImporter.GetAtPath(path);
            }
            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            var takes = importer.defaultClipAnimations;
            if (takes.Length != 1) throw new InvalidDataException(path);
            if (clips == null || clips.Length != 1) clips = takes;
            // A replaced Mixamo take can have a different length than its saved import settings.
            clips[0].takeName = takes[0].takeName;
            clips[0].firstFrame = takes[0].firstFrame + spec.startOffset;
            clips[0].lastFrame = takes[0].lastFrame - spec.endOffset;
            if (spec.startOffset < 0 || spec.endOffset < 0 || clips[0].lastFrame <= clips[0].firstFrame)
                throw new InvalidDataException($"Invalid frame range for {path}");
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].name = spec.state;
                clips[i].loopTime = spec.loop;
                bool climb = spec.state is "Climb" or "ClimbTop";
                clips[i].lockRootRotation = !climb;
                clips[i].keepOriginalOrientation = !climb;
                // The motor supplies the vertical arc. Discard authored root lift on jumps.
                clips[i].lockRootHeightY = !climb && spec.state != "Jump" && spec.state != "Plunge";
                clips[i].keepOriginalPositionY = !climb;
                if (spec.state == "CrouchWalk") clips[i].heightFromFeet = false;
                // CRITICAL: Keep XZ unlocked so Unity extracts Mixamo root displacement into root motion,
                // which Animator.applyRootMotion = false discards — keeping the character centered in RigCamera!
                clips[i].lockRootPositionXZ = false;
                clips[i].keepOriginalPositionXZ = false;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static Avatar LoadAvatar(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (obj is Avatar avatar) return avatar;
            return null;
        }

        private static AnimationClip LoadClip(string fbxPath)
        {
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__")) return clip;
            return null;
        }

        private static Material CreateOrUpdateToonMat(string matPath, Shader shader, string texPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else mat.shader = shader;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null) throw new FileNotFoundException(texPath);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildPropPrefab(string fbxPath, string prefabPath, Material mat, int rigLayer)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null) throw new FileNotFoundException(fbxPath);
            bool exists = File.Exists(prefabPath);
            GameObject inst = exists ? PrefabUtility.LoadPrefabContents(prefabPath)
                : (GameObject)PrefabUtility.InstantiatePrefab(src);
            try
            {
                inst.name = Path.GetFileNameWithoutExtension(prefabPath);
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
                if (rigLayer >= 0) SetLayerRecursively(inst, rigLayer);
                PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            }
            finally { if (exists) PrefabUtility.UnloadPrefabContents(inst); else Object.DestroyImmediate(inst); }
        }

        // Preserve breathing and planted feet. Sample both arms together so the
        // two-handed grip stays rigid as the chest moves through the idle loop.
        private static AnimationClip ShoulderIdle(AnimationClip idle, AnimationClip run, string path)
        {
            var baked = Object.Instantiate(idle);
            baked.name = idle.name;
            var bindings = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            foreach (var binding in AnimationUtility.GetCurveBindings(run))
            {
                string key = binding.propertyName;
                if (!key.Contains(" Shoulder ") && !key.Contains(" Arm ") &&
                    !key.Contains(" Forearm ") && !key.Contains(" Hand ")) continue;
                float pose = AnimationUtility.GetEditorCurve(run, binding).Evaluate(run.length / 6f);
                bindings.Add(binding);
                curves.Add(AnimationCurve.Constant(0, idle.length, pose));
            }
            if (bindings.Count < 18) throw new InvalidDataException("Missing humanoid arm curves");
            AnimationUtility.SetEditorCurves(baked, bindings.ToArray(), curves.ToArray());
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(baked, path);
                return baked;
            }
            EditorUtility.CopySerializedIfDifferent(baked, existing);
            Object.DestroyImmediate(baked);
            return existing;
        }

        private static AnimatorController BuildAnimators(ArtPipelineManifest m)
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(m.baseControllerPath);
            if (ctrl == null)
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(m.baseControllerPath);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimationClip crouchIdleClip = null, walkClip = null;
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            for (int i = 0; i < m.clips.Length; i++)
            {
                var spec = m.clips[i];
                AnimationClip snsClip = LoadClip(spec.baseFbxPath);
                AnimationClip gsClip = LoadClip(spec.overrideFbxPath);
                if (snsClip == null || gsClip == null) throw new FileNotFoundException(spec.state);
                if (spec.state == "Idle")
                {
                    var run = System.Array.Find(m.clips, clip => clip.state == "Run");
                    gsClip = ShoulderIdle(gsClip, LoadClip(run.overrideFbxPath),
                        Path.ChangeExtension(spec.overrideFbxPath, "Shoulder.anim"));
                }
                if (spec.state == "CrouchIdle") crouchIdleClip = snsClip;
                if (spec.state == "Walk") walkClip = snsClip;
                AnimatorState st = null;
                foreach (var child in sm.states)
                    if (child.state.name == spec.state) st = child.state;
                if (st == null) st = sm.AddState(spec.state, new Vector3(260f, i * 48f, 0f));
                st.motion = snsClip;
                EditorUtility.SetDirty(st);
                if (i == 0) sm.defaultState = st;
                if (snsClip != null && gsClip != null)
                    overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(snsClip, gsClip));
            }
            if (crouchIdleClip != null && walkClip != null && !System.Array.Exists(m.clips, c => c.state == "CrouchWalk"))
                EnsureCrouchWalkBlendState(ctrl, sm, crouchIdleClip, walkClip, m.clips.Length);
            if (m.baseControllerPath == Default.baseControllerPath)
                BindClimbStates(sm, overrides);
            EditorUtility.SetDirty(sm);
            EditorUtility.SetDirty(ctrl);

            AnimatorOverrideController aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(m.overrideControllerPath);
            if (aoc == null)
            {
                aoc = new AnimatorOverrideController(ctrl);
                AssetDatabase.CreateAsset(aoc, m.overrideControllerPath);
            }
            else
            {
                aoc.runtimeAnimatorController = ctrl;
            }
            aoc.ApplyOverrides(overrides);
            EditorUtility.SetDirty(aoc);
            return ctrl;
        }

        private static void EnsureCrouchWalkBlendState(AnimatorController ctrl, AnimatorStateMachine sm,
            AnimationClip crouchIdle, AnimationClip walk, int index)
        {
            if (System.Array.FindIndex(ctrl.parameters, p => p.name == "CrouchBlend") < 0)
                ctrl.AddParameter(new AnimatorControllerParameter
                    { name = "CrouchBlend", type = AnimatorControllerParameterType.Float, defaultFloat = 0.45f });
            AnimatorState st = null;
            foreach (var child in sm.states)
                if (child.state.name == "CrouchWalk") st = child.state;
            if (st == null) st = sm.AddState("CrouchWalk", new Vector3(260f, index * 48f, 0f));
            var tree = st.motion as BlendTree;
            if (tree == null)
            {
                tree = new BlendTree { name = "CrouchWalkTree", hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(tree, ctrl);
                st.motion = tree;
            }
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "CrouchBlend";
            tree.useAutomaticThresholds = false;
            tree.children = new[]
            {
                new ChildMotion { motion = crouchIdle, threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = walk, threshold = 1f, timeScale = 0.9f }
            };
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(st);
        }

        private static void BuildHeroPrefab(Character c, Dictionary<string, Material> materials,
            AnimatorController baseCtrl, int rigLayer)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(c.outputFbxPath);
            if (src == null) throw new FileNotFoundException(c.outputFbxPath);

            bool exists = File.Exists(c.prefabPath);
            GameObject root = exists
                ? PrefabUtility.LoadPrefabContents(c.prefabPath)
                : new GameObject(Path.GetFileNameWithoutExtension(c.prefabPath));
            try
            {
                Transform modelTransform = root.transform.Find("Model");
                GameObject model = modelTransform != null
                    ? modelTransform.gameObject
                    : (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                Animator anim = model.GetComponent<Animator>();
                if (anim == null) anim = model.AddComponent<Animator>();
                anim.runtimeAnimatorController = baseCtrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                    var rule = System.Array.Find(c.meshMaterialRules, r => smr.name.Contains(r.match));
                    var slots = smr.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++) slots[i] = materials[rule?.slot ?? "base"];
                    smr.sharedMaterials = slots;
                }

                Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);
                foreach (var spec in c.sockets)
                {
                    var bone = FindDescendant(model.transform, spec.bone);
                    if (bone == null) throw new InvalidDataException(spec.bone);
                    var socket = bone.Find(spec.name) ?? new GameObject(spec.name).transform;
                    socket.SetParent(bone, false);
                    socket.localPosition = Vector(spec.localPos);
                    socket.localRotation = Quaternion.Euler(Vector(spec.localEuler));
                    if (socket.childCount > 0 || string.IsNullOrEmpty(spec.defaultChildPrefab)) continue;
                    var child = AssetDatabase.LoadAssetAtPath<GameObject>(spec.defaultChildPrefab);
                    if (child == null) throw new FileNotFoundException(spec.defaultChildPrefab);
                    PrefabUtility.InstantiatePrefab(child, socket);
                }

                if (rigLayer >= 0) SetLayerRecursively(root, rigLayer);
                PrefabUtility.SaveAsPrefabAsset(root, c.prefabPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        internal static Transform FindDescendant(Transform root, string exactName)
        {
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindDescendant(root.GetChild(i), exactName);
                if (hit != null) return hit;
            }
            return null;
        }

        internal static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            Transform t = obj.transform;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }
    }
}
