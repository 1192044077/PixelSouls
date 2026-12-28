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

        private void Awaken(float dx)
        {
            _boss.ResetForSandbox(-1);
            _boss.ApplyDamage(new DamagePayload(241, 0, 0, 1, 0, false));
            _boss.StepFixed(Frame, -8, true);
            Assert.AreEqual("Cinder_Awaken", _boss.ActiveAttackStep.AnimationStateName);
            Assert.IsFalse(_boss.ActiveAttackStep.CanBeParried);
            _boss.StepFixed(33 * Frame, dx, true);
            _boss.StepFixed(.5f, dx, true);
            _boss.StepFixed(Frame, dx, true);
        }

        private sealed class Probe : PixelSoul.Gameplay.Combat.IHitboxScanner
        {
            public int Windows, Scans;
            public void BeginSwing() => Windows++;
            public int ScanAndApplyDamage(UnityEngine.Vector2 offset, UnityEngine.Vector2 size, int facing,
                in DamagePayload payload, System.Collections.Generic.List<DamageResult> results)
            {
                Scans++;
                return 0;
            }
        }

        [Test] public void AwakeningAndWaveEachShareOneWindowAcrossPhysicsTicks()
        {
            var probe = new Probe();
            _boss = new EnemyCombatBrain(UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(
                "Assets/_Project/Data/Enemies/Enemy_CinderKnight.asset"), probe);
            Awaken(-1);
            Assert.AreEqual(1, probe.Windows);
            Assert.Positive(probe.Scans);
            ReachSlam();
            int windows = probe.Windows;
            for (int i = 0; i < 135; i++) _boss.StepFixed(.02f, -3, true);
            Assert.AreEqual(windows+2, probe.Windows);
            Assert.Zero(_boss.WaveDistance);
        }

        [Test] public void HalfHealthDoesNotInterruptOrTriggerEarly()
        {
            _boss.ApplyDamage(new DamagePayload(240, 0, 0, 1, 0, false));
            ReachSlam();
            Next();
            Assert.IsFalse(_boss.IsAwakened);
            _boss.ApplyDamage(new DamagePayload(1, 0, 0, 1, 0, false));
            Assert.AreEqual("Cinder_Thrust", _boss.ActiveAttackStep.AnimationStateName);
            Next();
            Assert.IsTrue(_boss.IsAwakened);
            Assert.AreEqual("Cinder_Awaken", _boss.ActiveAttackStep.AnimationStateName);
            Next();
            Assert.AreEqual("Cinder_Sweep", _boss.ActiveAttackStep.AnimationStateName);
            _boss.ResetForSandbox(1);
            Assert.IsFalse(_boss.IsAwakened);
        }

        [TestCase(-1, "Cinder_Forward", 5)]
        [TestCase(1, "Cinder_Counter", 6)]
        public void RushChoosesSideOnceAfterTwoRecoveryFrames(int side, string action, int tell)
        {
            Awaken(-5);
            _boss.StepFixed(15*Frame, -side, true);
            Assert.AreEqual("Cinder_Rush", _boss.ActiveAttackStep.AnimationStateName);
            _boss.StepFixed(Frame, side, true);
            Assert.AreEqual(action, _boss.ActiveAttackStep.AnimationStateName);
            _boss.StepFixed((tell-1)*Frame, -side, true);
            Assert.AreEqual(side, _boss.FacingSign);
            Assert.AreEqual(tell, _boss.ActiveAttackStep.ActiveStartFrame);
        }

        [Test] public void MissedRushCannotReacquireLate()
        {
            Awaken(-5);
            _boss.StepFixed(16*Frame, -4, true);
            _boss.StepFixed(10*Frame, 1, true);
            Assert.AreEqual(Recover, _boss.CurrentStateId);
        }

        [Test] public void ThrustFlowsIntoAdvancingRiseWithoutAnotherBurst()
        {
            Awaken(-3);
            _boss.StepFixed(18*Frame, -3, true);
            Assert.AreEqual("Cinder_Thrust", _boss.ActiveAttackStep.AnimationStateName);
            _boss.StepFixed(Frame, -3, true);
            Assert.AreEqual("Cinder_Rise", _boss.ActiveAttackStep.AnimationStateName);
            Assert.AreEqual(5, _boss.ActiveAttackStep.ActiveStartFrame);
            _boss.StepFixed(2*Frame, -3, true);
            Assert.AreEqual(-4.8f, _boss.Motion.OverrideVelocityX);
            Next();
            ReachSlam();
            Next();
            Assert.AreEqual("Cinder_Thrust", _boss.ActiveAttackStep.AnimationStateName);
        }

        [TestCase(0)]
        [TestCase(18)]
        [TestCase(32)]
        public void CastReducesDamageAndIgnoresInterruptsOnlyWhileActive(int frame)
        {
            _boss.ResetForSandbox(-1);
            _boss.ApplyDamage(new DamagePayload(241,0,0,1,0,false));
            _boss.StepFixed(Frame,-3,true);
            if (frame > 0) _boss.StepFixed(frame*Frame,-3,true);
            _boss.ApplyDamage(new DamagePayload(100,200,10,1,.2f,false));
            _boss.OnParriedByDefender(.1f);
            Assert.AreEqual(229f,_boss.Health.CurrentHealth);
            Assert.AreEqual(145f,_boss.Poise.CurrentPoise);
            Assert.Zero(_boss.Motion.KnockbackVelocityX);
            Assert.IsFalse(_boss.Motion.IsFrozenByHitstop);
            Assert.AreEqual("Cinder_Awaken",_boss.ActiveAttackStep.AnimationStateName);
            _boss.StepFixed((33-frame)*Frame,-3,true);
            _boss.ApplyDamage(new DamagePayload(20,145,1,1,0,false));
            Assert.AreEqual(209f,_boss.Health.CurrentHealth);
            Assert.IsTrue(_boss.IsExecutable);
        }

        [TestCase(1f,0f)]
        [TestCase(-3f,0f)]
        [TestCase(-1f,1.6f)]
        public void LosingReachCancelsEitherLink(float dx, float dy)
        {
            _boss.StepFixed(14*Frame,dx,true,dy);
            Assert.AreEqual(Recover, _boss.CurrentStateId);
            Awaken(-1);
            Next();
            _boss.StepFixed(12*Frame,dx,true,dy);
            Assert.AreEqual(Recover, _boss.CurrentStateId);
            Assert.Zero(_boss.WaveDistance);
        }

        [Test] public void GroundWaveTravelsOnlyInAwakenedRecoveryAndClearsOnBreak()
        {
            Awaken(-1.5f);
            ReachSlam();
            _boss.StepFixed(15*Frame, -3, true);
            Assert.Zero(_boss.WaveDistance);
            _boss.StepFixed(Frame, -3, true);
            Assert.AreEqual(1.5f, _boss.WaveDistance);
            _boss.StepFixed(6*Frame, -3, true);
            Assert.AreEqual(4.5f, _boss.WaveDistance);
            _boss.ApplyDamage(new DamagePayload(1, 145, 0, 1, 0, false));
            Assert.IsTrue(_boss.IsExecutable);
            Assert.Zero(_boss.WaveDistance);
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
            _boss.StepFixed(14 * Frame, -1, true);
            Assert.AreEqual("Cinder_Return", _boss.ActiveAttackStep.AnimationStateName);
            _boss.StepFixed(12 * Frame, -1, true);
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
            _boss.ApplyDamage(new DamagePayload(10, 127, 0, 1, 0, false));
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
            Assert.AreEqual(480f, _boss.Health.CurrentHealth);
            Assert.AreEqual(145f, _boss.Poise.CurrentPoise);
            Assert.IsFalse(_boss.Motion.HasOverrideVelocity);
            _boss.StepFixed(Frame, -1f, true);
            Assert.AreEqual(8, _boss.ActiveAttackStep.ActiveStartFrame);
        }
    }
}
