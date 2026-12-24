using System;
using PixelSoul.Core;
using PixelSoul.Core.Combat;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class RollState : PlayerCombatStateBase
    {
        public RollState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Roll;

        private const float MaxOverlapExitSeconds = .25f;
        private RollTierSpec _spec;
        private int _rollDirection;
        private bool _waitingForOverlapExit;
        private float _overlapExitElapsed;

        public override bool IsInvulnerable => !_waitingForOverlapExit &&
            CurrentFrame >= _spec.IFrameStartFrame && CurrentFrame < _spec.IFrameEndFrame;

        public override void Enter()
        {
            ResetClock();
            _spec = Brain.Equipment.CurrentRollSpec;
            _waitingForOverlapExit = false;
            _overlapExitElapsed = 0f;
            Brain.FaceInput();
            _rollDirection = Brain.FacingSign;
            Brain.RollPassThrough?.SetPassThrough(true);
            Brain.SetVulnerable(!IsInvulnerable);
            Brain.Motion.SetOverrideVelocity(_spec.RollSpeed * _rollDirection);
            Brain.NotifyActionStarted("Roll", true);
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            Brain.SetVulnerable(!IsInvulnerable);
            if (CurrentFrame < _spec.TotalFrames) return;

            // Count only time beyond the last roll frame against the escape budget.
            _overlapExitElapsed = Math.Max(0f, StateElapsed - _spec.TotalFrames / PixelConstants.CombatTargetFps);
            var pass = Brain.RollPassThrough;
            if (pass != null && pass.IsOverlappingEnemy() && _overlapExitElapsed < MaxOverlapExitSeconds - 1e-6f)
            {
                _waitingForOverlapExit = true;
                int direction = pass.ResolveExitPushDirection(_rollDirection);
                Brain.Motion.SetOverrideVelocity(direction * _spec.RollSpeed * .6f);
                return;
            }
            Brain.ReturnToLocomotion();
        }

        public override void Exit()
        {
            Brain.RollPassThrough?.SetPassThrough(false);
            Brain.Motion.ClearOverrideVelocity();
            Brain.SetVulnerable(!Brain.Health.IsDead);
        }
    }
}
