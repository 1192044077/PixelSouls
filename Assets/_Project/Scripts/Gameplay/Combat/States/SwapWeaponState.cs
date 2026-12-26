using PixelSoul.Core;
using PixelSoul.Core.Combat;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class SwapWeaponState : PlayerCombatStateBase
    {
        private bool _swapped;
        public override CombatStateId StateId => CombatStateId.SwapWeapon;
        public float PhaseDurationSeconds => (_swapped ? Brain.Config.SwapDrawFrames : Brain.Config.SwapSheathFrames)
            / PixelConstants.CombatTargetFps;

        public SwapWeaponState(PlayerCombatBrain brain) : base(brain) { }

        public override void Enter()
        {
            ResetClock();
            _swapped = false;
            Brain.Motion.ClearOverrideVelocity();
            Brain.NotifyActionStarted("Sheath", true);
        }

        public override void FixedTick(float effectiveDt)
        {
            Brain.Motion.SetDesiredMoveVelocity(Brain.CurrentInput.Move.x * Brain.Config.MoveSpeed * .45f);
            Brain.Regenerate(effectiveDt, Brain.Equipment.CurrentRollSpec.StaminaRegenMultiplier);
            AdvanceClock(effectiveDt);

            int sheath = Brain.Config.SwapSheathFrames;
            int total = sheath + Brain.Config.SwapDrawFrames;
            if (!_swapped && CurrentFrame >= sheath)
            {
                _swapped = true;
                Brain.PerformWeaponSwap();
                Brain.NotifyActionStarted("Draw", true);
            }
            if (_swapped && CurrentFrame >= total - 1 &&
                Brain.InputBuffer.TryConsume(InputCommandType.Roll, Brain.InputClockTime) && Brain.TryStartRoll())
                return;
            if (CurrentFrame >= total) Brain.ReturnToLocomotion();
        }
    }
}
