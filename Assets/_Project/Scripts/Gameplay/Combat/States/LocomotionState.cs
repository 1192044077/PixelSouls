namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class LocomotionState : PlayerCombatStateBase
    {
        public LocomotionState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Locomotion;

        private bool _running;

        public override void Enter()
        {
            ResetClock();
            Move(true);
        }

        private void Move(bool entering)
        {
            float x = Brain.CurrentInput.Move.x;
            Brain.FaceInput();
            Brain.Motion.SetDesiredMoveVelocity(x * Brain.Config.MoveSpeed);
            if (!entering && _running == (x != 0f)) return;
            _running = x != 0f;
            Brain.NotifyActionStarted(_running ? "Run" : "Idle", entering);
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            Move(false);
            Brain.Regenerate(effectiveDt, Brain.Equipment.CurrentRollSpec.StaminaRegenMultiplier);
            if (!Brain.TryBufferedAction(true) && Brain.CurrentInput.GuardHeld)
                Brain.EnterGuardParry(false);
        }
    }
}
