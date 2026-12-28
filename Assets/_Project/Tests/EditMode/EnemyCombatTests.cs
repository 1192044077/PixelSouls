using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using UnityEngine;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class EnemyCombatTests : IHitboxScanner
    {
        private const float Frame = 1f / 12f;
        private EnemyCombatBrain _enemy;
        private int _swings, _scans;
        private DamagePayload _payload;
        private DamageResult _result;
        private IDamageable _target;

        private static EnemyCombatBrain DungeonEnemy(string role, IHitboxScanner scanner = null)
        {
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<PixelSoul.Data.Combat.EnemyConfigSO>(
                "Assets/_Project/Data/Enemies/Enemy_" + role + ".asset");
            Assert.NotNull(cfg);
            return new EnemyCombatBrain(cfg, scanner);
        }

        [Test] public void DuelistControllerContainsEveryCombatPose()
        {
            var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                "Assets/_Project/Art/Models/Enemies/AshDuelist.controller");
            var poses = new HashSet<string>();
            foreach (var child in controller.layers[0].stateMachine.states)
                if (child.state.motion) poses.Add(child.state.name);
            CollectionAssert.IsSubsetOf(new[] { "Idle", "Run", "Attack_Light_01", "Attack_Light_02",
                "Stagger", "Dead", "Executed", "GetUp", "Stagger_Break" }, poses);
        }

        [Test] public void DuelistCommitsTwoSwingsAndLeavesRecoveryWindow()
        {
            var enemy = DungeonEnemy("AshDuelist", this);
            enemy.StepFixed(Frame, -2.3f, true);
            enemy.StepFixed(5 * Frame, -2.3f, true);
            Assert.Zero(_swings);
            Assert.IsFalse(enemy.Motion.HasOverrideVelocity);
            enemy.StepFixed(Frame, -2.3f, true);
            Assert.AreEqual(-6f, enemy.Motion.OverrideVelocityX);
            Assert.AreEqual(13f, _payload.HealthDamage, .001f);
            enemy.StepFixed(5 * Frame, 1f, true);
            Assert.AreEqual(1, _swings);
            Assert.AreEqual("Attack_Light_02", enemy.ActiveAttackStep.AnimationStateName);
            enemy.StepFixed(4 * Frame, 1f, true);
            Assert.AreEqual(2, _swings);
            Assert.AreEqual(-1, enemy.FacingSign);
            Assert.Zero(enemy.Motion.OverrideVelocityX);
            Assert.AreEqual(17f, _payload.HealthDamage, .001f);
            enemy.StepFixed(9 * Frame, 1f, true);
            Assert.AreEqual(Attack, enemy.CurrentStateId);
            Assert.IsFalse(enemy.Motion.HasOverrideVelocity);
            enemy.StepFixed(Frame, 1f, true);
            Assert.AreEqual(Recover, enemy.CurrentStateId);
            Assert.Greater(enemy.AttackCooldownRemaining, 0f);
        }

        [TestCase(false, 0f)]
        [TestCase(true, 5f)]
        public void DuelistDropsFollowUpWhenTargetDiesOrChangesFloor(bool alive, float dy)
        {
            var enemy = DungeonEnemy("AshDuelist", this);
            enemy.StepFixed(Frame, 1f, true);
            enemy.StepFixed(11 * Frame, 1f, alive, dy);
            Assert.AreEqual(Recover, enemy.CurrentStateId);
            Assert.AreEqual(1, _swings);
        }

        [Test] public void DuelistFlinchClearsLungeAndRestartsFromOpener()
        {
            var enemy = DungeonEnemy("AshDuelist", this);
            enemy.StepFixed(Frame, 2f, true);
            enemy.StepFixed(6 * Frame, 2f, true);
            enemy.ApplyDamage(new DamagePayload(3, 5, 0, -1, 0, false));
            Assert.AreEqual(Stagger, enemy.CurrentStateId);
            Assert.IsFalse(enemy.Motion.HasOverrideVelocity);
            enemy.StepFixed(1f, 1f, true);
            enemy.StepFixed(Frame, 1f, true);
            Assert.AreEqual("Attack_Light_01", enemy.ActiveAttackStep.AnimationStateName);
            Assert.AreEqual(1, _swings);
        }

        [Test] public void DuelistParryIntoExecutionCancelsSecondSwing()
        {
            var enemy = DungeonEnemy("AshDuelist", this);
            enemy.StepFixed(Frame, 1f, true);
            enemy.StepFixed(6 * Frame, 1f, true);
            enemy.OnParriedByDefender(0);
            Assert.IsTrue(enemy.TryBeginExecution(-1, 1f));
            enemy.ApplyExecutionDamage(new DamagePayload(20, 10, 0, -1, 0, false));
            enemy.StepFixed(2f, 1f, true);
            Assert.AreEqual(GetUp, enemy.CurrentStateId);
            enemy.StepFixed(2.3f, 1f, true);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            Assert.AreEqual(1, _swings);
        }

        [Test] public void GuardUsesOneTelegraphedSlash()
        {
            var guard = DungeonEnemy("HollowGuard");
            guard.StepFixed(Frame, 1.2f, true);
            Assert.AreEqual(Attack, guard.CurrentStateId);
            Assert.AreEqual(8, guard.ActiveAttackStep.ActiveStartFrame);
            Assert.AreEqual(10, guard.ActiveAttackStep.ActiveEndFrameExclusive);
            Assert.AreEqual(19 * Frame, guard.CurrentActionDurationSeconds, .0001f);
        }

        [Test] public void ArcherDrawsLocksAndReleasesOnceDespiteLateRollThrough()
        {
            var archer = DungeonEnemy("KeepArcher");
            var actions = new List<string>();
            var shots = new List<EnemyProjectileSpawnRequest>();
            archer.OnActionStarted += (s, _) => actions.Add(s);
            archer.OnProjectileSpawnRequested += shots.Add;
            archer.StepFixed(Frame, -5f, true);
            Assert.AreEqual(11 * Frame, archer.CurrentActionDurationSeconds, .0001f);
            archer.StepFixed(11 * Frame, -4f, true, 1.375f);
            Assert.AreEqual(6 * Frame, archer.CurrentActionDurationSeconds, .0001f);
            archer.StepFixed(5 * Frame, 1f, true);
            Assert.IsEmpty(shots);
            archer.StepFixed(Frame, 1f, true);
            CollectionAssert.AreEqual(new[] {"Bow_Draw", "Bow_Aim", "Bow_Release"}, actions);
            Assert.AreEqual(9 * Frame, archer.CurrentActionDurationSeconds, .0001f);
            archer.StepFixed(9 * Frame, 1f, true);
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(-1, shots[0].FacingSign);
            Assert.AreEqual(-4f, shots[0].TargetDeltaX);
            Assert.AreEqual(1.375f, shots[0].TargetDeltaY);
            Assert.AreEqual(Recover, archer.CurrentStateId);
        }

        [TestCase(0)]
        [TestCase(11)]
        [TestCase(16)]
        public void ArcherInterruptedBeforeReleaseDoesNotShoot(int frames)
        {
            var archer = DungeonEnemy("KeepArcher");
            int shots = 0;
            archer.OnProjectileSpawnRequested += _ => shots++;
            archer.StepFixed(Frame, 4f, true);
            if (frames > 0) archer.StepFixed(frames * Frame, 4f, true);
            archer.ApplyDamage(new DamagePayload(5, 50, 0, 1, 0, false));
            archer.StepFixed(18 * Frame, 4f, true);
            Assert.AreEqual(0, shots);
            Assert.IsTrue(archer.IsExecutable);
        }

        [Test] public void ArcherFlinchCancelsDrawWithoutOpeningExecution()
        {
            var archer = DungeonEnemy("KeepArcher");
            int shots = 0;
            archer.OnProjectileSpawnRequested += _ => shots++;
            archer.StepFixed(Frame, 4f, true);
            archer.StepFixed(11 * Frame, 4f, true);
            archer.ApplyDamage(new DamagePayload(22, 23.1f, 0, 1, 0, false));
            archer.StepFixed(6 * Frame, 4f, true);
            Assert.AreEqual(0, shots);
            Assert.IsFalse(archer.IsExecutable);
        }

        [Test] public void ArcherHonoursStealthAndDoesNotShootAcrossFloors()
        {
            var archer = DungeonEnemy("KeepArcher");
            archer.ResetForSandbox(1);
            archer.StepFixed(Frame, -2f, true, 0f, 0f, true);
            Assert.AreEqual(Idle, archer.CurrentStateId);
            archer.StepFixed(Frame, -2f, true, 5f);
            Assert.AreEqual(Idle, archer.CurrentStateId);
            archer.StepFixed(Frame, -2f, true);
            Assert.AreEqual(Throw, archer.CurrentStateId);
            archer.StepFixed(Frame, -2f, true, 5f);
            Assert.AreEqual(Idle, archer.CurrentStateId);
        }

        [Test] public void ArcherCrossedFramesAndCooldownRetreatAreBounded()
        {
            var archer = DungeonEnemy("KeepArcher");
            int shots = 0;
            archer.OnProjectileSpawnRequested += _ => shots++;
            archer.StepFixed(Frame, -2f, true);
            archer.StepFixed(27 * Frame, -2f, true);
            Assert.AreEqual(1, shots);
            archer.StepFixed(.5f, -2f, true);
            archer.StepFixed(Frame, -2f, true);
            Assert.AreEqual(Backstep, archer.CurrentStateId);
            Assert.Greater(archer.Motion.DesiredMoveVelocityX, 0f);
            archer.StepFixed(Frame, -2f, true, 0f, -1.5f);
            Assert.AreEqual(Idle, archer.CurrentStateId);
            Assert.AreEqual(0f, archer.Motion.DesiredMoveVelocityX);
        }

        [SetUp] public void Setup()
        {
            _enemy = new EnemyCombatBrain(null, this);
            _swings = _scans = 0;
            _result = default;
            _target = null;
        }

        public void BeginSwing() => _swings++;
        public int ScanAndApplyDamage(Vector2 offset, Vector2 size, int facing, in DamagePayload payload,
            List<DamageResult> results)
        {
            _scans++;
            _payload = payload;
            results.Add(_target?.ApplyDamage(in payload) ?? _result);
            return 1;
        }

        private void Tick(int frames = 1, float dx = 1f, bool alive = true)
            => _enemy.StepFixed(frames * Frame, dx, alive);

        private DamageResult Hit(float hp, float poise = 0, float stop = 0)
            => _enemy.ApplyDamage(new DamagePayload(hp, poise, 2, -1, stop, true));

        [Test] public void DetectionRequiresLiveTargetAndTracksFacing()
        {
            Tick(alive: false);
            Tick(dx: 7.51f);
            Assert.AreEqual(Idle, _enemy.CurrentStateId);
            Tick(dx: -7.5f);
            Assert.AreEqual(Chase, _enemy.CurrentStateId);
            Assert.AreEqual(-1, _enemy.FacingSign);
            Assert.AreEqual(-2.4f, _enemy.Motion.DesiredMoveVelocityX);
            Tick(alive: false);
            Assert.AreEqual(Idle, _enemy.CurrentStateId);
            Assert.AreEqual(0, _enemy.Motion.DesiredMoveVelocityX);
        }

        [Test] public void CyclesFastAndSlowIncludingCrossedFrames()
        {
            var durations = new List<float>();
            _enemy.OnActionStarted += (_, _) =>
            {
                if (_enemy.CurrentStateId == Attack) durations.Add(_enemy.CurrentActionDurationSeconds);
            };
            Tick(dx: -1.65f);
            Tick(4);
            Assert.AreEqual(0, _scans);
            Tick();
            Assert.AreEqual(-2.6f, _enemy.Motion.OverrideVelocityX);
            Assert.AreSame(_enemy, _payload.Source);
            Assert.AreEqual(-1, _payload.AttackDirection);
            Assert.AreEqual(18, _payload.HealthDamage);
            Assert.AreEqual(20, _payload.PoiseDamage);
            Assert.IsTrue(_payload.CanBeParried);
            Tick(2);
            Assert.AreEqual(2, _scans);
            Assert.IsFalse(_enemy.Motion.HasOverrideVelocity);
            Tick(6);
            Assert.AreEqual(Recover, _enemy.CurrentStateId);
            Assert.AreEqual(0, _enemy.CurrentActionDurationSeconds);
            Tick(5);
            Assert.AreEqual(Recover, _enemy.CurrentStateId);
            Tick(); Tick();
            Tick(8);
            Assert.AreEqual(2, _scans);
            Tick(4);
            Assert.AreEqual(5, _scans);
            Assert.AreEqual(34, _payload.HealthDamage);
            Assert.AreEqual(38, _payload.PoiseDamage);
            Assert.AreEqual(2, _swings);
            Tick(8); Tick(6); Tick();
            CollectionAssert.AreEqual(new[] { 13f / 12, 20f / 12, 13f / 12 }, durations);
        }

        [Test] public void CooldownRespectsPreferredSpacing()
        {
            _enemy = new EnemyCombatBrain(null, this, attackCooldown: 1f);
            Tick(); Tick(13); Tick(6); Tick(dx: 1.35f);
            Assert.AreEqual(Chase, _enemy.CurrentStateId);
            Assert.AreEqual(0, _enemy.Motion.DesiredMoveVelocityX);
            Tick(dx: 1.5f);
            Assert.AreEqual(2.4f, _enemy.Motion.DesiredMoveVelocityX);
            Tick(5);
            Assert.AreEqual(Attack, _enemy.CurrentStateId);
        }

        [Test] public void ContactFreezesOnlyOncePerSwing()
        {
            int stops = 0, arcs = 0;
            _enemy.OnHitstopStarted += _ => stops++;
            _enemy.OnSlashVfxTriggered += (_, _) => arcs++;
            _result = DamageResult.Guarded(2, 3, .06f);
            Tick(); Tick(9);
            Assert.AreEqual(5, _enemy.CurrentStateFrame);
            Assert.AreEqual(0, _enemy.StepFixed(.06f, 1, true));
            Tick();
            Assert.AreEqual(6, _enemy.CurrentStateFrame);
            Assert.AreEqual(1, stops);
            Assert.AreEqual(1, arcs);
        }

        [TestCase(true), TestCase(false)]
        public void ParryInterruptsOnceAndAmplifiesOnlyDuringStagger(bool live)
        {
            var flags = new List<bool>();
            int stops = 0;
            _enemy.OnParriedStaggerChanged += flags.Add;
            _enemy.OnHitstopStarted += _ => stops++;
            if (live)
            {
                var player = new PlayerCombatBrain(null, null);
                player.ResetForSandbox(-1);
                player.CaptureInput(new PlayerInputSnapshot(default, true, false, false, false,
                    false, false, false, false, false), 0);
                player.StepFixed(Frame);
                _target = player;
            }
            else _result = DamageResult.Parried(.12f);
            Tick(); Tick(5);
            Assert.AreEqual(1, stops);
            Assert.AreEqual(StaggerReason.Parried, _enemy.CurrentStaggerReason);
            Assert.IsFalse(_enemy.Motion.HasOverrideVelocity);
            Assert.AreEqual(0, _enemy.StepFixed(.12f, 1, true));
            Assert.AreEqual(30, Hit(20, 35).AppliedHealthDamage);
            Tick(28);
            Assert.IsTrue(_enemy.IsParriedStagger);
            Tick();
            Assert.AreEqual(20, Hit(20).AppliedHealthDamage);
            CollectionAssert.AreEqual(new[] { true, false }, flags);
        }

        [TestCase(18, 2)]
        [TestCase(23, 3)]
        [TestCase(32, 3)]
        public void FlinchEndsOnFrameAndDoesNotChain(int poise, int frames)
        {
            Assert.IsTrue(Hit(5, poise).TriggeredStagger);
            Assert.AreEqual(StaggerReason.Flinch, _enemy.CurrentStaggerReason);
            Tick(frames - 1);
            Assert.AreEqual(Stagger, _enemy.CurrentStateId);
            Tick();
            Assert.AreEqual(Idle, _enemy.CurrentStateId);
            Assert.IsFalse(Hit(5, 1).TriggeredStagger);
        }

        [Test] public void RepeatedBreakDoesNotExtendExecutionWindow()
        {
            Assert.IsTrue(Hit(1,42).TriggeredStagger);
            Tick(24);
            Assert.IsFalse(Hit(1,42).TriggeredStagger);
            Assert.IsTrue(_enemy.IsExecutable);
            Tick(3);
            Assert.AreEqual(Idle, _enemy.CurrentStateId);
            Assert.IsFalse(_enemy.IsExecutable);
        }

        [Test] public void PoiseBreakAndDeathReset()
        {
            var actions = new List<string>();
            _enemy.OnActionStarted += (name, _) => actions.Add(name);
            Tick(); Tick(5);
            Assert.IsTrue(Hit(10, 42, .1f).TriggeredStagger);
            Assert.AreEqual(StaggerReason.PoiseBreak, _enemy.CurrentStaggerReason);
            Assert.IsTrue(_enemy.IsPoiseBroken);
            Assert.IsTrue(_enemy.IsExecutable);
            CollectionAssert.Contains(actions, "Stagger_Break");
            Assert.AreEqual(0, _enemy.StepFixed(.1f, 1, true));
            Tick(26);
            Assert.AreEqual(Stagger, _enemy.CurrentStateId);
            Assert.AreEqual(12.5f, Hit(10).AppliedHealthDamage, .001f);
            Tick();
            Assert.AreEqual(Idle, _enemy.CurrentStateId);
            Assert.IsFalse(_enemy.IsExecutable);
            Assert.IsTrue(Hit(100).TriggeredDeath);
            Tick();
            Assert.AreEqual(Dead, _enemy.CurrentStateId);
            Assert.IsFalse(_enemy.CanReceiveDamage);
            Assert.AreEqual(0, _enemy.Motion.CurrentVelocityX);
            Assert.AreEqual(DamageOutcome.None, Hit(1).Outcome);
            _enemy.ResetForSandbox(-1);
            Assert.AreEqual(120, _enemy.Health.CurrentHealth);
            Assert.AreEqual(42, _enemy.Poise.CurrentPoise);
            Assert.AreEqual(-1, _enemy.FacingSign);
            Tick();
            Assert.AreEqual("Enemy_Slash_Fast", _enemy.ActiveAttackStep.AnimationStateName);
        }

        [Test] public void StealthBackstabOnlyTriggersOnceFromBehindUnalerted()
        {
            // Enemy idle facing right (+1): crouching attack from behind (+1) triggers 1.75x damage & 1.6x poise.
            _enemy.ResetForSandbox(1);
            var backstab = _enemy.ApplyDamage(new DamagePayload(20f, 18f, 2f, 1, .045f, true, null, DamageSpecial.StealthAttempt));
            Assert.IsTrue(backstab.TriggeredBackstab);
            Assert.AreEqual(35f, backstab.AppliedHealthDamage, .001f);
            Assert.AreEqual(28.8f, backstab.AppliedPoiseDamage, .001f);
            Assert.AreEqual(.12f, backstab.HitstopDuration, .001f);
            Assert.AreNotEqual(Idle, _enemy.CurrentStateId);

            // Second stealth attempt on same enemy cannot backstab (no longer Idle).
            var second = _enemy.ApplyDamage(new DamagePayload(20f, 5f, 2f, 1, .045f, true, null, DamageSpecial.StealthAttempt));
            Assert.IsFalse(second.TriggeredBackstab);
            Assert.AreEqual(20f, second.AppliedHealthDamage, .001f);

            // Frontal stealth attempt on Idle enemy is normal hit.
            _enemy.ResetForSandbox(1);
            var front = _enemy.ApplyDamage(new DamagePayload(20f, 10f, 2f, -1, .045f, true, null, DamageSpecial.StealthAttempt));
            Assert.IsFalse(front.TriggeredBackstab);
            Assert.AreEqual(20f, front.AppliedHealthDamage, .001f);

            // Standing (non-stealth) hit from behind is normal hit.
            _enemy.ResetForSandbox(1);
            var standing = _enemy.ApplyDamage(new DamagePayload(20f, 10f, 2f, 1, .045f, true));
            Assert.IsFalse(standing.TriggeredBackstab);
            Assert.AreEqual(20f, standing.AppliedHealthDamage, .001f);

            // Alerted enemy hit from behind with StealthAttempt is normal hit.
            _enemy.ResetForSandbox(1);
            Tick(dx: 5f);
            Assert.AreEqual(Chase, _enemy.CurrentStateId);
            var alerted = _enemy.ApplyDamage(new DamagePayload(20f, 10f, 2f, 1, .045f, true, null, DamageSpecial.StealthAttempt));
            Assert.IsFalse(alerted.TriggeredBackstab);
            Assert.AreEqual(20f, alerted.AppliedHealthDamage, .001f);
        }
    }
}
