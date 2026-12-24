using System.Reflection;
using NUnit.Framework;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Movement;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class CombatCoreComponentsTests
    {
        [Test]
        public void HitstopKeepsLongestAndReturnsOnlyRemainder()
        {
            var clock = new HitstopClock();
            Assert.AreEqual(.5f, clock.Step(.5f));
            clock.Trigger(.25f);
            clock.Trigger(.5f);
            clock.Trigger(.125f);
            Assert.AreEqual(0f, clock.Step(.25f));
            Assert.AreEqual(.25f, clock.RemainingTime);
            Assert.AreEqual(.125f, clock.Step(.375f));
            Assert.IsFalse(clock.IsFrozen);
            clock.Trigger(.5f);
            Assert.AreEqual(0f, clock.Step(.5f));
            Assert.IsFalse(clock.IsFrozen);
            clock.Trigger(1f);
            clock.Clear();
            Assert.AreEqual(1f, clock.Step(1f));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        [TestCase(-1f)]
        public void InvalidInputsCannotPoisonCombatState(float bad)
        {
            var clock = new HitstopClock();
            clock.Trigger(.25f);
            clock.Trigger(bad);
            Assert.AreEqual(0f, clock.Step(bad));
            Assert.AreEqual(.25f, clock.RemainingTime);
            var payload = new DamagePayload(bad, bad, bad, 0, bad, false);
            Assert.AreEqual(1, payload.AttackDirection);
            Assert.AreEqual(0f, payload.HealthDamage);
            Assert.AreEqual(0f, payload.PoiseDamage);
            Assert.AreEqual(0f, payload.KnockbackImpulse);
            Assert.AreEqual(0f, payload.HitstopDuration);
            var hp = new HealthModel(10);
            hp.ApplyDamage(5);
            Assert.AreEqual(0f, hp.ApplyDamage(bad));
            Assert.AreEqual(0f, hp.Heal(bad));
            Assert.AreEqual(5f, hp.CurrentHealth);
            var stamina = NewStamina();
            Assert.IsFalse(stamina.TryConsumeAction(bad));
            Assert.IsFalse(stamina.ConsumeGuardDamage(bad));
            Assert.AreEqual(100f, stamina.CurrentStamina);
            Assert.AreEqual(0f, stamina.RegenDelayRemaining);
            stamina.TryConsumeAction(10);
            stamina.Tick(bad);
            Assert.AreEqual(.6f, stamina.RegenDelayRemaining);
            stamina.Tick(3, bad);
            Assert.AreEqual(90f, stamina.CurrentStamina);
            var poise = new PoiseModel(30, 3, 15);
            Assert.IsFalse(poise.ApplyPoiseDamage(bad));
            Assert.AreEqual(0f, poise.RegenDelayRemaining);
            poise.ApplyPoiseDamage(10);
            poise.Tick(bad);
            Assert.AreEqual(20f, poise.CurrentPoise);
            Assert.AreEqual(3f, poise.RegenDelayRemaining);
        }

        [Test]
        public void SwapWinsTiesAndExpiresNormally()
        {
            var buffer = new InputBuffer();
            var swap = InputCommandType.SwapWeapon;
            Assert.AreEqual(9, (int)swap);
            buffer.Record(InputCommandType.Roll, 1);
            buffer.Record(swap, 1);
            Assert.AreEqual(swap, buffer.TryConsumeMostRecent(1.15, swap, InputCommandType.Roll));
            Assert.IsFalse(buffer.TryConsume(swap, 1.15));
            buffer.Record(swap, 2);
            Assert.IsFalse(buffer.TryConsume(swap, 2.151));
        }

        [Test]
        public void DamageContractPreservesSourceAndReportsOutcomeFlags()
        {
            var payload = new DamagePayload(20, 10, 3, -4, .1f, true, this);
            Assert.AreSame(this, payload.Source);
            Assert.AreEqual(-1, payload.AttackDirection);
            Assert.IsTrue(payload.CanBeParried);
            Assert.AreEqual(DamageOutcome.None, DamageResult.None().Outcome);
            Assert.AreEqual(DamageOutcome.Invulnerable, DamageResult.Invulnerable().Outcome);
            var parry = DamageResult.Parried(.12f);
            Assert.IsTrue(parry.TriggeredParry);
            Assert.AreEqual(.12f, parry.HitstopDuration);
            Assert.AreEqual(0f, parry.AppliedHealthDamage);
            Assert.AreEqual(0f, parry.StaminaDrain);
            var hit = DamageResult.Hit(20, 10, .1f, true);
            Assert.IsTrue(hit.TriggeredStagger);
            Assert.AreEqual(10f, hit.AppliedPoiseDamage);
            var guard = DamageResult.Guarded(3, 8.5f, .1f);
            Assert.AreEqual(3f, guard.AppliedHealthDamage);
            Assert.AreEqual(8.5f, guard.StaminaDrain);
            Assert.IsFalse(guard.TriggeredGuardBreak);
            var broken = DamageResult.GuardBroken(3, 8.5f, .1f);
            Assert.IsTrue(broken.TriggeredGuardBreak && broken.TriggeredStagger);
            Assert.IsFalse(broken.TriggeredDeath);
            Assert.IsTrue(DamageResult.Dead(3, 0, .1f).TriggeredDeath);
        }

        [Test]
        public void HealthClampsActualChangesAndDeathRequiresReset()
        {
            var hp = new HealthModel(100);
            Assert.AreEqual(25f, hp.ApplyDamage(25));
            Assert.AreEqual(.75f, hp.Normalized);
            Assert.AreEqual(25f, hp.Heal(60));
            Assert.AreEqual(100f, hp.ApplyDamage(120));
            Assert.IsTrue(hp.IsDead);
            Assert.AreEqual(0f, hp.Heal(100));
            Assert.AreEqual(0f, hp.ApplyDamage(1));
            hp.ResetFull();
            Assert.AreEqual(1f, hp.Normalized);
        }

        private static StaminaModel NewStamina() => new(100, 32, .6f, 1, -25);

        [Test]
        public void LastPointCanOverdrawButZeroStillLocksActions()
        {
            var stamina = NewStamina();
            Assert.IsTrue(stamina.TryConsumeAction(99));
            Assert.IsTrue(stamina.TryConsumeAction(40));
            Assert.AreEqual(-25f, stamina.CurrentStamina);
            Assert.AreEqual(1f, stamina.RegenDelayRemaining);
            Assert.IsFalse(stamina.TryConsumeAction(0));
            stamina.Tick(1f + 25f / 32f);
            Assert.AreEqual(0f, stamina.CurrentStamina);
            Assert.IsTrue(stamina.IsExhausted);
            Assert.IsFalse(stamina.CanSpendAction);
            stamina.Tick(.125f);
            Assert.IsFalse(stamina.IsExhausted);
            Assert.IsTrue(stamina.TryConsumeAction(0));
        }

        [Test]
        public void GuardBreakAtZeroAndRepeatedDrainRespectDebtLimit()
        {
            var stamina = NewStamina();
            Assert.IsFalse(stamina.ConsumeGuardDamage(0));
            Assert.IsFalse(stamina.ConsumeGuardDamage(90));
            Assert.IsTrue(stamina.ConsumeGuardDamage(10));
            Assert.IsTrue(stamina.IsExhausted);
            Assert.IsTrue(stamina.ConsumeGuardDamage(50));
            Assert.AreEqual(-25f, stamina.CurrentStamina);
            stamina.ResetFull();
            Assert.AreEqual(100f, stamina.CurrentStamina);
            Assert.AreEqual(0f, stamina.RegenDelayRemaining);
            Assert.IsFalse(stamina.IsExhausted);
        }

        [Test]
        public void RegenUsesOnlyTimeAfterDelayAndCallerMultiplier()
        {
            var stamina = NewStamina();
            stamina.TryConsumeAction(20);
            stamina.Tick(.3f);
            Assert.AreEqual(80f, stamina.CurrentStamina);
            stamina.Tick(.8f, .25f * .9f);
            Assert.AreEqual(83.6f, stamina.CurrentStamina, .0001f);
            stamina.Tick(10);
            Assert.AreEqual(100f, stamina.CurrentStamina);
        }

        [Test]
        public void ArmorScalesPoiseAndBreakRefillsImmediately()
        {
            var poise = new PoiseModel(30, 3, 15);
            Assert.IsFalse(poise.ApplyPoiseDamage(100, -1));
            Assert.AreEqual(0f, poise.RegenDelayRemaining);
            Assert.IsFalse(poise.ApplyPoiseDamage(20, .5f));
            Assert.AreEqual(20f, poise.CurrentPoise);
            poise.Tick(2);
            Assert.IsFalse(poise.ApplyPoiseDamage(10, 2));
            Assert.AreEqual(10f, poise.CurrentPoise);
            Assert.AreEqual(3f, poise.RegenDelayRemaining);
            poise.Tick(3.5f);
            Assert.AreEqual(17.5f, poise.CurrentPoise);
            Assert.IsTrue(poise.ApplyPoiseDamage(17.5f));
            Assert.AreEqual(30f, poise.CurrentPoise);
            poise.ResetFull();
            Assert.AreEqual(0f, poise.RegenDelayRemaining);
        }

        [Test]
        public void HitstopPreservesLungeAndKnockbackForOnlyThisActor()
        {
            var motor = new FlatGroundMotionModel(4);
            Assert.IsTrue(motor.SetFacing(-5));
            Assert.IsFalse(motor.SetFacing(-1));
            motor.SetDesiredMoveVelocity(2);
            motor.SetOverrideVelocity(6);
            motor.ApplyKnockback(-3);
            motor.TriggerHitstop(.5f);
            Assert.AreEqual(0f, motor.Step(.25f, out float dt));
            Assert.AreEqual(0f, dt);
            Assert.AreEqual(-3f, motor.KnockbackVelocityX);
            Assert.IsFalse(new FlatGroundMotionModel().IsFrozenByHitstop);
            Assert.AreEqual(4f, motor.Step(.5f, out dt));
            Assert.AreEqual(.25f, dt);
            motor.ClearOverrideVelocity();
            Assert.AreEqual(2f, motor.Step(1f, out _));
            motor.ApplyKnockback(2);
            Assert.AreEqual(3f, motor.Step(.25f, out _));
            motor.TriggerHitstop(1);
            motor.ResetMotion();
            Assert.AreEqual(1, motor.FacingSign);
            Assert.IsFalse(motor.IsFrozenByHitstop);
            Assert.AreEqual(0f, motor.Step(.5f, out _));
        }
    }

    [TestFixture]
    public sealed class CombatConfigTests
    {
        private ScriptableObject _asset;
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _asset = asset;
            return asset;
        }

        private void Set(string field, object value) => _asset.GetType().GetField(field, Private).SetValue(_asset, value);
        private void Validate() => _asset.GetType().GetMethod("OnValidate", Private).Invoke(_asset, null);

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(_asset);

        [Test]
        public void ArmorUsesHalfOpenClampedWindow()
        {
            var step = Create<AttackStepSO>();
            Assert.IsFalse(step.HasHyperArmor);
            Assert.IsTrue(step.CanBeParried);
            Assert.AreEqual(1f, step.PoiseDamageMultiplier);
            Assert.AreEqual(2.5f, step.KnockbackImpulse);
            Set("hyperArmorStartFrame", 2);
            Set("hyperArmorEndFrameExclusive", 100);
            Set("poiseDamageMultiplier", -1f);
            Set("knockbackImpulse", -2f);
            Validate();
            Assert.AreEqual(0f, step.PoiseDamageMultiplier);
            Assert.AreEqual(0f, step.KnockbackImpulse);
            Assert.IsFalse(step.IsHyperArmorFrame(1));
            Assert.IsTrue(step.IsHyperArmorFrame(2));
            Assert.IsTrue(step.IsHyperArmorFrame(step.TotalFrames - 1));
            Assert.IsFalse(step.IsHyperArmorFrame(step.TotalFrames));
            Set("hyperArmorEndFrameExclusive", -1);
            Validate();
            Assert.AreEqual(2, step.HyperArmorEndFrameExclusive);
            Assert.IsFalse(step.HasHyperArmor);
        }

        [TestCase(-1f, 0f)]
        [TestCase(2f, 1f)]
        public void WeaponReductionIsFraction(float value, float expected)
        {
            var weapon = Create<WeaponDataSO>();
            Assert.AreEqual(.85f, weapon.GuardDamageReduction);
            Set("guardDamageReduction", value);
            Validate();
            Assert.AreEqual(expected, weapon.GuardDamageReduction);
        }

        [Test]
        public void ActorClampsDependentFields()
        {
            var actor = Create<CombatActorConfigSO>();
            Assert.AreEqual(-25f, actor.MaxStaminaDebt);
            Assert.AreEqual(6, actor.HealApplyFrame);
            Set("maxStaminaDebt", 10f);
            Set("exhaustedRegenDelay", .1f);
            Set("healTotalFrames", 0);
            Set("parryWindowFrames", 0);
            Validate();
            Assert.AreEqual(0f, actor.MaxStaminaDebt);
            Assert.AreEqual(actor.StaminaRegenDelay, actor.ExhaustedRegenDelay);
            Assert.AreEqual(0, actor.HealApplyFrame);
            Assert.AreEqual(1, actor.ParryWindowFrames);
        }

        [Test]
        public void EnemySpacingFitsReach()
        {
            var enemy = Create<EnemyConfigSO>();
            Assert.IsFalse(enemy.HasValidId);
            Assert.AreEqual(120f, enemy.MaxHealth);
            Set("attackPatterns", null);
            Set("detectRange", 1f);
            Validate();
            Assert.IsEmpty(enemy.AttackPatterns);
            Assert.AreEqual(1f, enemy.AttackRange);
            Assert.AreEqual(1f, enemy.PreferredSpacing);
        }

        [Test]
        public void SlashFallsBackForMissingSprites()
        {
            var slash = Create<SlashVfxDataSO>();
            Assert.IsFalse(slash.HasValidId);
            Assert.IsEmpty(slash.Frames);
            Set("frames", new Sprite[1]);
            Set("fps", 0f);
            Set("tintHex", "");
            Set("fallbackArcDegrees", 500f);
            Validate();
            Assert.IsFalse(slash.HasSpriteFrames);
            Assert.AreEqual(12f, slash.Fps);
            Assert.AreEqual(PixelConstants.HexBoneWhiteHighlight, slash.TintHex);
            Assert.AreEqual(360f, slash.FallbackArcDegrees);
        }
    }
}
