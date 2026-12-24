using System;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class StaggerState : PlayerCombatStateBase
    {
        public StaggerState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Stagger;

        public StaggerReason Reason { get; private set; }
        public float RemainingDuration { get; private set; }

        public void Configure(StaggerReason reason, float duration)
        {
            Reason = reason;
            RemainingDuration = duration;
        }

        public void Restart(StaggerReason reason, float duration)
        {
            Configure(reason, Math.Max(RemainingDuration, duration));
            Enter();
        }

        public override void Enter()
        {
            ResetClock();
            StopMoving();
            Brain.NotifyActionStarted("Stagger", true);
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            RemainingDuration = Math.Max(0f, RemainingDuration - effectiveDt);
            if (RemainingDuration <= 1e-6f) Brain.ReturnToLocomotion();
        }
    }
}
