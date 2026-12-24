using System;

namespace PixelSoul.Core.Combat
{
    public enum LoadTier
    {
        Light = 0,
        Medium = 1,
        Heavy = 2
    }

    [Serializable]
    public struct RollTierSpec
    {
        public LoadTier Tier;
        public float MaxLoadRatio;
        public int TotalFrames;
        public int IFrameStartFrame;
        public int IFrameEndFrame;
        public float RollSpeed;
        public float StaminaCost;
        public float StaminaRegenMultiplier;
    }

    /// <summary>
    /// 负重翻滚档位纯数学计算器。
    /// 硬约束：负重只影响翻滚档位与精力恢复，严禁影响主角跳跃初速度或跳高，防止满包卡平台。
    /// </summary>
    public static class LoadTierCalculator
    {
        public const float DefaultLightMaxRatio = 0.35f;
        public const float DefaultMediumMaxRatio = 0.70f;

        private static void RequireFinite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name);
        }

        public static float ComputeTotalLoadWeight(float equippedWeaponsWeight, float bagRelicsWeight)
        {
            RequireFinite(equippedWeaponsWeight, nameof(equippedWeaponsWeight));
            RequireFinite(bagRelicsWeight, nameof(bagRelicsWeight));
            float total = Math.Max(0f, equippedWeaponsWeight) + Math.Max(0f, bagRelicsWeight);
            RequireFinite(total, nameof(total));
            return total;
        }

        public static float ComputeLoadRatio(float currentWeight, float maxCarryWeight,
            float lightMaxRatio = DefaultLightMaxRatio, float mediumMaxRatio = DefaultMediumMaxRatio)
        {
            RequireFinite(currentWeight, nameof(currentWeight));
            RequireFinite(maxCarryWeight, nameof(maxCarryWeight));
            RequireFinite(lightMaxRatio, nameof(lightMaxRatio));
            RequireFinite(mediumMaxRatio, nameof(mediumMaxRatio));
            if (lightMaxRatio < 0f || lightMaxRatio >= mediumMaxRatio)
                throw new ArgumentOutOfRangeException(nameof(lightMaxRatio));
            if (maxCarryWeight <= 0f)
                return 1f;

            return currentWeight <= 0f ? 0f : currentWeight / maxCarryWeight;
        }

        public static LoadTier EvaluateTier(
            float currentWeight,
            float maxCarryWeight,
            float lightMaxRatio = DefaultLightMaxRatio,
            float mediumMaxRatio = DefaultMediumMaxRatio)
        {
            float ratio = ComputeLoadRatio(currentWeight, maxCarryWeight, lightMaxRatio, mediumMaxRatio);
            if (ratio <= lightMaxRatio)
                return LoadTier.Light;
            if (ratio <= mediumMaxRatio)
                return LoadTier.Medium;
            return LoadTier.Heavy;
        }

        /// <summary>
        /// 返回主角跳跃初速度：按设计红线，结果与负重及 LoadTier 严格无关。
        /// </summary>
        public static float ComputeJumpVelocity(float baseJumpVelocity, LoadTier _ignoredLoadTier)
        {
            return baseJumpVelocity;
        }
    }
}
