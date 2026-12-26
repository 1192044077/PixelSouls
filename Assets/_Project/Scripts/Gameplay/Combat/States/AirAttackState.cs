using System;
using System.Collections.Generic;
using PixelSoul.Core.Combat;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class AirAttackState : PlayerCombatStateBase
    {
        private readonly List<DamageResult> _results = new(16);
        private WeaponSpec _weapon;
        private bool _activeStarted, _impactStopped;

        public AttackStepSpec CurrentStep { get; private set; }
        public override CombatStateId StateId => CombatStateId.AirAttack;

        public AirAttackState(PlayerCombatBrain brain) : base(brain) { }

        public void Configure(AttackStepSpec step) => CurrentStep = step;

        public override void Enter()
        {
            ResetClock();
            _weapon = Brain.Equipment.ActiveWeapon;
            CurrentStep ??= CombatEvents.CreateDefaultAirAttackStep(_weapon?.Archetype ?? Data.Combat.WeaponArchetype.StraightSword);
            _activeStarted = _impactStopped = false;
            Brain.FaceInput();
            // Gently cushion fast descent at slash onset so the aerial cleave feels responsive before falling.
            if (Brain.Motion.CurrentVelocityY < -3.5f)
            {
                Brain.Motion.SetVerticalOverride(-3.5f);
                Brain.Motion.ClearVerticalOverride();
            }
            Brain.NotifyActionStarted(CurrentStep.AnimationStateName, true);
            if (CurrentStep.IsActiveFrame(0)) Scan();
        }

        public override void Exit() => Brain.Motion.ClearOverrideVelocity();

        public override void FixedTick(float effectiveDt)
        {
            if (Brain.Motion.IsGrounded)
            {
                Brain.ReturnToLocomotion();
                return;
            }
            Brain.Motion.SetDesiredMoveVelocity(Brain.CurrentInput.Move.x * Brain.Config.MoveSpeed * .65f);
            int before = CurrentFrame;
            AdvanceClock(effectiveDt);
            int end = CurrentFrame;
            int first = before == end ? end : before + 1;
            for (int frame = Math.Max(first, CurrentStep.ActiveStartFrame);
                 frame <= end && frame < CurrentStep.ActiveEndFrameExclusive; frame++)
            {
                CurrentFrame = frame;
                Scan();
                if (Brain.CurrentState != this) return;
                if (Brain.Motion.IsFrozenByHitstop)
                {
                    if (frame != end) SeekFrame(frame);
                    return;
                }
            }
            CurrentFrame = end;
            if (CurrentFrame >= CurrentStep.TotalFrames) Brain.ReturnToLocomotion();
        }

        private void Scan()
        {
            if (!_activeStarted)
            {
                _activeStarted = true;
                Brain.HitboxScanner?.BeginSwing();
                Brain.NotifySlashVfx(CurrentStep.SlashVfxId);
            }
            if (Brain.HitboxScanner == null || _weapon == null) return;
            var payload = new DamagePayload(_weapon.BaseDamage * CurrentStep.DamageMultiplier,
                _weapon.PoiseDamage * CurrentStep.PoiseDamageMultiplier, CurrentStep.KnockbackImpulse,
                Brain.FacingSign, CurrentStep.HitstopDuration, CurrentStep.CanBeParried, Brain);
            _results.Clear();
            Brain.HitboxScanner.ScanAndApplyDamage(CurrentStep.HitboxOffset, CurrentStep.HitboxSize,
                Brain.FacingSign, in payload, _results);
            if (Brain.CurrentState != this) return;
            bool hit = false;
            foreach (var result in _results)
            {
                if (result.TriggeredParry)
                {
                    Brain.OnAttackParried(result.HitstopDuration);
                    return;
                }
                if (result.Outcome is DamageOutcome.Hit or DamageOutcome.Guarded or
                    DamageOutcome.GuardBroken or DamageOutcome.Dead) hit = true;
            }
            if (hit && !_impactStopped)
            {
                _impactStopped = true;
                Brain.TriggerHitstop(CurrentStep.HitstopDuration);
            }
        }
    }
}
