using System.Collections.Generic;
using NUnit.Framework;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Combat.States;
using PixelSoul.Gameplay.Input;
using UnityEngine;
using static PixelSoul.Gameplay.Combat.CombatStateId;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class PlayerCombatFsmTests : IHitboxScanner, IRollPassThroughHandler
    {
        private const float Frame = 1f / 12f;
        private PlayerCombatBrain _brain;
        private WeaponSpec _sword, _great;
        private bool _pass, _overlap;
        private int _swings, _scans;
        private DamagePayload _payload;
        private IDamageable _target;
        private DamageResult _result;
        private double _time;

        [SetUp]
        public void Setup()
        {
            _sword = new WeaponSpec("weapon.straight_sword", "Sword", WeaponArchetype.StraightSword,
                22, 18, 6, .85f, new[]
                {
                    new AttackStepSpec("L1", 3, 2, 4, 5, 6, 1, 16, .045f, 3.2f, knockbackImpulse: 2.4f, slashVfxId: "arc"),
                    new AttackStepSpec("L2", 3, 2, 4, 5, 6, 1.05f, 16),
                    new AttackStepSpec("L3", 4, 2, 6, 12, 8, 1.25f, 20)
                }, new AttackStepSpec("H", 6, 3, 7, 16, 11, 1.65f, 30, .085f, 4.8f, 1.8f));
            _great = new WeaponSpec("weapon.greatsword", "Great", WeaponArchetype.Greatsword, 42, 40, 16, .9f,
                new[] { new AttackStepSpec("G", 6, 3, 7, 10, 12, 1, 28, .095f, 3, 1, 4, 9) }, null);
            _brain = new PlayerCombatBrain(CombatActorSpec.Default, new PlayerEquipmentModel(_sword), this, this);
            _time = _swings = _scans = 0;
            _pass = _overlap = false;
            _target = null;
            _result = default;
        }

        public void BeginSwing() => _swings++;
        public int ScanAndApplyDamage(Vector2 offset, Vector2 size, int facing, in DamagePayload payload, List<DamageResult> results)
        {
            _scans++;
            _payload = payload;
            results.Add(_target?.ApplyDamage(in payload) ?? _result);
            return 1;
        }
        public void SetPassThrough(bool enabled) => _pass = enabled;
        public bool IsOverlappingEnemy() => _overlap;
        public int ResolveExitPushDirection(int preferredFacingSign) => -preferredFacingSign;

        private void Tick(int frames = 1, float x = 0, bool light = false, bool heavy = false,
            bool roll = false, bool guard = false, bool heal = false, bool swap = false)
        {
            _time += frames * Frame;
            _brain.CaptureInput(new PlayerInputSnapshot(new Vector2(x, 0), guard, false, light, heavy,
                roll, false, heal, false, false, swap), _time);
            _brain.StepFixed(frames * Frame);
        }
        private DamageResult Hit(float hp = 20, float poise = 0, int dir = -1, bool parry = true, float stop = 0)
            => _brain.ApplyDamage(new DamagePayload(hp, poise, 4, dir, stop, parry));
        private void State(CombatStateId id) => Assert.AreEqual(id, _brain.CurrentStateId);

        private static WeaponSpec SandboxWeapon(string name)
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDataSO>(
                "Assets/_Project/Data/Weapons/Weapon_" + name + ".asset");
            Assert.IsNotNull(asset);
            return WeaponSpec.FromAsset(asset);
        }

        [TestCase("StraightSword", 0, 2, 4, 8, 4, 5, 16)]
        [TestCase("StraightSword", 1, 2, 4, 8, 4, 5, 16)]
        [TestCase("StraightSword", 2, 4, 6, 12, 12, 8, 20)]
        [TestCase("StraightSword", -1, 6, 9, 15, 15, 10, 30)]
        [TestCase("Greatsword", 0, 5, 8, 15, 9, 11, 28)]
        [TestCase("Greatsword", 1, 7, 10, 18, 18, 13, 32)]
        [TestCase("Greatsword", -1, 9, 12, 22, 22, 16, 42)]
        public void SandboxAttackWindows(string name, int index, int first, int end, int total,
            int combo, int dodge, int cost)
        {
            var weapon = SandboxWeapon(name);
            _brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(weapon), this, this);
            Tick(light: index >= 0, heavy: index < 0);
            for (int i = 0; i < index; i++)
                Tick(weapon.LightComboSteps[i].ComboCancelFromFrame, light: true);
            var attack = (AttackState)_brain.CurrentState;
            var step = attack.CurrentStep;
            Assert.AreEqual(index < 0 ? weapon.HeavyAttackStep : weapon.LightComboSteps[index], step);
            Assert.AreEqual(total, step.TotalFrames);
            Assert.AreEqual(combo, step.ComboCancelFromFrame);
            Assert.AreEqual(dodge, step.RollCancelFromFrame);
            Assert.AreEqual(cost, step.StaminaCost);
            int swings = _swings;
            Tick(first - 1);
            Assert.AreEqual(swings, _swings);
            Tick();
            Assert.AreEqual(swings + 1, _swings);
            Assert.IsTrue(_brain.Motion.HasOverrideVelocity);
            Tick(end - first);
            Assert.IsFalse(_brain.Motion.HasOverrideVelocity);
            if (dodge > end + 1) Tick(dodge - end - 1);
            State(Attack);
            Assert.AreEqual(dodge - 1, _brain.CurrentStateFrame);
            Tick(roll: true);
            State(Roll);
        }

        [TestCase("StraightSword", 4, 54)]
        [TestCase("Greatsword", 9, 30)]
        public void SandboxBufferedHeavyChainsAtFirstLegalFrame(string name, int frame, int stamina)
        {
            var weapon = SandboxWeapon(name);
            _brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(weapon), this, this);
            Tick(light: true);
            Tick(frame - 1, heavy: true);
            Assert.IsFalse(((AttackState)_brain.CurrentState).IsHeavy);
            Tick();
            Assert.IsTrue(((AttackState)_brain.CurrentState).IsHeavy);
            Assert.AreEqual(0, _brain.CurrentStateFrame);
            Assert.AreEqual(stamina, _brain.Stamina.CurrentStamina);
        }

        [TestCase(2, false), TestCase(3, true), TestCase(7, true), TestCase(8, false)]
        public void GreatswordOpenerArmorTracksEarlierStrike(int frame, bool armored)
        {
            _brain = new PlayerCombatBrain(null, new PlayerEquipmentModel(SandboxWeapon("Greatsword")));
            Tick(light: true);
            Tick(frame);
            Assert.AreEqual(armored, ((AttackState)_brain.CurrentState).IsHyperArmorActive);
            Assert.AreEqual(!armored, Hit(5, 10).TriggeredStagger);
        }

        [TestCase(1, 7, 0, 20), TestCase(2, 9, 1, 24), TestCase(3, 12, 2, 32)]
        public void RollPreviewDoesNotChangeWeight(int cycles, int frames, int start, int cost)
        {
            var equipment = new PlayerEquipmentModel(SandboxWeapon("StraightSword"), SandboxWeapon("Greatsword"));
            equipment.SetExtraBagWeight(4);
            _brain = new PlayerCombatBrain(null, equipment);
            for (int i = 0; i < cycles; i++) equipment.CycleRollPreview();
            Assert.AreEqual(26f, equipment.TotalLoadWeight);
            Assert.AreEqual(LoadTier.Medium, equipment.CurrentLoadTier);
            Tick(roll: true);
            Assert.AreEqual(100 - cost, _brain.Stamina.CurrentStamina);
            for (int i = 0; i < frames; i++)
            {
                State(Roll);
                Assert.AreEqual(i >= start && i < 5, _brain.CurrentState.IsInvulnerable);
                Tick();
            }
            State(Locomotion);
            _brain.ResetForSandbox();
            Assert.IsNull(equipment.RollPreview);
            Assert.AreEqual(9, equipment.CurrentRollSpec.TotalFrames);
        }

        [TestCase(0, 7, 8.2f)]
        [TestCase(10, 9, 6.6f)]
        [TestCase(30, 12, 4.6f)]
        public void RollTravelIsPreservedAcrossPhysicsSteps(int bag, int frames, float speed)
        {
            _brain.Equipment.SetExtraBagWeight(bag);
            Tick(roll: true);
            float travel = 0f, peak = 0f;
            for (int i = 0; i < 60 && _brain.CurrentStateId == Roll; i++)
            {
                _brain.StepFixed(.02f);
                travel += _brain.Motion.CurrentVelocityX * .02f;
                peak = Mathf.Max(peak, _brain.Motion.CurrentVelocityX);
            }
            Assert.AreEqual(frames * Frame * speed, travel, .001f);
            Assert.Greater(peak, speed);
            Assert.Less(_brain.Motion.CurrentVelocityX, speed);
        }

        [Test] public void OverlappingEnemiesCannotStackHitsInsideTwoTicks()
        {
            var a = new DamagePayload(10, 6, 0, 1, 0, false, new object());
            var b = new DamagePayload(14, 9, 2, -1, 0, false, new object());
            _brain.ApplyDamage(a);
            Tick();
            Assert.AreEqual(DamageOutcome.Invulnerable, _brain.ApplyDamage(b).Outcome);
            Assert.AreEqual(90, _brain.Health.CurrentHealth);
            Assert.AreEqual(24, _brain.Poise.CurrentPoise);
            Assert.Zero(_brain.Motion.KnockbackVelocityX);
            Tick();
            Assert.AreEqual(DamageOutcome.Hit, _brain.ApplyDamage(b).Outcome);
            Assert.AreEqual(76, _brain.Health.CurrentHealth);
            Assert.AreEqual(DamageOutcome.Hit, _brain.ApplyDamage(b).Outcome);
            _brain.ResetForSandbox();
            Assert.AreEqual(DamageOutcome.Hit, _brain.ApplyDamage(a).Outcome);
        }

        [Test] public void RepeatedPoiseBreakDoesNotRenewPlayerLock()
        {
            Assert.IsTrue(Hit(10,30).TriggeredStagger);
            Tick(6);
            Assert.IsFalse(Hit(10,30).TriggeredStagger);
            Assert.AreEqual(80, _brain.Health.CurrentHealth);
            Tick(2);
            State(Locomotion);
        }

        [Test] public void NoFrontalSingleHitBreaksAnyEnemyAndMultiHitBreakpointsHold()
        {
            var sword = SandboxWeapon("StraightSword");
            var great = SandboxWeapon("Greatsword");
            float swordHeavyPoise = sword.PoiseDamage * sword.HeavyAttackStep.PoiseDamageMultiplier;
            float greatLightPoise = great.PoiseDamage * great.LightComboSteps[0].PoiseDamageMultiplier;
            float greatHeavyPoise = great.PoiseDamage * great.HeavyAttackStep.PoiseDamageMultiplier;
            Assert.AreEqual(23.1f, swordHeavyPoise, .001f);
            Assert.AreEqual(36.3f, sword.BaseDamage * sword.HeavyAttackStep.DamageMultiplier, .001f);
            Assert.AreEqual(30f, sword.HeavyAttackStep.StaminaCost);
            Assert.AreEqual(28f, greatLightPoise, .001f);
            Assert.AreEqual(49f, greatHeavyPoise, .001f);
            Assert.AreEqual(75.6f, great.BaseDamage * great.HeavyAttackStep.DamageMultiplier, .001f);

            EnemyConfigSO Enemy(string name) => UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyConfigSO>(
                "Assets/_Project/Data/Enemies/Enemy_" + name + ".asset");
            foreach (string role in new[] { "KeepArcher", "HollowGuard", "AshDuelist", "RuinSentinel", "IronWarden", "CinderKnight" })
            {
                float maxPoise = Enemy(role).MaxPoise;
                Assert.Less(swordHeavyPoise, maxPoise, role + " must not break in 1 Straight Heavy");
                Assert.Less(greatLightPoise, maxPoise, role + " must not break in 1 Greatsword L1");
                Assert.Less(greatHeavyPoise, maxPoise, role + " must not break in 1 Greatsword Heavy");
            }

            // Two Greatsword Heavies break normal/sentinel/unshielded warden; shielded warden & boss require 3.
            Assert.GreaterOrEqual(greatHeavyPoise * 2f, Enemy("HollowGuard").MaxPoise);
            Assert.GreaterOrEqual(greatHeavyPoise * 2f, Enemy("AshDuelist").MaxPoise);
            Assert.GreaterOrEqual(greatHeavyPoise * 2f, Enemy("RuinSentinel").MaxPoise);
            var warden = Enemy("IronWarden");
            Assert.GreaterOrEqual(greatHeavyPoise * 2f, warden.MaxPoise);
            Assert.Less(greatHeavyPoise * 2f * warden.ShieldPoiseMultiplier, warden.MaxPoise);
            Assert.GreaterOrEqual(greatHeavyPoise * 3f * warden.ShieldPoiseMultiplier, warden.MaxPoise);
            var boss = Enemy("CinderKnight");
            Assert.Less(greatHeavyPoise * 2f, boss.MaxPoise);
            Assert.GreaterOrEqual(greatHeavyPoise * 3f, boss.MaxPoise);
        }

        [Test] public void LightHitInterruptsHealingWithoutRepeatedFlinch()
        {
            Tick(heal: true);
            Assert.IsTrue(Hit(5, 5).TriggeredStagger);
            State(Stagger);
            Tick();
            Assert.IsFalse(Hit(5, 5).TriggeredStagger);
            Tick();
            State(Locomotion);
            Assert.AreEqual(3, _brain.RemainingFlasks);
            Assert.AreEqual(90, _brain.Health.CurrentHealth);
            Assert.IsTrue(Hit(5, 20).TriggeredStagger);
            Assert.AreEqual(StaggerReason.PoiseBreak, ((StaggerState)_brain.CurrentState).Reason);
        }

        [Test] public void FlinchAfterHealCommitPreservesSpentFlaskAndHealth()
        {
            Hit(70);
            Tick(heal: true);
            Tick(9);
            Assert.IsTrue(Hit(5, 5).TriggeredStagger);
            State(Stagger);
            Assert.AreEqual(2, _brain.RemainingFlasks);
            Assert.AreEqual(70, _brain.Health.CurrentHealth);
        }

        [Test] public void MovementAndLatestInput()
        {
            var names = new List<string>();
            _brain.OnActionStarted += (name, _) => names.Add(name);
            Tick(x: -1); Tick(x: -1);
            Assert.AreEqual(-4.2f, _brain.Motion.CurrentVelocityX);
            Assert.AreEqual(-1, _brain.FacingSign);
            Tick();
            _brain.CaptureInput(new PlayerInputSnapshot(default, false, false, true, false, false, false, false, false, false), _time);
            Tick(heal: true);
            CollectionAssert.AreEqual(new[] { "Run", "Idle", "Heal" }, names);
        }

        [Test] public void CommittedUntilExactRollWindow()
        {
            Tick(light: true); Tick(roll: true); Tick(2);
            Assert.AreEqual(3.2f, _brain.Motion.OverrideVelocityX);
            Tick(2);
            State(Attack);
            Assert.IsFalse(_brain.Motion.HasOverrideVelocity);
            Tick(roll: true);
            State(Roll);
        }

        [Test] public void ActiveWindowAcrossLongTickAndComboRestarts()
        {
            var actions = new List<string>();
            _brain.OnActionStarted += (name, force) => { if (force) actions.Add(name); };
            Tick(light: true); Tick(5, x: -1, light: true);
            Assert.AreEqual(0, _brain.CurrentStateFrame);
            Assert.AreEqual(-1, _brain.FacingSign);
            Assert.AreEqual(2, _scans);
            Tick(5, light: true);
            Assert.AreEqual(2, ((AttackState)_brain.CurrentState).ComboIndex);
            Assert.AreEqual(48, _brain.Stamina.CurrentStamina);
            Tick(12);
            State(Locomotion);
            Assert.AreEqual(3, _swings);
            CollectionAssert.AreEqual(new[] { "L1", "L2", "L3", "Idle" }, actions);
        }

        [TestCase(true), TestCase(false)]
        public void HeavyCommitsAndScalesPayload(bool chain)
        {
            if (chain) Tick(light: true);
            Tick(chain ? 5 : 1, heavy: true);
            Assert.IsTrue(((AttackState)_brain.CurrentState).IsHeavy);
            Assert.AreEqual(chain ? 54 : 70, _brain.Stamina.CurrentStamina);
            Tick(6);
            Assert.AreEqual(36.3f, _payload.HealthDamage, .001f);
            Assert.AreEqual(32.4f, _payload.PoiseDamage, .001f);
            Assert.AreSame(_brain, _payload.Source);
            Tick(4, roll: true); State(Attack);
            Tick(); State(Roll);
        }

        [Test] public void OverdrawLocksComboAttackAndRoll()
        {
            _brain.Stamina.TryConsumeAction(99);
            Tick(light: true); Tick(5, light: true);
            Assert.AreEqual(-15, _brain.Stamina.CurrentStamina);
            Tick(4); Tick(heavy: true); Tick(roll: true);
            State(Locomotion);
        }

        [TestCase(3, 30, true), TestCase(4, 30, false)]
        [TestCase(8, 60, true), TestCase(9, 30, true)]
        public void ArmorBounds(int frame, float poise, bool breaks)
        {
            _brain.Equipment.SetLoadout(_great, null, 40);
            Tick(light: true); Tick(frame);
            var result = Hit(20, poise);
            Assert.AreEqual(frame >= 4 && frame < 9 ? poise / 2 : poise, result.AppliedPoiseDamage);
            Assert.AreEqual(breaks, result.TriggeredStagger);
            State(breaks ? Stagger : Attack);
        }

        [TestCase(.04f, Roll), TestCase(Frame, Attack)]
        public void ImpactStopsOnlyOnceAndKeepsBufferedInput(float finalDt, CombatStateId expected)
        {
            int stops = 0, arcs = 0;
            _brain.OnHitstopStarted += _ => stops++;
            _brain.OnSlashVfxTriggered += (id, sign) => { Assert.AreEqual("arc", id); arcs++; };
            _result = DamageResult.Guarded(1, 1, .045f);
            Tick(light: true); Tick(3);
            Assert.IsTrue(_brain.Motion.IsFrozenByHitstop);
            Assert.AreEqual(0, _brain.StepFixed(.045f));
            Assert.AreEqual(3, _brain.CurrentStateFrame);
            Tick(); Tick();
            Assert.AreEqual(1, stops);
            Assert.AreEqual(1, arcs);
            Hit(0, 1, stop: .12f); // Isolate hitstop from damaging interruptions.
            Tick(roll: true);
            Assert.AreEqual(5, _brain.CurrentStateFrame);
            Assert.AreEqual(3, _brain.Poise.RegenDelayRemaining);
            Tick(); State(Attack);
            _brain.StepFixed(finalDt); // Input age is now 0.123s or 0.167s.
            State(expected);
        }

        [TestCase(0, 0, 7, 20), TestCase(10, 1, 9, 24), TestCase(30, 2, 12, 32)]
        public void LockedRollAndSafeExit(float bag, int start, int total, int cost)
        {
            _brain.Equipment.SetExtraBagWeight(bag);
            Tick(x: -1, roll: true);
            _brain.Equipment.SetExtraBagWeight(0);
            Assert.AreEqual(total * Frame, _brain.CurrentActionDurationSeconds, .0001f);
            Assert.AreEqual(100 - cost, _brain.Stamina.CurrentStamina);
            _overlap = true;
            for (int i = 0; i < total; i++)
            {
                Assert.IsTrue(_pass);
                Assert.AreEqual(i >= start && i < 5 ? DamageOutcome.Invulnerable : DamageOutcome.Hit, Hit(0).Outcome);
                Tick(x: 1);
            }
            State(Roll);
            Assert.Greater(_brain.Motion.OverrideVelocityX, 0);
            Assert.AreEqual(DamageOutcome.Hit, Hit().Outcome);
            if (bag == 0) _overlap = false;
            Tick(bag == 0 ? 1 : 3);
            State(Locomotion);
            Assert.IsFalse(_pass);
            Assert.IsFalse(_brain.Motion.HasOverrideVelocity);
        }

        [Test] public void BothSlotsAlwaysCountAndSwapOnlyAtRecovery()
        {
            var e = _brain.Equipment;
            Assert.IsFalse(e.TrySwapSlot());
            int loads = 0, swaps = 0;
            _brain.OnLoadChanged += (_, _) => loads++;
            _brain.OnWeaponEquipped += _ => swaps++;
            e.SetLoadout(_sword, _great, 40);
            Tick(light: true); Tick(5, swap: true); State(Attack);
            Tick(); State(SwapWeapon);
            Tick(3); Assert.AreSame(_great, e.ActiveWeapon);
            Tick(3); State(Locomotion);
            Assert.AreEqual(22, e.TotalLoadWeight);
            Assert.AreEqual(LoadTier.Medium, e.CurrentLoadTier);
            e.SetExtraBagWeight(10);
            Assert.AreEqual(LoadTier.Heavy, e.CurrentLoadTier);
            Tick(swap: true); Tick(6);
            Assert.AreEqual(32, e.TotalLoadWeight);
            e.SetExtraBagWeight(float.NaN);
            Assert.AreEqual(22, e.TotalLoadWeight);
            Assert.AreEqual(3, loads);
            Assert.AreEqual(2, swaps);
        }

        [TestCase(0), TestCase(3)]
        public void LiveParryStaggersAttackerOnce(int windup)
        {
            var step = new AttackStepSpec("Test", windup, 1, 2, 6, 6);
            _brain.Equipment.SetLoadout(new WeaponSpec("test", "Test", WeaponArchetype.StraightSword,
                22, 18, 6, .85f, new[] { step }, null), null, 40);
            var defender = new PlayerCombatBrain(null, new PlayerEquipmentModel(_sword));
            _target = defender;
            int reactions = 0, stops = 0;
            _brain.OnHitstopStarted += _ => stops++;
            _brain.OnActionStarted += (name, _) => { if (name == "Stagger") reactions++; };
            defender.ResetForSandbox(-1);
            defender.CaptureInput(new PlayerInputSnapshot(default, true, false, false, false, false, false, false, false, false), 0);
            defender.StepFixed(Frame);
            Tick(light: true); if (windup > 0) Tick(windup);
            Assert.AreEqual(1, stops);
            Assert.AreEqual(100, defender.Health.CurrentHealth);
            Assert.AreEqual(100, defender.Stamina.CurrentStamina);
            Assert.AreEqual(0, defender.StepFixed(.12f));
            Assert.AreEqual(0, _brain.StepFixed(.12f));
            Assert.AreEqual(1, reactions);
            Assert.AreEqual(StaggerReason.Parried, ((StaggerState)_brain.CurrentState).Reason);
        }

        [Test] public void TapWindowAndCooldown()
        {
            Tick(guard: true); Tick();
            Assert.AreEqual(DamageOutcome.Parried, Hit().Outcome);
            _brain.StepFixed(.12f);
            Tick(); State(Locomotion);
            Assert.AreEqual(.25f, _brain.ParryCooldownRemaining);
            Tick(guard: true);
            Assert.AreEqual(DamageOutcome.Guarded, Hit().Outcome);
            Tick(); Tick(3); Tick(guard: true); Assert.IsTrue(_brain.CurrentState.IsParryWindowActive);
            Tick(2, roll: true, guard: true); Tick(7, guard: true); Tick(guard: true); Assert.IsFalse(_brain.CurrentState.IsParryWindowActive);
        }

        [TestCase(Attack), TestCase(Roll), TestCase(Heal), TestCase(SwapWeapon)]
        public void GuardCancelsAfterWindow(CombatStateId next)
        {
            _brain.Equipment.SetLoadout(_sword, _great, 40);
            Tick(guard: true);
            Tick(guard: true, heavy: next == Attack, roll: next == Roll, heal: next == Heal, swap: next == SwapWeapon);
            State(GuardParry);
            Tick(guard: true); State(next);
            if (next == SwapWeapon) { Tick(3); Assert.AreSame(_great, _brain.Equipment.ActiveWeapon); }
        }

        [Test] public void GuardDrainBreakAndRestagger()
        {
            Tick(guard: true);
            Assert.AreEqual(DamageOutcome.Guarded, Hit(20, 20, parry: false).Outcome);
            Assert.AreEqual(97, _brain.Health.CurrentHealth, .001f);
            Assert.AreEqual(83, _brain.Stamina.CurrentStamina);
            Assert.AreEqual(-2, _brain.Motion.KnockbackVelocityX);
            Tick(2, guard: true);
            Assert.IsTrue(Hit(20, 100).TriggeredGuardBreak);
            Assert.AreEqual(StaggerReason.GuardBreak, ((StaggerState)_brain.CurrentState).Reason);
            Tick(12); Hit(1, 30); Tick(2);
            State(Stagger); Tick(6); State(Locomotion);
        }

        [TestCase(0), TestCase(2)]
        public void BackstabBypassesDefense(int frames)
        {
            Tick(guard: true);
            if (frames > 0) Tick(frames, guard: true);
            Assert.AreEqual(DamageOutcome.Hit, Hit(20, 10, 1).Outcome);
            Assert.AreEqual(80, _brain.Health.CurrentHealth);
            Assert.AreEqual(20, _brain.Poise.CurrentPoise);
        }

        [TestCase(true), TestCase(false)]
        public void HealCommit(bool interrupt)
        {
            Hit(70); Tick(heal: true); Tick(8, roll: true);
            Assert.AreEqual(15 * Frame, _brain.CurrentActionDurationSeconds, .0001f);
            Assert.AreEqual(30, _brain.Health.CurrentHealth);
            if (interrupt) Hit(0, 30);
            Tick();
            Assert.AreEqual(interrupt ? 3 : 2, _brain.RemainingFlasks);
            Assert.AreEqual(interrupt ? 30 : 75, _brain.Health.CurrentHealth);
            State(interrupt ? Stagger : Heal);
            if (interrupt) return;
            Tick(6); State(Locomotion);
            for (int i = 0; i < 2; i++) { Tick(heal: true); Tick(15); }
            Tick(heal: true); State(Locomotion);
        }

        [TestCase(true), TestCase(false)]
        public void DeathAndReset(bool guard)
        {
            if (guard) Tick(guard: true);
            Assert.IsTrue(Hit(1000, 20, parry: false, stop: .1f).TriggeredDeath);
            Tick(10, light: true); State(Dead);
            Assert.AreEqual(DamageOutcome.None, Hit().Outcome);
            _brain.ResetForSandbox(-1); Tick(); State(Locomotion);
            Assert.AreEqual(-1, _brain.FacingSign);
            Assert.AreEqual(100, _brain.Health.CurrentHealth);
            Assert.AreEqual(100, _brain.Stamina.CurrentStamina);
            Assert.AreEqual(30, _brain.Poise.CurrentPoise);
            Assert.AreEqual(3, _brain.RemainingFlasks);
            Assert.AreEqual(0, _brain.ParryCooldownRemaining);
        }
    }

    [TestFixture]
    public sealed class PlayerCombatSpecAssetTests
    {
        [Test] public void SnapshotAssets()
        {
            var step = ScriptableObject.CreateInstance<AttackStepSO>();
            var weapon = ScriptableObject.CreateInstance<WeaponDataSO>();
            var actor = ScriptableObject.CreateInstance<CombatActorConfigSO>();
            var tiers = ScriptableObject.CreateInstance<LoadTierConfigSO>();
            try
            {
                var attack = AttackStepSpec.FromAsset(step);
                Assert.AreEqual(step.TotalFrames, attack.TotalFrames);
                Assert.AreEqual(step.HitboxSize, attack.HitboxSize);
                var spec = WeaponSpec.FromAsset(weapon);
                Assert.AreSame(weapon, spec.SourceAsset);
                Assert.AreEqual(weapon.GuardDamageReduction, spec.GuardDamageReduction);
                Assert.AreEqual(actor.ParryWindowFrames, CombatActorSpec.FromAsset(actor).ParryWindowFrames);
                Assert.AreEqual(tiers.GetSpec(LoadTier.Medium), RollTierTable.FromAsset(tiers).Medium);
            }
            finally
            {
                Object.DestroyImmediate(step);
                Object.DestroyImmediate(weapon);
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(tiers);
            }
        }
    }
}
