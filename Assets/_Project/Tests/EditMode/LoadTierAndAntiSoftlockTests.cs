using System;
using PixelSoul.App.Session;
using PixelSoul.Core.Session;
using NUnit.Framework;
using PixelSoul.Core.Combat;

namespace PixelSoul.Tests.EditMode
{
    public sealed class LoadTierAndAntiSoftlockTests
    {
        [TestCase(0f, 100f, LoadTier.Light)]
        [TestCase(35f, 100f, LoadTier.Light)]
        [TestCase(35.1f, 100f, LoadTier.Medium)]
        [TestCase(70f, 100f, LoadTier.Medium)]
        [TestCase(70.1f, 100f, LoadTier.Heavy)]
        [TestCase(120f, 100f, LoadTier.Heavy)]
        public void EvaluateTier_MapsWeightRatioToExpectedRollTier(float currentWeight, float maxWeight, LoadTier expected)
        {
            LoadTier actual = LoadTierCalculator.EvaluateTier(currentWeight, maxWeight);
            Assert.AreEqual(expected, actual);
        }

        [Test]
        public void JumpVelocity_IsStrictlyDecoupledFromLoadTier_PreventingPlatformSoftlock()
        {
            const float baseJumpVelocity = 11.5f;

            float lightJump = LoadTierCalculator.ComputeJumpVelocity(baseJumpVelocity, LoadTier.Light);
            float mediumJump = LoadTierCalculator.ComputeJumpVelocity(baseJumpVelocity, LoadTier.Medium);
            float heavyJump = LoadTierCalculator.ComputeJumpVelocity(baseJumpVelocity, LoadTier.Heavy);

            Assert.AreEqual(baseJumpVelocity, lightJump, 0.0001f);
            Assert.AreEqual(baseJumpVelocity, mediumJump, 0.0001f);
            Assert.AreEqual(baseJumpVelocity, heavyJump, 0.0001f);
        }

        [TestCase(0f, 0f, LoadTier.Light)]
        [TestCase(25f, 10f, LoadTier.Medium)]
        [TestCase(25f, 65f, LoadTier.Heavy)]
        public void BothWeaponsAndBag_OnlyChangeRoll(float secondary, float relic, LoadTier expected)
        {
            var run = new GameSession().StartNewRun(equippedWeaponsWeight: 10f + secondary);
            run.BagItems.Add(new RelicInstance { Weight = relic });
            Assert.AreEqual(10f + secondary + relic, run.ComputeTotalLoadWeight());
            var tier = LoadTierCalculator.EvaluateTier(run.ComputeTotalLoadWeight(), run.MaxCarryWeight);
            Assert.AreEqual(expected, tier);
            Assert.AreEqual(11.5f, LoadTierCalculator.ComputeJumpVelocity(11.5f, tier));
        }

        [Test]
        public void InvalidWeightsAndThresholds_CannotSilentlyChangeTier()
        {
            Assert.AreEqual(7f, LoadTierCalculator.ComputeTotalLoadWeight(-2f, 7f));
            Assert.AreEqual(7f, LoadTierCalculator.ComputeTotalLoadWeight(7f, -2f));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTierCalculator.ComputeTotalLoadWeight(float.NaN, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTierCalculator.ComputeTotalLoadWeight(0, float.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTierCalculator.ComputeLoadRatio(1, 10, .5f, .5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => LoadTierCalculator.EvaluateTier(1, 10, float.NaN));
        }
    }
}
