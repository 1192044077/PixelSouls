namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class HealState : PlayerCombatStateBase
    {
        public HealState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Heal;

        private bool _applied;

        public override void Enter()
        {
            ResetClock();
            _applied = false;
            Brain.NotifyActionStarted("Heal", true);
            UpdateHeal();
        }

        private void UpdateHeal()
        {
            Brain.Motion.SetDesiredMoveVelocity(Brain.CurrentInput.Move.x * Brain.Config.MoveSpeed *
                Brain.Config.HealMoveSpeedMultiplier);
            if (_applied || CurrentFrame < Brain.Config.HealApplyFrame) return;
            _applied = true;
            Brain.UseFlask();
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            UpdateHeal();
            if (CurrentFrame >= Brain.Config.HealTotalFrames) Brain.ReturnToLocomotion();
        }
    }
}
