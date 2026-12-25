using System.Collections.Generic;
using PixelSoul.Core.Combat;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class PlungeAttackState : PlayerCombatStateBase
    {
        private enum Phase { Windup, Diving, Landing }
        private readonly List<DamageResult> _results = new(16);
        private readonly AttackStepSpec _fallback = CombatEvents.CreateDefaultPlungeStep();
        private Phase _phase;
        private WeaponSpec _weapon;
        private bool _activeStarted, _impactStopped;
        public AttackStepSpec CurrentStep { get; private set; }
        public float LandingDuration => _phase == Phase.Landing ? CurrentStep.DurationSeconds : 0f;
        public override CombatStateId StateId => CombatStateId.PlungeAttack;

        public PlungeAttackState(PlayerCombatBrain brain) : base(brain) { }

        public override void Enter()
        {
            ResetClock();
            StopMoving();
            _phase = Phase.Windup;
            _activeStarted = _impactStopped = false;
            Brain.Motion.SetVerticalOverride(0f);
            Brain.NotifyActionStarted("PlungeWindup", true);
        }

        public override void Exit()
        {
            Brain.Motion.ClearVerticalOverride();
            Brain.Motion.ClearOverrideVelocity();
        }

        public override void FixedTick(float effectiveDt)
        {
            if (_phase == Phase.Landing)
            {
                AdvanceLanding(effectiveDt);
                return;
            }
            if (Brain.Motion.IsGrounded)
            {
                Brain.Motion.ClearVerticalOverride();
                ResetClock();
                _phase = Phase.Landing;
                _weapon = Brain.Equipment.ActiveWeapon;
                CurrentStep = _weapon?.PlungeAttackStep ?? _fallback;
                Brain.NotifyActionStarted(CurrentStep.AnimationStateName, true);
                if (CurrentStep.IsActiveFrame(0)) Scan();
                return;
            }

            AdvanceClock(effectiveDt);
            if (_phase == Phase.Diving)
            {
                if (StateElapsed > 4f) Brain.ReturnToLocomotion();
                return;
            }
            if (CurrentFrame < Brain.Config.PlungeWindupFrames) return;
            _phase = Phase.Diving;
            ResetClock();
            Brain.Motion.SetVerticalOverride(-Brain.Config.PlungeFallSpeed);
            Brain.NotifyActionStarted("PlungeFall", true);
        }

        private bool TryCancel() => Brain.Motion.IsGrounded && CurrentFrame >= CurrentStep.RollCancelFromFrame &&
            Brain.InputBuffer.TryConsume(InputCommandType.Roll, Brain.InputClockTime) && Brain.TryStartRoll();

        private void AdvanceLanding(float effectiveDt)
        {
            if (TryCancel()) return;
            int before = CurrentFrame;
            AdvanceClock(effectiveDt);
            int end = CurrentFrame;

            // Sample every crossed active frame, including a whole window inside a long tick.
            // Within a frame keep polling for targets that just entered the box.
            int first = before == end ? end : before + 1;
            for (int frame = System.Math.Max(first, CurrentStep.ActiveStartFrame);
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
            if (!CurrentStep.IsActiveFrame(end)) StopMoving();
            if (TryCancel()) return;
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
            Brain.Motion.SetOverrideVelocity(CurrentStep.ForwardLungeSpeed * Brain.FacingSign);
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
