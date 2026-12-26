namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class LocomotionState : PlayerCombatStateBase
    {
        public LocomotionState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Locomotion;

        private string _action;

        public override void Enter()
        {
            ResetClock();
            RefreshMotion(true);
        }

        internal void RefreshMotion(bool entering)
        {
            float x = Brain.CurrentInput.Move.x;
            bool crouch = Brain.Motion.IsGrounded && Brain.CurrentInput.CrouchHeld;
            Brain.FaceInput();
            float speed = crouch ? Brain.Config.MoveSpeed * Brain.Config.CrouchMoveSpeedMultiplier : Brain.Config.MoveSpeed;
            Brain.Motion.SetDesiredMoveVelocity(x * speed);
            string action = Brain.Motion.IsGrounded
                ? (crouch ? (x != 0f ? "CrouchWalk" : "CrouchIdle") : (x != 0f ? "Run" : "Idle"))
                : (Brain.Motion.CurrentVelocityY < -.5f ? "Fall" : "Jump");
            if (!entering && action == _action) return;
            _action = action;
            Brain.NotifyActionStarted(action, entering);
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            RefreshMotion(false);
            Brain.Regenerate(effectiveDt, Brain.Equipment.CurrentRollSpec.StaminaRegenMultiplier);
            if (!Brain.TryBufferedAction(true) && Brain.Motion.IsGrounded && Brain.CurrentInput.GuardHeld)
                Brain.EnterGuardParry(false);
        }
    }
}
