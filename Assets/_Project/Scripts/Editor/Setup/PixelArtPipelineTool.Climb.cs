using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    public static partial class PixelArtPipelineTool
    {
        [MenuItem("PixelSoul/Art Pipeline/Configure climb clips")]
        public static void ConfigureClimb()
        {
            var manifest = Default;
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(manifest.baseControllerPath);
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            BindClimbStates(ctrl.layers[0].stateMachine, pairs);
            AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(manifest.overrideControllerPath).ApplyOverrides(pairs);
            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(manifest.overrideControllerPath));
            AssetDatabase.SaveAssets();
        }

        private static void BindClimbStates(AnimatorStateMachine machine, List<KeyValuePair<AnimationClip, AnimationClip>> overrides)
        {
            int row = 0;
            var obsolete = System.Array.Find(machine.states, child => child.state.name == "RopeHold").state;
            if (obsolete) machine.RemoveState(obsolete);
            foreach (var name in new[] { "Climb", "ClimbTop" })
            {
                string path = "Assets/_Project/Art/Models/Player/Animations/" + name + ".fbx";
                ConfigureClipFbx(path, null, new Clip { state = name, ownAvatar = true, loop = name != "ClimbTop" });
                var clip = LoadClip(path);
                if (!clip || !clip.humanMotion) throw new System.IO.InvalidDataException(path);
                var state = System.Array.Find(machine.states, child => child.state.name == name).state;
                if (!state) state = machine.AddState(name, new Vector3(520, 48 * row, 0));
                row++;
                state.motion = clip;
                EditorUtility.SetDirty(state);
                overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(clip, clip));
            }
            EditorUtility.SetDirty(machine);
        }
    }
}
