using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    public sealed class CombatDataValidationTests
    {
        private ScriptableObject _asset;

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _asset = asset;
            return asset;
        }

        private void SetField(string name, object value)
        {
            _asset.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_asset, value);
        }

        [TearDown]
        public void Cleanup() => UnityEngine.Object.DestroyImmediate(_asset);

        [Test]
        public void AttackFrames_UseExclusiveEnd()
        {
            var step = Create<AttackStepSO>();
            int start = step.WindupFrames;
            int end = start + step.ActiveFrames;
            Assert.AreEqual(end, step.ActiveEndFrameExclusive);
            Assert.IsFalse(step.IsActiveFrame(start - 1));
            Assert.AreEqual(AttackPhase.Windup, step.GetPhase(start - 1));
            for (int i = start; i < end; i++)
            {
                Assert.IsTrue(step.IsActiveFrame(i));
                Assert.AreEqual(AttackPhase.Active, step.GetPhase(i));
            }
            Assert.IsFalse(step.IsActiveFrame(end));
            Assert.AreEqual(AttackPhase.Recovery, step.GetPhase(end));
            Assert.AreEqual(AttackPhase.Finished, step.GetPhase(step.TotalFrames));
        }

        [Test]
        public void NewWeapon_HasNoIdAndProtectsCombo()
        {
            var weapon = Create<WeaponDataSO>();
            Assert.AreEqual(string.Empty, weapon.Id);
            Assert.IsFalse(weapon.HasValidId);
            Assert.IsEmpty(weapon.LightComboSteps);
            SetField("lightComboSteps", new AttackStepSO[1]);
            Assert.IsFalse(weapon.LightComboSteps is AttackStepSO[]);
            Assert.Throws<NotSupportedException>(() => ((IList<AttackStepSO>)weapon.LightComboSteps)[0] = null);
            SetField("lightComboSteps", null);
            Assert.IsEmpty(weapon.LightComboSteps);
        }

        [Test]
        public void MissingHeavy_NeverFallsBack()
        {
            var config = Create<LoadTierConfigSO>();
            Assert.IsFalse(config.Tiers is RollTierSpec[]);
            SetField("tiers", new[] { config.GetSpec(LoadTier.Light), config.GetSpec(LoadTier.Medium) });
            Assert.IsFalse(config.TryValidate(out _));
            Assert.Throws<InvalidOperationException>(() => config.GetSpec(LoadTier.Heavy));
            Assert.Throws<InvalidOperationException>(() => config.EvaluateTier(99, 100));
        }

        [Test]
        public void Config_UsesOwnThresholdsAndRejectsInvalidSpecs()
        {
            var config = Create<LoadTierConfigSO>();
            var light = config.GetSpec(LoadTier.Light);
            var medium = config.GetSpec(LoadTier.Medium);
            var heavy = config.GetSpec(LoadTier.Heavy);
            light.MaxLoadRatio = .1f;
            medium.MaxLoadRatio = .3f;
            var tiers = new[] { heavy, medium, light };
            SetField("tiers", tiers);
            Assert.IsTrue(config.TryValidate(out string error), error);
            Assert.AreEqual(LoadTier.Medium, config.EvaluateTier(20, 100));
            Assert.AreEqual(LoadTier.Heavy, config.EvaluateTier(40, 100));
            tiers[0] = medium;
            Assert.IsFalse(config.TryValidate(out _));
            tiers[0] = heavy;
            tiers[1].MaxLoadRatio = light.MaxLoadRatio;
            Assert.IsFalse(config.TryValidate(out _));
            tiers[1] = medium;
            tiers[1].IFrameEndFrame = medium.TotalFrames + 1;
            Assert.IsFalse(config.TryValidate(out _));
        }
    }
}
