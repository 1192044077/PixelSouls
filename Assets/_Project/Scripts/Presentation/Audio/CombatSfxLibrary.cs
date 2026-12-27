using UnityEngine;

namespace PixelSoul.Presentation.Audio
{
    public enum CombatCue
    {
        Slash, Thrust, Sweep, Cleave, Slice, Crush, Block, Parry, Break, Plunge,
        Step1, Step2, Sneak, Roll, Jump, Land, Flask, Restore, Hurt, Death, Exhaust
    }

    public sealed class CombatSfxLibrary : ScriptableObject
    {
        [SerializeField] private AudioClip[] clips = null;

        public AudioClip this[CombatCue cue] => clips[(int)cue];

        public bool IsComplete()
        {
            var names = System.Enum.GetNames(typeof(CombatCue));
            if (clips == null || clips.Length != names.Length) return false;
            for (int i = 0; i < names.Length; ++i)
                if (!clips[i] || clips[i].name != names[i]) return false;
            return true;
        }
    }
}
