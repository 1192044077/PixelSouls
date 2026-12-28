using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;

namespace PixelSoul.Tests.EditMode
{
    public sealed class IronWardenTests
    {
        private const float Frame = 1f / 12f;
        private EnemyCombatBrain _warden;
        private static DamagePayload Hit(int sign, float hp = 22f, float poise = 18f)
            => new DamagePayload(hp, poise, 2f, sign, 0f, true);

        [SetUp]
        public void Initialize()
        {
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(
                "Assets/_Project/Data/Enemies/Enemy_IronWarden.asset");
            Assert.NotNull(cfg);
            _warden = new EnemyCombatBrain(cfg);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void FrontalBlockPreservesPoiseDamageAndAllowsRearHits(int sign)
        {
            _warden.StepFixed(Frame, 3 * sign, true);
            Assert.AreEqual(ShieldAdvance, _warden.CurrentStateId);
            Assert.AreEqual(sign * 1.45f, _warden.Motion.DesiredMoveVelocityX);
            var block = _warden.ApplyDamage(Hit(-sign));
            Assert.AreEqual(DamageOutcome.Guarded, block.Outcome);
            Assert.AreEqual(3.3f, block.AppliedHealthDamage, .001f);
            Assert.AreEqual(11.7f, block.AppliedPoiseDamage, .001f);
            Assert.Zero(block.StaminaDrain);
            Assert.AreEqual(78.3f, _warden.Poise.CurrentPoise, .001f);
            _warden.StepFixed(Frame, -sign, true);
            Assert.Zero(_warden.Motion.DesiredMoveVelocityX);
            _warden.StepFixed(5 * Frame, -sign, true);
            Assert.AreEqual(sign, _warden.FacingSign);
            var rear = _warden.ApplyDamage(Hit(sign));
            Assert.AreEqual(22f, rear.AppliedHealthDamage);
            Assert.AreEqual(Stagger, _warden.CurrentStateId);
            Assert.IsFalse(_warden.IsShieldRaised);
        }

        [Test] public void PivotWaitsSevenFramesAndResetsOnRestart()
        {
            _warden.StepFixed(Frame, 1, true);
            _warden.StepFixed(6 * Frame, -1, true);
            Assert.AreEqual(1, _warden.FacingSign);
            _warden.ResetForSandbox();
            _warden.StepFixed(Frame, 1, true);
            _warden.StepFixed(Frame, -1, true);
            Assert.AreEqual(1, _warden.FacingSign);
            _warden.StepFixed(6 * Frame, -1, true);
            Assert.AreEqual(-1, _warden.FacingSign);
            Assert.AreEqual(ShieldGuard, _warden.CurrentStateId);
        }

        [Test] public void GuardBreakAllowsExecutionAndRecovery()
        {
            _warden.StepFixed(Frame, 1, true);
            for (int i = 0; i < 2; i++)
                Assert.AreEqual(DamageOutcome.Guarded, _warden.ApplyDamage(Hit(-1, 22f, 49f)).Outcome);
            var result = _warden.ApplyDamage(Hit(-1, 22f, 49f));
            Assert.IsTrue(result.TriggeredGuardBreak);
            Assert.IsTrue(result.TriggeredStagger);
            Assert.AreEqual(StaggerReason.GuardBreak, _warden.CurrentStaggerReason);
            Assert.IsTrue(_warden.TryBeginExecution(-1, 1));
            _warden.ApplyExecutionDamage(Hit(-1));
            Assert.IsFalse(_warden.CanReceiveDamage);
            _warden.StepFixed(2, 1, true);
            Assert.AreEqual(GetUp, _warden.CurrentStateId);
            _warden.StepFixed(2.3f, 1, true);
            Assert.AreEqual(Idle, _warden.CurrentStateId);
            Assert.IsTrue(_warden.CanReceiveDamage);
        }

        [Test] public void SwordWindupIsUnprotected()
        {
            _warden.StepFixed(Frame, 1.5f, true);
            _warden.StepFixed(8 * Frame, 1.5f, true);
            Assert.AreEqual("Attack_Light_01", _warden.ActiveAttackStep.AnimationStateName);
            Assert.IsTrue(_warden.ActiveAttackStep.CanBeParried);
            Assert.AreEqual(22f, _warden.ApplyDamage(Hit(-1)).AppliedHealthDamage);
            Assert.AreEqual(Stagger, _warden.CurrentStateId);
        }

        [Test] public void BashHasTelegraphAndDoesNotChainOrSpawnSwordArc()
        {
            int arcs = 0;
            _warden.OnSlashVfxTriggered += (_, _) => arcs++;
            _warden.StepFixed(Frame, 1, true);
            _warden.StepFixed(7 * Frame, 1, true);
            Assert.AreEqual(ShieldGuard, _warden.CurrentStateId);
            _warden.StepFixed(Frame, 1, true);
            Assert.AreEqual("Shield_Bash", _warden.ActiveAttackStep.AnimationStateName);
            Assert.IsFalse(_warden.ActiveAttackStep.CanBeParried);
            _warden.StepFixed(6 * Frame, 1, true);
            Assert.IsFalse(_warden.Motion.HasOverrideVelocity);
            _warden.StepFixed(Frame, 1, true);
            Assert.AreEqual(2.4f, _warden.Motion.OverrideVelocityX);
            _warden.StepFixed(10 * Frame, 1, true);
            Assert.Zero(arcs);
            Assert.AreEqual(Recover, _warden.CurrentStateId);
            _warden.StepFixed(.5f, 1, true);
            _warden.StepFixed(Frame, 1, true);
            _warden.StepFixed(8 * Frame, 1, true);
            Assert.AreEqual("Attack_Light_01", _warden.ActiveAttackStep.AnimationStateName);
        }

        [Test] public void LethalChipTakesPriorityOverGuardBreak()
        {
            _warden.StepFixed(Frame, 1, true);
            var result = _warden.ApplyDamage(Hit(-1, 2000, 100));
            Assert.IsTrue(result.TriggeredDeath);
            Assert.IsFalse(_warden.IsExecutable);
            Assert.AreEqual(Dead, _warden.CurrentStateId);
        }

        [Test] public void ChangingFloorsEndsBlockAndRetreatsToPost()
        {
            _warden.StepFixed(Frame, 3, true);
            _warden.StepFixed(.7f, 3, true, -5f, -1f);
            Assert.AreEqual(Retreat, _warden.CurrentStateId);
            Assert.IsFalse(_warden.IsShieldRaised);
            Assert.Less(_warden.Motion.DesiredMoveVelocityX, 0f);
        }
    }
}
