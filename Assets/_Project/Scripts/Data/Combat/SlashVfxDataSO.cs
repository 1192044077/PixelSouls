using System;
using System.Collections.Generic;
using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Data.Combat
{
    [CreateAssetMenu(menuName = "PixelSoul/Combat/Slash VFX Data")]
    public sealed class SlashVfxDataSO : ScriptableObject
    {
        [SerializeField] private string vfxId = string.Empty;
        [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
        [SerializeField, Min(1f)] private float fps = PixelConstants.CombatTargetFps;
        [SerializeField] private Vector2 localOffset = new(0.85f, 0.80f);
        [SerializeField] private string tintHex = PixelConstants.HexBoneWhiteHighlight;
        [SerializeField, Min(0.01f)] private float fallbackRadius = 1.15f;
        [SerializeField, Range(1f, 360f)] private float fallbackArcDegrees = 125f;

        public string VfxId => vfxId;
        public bool HasValidId => !string.IsNullOrWhiteSpace(vfxId);
        public IReadOnlyList<Sprite> Frames => Array.AsReadOnly(frames ?? Array.Empty<Sprite>());
        public bool HasSpriteFrames => frames != null && Array.Exists(frames, sprite => sprite != null);
        public float Fps => fps;
        public Vector2 LocalOffset => localOffset;
        public string TintHex => tintHex;
        public float FallbackRadius => fallbackRadius;
        public float FallbackArcDegrees => fallbackArcDegrees;

        private void OnValidate()
        {
            if (!(fps >= 1f && fps <= float.MaxValue)) fps = PixelConstants.CombatTargetFps;
            if (!(fallbackRadius >= .01f && fallbackRadius <= float.MaxValue)) fallbackRadius = .01f;
            fallbackArcDegrees = float.IsNaN(fallbackArcDegrees) ? 125f : Mathf.Clamp(fallbackArcDegrees, 1f, 360f);
            if (!string.Equals(tintHex, PixelConstants.HexBoneWhiteHighlight, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(tintHex, "#879EA3", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(tintHex, PixelConstants.HexAntiqueGold, StringComparison.OrdinalIgnoreCase))
                tintHex = PixelConstants.HexBoneWhiteHighlight;
        }
    }
}
