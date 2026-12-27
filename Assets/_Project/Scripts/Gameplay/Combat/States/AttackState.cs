using System.Collections.Generic;
using PixelSoul.Core.Combat;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class AttackState : PlayerCombatStateBase
    {
        public AttackState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Attack;

        private readonly List<DamageResult> _results = new List<DamageResult>(16);
        private bool _activeStarted;
        private bool _impactStopped;
        private bool _parried;
        private bool _startedFromCrouch;
        private WeaponSpec _weapon;

        public AttackStepSpec CurrentStep { get; private set; }
        public bool IsHeavy { get; private set; }
        public int ComboIndex { get; private set; }
        public bool IsStealthWindup => _startedFromCrouch && CurrentStep != null && CurrentFrame < CurrentStep.ActiveStartFrame;
        public override bool IsHyperArmorActive => CurrentStep != null && CurrentStep.IsHyperArmorFrame(CurrentFrame);

        internal void Configure(AttackStepSpec step, bool isHeavy, int comboIndex, bool startedFromCrouch = false)
        {
            CurrentStep = step;
            IsHeavy = isHeavy;
            ComboIndex = comboIndex;
            _startedFromCrouch = startedFromCrouch;
        }

        internal void MarkParried() => _parried = true;
        public override void Enter() => BeginStep(CurrentStep, IsHeavy, ComboIndex, _startedFromCrouch);
        public override void Exit() => Brain.Motion.ClearOverrideVelocity();

        public void BeginStep(AttackStepSpec step, bool isHeavy, int comboIndex, bool startedFromCrouch = false)
        {
            Configure(step, isHeavy, comboIndex, startedFromCrouch);
            _weapon = Brain.Equipment.ActiveWeapon;
            _activeStarted = _impactStopped = _parried = false;
            ResetClock();
            StopMoving();
            Brain.FaceInput();
            Brain.NotifyActionStarted(step.AnimationStateName, true);
            if (step.IsActiveFrame(0)) Scan();
        }

        public override void FixedTick(float effectiveDt)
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
            if (Brain.HitboxScanner == null) return;
            var payload = new DamagePayload(_weapon.BaseDamage * CurrentStep.DamageMultiplier,
                _weapon.PoiseDamage * CurrentStep.PoiseDamageMultiplier, CurrentStep.KnockbackImpulse,
                Brain.FacingSign, CurrentStep.HitstopDuration, CurrentStep.CanBeParried, Brain,
                _startedFromCrouch ? DamageSpecial.StealthAttempt : DamageSpecial.None);
            _results.Clear();
            Brain.HitboxScanner.ScanAndApplyDamage(CurrentStep.HitboxOffset, CurrentStep.HitboxSize,
                Brain.FacingSign, in payload, _results);

            // On frame zero, ChangeState queues the stagger until Enter returns.
            // A synchronous defender callback already handled the reaction in that case.
            if (_parried || Brain.CurrentState != this) return;
            bool hit = false;
            float hitstop = CurrentStep.HitstopDuration;
            foreach (var result in _results)
            {
                if (result.TriggeredParry)
                {
                    Brain.OnAttackParried(result.HitstopDuration);
                    return;
                }
                if (result.TriggeredBackstab)
                {
                    Brain.NotifyBackstabLanded();
                    if (result.HitstopDuration > hitstop) hitstop = result.HitstopDuration;
                }
                if (result.Outcome is DamageOutcome.Hit or DamageOutcome.Guarded or
                    DamageOutcome.GuardBroken or DamageOutcome.Dead) hit = true;
            }
            if (hit && !_impactStopped)
            {
                _impactStopped = true;
                Brain.TriggerHitstop(hitstop);
            }
        }

        private bool TryCancel()
        {
            if (CurrentFrame < CurrentStep.ActiveEndFrameExclusive) return false;
            var buffer = Brain.InputBuffer;
            double now = Brain.InputClockTime;
            if (CurrentFrame >= CurrentStep.RollCancelFromFrame)
            {
                if (buffer.TryConsume(InputCommandType.Roll, now) && Brain.TryStartRoll()) return true;
                if (buffer.TryConsume(InputCommandType.SwapWeapon, now) && Brain.TrySwapWeapon())
                    return true;
            }

            if (IsHeavy || CurrentFrame < CurrentStep.ComboCancelFromFrame ||
                CurrentStep.ComboCancelFromFrame >= CurrentStep.TotalFrames) return false;
            bool canLight = ComboIndex + 1 < _weapon.LightComboSteps.Count;
            bool canHeavy = _weapon.HeavyAttackStep != null;
            if (!canLight && !canHeavy) return false;
            var command = buffer.TryConsumeMostRecent(now,
                canLight ? InputCommandType.LightAttack : InputCommandType.None,
                canHeavy ? InputCommandType.HeavyAttack : InputCommandType.None);
            if (command == InputCommandType.None) return false;
            bool heavy = command == InputCommandType.HeavyAttack;
            int index = heavy ? 0 : ComboIndex + 1;
            var step = heavy ? _weapon.HeavyAttackStep : _weapon.LightComboSteps[index];
            if (step == null || !Brain.SpendAction(step.StaminaCost)) return false;
            BeginStep(step, heavy, index, false);
            return true;
        }
    }
}
