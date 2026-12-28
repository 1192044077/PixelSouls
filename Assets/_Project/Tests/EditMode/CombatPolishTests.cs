using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Gameplay.Input;
using UnityEngine;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class CombatPolishTests
    {
        private const float Frame = 1f / 12f;

        [TestCase("StraightSword/SnS_Execute", "Execute", 69)]
        [TestCase("Greatsword/GS_Execute", "Execute", 44)]
        [TestCase("StraightSword/SnS_GetUp", "GetUp", 57)]
        [TestCase("Greatsword/GS_GetUp", "GetUp", 57)]
        public void ExecutionClips_KeepCalibratedSourceIntervals(string path, string state, int intervals)
        {
            const string root = "Assets/_Project/Art/Models/Player/Animations/";
            var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AnimationClip>(root + path + ".fbx");
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.name, Is.EqualTo(state));
            Assert.That(clip.humanMotion && !clip.isLooping, Is.True);
            Assert.That(clip.length * clip.frameRate, Is.EqualTo(intervals).Within(.05f));
        }

        private static void Press(PlayerCombatBrain brain, RawCombatInputState raw, float dt = .02f)
        {
            brain.CaptureInput(new SoulslikeInputResolver().Resolve(raw), brain.InputClockTime + dt);
            brain.StepFixed(dt);
        }

        private sealed class HitSpy : IHitboxScanner
        {
            public int Swings, Scans;
            public void BeginSwing() => Swings++;
            public int ScanAndApplyDamage(Vector2 offset, Vector2 size, int facing, in DamagePayload payload,
                List<DamageResult> results)
            {
                Scans++;
                results.Add(DamageResult.Hit(payload.HealthDamage, payload.PoiseDamage, payload.HitstopDuration, false));
                return 1;
            }
        }

        [Test]
        public void AirLightAttackSlashesOncePerJumpThenFallsAndResetsOnGround()
        {
            var spy = new HitSpy();
            var sword = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 20f, 15f, 0f, 0f, null, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(sword), spy);
            var actions = new List<string>();
            brain.OnActionStarted += (name, _) => actions.Add(name);

            brain.UpdateGroundState(false, false, 2f, 2f);
            Press(brain, new RawCombatInputState(mouseLeftPressed: true));
            Assert.AreEqual(CombatStateId.AirAttack, brain.CurrentStateId);
            Assert.IsTrue(brain.HasUsedAirAttackThisJump);
            CollectionAssert.Contains(actions, "AirAttack");

            // Complete the single aerial slash (7 frames + 0.05s hitstop).
            brain.StepFixed(2 * Frame);
            brain.StepFixed(.05f);
            brain.StepFixed(6 * Frame);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.AreEqual(1, spy.Swings);
            Assert.GreaterOrEqual(spy.Scans, 1);

            // Second light attack midair must be blocked until landing.
            Press(brain, new RawCombatInputState(mouseLeftPressed: true));
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);

            // Heavy attack midair still triggers PlungeAttack.
            Press(brain, new RawCombatInputState(mouseLeftPressed: true, shiftHeld: true));
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);

            // Landing resets the air-attack flag.
            brain.UpdateGroundState(true, false, 0f, 0f);
            Assert.IsFalse(brain.HasUsedAirAttackThisJump);
        }

        [Test]
        public void SwapWeaponPlaysSheathMidpointSwapAndDraw()
        {
            var primary = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 20f, 15f, 6f, .5f, null, null);
            var secondary = new WeaponSpec("gs", "GS", WeaponArchetype.Greatsword, 40f, 35f, 16f, .7f, null, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(primary, secondary));
            var actions = new List<string>();
            brain.OnActionStarted += (name, _) => actions.Add(name);

            Press(brain, new RawCombatInputState(qPressed: true));
            Assert.AreEqual(CombatStateId.SwapWeapon, brain.CurrentStateId);
            Assert.AreEqual(WeaponSlot.Primary, brain.Equipment.ActiveSlot);
            CollectionAssert.Contains(actions, "Sheath");

            brain.StepFixed(3 * Frame);
            Assert.AreEqual(WeaponSlot.Secondary, brain.Equipment.ActiveSlot);
            CollectionAssert.Contains(actions, "Draw");

            brain.StepFixed(3 * Frame);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
        }

        [Test]
        public void CrouchSlowsMovementAndShrinksUnalertedEnemyDetection()
        {
            var brain = new PlayerCombatBrain(null, null);
            var actions = new List<string>();
            brain.OnActionStarted += (name, _) => actions.Add(name);

            Press(brain, new RawCombatInputState(sHeld: true));
            Assert.IsTrue(brain.IsCrouching);
            CollectionAssert.Contains(actions, "CrouchIdle");

            Press(brain, new RawCombatInputState(moveX: 1f, sHeld: true));
            Assert.IsTrue(brain.IsCrouching);
            Assert.AreEqual(brain.Config.MoveSpeed * brain.Config.CrouchMoveSpeedMultiplier,
                brain.Motion.DesiredMoveVelocityX, .001f);
            CollectionAssert.Contains(actions, "CrouchWalk");

            // Enemy facing right (+1): player crouching behind at dx = -1.25 stays hidden (> 0.95u back range, inside melee sweet spot).
            var enemy = new EnemyCombatBrain(null);
            enemy.ResetForSandbox(1);
            enemy.StepFixed(.05f, -1.25f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Idle, enemy.CurrentStateId);

            // Player crouching in front at dx = +5.0 stays hidden (> 3.6u front range), spotted at +3.2.
            enemy.StepFixed(.05f, 5.0f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            enemy.StepFixed(.05f, 3.2f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Chase, enemy.CurrentStateId);

            // Once alerted, crouching at +6.0 no longer breaks pursuit (full 7.5u range applies).
            enemy.StepFixed(.05f, 6.0f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Chase, enemy.CurrentStateId);

            // Reset to Idle facing right: sneaking behind within 0.85u finally alerts enemy.
            enemy.ResetForSandbox(1);
            enemy.StepFixed(.05f, -0.85f, true, 0f, 0f, targetCrouching: true);
            Assert.IsTrue(enemy.CurrentStateId == Chase || enemy.CurrentStateId == Attack);
        }
        private sealed class FakeExecutionProvider : IExecutionProvider
        {
            public IExecutableTarget Target;
            public int DesiredFacing = 1;
            public int AlignCount;

            public bool TryFindExecutionTarget(out ExecutionCandidate candidate)
            {
                if (Target != null && Target.IsExecutable)
                {
                    candidate = new ExecutionCandidate(Target, DesiredFacing);
                    return true;
                }
                candidate = default;
                return false;
            }

            public void AlignForExecution(IExecutableTarget target, int facingSign) => AlignCount++;
        }

        private sealed class FakeInteraction : IInteractionHandler
        {
            public int Count;
            public bool TryInteract() { Count++; return true; }
        }

        private sealed class DirectTargetScanner : IHitboxScanner
        {
            public IDamageable Target;
            public DamageResult LastResult;
            public void BeginSwing() { }
            public int ScanAndApplyDamage(Vector2 offset, Vector2 size, int facing, in DamagePayload payload,
                List<DamageResult> results)
            {
                LastResult = Target.ApplyDamage(in payload);
                results.Add(LastResult);
                return 1;
            }
        }

        [Test]
        public void CrouchOpenerAttackDeliversStealthBackstabOnlyOnFirstStrike()
        {
            var enemy = new EnemyCombatBrain(null);
            enemy.ResetForSandbox(1);
            var scanner = new DirectTargetScanner { Target = enemy };
            var l1 = new AttackStepSpec("Attack_Light_01", 2, 2, 4, 4, 5, 1f, 16f, .045f, 3.2f, 1f);
            var l2 = new AttackStepSpec("Attack_Light_02", 2, 2, 4, 4, 5, 1.05f, 16f, .045f, 3.5f, 1.05f);
            var sword = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 22f, 18f, 6f, .85f,
                new[] { l1, l2 }, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(sword), scanner);
            int backstabs = 0;
            brain.OnBackstabLanded += () => backstabs++;

            // Enter crouch, then attack while facing right (+1, same as enemy facing -> behind enemy).
            Press(brain, new RawCombatInputState(sHeld: true));
            Assert.IsTrue(brain.IsCrouching);
            Press(brain, new RawCombatInputState(sHeld: true, mouseLeftPressed: true));
            Assert.AreEqual(CombatStateId.Attack, brain.CurrentStateId);

            // Step to active frame 2 -> triggers stealth backstab (22 * 1.75 = 38.5).
            brain.StepFixed(2 * Frame);
            Assert.AreEqual(1, backstabs);
            Assert.IsTrue(scanner.LastResult.TriggeredBackstab);
            Assert.AreEqual(38.5f, scanner.LastResult.AppliedHealthDamage, .001f);

            // Clear hitstop, chain into L2 -> second strike must NOT backstab.
            brain.StepFixed(.12f);
            brain.StepFixed(2 * Frame);
            Press(brain, new RawCombatInputState(mouseLeftPressed: true));
            brain.StepFixed(2 * Frame);
            Assert.AreEqual(1, backstabs);
            Assert.IsFalse(scanner.LastResult.TriggeredBackstab);
        }

        [Test]
        public void ExecutionOutranksStairsSurvivingEnemyPlaysGetUpAndLethalGoesDead()
        {
            var enemy = new EnemyCombatBrain(null);
            enemy.ResetForSandbox(-1);
            enemy.OnParriedByDefender(.12f);
            enemy.StepFixed(.12f, 1f, true);
            Assert.IsTrue(enemy.IsExecutable);

            var provider = new FakeExecutionProvider { Target = enemy, DesiredFacing = 1 };
            var stairs = new FakeInteraction();
            var sword = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 22f, 18f, 6f, .85f, null, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(sword), null, null, stairs, provider);
            var enemyActions = new List<string>();
            enemy.OnActionStarted += (a, _) => enemyActions.Add(a);

            // E key triggers Execute instead of Stairs.
            Press(brain, new RawCombatInputState(ePressed: true));
            Assert.AreEqual(CombatStateId.Execute, brain.CurrentStateId);
            Assert.AreEqual(0, stairs.Count);
            Assert.AreEqual(1, provider.AlignCount);
            Assert.IsFalse(brain.CanReceiveDamage);
            Assert.AreEqual(Executed, enemy.CurrentStateId);
            Assert.IsFalse(enemy.CanReceiveDamage);

            // Third-party damage ignored while locked in execution.
            Assert.AreEqual(DamageOutcome.None, enemy.ApplyDamage(new DamagePayload(50f, 50f, 1f, 1, 0f, false)).Outcome);

            // Frame 5 applies 2.6x damage (22 * 2.6 = 57.2) -> enemy survives (62.8 HP) and starts full 1.9s knockdown.
            brain.StepFixed(4 * Frame);
            Assert.AreEqual(120f, enemy.Health.CurrentHealth);
            CollectionAssert.DoesNotContain(enemyActions, "Executed");
            brain.StepFixed(Frame);
            Assert.AreEqual(120f - 57.2f, enemy.Health.CurrentHealth, .01f);
            Assert.AreEqual(Executed, enemy.CurrentStateId);
            CollectionAssert.Contains(enemyActions, "Executed");

            // Finish hitstop + remaining 9 player frames -> player returns to Locomotion while enemy finishes knockdown (protected).
            brain.StepFixed(.14f);
            brain.StepFixed(9 * Frame);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.IsTrue(brain.CanReceiveDamage);
            Assert.AreEqual(Executed, enemy.CurrentStateId);
            Assert.IsFalse(enemy.CanReceiveDamage);
            Assert.AreEqual(DamageOutcome.None, enemy.ApplyDamage(new DamagePayload(50f, 50f, 1f, 1, 0f, false)).Outcome);

            // Advance enemy past hitstop + full 1.9s knockdown -> enters full 2.2s GetUp (still knockdown-protected).
            enemy.StepFixed(.14f, 10f, true);
            enemy.StepFixed(1.91f, 10f, true);
            Assert.AreEqual(GetUp, enemy.CurrentStateId);
            Assert.IsFalse(enemy.CanReceiveDamage);
            Assert.AreEqual(DamageOutcome.None, enemy.ApplyDamage(new DamagePayload(50f, 50f, 1f, 1, 0f, false)).Outcome);
            CollectionAssert.Contains(enemyActions, "GetUp");

            // Advance enemy through full 2.2s GetUp -> returns to Idle and restores vulnerability.
            enemy.StepFixed(2.21f, 10f, true);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            Assert.IsTrue(enemy.CanReceiveDamage);

            // Lethal execution: poise-break surviving enemy (62.8 HP) with Greatsword (42 * 2.1 = 88.2 -> Dead).
            enemy.ApplyDamage(new DamagePayload(1f, 42f, 0f, 1, 0f, true));
            Assert.IsTrue(enemy.IsExecutable);
            var gs = new WeaponSpec("gs", "GS", WeaponArchetype.Greatsword, 42f, 28f, 16f, .9f, null, null);
            brain.Equipment.SetLoadout(gs, sword, 40f);
            Press(brain, new RawCombatInputState(ePressed: true));
            Assert.AreEqual(CombatStateId.Execute, brain.CurrentStateId);
            brain.StepFixed(5 * Frame);
            Assert.AreEqual(Dead, enemy.CurrentStateId);
            Assert.IsFalse(enemy.CanReceiveDamage);
            brain.StepFixed(.14f);
            brain.StepFixed(9 * Frame);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.AreEqual(Dead, enemy.CurrentStateId);
        }

        [Test]
        public void GreatswordExecutionUsesSofterMultiplierThanStraightSword()
        {
            var bossCfg = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(
                "Assets/_Project/Data/Enemies/Enemy_CinderKnight.asset");
            Assert.NotNull(bossCfg);
            var boss = new EnemyCombatBrain(bossCfg);
            boss.ResetForSandbox(-1);
            boss.OnParriedByDefender(.12f);
            boss.StepFixed(.12f, 1f, true);

            var provider = new FakeExecutionProvider { Target = boss, DesiredFacing = 1 };
            var gs = new WeaponSpec("gs", "GS", WeaponArchetype.Greatsword, 42f, 28f, 16f, .9f, null, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(gs), null, null, null, provider);
            Press(brain, new RawCombatInputState(ePressed: true));
            brain.StepFixed(5 * Frame);
            Assert.AreEqual(bossCfg.MaxHealth - 88.2f, boss.Health.CurrentHealth, .01f);
        }

        [Test]
        public void ResetMidExecutionCleanlyUnlocksEnemyAndRestoresVulnerability()
        {
            var enemy = new EnemyCombatBrain(null);
            enemy.ResetForSandbox(-1);
            enemy.OnParriedByDefender(.12f);
            enemy.StepFixed(.12f, 1f, true);
            var provider = new FakeExecutionProvider { Target = enemy, DesiredFacing = 1 };
            var brain = new PlayerCombatBrain(null, null, null, null, null, provider);

            Press(brain, new RawCombatInputState(ePressed: true));
            Assert.AreEqual(CombatStateId.Execute, brain.CurrentStateId);
            Assert.AreEqual(Executed, enemy.CurrentStateId);

            // Mid-execution sandbox reset clears lock on both actors.
            brain.ResetForSandbox(1);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.IsTrue(brain.CanReceiveDamage);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            Assert.IsTrue(enemy.CanReceiveDamage);
        }
    }
}
