using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Enemy;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;

namespace PixelSoul.Tests.EditMode
{
    public sealed class CinderKnightTests
    {
        private const float Frame = 1f / 12f;
        private EnemyCombatBrain _boss;

        [SetUp] public void Spawn()
        {
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(
                "Assets/_Project/Data/Enemies/Enemy_CinderKnight.asset");
            Assert.NotNull(cfg);
            Assert.IsTrue(cfg.IsBossFlatArenaOnly);
            _boss = new EnemyCombatBrain(cfg);
            _boss.StepFixed(Frame, -1.7f, true);
        }

        private void Next()
        {
            _boss.StepFixed(_boss.CurrentActionDurationSeconds, -1.7f, true);
            if (_boss.CurrentStateId == Recover)
            {
                _boss.StepFixed(.5f, -1.7f, true);
                _boss.StepFixed(Frame, -1.7f, true);
            }
            Assert.AreEqual(Attack, _boss.CurrentStateId);
        }

        private void ReachSlam()
        {
            Next();
            Next();
            Assert.AreEqual("Cinder_Slam", _boss.ActiveAttackStep.AnimationStateName);
        }

        [TestCase(5.7f, "Cinder_Rush", 10)]
        [TestCase(3.2f, "Cinder_Thrust", 14)]
        [TestCase(1.5f, "Cinder_Sweep", 8)]
        public void RangeSelectsOpening(float distance, string name, int startup)
        {
            _boss.ResetForSandbox(-1);
            _boss.StepFixed(Frame, distance, true);
            Assert.AreEqual(name, _boss.ActiveAttackStep.AnimationStateName);
            Assert.AreEqual(startup, _boss.ActiveAttackStep.ActiveStartFrame);
        }

        [TestCase(5f, 5, 10)]
        [TestCase(3f, 11, 14)]
        public void AdvancePrecedesImpactAndStopsAtCrossUp(float distance, int travel, int hit)
        {
            _boss.ResetForSandbox(-1);
            int impacts = 0;
            _boss.OnSlashVfxTriggered += (_, _) => impacts++;
            _boss.StepFixed(Frame, distance, true);
            _boss.StepFixed(travel * Frame, distance, true);
            Assert.Positive(_boss.Motion.OverrideVelocityX);
            Assert.Zero(impacts);
            _boss.StepFixed((hit-travel)*Frame, -1, true);
            Assert.AreEqual(1, impacts);
            Assert.AreEqual(1, _boss.FacingSign);
            Assert.Zero(_boss.Motion.OverrideVelocityX);
        }

        [Test] public void MissedRushClosesOnFootBeforeThrusting()
        {
            _boss.ResetForSandbox(-1);
            _boss.StepFixed(Frame, -5f, true);
            _boss.StepFixed(26 * Frame, -5f, true);
            _boss.StepFixed(.6f, -5f, true);
            _boss.StepFixed(Frame, -5f, true);
            Assert.AreEqual(Chase, _boss.CurrentStateId);
            Assert.Less(_boss.Motion.DesiredMoveVelocityX, 0f);
            _boss.StepFixed(Frame, -3.6f, true);
            Assert.AreEqual("Cinder_Thrust", _boss.ActiveAttackStep.AnimationStateName);
        }

        [Test] public void AllThreeCutsLockFacingThenChangeOpening()
        {
            int impacts = 0;
            _boss.OnSlashVfxTriggered += (_, _) => impacts++;
            _boss.StepFixed(14 * Frame, 1, true);
            Assert.AreEqual("Cinder_Return", _boss.ActiveAttackStep.AnimationStateName);
            _boss.StepFixed(12 * Frame, 1, true);
            Assert.AreEqual("Cinder_Slam", _boss.ActiveAttackStep.AnimationStateName);
            Assert.AreEqual(-1, _boss.FacingSign);
            Next();
            Assert.AreEqual(3, impacts);
            Assert.AreEqual("Cinder_Thrust", _boss.ActiveAttackStep.AnimationStateName);
        }

        [Test] public void DeadTargetCancelsReturnCut()
        {
            _boss.StepFixed(14 * Frame, -1f, false);
            Assert.AreEqual(Recover, _boss.CurrentStateId);
        }

        [Test] public void SlamSignalsOnceAndLeavesFullHealWindow()
        {
            ReachSlam();
            int impacts = 0;
            _boss.OnSlashVfxTriggered += (_, _) => impacts++;
            Assert.IsFalse(_boss.ActiveAttackStep.CanBeParried);
            _boss.StepFixed(Frame * 11, 1f, true);
            Assert.Zero(impacts);
            _boss.StepFixed(Frame * 4, 1f, true);
            Assert.AreEqual(1, impacts);
            Assert.IsFalse(_boss.Motion.HasOverrideVelocity);
            _boss.StepFixed(Frame * 15, 1f, true);
            Assert.AreEqual(Attack, _boss.CurrentStateId);
            Assert.IsFalse(_boss.ActiveAttackStep.IsActiveFrame(_boss.CurrentStateFrame));
            Assert.AreEqual(-1, _boss.FacingSign);
            _boss.StepFixed(Frame * 3, 1f, true);
            Assert.AreEqual(Recover, _boss.CurrentStateId);
        }

        [Test] public void SlamResistsFlinchButNotPoiseBreak()
        {
            ReachSlam();
            _boss.StepFixed(9 * Frame, -1, true);
            _boss.ApplyDamage(new DamagePayload(10, 18, 0, 1, 0, false));
            Assert.AreEqual(Attack, _boss.CurrentStateId);
            _boss.ApplyDamage(new DamagePayload(10, 82, 0, 1, 0, false));
            Assert.IsTrue(_boss.IsExecutable);
            Assert.IsNull(_boss.ActiveAttackStep);
        }

        [Test] public void ParryStopsStrideBeforeSecondAttack()
        {
            Assert.IsTrue(_boss.ActiveAttackStep.CanBeParried);
            _boss.OnParriedByDefender(0);
            Assert.IsTrue(_boss.IsExecutable);
            Assert.IsTrue(_boss.TryBeginExecution(1, 1f));
            Assert.IsNull(_boss.ActiveAttackStep);
        }

        [Test] public void DefeatAndResetClearActiveHitAndRestoreOpeningAttack()
        {
            ReachSlam();
            _boss.StepFixed(12 * Frame, -1f, true);
            _boss.ApplyDamage(new DamagePayload(1000, 100, 0, 1, .08f, false));
            Assert.AreEqual(Dead, _boss.CurrentStateId);
            Assert.IsNull(_boss.ActiveAttackStep);
            _boss.ResetForSandbox(-1);
            Assert.AreEqual(420f, _boss.Health.CurrentHealth);
            Assert.AreEqual(100f, _boss.Poise.CurrentPoise);
            Assert.IsFalse(_boss.Motion.HasOverrideVelocity);
            _boss.StepFixed(Frame, -1f, true);
            Assert.AreEqual(8, _boss.ActiveAttackStep.ActiveStartFrame);
        }
    }
}
