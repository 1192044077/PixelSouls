using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Enemy;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class EnemyAntiCheeseTests
    {
        private const float Frame = 1f / 12f;

        [Test]
        public void ThrowHoldsPositionFiresOnceOnFrameSixAndWaitsForCooldown()
        {
            var enemy = new EnemyCombatBrain(null);
            var shots = new List<EnemyProjectileSpawnRequest>();
            IEnemyCombatEventSource source = enemy;
            source.OnProjectileSpawnRequested += shots.Add;
            enemy.StepFixed(.02f, 4f, true);
            Assert.AreEqual(Chase, enemy.CurrentStateId);
            for (int i = 0; i < 64; i++)
            {
                enemy.StepFixed(.01f, -3f, true, 2f);
                Assert.AreEqual(0f, enemy.Motion.DesiredMoveVelocityX);
                Assert.AreEqual(-1, enemy.FacingSign);
                Assert.AreEqual(Idle, enemy.CurrentStateId);
            }
            enemy.StepFixed(.01f, -3f, true, 2f);
            Assert.AreEqual(Throw, enemy.CurrentStateId);
            enemy.StepFixed(5 * Frame, -3f, true, 2f);
            Assert.IsEmpty(shots);
            enemy.StepFixed(Frame, -2f, true, 3f);
            Assert.AreEqual(6, enemy.CurrentStateFrame);
            Assert.AreEqual(1, shots.Count);
            var shot = shots[0];
            Assert.AreEqual(-1, shot.FacingSign);
            Assert.AreEqual(-2f, shot.TargetDeltaX);
            Assert.AreEqual(3f, shot.TargetDeltaY);
            Assert.AreEqual(8.5f, shot.Speed);
            Assert.AreEqual(14f, shot.Damage);
            Assert.AreEqual(12f, shot.PoiseDamage);
            Assert.IsTrue(shot.CanBeParried);
            enemy.StepFixed(5 * Frame, -2f, true, 3f);
            Assert.AreEqual(Recover, enemy.CurrentStateId);
            Assert.AreEqual(2.2f, enemy.ThrowCooldownRemaining);
            enemy.StepFixed(.5f, -2f, true, 3f);
            enemy.StepFixed(1.69f, -2f, true, 3f);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            Assert.AreEqual(0f, enemy.Motion.DesiredMoveVelocityX);
            Assert.AreEqual(1, shots.Count);
            enemy.StepFixed(.02f, -2f, true, 3f);
            Assert.AreEqual(Throw, enemy.CurrentStateId);
            enemy.StepFixed(1f, -2f, true, 3f);
            Assert.AreEqual(2, shots.Count);
            Assert.AreEqual(Recover, enemy.CurrentStateId);
            enemy.ResetForSandbox();
            Assert.AreEqual(0f, enemy.ThrowCooldownRemaining);
            enemy.StepFixed(.1f, -2f, true, 3f);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
        }

        [Test]
        public void RetreatStopsAtAnchorAndResumesChaseOnLevelGround()
        {
            var enemy = new EnemyCombatBrain(null, antiCheeseOverride: EnemyAntiCheeseMode.RetreatToAnchor);
            float x = 3f;
            enemy.StepFixed(.65f, 4f, true, 2f, -x);
            Assert.AreEqual(Retreat, enemy.CurrentStateId);
            for (int i = 0; i < 30 && x > .25f; i++)
            {
                Assert.Less(enemy.Motion.DesiredMoveVelocityX, 0f);
                x += enemy.Motion.DesiredMoveVelocityX * .05f;
                enemy.StepFixed(.05f, 4f, true, 2f, -x);
            }
            Assert.That(x, Is.InRange(0f, .25f));
            for (int i = 0; i < 50; i++)
            {
                enemy.StepFixed(.1f, 4f, true, 2f, -x);
                Assert.AreEqual(Idle, enemy.CurrentStateId);
                Assert.AreEqual(0f, enemy.Motion.DesiredMoveVelocityX);
            }
            enemy.StepFixed(.02f, 4f, true, 0f, -x);
            Assert.AreEqual(Chase, enemy.CurrentStateId);
            Assert.Greater(enemy.Motion.DesiredMoveVelocityX, 0f);
        }

        [Test]
        public void GraceMustBeContinuousAndRetreatCanBeInterrupted()
        {
            var enemy = new EnemyCombatBrain(null, antiCheeseOverride: EnemyAntiCheeseMode.RetreatToAnchor);
            enemy.StepFixed(.6f, 4f, true, -3f, -2f);
            enemy.StepFixed(.02f, 4f, true, -1.25f, -2f);
            Assert.AreEqual(Chase, enemy.CurrentStateId);
            enemy.StepFixed(.1f, 4f, true, -3f, -2f);
            Assert.AreEqual(Idle, enemy.CurrentStateId);
            enemy.StepFixed(.55f, 4f, true, -3f, -2f);
            Assert.AreEqual(Retreat, enemy.CurrentStateId);
            enemy.StepFixed(.02f, 4f, true, 0f, -2f);
            Assert.AreEqual(Chase, enemy.CurrentStateId);
        }

        [TestCase(EnemyAntiCheeseMode.RangedThrow, true)]
        [TestCase(EnemyAntiCheeseMode.RetreatToAnchor, true)]
        [TestCase(EnemyAntiCheeseMode.None, false)]
        public void BossOrDisabledModeIgnoresHeight(EnemyAntiCheeseMode mode, bool boss)
        {
            var enemy = new EnemyCombatBrain(null, antiCheeseOverride: mode, isBossFlatArenaOnly: boss);
            for (int i = 0; i < 40; i++)
            {
                enemy.StepFixed(.1f, 3f, true, 5f, -3f);
                Assert.AreEqual(Chase, enemy.CurrentStateId);
            }
            enemy.StepFixed(Frame, 1f, true, 5f);
            Assert.AreEqual(Attack, enemy.CurrentStateId);
        }

        [Test]
        public void FlatOverloadsMatchAcrossMeleeCycles()
        {
            var legacy = new EnemyCombatBrain(null);
            var full = new EnemyCombatBrain(null);
            for (int i = 0; i < 80; i++)
            {
                float dx = i < 3 ? -4f : -1f;
                legacy.StepFixed(Frame, dx, true);
                full.StepFixed(Frame, dx, true, 0f, 5f);
                Assert.AreEqual(legacy.CurrentStateId, full.CurrentStateId);
                Assert.AreEqual(legacy.CurrentStateFrame, full.CurrentStateFrame);
                Assert.AreEqual(legacy.Motion.CurrentVelocityX, full.Motion.CurrentVelocityX);
                Assert.AreEqual(legacy.AttackCooldownRemaining, full.AttackCooldownRemaining);
                if (i == 3) Assert.AreEqual(Attack, full.CurrentStateId);
                Assert.AreEqual(0f, full.ThrowCooldownRemaining);
            }
        }
    }
}
