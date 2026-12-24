namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class DeadState : PlayerCombatStateBase
    {
        public DeadState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Dead;

        public override void Enter()
        {
            ResetClock();
            StopMoving();
            Brain.InputBuffer.Clear();
            Brain.SetVulnerable(false);
            Brain.NotifyActionStarted("Dead", true);
        }

        public override void FixedTick(float effectiveDt) { }
    }
}
