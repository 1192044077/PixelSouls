using System;
using System.Collections.Generic;
using PixelSoul.Core.Combat;
using UnityEngine;

namespace PixelSoul.Data.Combat
{
    /// <summary>
    /// 轻 / 中 / 胖滚三档参数只读配置（仅作用于翻滚与精力恢复，严禁影响跳跃高度）。
    /// </summary>
    [CreateAssetMenu(fileName = "Config_LoadTiers", menuName = "PixelSoul/Combat/Load Tier Config")]
    public sealed class LoadTierConfigSO : ScriptableObject
    {
        [SerializeField] private RollTierSpec[] tiers =
        {
            new()
            {
                Tier = LoadTier.Light,
                MaxLoadRatio = LoadTierCalculator.DefaultLightMaxRatio,
                TotalFrames = 6,
                IFrameStartFrame = 0,
                IFrameEndFrame = 4,
                RollSpeed = 7.5f,
                StaminaCost = 18f,
                StaminaRegenMultiplier = 1.0f
            },
            new()
            {
                Tier = LoadTier.Medium,
                MaxLoadRatio = LoadTierCalculator.DefaultMediumMaxRatio,
                TotalFrames = 8,
                IFrameStartFrame = 1,
                IFrameEndFrame = 4,
                RollSpeed = 6.2f,
                StaminaCost = 24f,
                StaminaRegenMultiplier = 0.88f
            },
            new()
            {
                Tier = LoadTier.Heavy,
                MaxLoadRatio = 999f,
                TotalFrames = 11,
                IFrameStartFrame = 2,
                IFrameEndFrame = 4,
                RollSpeed = 4.4f,
                StaminaCost = 34f,
                StaminaRegenMultiplier = 0.65f
            }
        };

        public IReadOnlyList<RollTierSpec> Tiers => Array.AsReadOnly(tiers ?? Array.Empty<RollTierSpec>());

        public RollTierSpec GetSpec(LoadTier tier)
        {
            foreach (var spec in tiers ?? Array.Empty<RollTierSpec>())
                if (spec.Tier == tier)
                    return spec;
            throw new InvalidOperationException($"Missing roll tier: {tier}");
        }

        public LoadTier EvaluateTier(float totalWeight, float maxCarryWeight)
        {
            var tier = LoadTierCalculator.EvaluateTier(totalWeight, maxCarryWeight,
                GetSpec(LoadTier.Light).MaxLoadRatio, GetSpec(LoadTier.Medium).MaxLoadRatio);
            return GetSpec(tier).Tier;
        }

        public bool TryValidate(out string error)
        {
            error = "Expected exactly one Light, Medium and Heavy tier.";
            if (tiers == null || tiers.Length != 3)
                return false;

            int seen = 0;
            foreach (var spec in tiers)
            {
                int index = (int)spec.Tier;
                if (index < 0 || index > 2 || (seen & (1 << index)) != 0)
                    return false;
                seen |= 1 << index;
                if (spec.IFrameStartFrame < 0 || spec.IFrameStartFrame >= spec.IFrameEndFrame ||
                    spec.IFrameEndFrame > spec.TotalFrames)
                {
                    error = $"Invalid invulnerability interval for {spec.Tier}.";
                    return false;
                }
            }

            float light = GetSpec(LoadTier.Light).MaxLoadRatio;
            float medium = GetSpec(LoadTier.Medium).MaxLoadRatio;
            float heavy = GetSpec(LoadTier.Heavy).MaxLoadRatio;
            if (!(0f <= light && light < medium && medium < heavy && heavy <= float.MaxValue))
            {
                error = "Tier thresholds must be finite, nonnegative and strictly increasing.";
                return false;
            }
            error = null;
            return true;
        }
    }
}
