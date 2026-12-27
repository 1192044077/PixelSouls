using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Core.Interaction;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Combat.States;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.Movement;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class VerticalCombatTests
    {
        private const float Frame = 1f / 12f;

        private static void Press(PlayerCombatBrain brain, RawCombatInputState raw)
        {
            brain.CaptureInput(new SoulslikeInputResolver().Resolve(raw), brain.InputClockTime + .02);
            brain.StepFixed(.02f);
        }

        [TestCase(0f, 1, -1)]
        [TestCase(0f, -1, 1)]
        [TestCase(.18f, 1, 1)]
        [TestCase(-.18f, -1, -1)]
        public void EnemyHeadSlideClearsCapsuleWithoutBouncing(float dx, int facing, int side)
        {
            var slide = FlatGroundMotionModel.SlideOffEnemy(dx, facing, new Vector2(-side, -14.5f), 1f);
            Assert.Greater(slide.x * side * .25f, .66f);
            Assert.Less(slide.y, 0f);
            var partial = FlatGroundMotionModel.SlideOffEnemy(dx, facing, Vector2.down * 7f, .5f);
            Assert.AreEqual(slide * .5f, partial);
        }

        [Test]
        public void LoadNeverChangesLaunchVelocityOrPeak()
        {
            float peak = 0f;
            foreach (var tier in new[] { LoadTier.Light, LoadTier.Medium, LoadTier.Heavy })
            {
                var brain = new PlayerCombatBrain(null, null);
                brain.Equipment.SetExtraBagWeight((int)tier * 20f);
                Assert.AreEqual(tier, brain.Equipment.CurrentLoadTier);
                int jumps = 0;
                brain.OnJumpStarted += () => jumps++;
                var actions = new List<string>();
                brain.OnActionStarted += (action, _) => actions.Add(action);
                Press(brain, new RawCombatInputState(jumpKeyPressed: true));
                Assert.AreEqual(1, jumps);
                CollectionAssert.Contains(actions, "Jump");
                Assert.AreEqual(100f, brain.Stamina.CurrentStamina);
                var motion = brain.Motion;
                Assert.AreEqual(9.2f, motion.CurrentVelocityY);
                float y = 0f;
                var c = brain.Config;
                for (int i = 0; i < 40; i++)
                    y = motion.IntegrateVerticalForSimulation(.02f, c.Gravity, c.FallGravityMultiplier, c.MaxFallSpeed, y);
                Assert.AreEqual(1.672f, motion.PeakAirY, .00001f);
                if (tier == LoadTier.Light) peak = motion.PeakAirY;
                Assert.AreEqual(peak, motion.PeakAirY);
                brain.StepFixed(.02f);
                CollectionAssert.Contains(actions, "Fall");
            }
        }

        [TestCase(.06f, true)]
        [TestCase(.09f, false)]
        public void CoyoteJumpUsesOneWindow(float elapsed, bool allowed)
        {
            var motion = new FlatGroundMotionModel();
            motion.RefreshCoyote(.08f);
            motion.SetGroundedState(false, false, 1f);
            motion.TickVerticalTimers(elapsed);
            Assert.AreEqual(allowed, motion.TryJump(9.2f));
            Assert.IsFalse(motion.TryJump(9.2f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DownJumpDropsOnlyThroughOneWayPlatforms(bool oneWay)
        {
            var brain = new PlayerCombatBrain(null, null);
            brain.UpdateGroundState(true, oneWay, 2f);
            var drops = new List<float>();
            brain.OnDropThroughTriggered += drops.Add;
            Press(brain, new RawCombatInputState(sHeld: true, jumpKeyPressed: true));
            Assert.IsFalse(brain.Motion.IsGrounded);
            Assert.IsFalse(brain.Motion.IsOnOneWayPlatform);
            Assert.AreEqual(oneWay ? 1 : 0, drops.Count);
            Assert.AreEqual(oneWay ? -1.5f : 9.2f, brain.Motion.CurrentVelocityY);
            Assert.AreEqual(0f, brain.Motion.CoyoteTimeRemaining);
            if (oneWay) Assert.AreEqual(.25f, drops[0]);
            brain.Motion.TriggerHitstop(.1f);
            Assert.AreEqual(0f, brain.StepFixed(.1f));
            Assert.AreEqual(oneWay ? .25f : 0f, brain.Motion.DropThroughRemaining);
            Assert.AreEqual(oneWay ? -1.5f : 9.2f, brain.Motion.CurrentVelocityY);
            brain.StepFixed(1f);
            Assert.AreEqual(0f, brain.Motion.DropThroughRemaining);
            brain.StepFixed(1f);
            Assert.AreEqual(-16f, brain.Motion.CurrentVelocityY);
            brain.ResetForSandbox();
            Assert.IsTrue(brain.Motion.IsGrounded);
            Assert.AreEqual(0f, brain.Motion.CurrentVelocityY);
        }

        [TestCase(3.49f)]
        [TestCase(3.5f)]
        [TestCase(5f)]
        [TestCase(50f)]
        public void LandingAtAnyHeightAllowsImmediateMovementWithoutCost(float height)
        {
            var brain = new PlayerCombatBrain(null, null);
            float hp = brain.Health.CurrentHealth;
            float stamina = brain.Stamina.CurrentStamina;
            brain.UpdateGroundState(false, false, 1f);
            brain.UpdateGroundState(false, false, height);
            brain.UpdateGroundState(true, false, 0f);
            Assert.AreEqual(height, brain.Motion.LastLandingFallHeight);
            Assert.IsFalse(brain.Motion.ConsumeJustLanded());
            Assert.AreEqual(hp, brain.Health.CurrentHealth);
            Assert.AreEqual(stamina, brain.Stamina.CurrentStamina);
            Press(brain, new RawCombatInputState(moveX: 1f));
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.Greater(brain.Motion.DesiredMoveVelocityX, 0f);
        }

        [TestCase(CombatStateId.Roll)]
        [TestCase(CombatStateId.Attack)]
        public void HighDropAcceptsActionOnLandingTick(CombatStateId expected)
        {
            var step = CombatEvents.CreateDefaultPlungeStep();
            var sword = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 20f, 15f,
                0f, 0f, new[] { step }, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(sword));
            brain.UpdateGroundState(false, false, 8f);
            brain.UpdateGroundState(true, false, 0f);
            Press(brain, new RawCombatInputState(spacePressed: expected == CombatStateId.Roll,
                mouseLeftPressed: expected == CombatStateId.Attack));
            Assert.AreEqual(expected, brain.CurrentStateId);
        }

        private sealed class Scanner : IHitboxScanner
        {
            public int Swings, Scans;
            public DamagePayload Payload;
            public void BeginSwing() => Swings++;
            public int ScanAndApplyDamage(Vector2 localOffset, Vector2 size, int facingSign,
                in DamagePayload payload, List<DamageResult> results)
            {
                Scans++;
                Payload = payload;
                Assert.AreEqual(new Vector2(.4f, .45f), localOffset);
                Assert.AreEqual(new Vector2(1.7f, 1.2f), size);
                results.Add(DamageResult.Hit(payload.HealthDamage, payload.PoiseDamage, payload.HitstopDuration, false));
                return 1;
            }
        }

        [Test]
        public void PlungeCommitsHitsOnContactAndCancelsOnFrameSix()
        {
            var scanner = new Scanner();
            var weapon = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 20f, 15f, 0f, 0f, null, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(weapon), scanner);
            var stops = new List<float>();
            var actions = new List<string>();
            brain.OnHitstopStarted += stops.Add;
            brain.OnActionStarted += (name, _) => actions.Add(name);
            brain.UpdateGroundState(false, false, 5f, 5f);
            Press(brain, new RawCombatInputState(mouseLeftPressed: true, shiftHeld: true));
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);
            Assert.AreEqual(80f, brain.Stamina.CurrentStamina);
            Assert.AreEqual(0f, brain.Motion.CurrentVelocityY);
            brain.StepFixed(Frame);
            Assert.AreEqual(0f, brain.Motion.OverrideVelocityY);
            brain.StepFixed(Frame);
            Assert.AreEqual(-14.5f, brain.Motion.CurrentVelocityY);
            Press(brain, new RawCombatInputState(spacePressed: true, jumpKeyPressed: true, mouseLeftPressed: true));
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);
            Assert.AreEqual(0, scanner.Scans);
            brain.UpdateGroundState(true, false, 0f);
            brain.StepFixed(.02f);
            CollectionAssert.IsSubsetOf(new[] { "PlungeWindup", "PlungeFall", "PlungeLand" }, actions);
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);
            Assert.AreEqual(.75f, brain.CurrentActionDurationSeconds);
            Assert.IsFalse(brain.Motion.HasVerticalOverride);
            Assert.AreEqual(0f, brain.Motion.CurrentVelocityY);
            Assert.AreEqual(36f, scanner.Payload.HealthDamage, .0001f);
            Assert.AreEqual(27f, scanner.Payload.PoiseDamage, .0001f);
            Assert.IsFalse(scanner.Payload.CanBeParried);
            Assert.AreEqual(0f, brain.StepFixed(.11f));
            Assert.AreEqual(0, brain.CurrentStateFrame);
            brain.StepFixed(5 * Frame);
            Assert.AreEqual(1, scanner.Swings);
            Assert.AreEqual(3, scanner.Scans);
            CollectionAssert.AreEqual(new[] { .11f }, stops);
            Press(brain, new RawCombatInputState(spacePressed: true));
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);
            brain.StepFixed(Frame);
            Assert.AreEqual(CombatStateId.Roll, brain.CurrentStateId);
        }

        [Test]
        public void LowAirAttackWaitsAndDiveTimeoutReleasesOverride()
        {
            var brain = new PlayerCombatBrain(null, null);
            brain.UpdateGroundState(false, false, .3f, .3f);
            Press(brain, new RawCombatInputState(mouseLeftPressed: true, shiftHeld: true));
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            brain.UpdateGroundState(false, false, .35f, .35f);
            brain.StepFixed(.02f);
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);
            brain.StepFixed(2 * Frame);
            brain.StepFixed(4.01f);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.IsFalse(brain.Motion.HasVerticalOverride);

            // Default +Infinity airHeight (e.g. pit without floor hit) must preserve plunge eligibility.
            brain.UpdateGroundState(false, false, 3f);
            Assert.IsTrue(float.IsPositiveInfinity(brain.Motion.CurrentAirHeight));
            Press(brain, new RawCombatInputState(mouseLeftPressed: true, shiftHeld: true));
            Assert.AreEqual(CombatStateId.PlungeAttack, brain.CurrentStateId);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SchemeASeparatesJumpAndRollAndKeepsMoveHorizontal(bool pad)
        {
            var resolver = new SoulslikeInputResolver();
            var jump = resolver.Resolve(new RawCombatInputState(moveX: 1f, sHeld: !pad, jumpKeyPressed: !pad,
                gamepadAPressed: pad, gamepadDownHeld: pad));
            Assert.IsTrue(jump.CrouchHeld && jump.JumpPressed);
            Assert.IsFalse(jump.RollPressed || jump.InteractPressed);
            Assert.AreEqual(Vector2.right, jump.Move);
            var roll = resolver.Resolve(new RawCombatInputState(spacePressed: !pad, gamepadBPressed: pad));
            Assert.IsTrue(roll.RollPressed);
            Assert.IsFalse(roll.JumpPressed || roll.CrouchHeld);
            var interact = resolver.Resolve(new RawCombatInputState(ePressed: !pad, gamepadInteractPressed: pad));
            Assert.IsTrue(interact.InteractPressed);
            Assert.IsFalse(interact.RollPressed || interact.JumpPressed);
        }

        [TestCase(InputCommandType.Roll, CombatStateId.Roll)]
        [TestCase(InputCommandType.Parry, CombatStateId.GuardParry)]
        [TestCase(InputCommandType.Heal, CombatStateId.Heal)]
        [TestCase(InputCommandType.SwapWeapon, CombatStateId.SwapWeapon)]
        public void GroundCommandsRemainBufferedUntilContact(InputCommandType command, CombatStateId expected)
        {
            var sword = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 20f, 15f, 0f, 0f, null, null);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(sword, sword));
            brain.UpdateGroundState(false, false, 1f, 1f);
            Press(brain, new RawCombatInputState(spacePressed: command == InputCommandType.Roll,
                mouseRightHeld: command == InputCommandType.Parry, rPressed: command == InputCommandType.Heal,
                qPressed: command == InputCommandType.SwapWeapon));
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.IsTrue(brain.InputBuffer.HasBuffered(command, brain.InputClockTime));
            brain.UpdateGroundState(true, false, 0f);
            brain.StepFixed(.02f);
            Assert.AreEqual(expected, brain.CurrentStateId);
            Assert.IsFalse(brain.InputBuffer.HasBuffered(command, brain.InputClockTime));
            if (command == InputCommandType.SwapWeapon)
            {
                brain.StepFixed(3 * Frame);
                Assert.AreEqual(WeaponSlot.Secondary, brain.Equipment.ActiveSlot);
                brain.StepFixed(3 * Frame);
                Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            }
        }

        [Test]
        public void WeaponLandingStepOverridesDefaultAndCompletesNormally()
        {
            var step = new AttackStepSpec("CustomLand", 1, 1, 2, 4, 3);
            var sword = new WeaponSpec("sword", "Sword", WeaponArchetype.StraightSword, 20f, 15f, 0f, 0f,
                null, null, plungeAttackStep: step);
            var brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(sword));
            brain.UpdateGroundState(false, false, 4f, 4f);
            Press(brain, new RawCombatInputState(gamepadRT: 1f));
            brain.StepFixed(2 * Frame);
            brain.UpdateGroundState(true, false, 0f);
            brain.StepFixed(.02f);
            Assert.AreSame(step, ((PlungeAttackState)brain.CurrentState).CurrentStep);
            Assert.AreEqual(4 * Frame, brain.CurrentActionDurationSeconds);
            brain.StepFixed(4 * Frame);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
        }

        private sealed class Door : IInteractionHandler, IInteractable
        {
            public string PromptKey => "door";
            public int Count;
            public bool CanInteract(in InteractionContext ctx) => ctx.Actor != null && ctx.FacingSign == 1;
            public void Interact(in InteractionContext ctx) => Count++;
            public bool TryInteract()
            {
                var ctx = new InteractionContext(this, Vector2.zero, 1);
                if (!CanInteract(ctx)) return false;
                Interact(ctx);
                return true;
            }
        }

        [Test]
        public void InteractionWaitsForGroundAndExpiresDuringLongFalls()
        {
            var door = new Door();
            var brain = new PlayerCombatBrain(null, null, interactionHandler: door);
            var interact = new RawCombatInputState(ePressed: true);
            Press(brain, interact);
            Assert.AreEqual(1, door.Count);
            brain.UpdateGroundState(false, false, 1f, 1f);
            Press(brain, interact);
            Assert.AreEqual(1, door.Count);
            brain.UpdateGroundState(true, false, 0f);
            brain.StepFixed(.02f);
            Assert.AreEqual(2, door.Count);
            brain.UpdateGroundState(false, false, 1f, 1f);
            Press(brain, interact);
            brain.StepFixed(.2f);
            brain.UpdateGroundState(true, false, 0f);
            brain.StepFixed(.02f);
            Assert.AreEqual(2, door.Count);
        }
    }
}
