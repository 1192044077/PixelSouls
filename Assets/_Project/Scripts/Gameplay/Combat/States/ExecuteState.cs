using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class ExecuteState : PlayerCombatStateBase
    {
        public const int TotalFrames = 14;
        public const int ImpactFrame = 5;
        public const float DamageMultiplier = 2.6f;
        public const float GreatswordDamageMultiplier = 2.1f;
        public const float PoiseMultiplier = 2.5f;
        public const float HitstopDuration = 0.14f;

        public static float GetDamageMultiplier(WeaponSpec weapon)
            => weapon != null && weapon.Archetype == WeaponArchetype.Greatsword
                ? GreatswordDamageMultiplier : DamageMultiplier;

        private IExecutableTarget _target;
        private int _facingSign = 1;
        private bool _impactApplied;

        public ExecuteState(PlayerCombatBrain brain) : base(brain) { }
        public override CombatStateId StateId => CombatStateId.Execute;
        public override bool IsInvulnerable => true;
        public float DurationSeconds => TotalFrames / PixelConstants.CombatTargetFps;

        internal void Configure(IExecutableTarget target, int facingSign)
        {
            _target = target;
            _facingSign = facingSign < 0 ? -1 : 1;
        }

        public override void Enter()
        {
            ResetClock();
            StopMoving();
            _impactApplied = false;
            if (_target == null || !_target.IsExecutable)
            {
                _target = null;
                Brain.ReturnToLocomotion();
                return;
            }

            if (Brain.Motion.SetFacing(_facingSign)) Brain.NotifyFacingChanged();
            Brain.ExecutionProvider?.AlignForExecution(_target, _facingSign);
            if (!_target.TryBeginExecution(_facingSign, DurationSeconds))
            {
                _target = null;
                Brain.ReturnToLocomotion();
                return;
            }

            Brain.SetVulnerable(false);
            Brain.NotifyExecutionStarted();
            Brain.NotifyActionStarted("Execute", true);
        }

        public override void FixedTick(float effectiveDt)
        {
            if (_target == null)
            {
                Brain.ReturnToLocomotion();
                return;
            }

            AdvanceClock(effectiveDt);
            if (!_impactApplied && CurrentFrame >= ImpactFrame)
            {
                _impactApplied = true;
                var weapon = Brain.Equipment.ActiveWeapon;
                float baseDmg = weapon != null ? weapon.BaseDamage : 22f;
                float basePoise = weapon != null ? weapon.PoiseDamage : 18f;
                var payload = new DamagePayload(
                    baseDmg * GetDamageMultiplier(weapon),
                    basePoise * PoiseMultiplier,
                    0f,
                    _facingSign,
                    HitstopDuration,
                    canBeParried: false,
                    source: Brain,
                    special: DamageSpecial.Execution);
                _target.ApplyExecutionDamage(in payload);
                Brain.TriggerHitstop(HitstopDuration);
                return;
            }

            if (CurrentFrame >= TotalFrames)
                Brain.ReturnToLocomotion();
        }

        public override void Exit()
        {
            var target = _target;
            _target = null;
            target?.EndExecution(cancelled: !_impactApplied);
            Brain.Motion.ClearOverrideVelocity();
            Brain.SetVulnerable(!Brain.Health.IsDead);
        }
    }
}
