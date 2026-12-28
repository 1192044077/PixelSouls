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
        public float DurationSeconds => _spec.TotalFrames / PixelConstants.CombatTargetFps;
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
            PrepareVelocity(1f / PixelConstants.CombatTargetFps);
            Brain.NotifyActionStarted("Roll", true);
        }

        // Normalized hip travel sampled every eight source frames from Stand To Roll (9..57).
        private static float Travel(float phase)
        {
            float sample = Math.Clamp(phase, 0f, 1f) * 6f;
            int i = (int)sample;
            float Point(int index) => index switch
            {
                0 => 0f, 1 => .083f, 2 => .335f, 3 => .622f,
                4 => .808f, 5 => .933f, _ => 1f
            };
            return Point(i) + (Point(i + 1) - Point(i)) * (sample - i);
        }

        internal void PrepareVelocity(float dt)
        {
            if (_waitingForOverlapExit || dt <= 0f) return;
            float first = Travel(StateElapsed / DurationSeconds);
            float last = Travel((StateElapsed + dt) / DurationSeconds);
            float distance = _spec.RollSpeed * DurationSeconds * (last - first);
            Brain.Motion.SetOverrideVelocity(_rollDirection * distance / dt);
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            Brain.SetVulnerable(!IsInvulnerable);
            if (CurrentFrame < _spec.TotalFrames) return;

            // Count only time beyond the last roll frame against the escape budget.
            _overlapExitElapsed = Math.Max(0f, StateElapsed - DurationSeconds);
            var pass = Brain.RollPassThrough;
            if (pass != null && pass.IsOverlappingEnemy() && _overlapExitElapsed < MaxOverlapExitSeconds - 1e-6f)
            {
                if (!_waitingForOverlapExit) Brain.NotifyActionStarted("Run", true);
                _waitingForOverlapExit = true;
                int direction = pass.ResolveExitPushDirection(_rollDirection);
                float easeOut = 1f - .5f * _overlapExitElapsed / MaxOverlapExitSeconds;
                // Clear one overlapping body within the existing 0.25 s escape budget.
                float speed = Math.Max(6f, _spec.RollSpeed * .6f);
                Brain.Motion.SetOverrideVelocity(direction * speed * easeOut);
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
