using System;
using PixelSoul.Core;
using PixelSoul.Core.StateMachine;

namespace PixelSoul.Gameplay.Combat.States
{
    public abstract class PlayerCombatStateBase : IState
    {
        protected PlayerCombatStateBase(PlayerCombatBrain brain) => Brain = brain;
        protected PlayerCombatBrain Brain { get; }
        public abstract CombatStateId StateId { get; }
        public int CurrentFrame { get; protected set; }
        public virtual bool IsInvulnerable => false;
        public virtual bool IsHyperArmorActive => false;
        public virtual bool IsGuardActive => false;
        public virtual bool IsParryWindowActive => false;
        protected float StateElapsed { get; set; }
        private double _elapsed;

        protected void ResetClock()
        {
            _elapsed = StateElapsed = 0f;
            CurrentFrame = 0;
        }

        protected void AdvanceClock(float effectiveDt)
        {
            // Accumulate at double precision even when FixedUpdate runs at 50 Hz.
            _elapsed += effectiveDt;
            StateElapsed = (float)_elapsed;
            CurrentFrame = (int)Math.Floor((double)StateElapsed * PixelConstants.CombatTargetFps + 1e-6);
        }

        protected void SeekFrame(int frame)
        {
            _elapsed = (double)frame / PixelConstants.CombatTargetFps;
            StateElapsed = (float)_elapsed;
            CurrentFrame = frame;
        }

        protected void StopMoving()
        {
            Brain.Motion.SetDesiredMoveVelocity(0f);
            Brain.Motion.ClearOverrideVelocity();
        }

        public virtual void Enter() => ResetClock();
        public virtual void Tick(float deltaTime) { }
        public abstract void FixedTick(float effectiveDt);
        public virtual void Exit() { }
    }
}
