namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class GuardParryState : PlayerCombatStateBase
    {
        public GuardParryState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.GuardParry;

        private bool _fromTap;
        private bool _openedParryWindow;
        private bool _parryEnabled;
        private int _minimumHoldFrames;

        public override bool IsGuardActive => true;
        public override bool IsParryWindowActive => _parryEnabled && CurrentFrame < Brain.Config.ParryWindowFrames;
        public void ConfigureEntry(bool fromTap) => _fromTap = fromTap;

        public override void Enter()
        {
            ResetClock();
            _openedParryWindow = _parryEnabled = _fromTap && Brain.ParryCooldownRemaining <= 0f;
            _minimumHoldFrames = _openedParryWindow ? Brain.Config.ParryWindowFrames : 0;
            Move();
            RefreshAction(true);
        }

        internal void RefreshAction(bool immediate)
        {
            bool shield = Brain.Equipment.IsOffhandActive;
            string action = IsParryWindowActive ? (shield ? "Parry_Shield" : "Parry")
                : (shield ? "Guard_Shield" : "Guard");
            Brain.NotifyActionStarted(action, immediate);
        }

        private void Move()
        {
            if (!IsParryWindowActive) Brain.FaceInput();
            Brain.Motion.SetDesiredMoveVelocity(Brain.CurrentInput.Move.x * Brain.Config.MoveSpeed *
                Brain.Config.GuardMoveSpeedMultiplier);
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            if (_parryEnabled && !IsParryWindowActive)
            {
                _parryEnabled = false;
                if (Brain.CurrentInput.GuardHeld) RefreshAction(false);
            }
            Move();
            Brain.Regenerate(effectiveDt, Brain.Equipment.CurrentRollSpec.StaminaRegenMultiplier *
                Brain.Config.GuardStaminaRegenMultiplier);
            if (!IsParryWindowActive && Brain.TryBufferedAction(false)) return;
            if (!Brain.CurrentInput.GuardHeld && CurrentFrame >= _minimumHoldFrames)
                Brain.ReturnToLocomotion();
        }

        public override void Exit()
        {
            if (_openedParryWindow) Brain.StartParryCooldown();
        }
    }
}
