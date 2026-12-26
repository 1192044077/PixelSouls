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

            // Enemy facing right (+1): player crouching behind at dx = -2.5 stays hidden (> 1.6u back range).
            var enemy = new EnemyCombatBrain(null);
            enemy.ResetForSandbox(1);
            enemy.StepFixed(.05f, -2.5f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Idle, enemy.CurrentStateId);

            // Player crouching in front at dx = +5.0 stays hidden (> 3.6u front range), spotted at +3.2.
            enemy.StepFixed(.05f, 5.0f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            enemy.StepFixed(.05f, 3.2f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Chase, enemy.CurrentStateId);

            // Once alerted, crouching at +6.0 no longer breaks pursuit (full 7.5u range applies).
            enemy.StepFixed(.05f, 6.0f, true, 0f, 0f, targetCrouching: true);
            Assert.AreEqual(Chase, enemy.CurrentStateId);

            // Reset to Idle facing right: sneaking behind within 1.5u finally alerts enemy (and immediately attacks since <= 1.65u attackRange).
            enemy.ResetForSandbox(1);
            enemy.StepFixed(.05f, -1.5f, true, 0f, 0f, targetCrouching: true);
            Assert.IsTrue(enemy.CurrentStateId == Chase || enemy.CurrentStateId == Attack);
        }
    }
}
