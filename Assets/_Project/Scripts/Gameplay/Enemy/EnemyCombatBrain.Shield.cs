using System;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;

namespace PixelSoul.Gameplay.Enemy
{
    public sealed partial class EnemyCombatBrain
    {
        private readonly AttackStepSpec _bash;
        private readonly float _shieldReduction, _shieldPoiseMultiplier, _bashRange;
        private bool _lastWasBash;
        private double _turnDelay;

        public bool IsShieldRaised => CurrentStateId is ShieldAdvance or ShieldGuard;

        private void TrackShield(float dx, float dt)
        {
            // Let a roll through the shield expose the back before the warden can pivot.
            if (IsShieldRaised && dx * FacingSign < 0f)
            {
                if (CurrentStateId != ShieldGuard) Enter(ShieldGuard, "Guard_Shield");
                _turnDelay += dt;
                if (_turnDelay * PixelConstants.CombatTargetFps + 1e-6 < 7) return;
                Enter(ShieldGuard, "Guard_Shield");
            }
            _turnDelay = 0;
            Face(dx);
            if (Math.Abs(dx) > _range)
            {
                if (CurrentStateId != ShieldAdvance) Enter(ShieldAdvance, "Shield_Walk");
                Motion.SetDesiredMoveVelocity(FacingSign * _speed);
                return;
            }
            if (CurrentStateId != ShieldGuard)
            {
                Enter(ShieldGuard, "Guard_Shield");
                return;
            }
            if (CurrentStateFrame < 8 || AttackCooldownRemaining > 0f) return;
            _lastWasBash = !_lastWasBash && Math.Abs(dx) <= _bashRange;
            if (_lastWasBash) BeginSwing(_bash, dx);
            else StartSwing(_nextPattern, dx);
        }

        private DamageResult BlockWithShield(in DamagePayload payload)
        {
            float hp = Health.ApplyDamage(payload.HealthDamage * (1f - _shieldReduction));
            float shieldPoise = payload.PoiseDamage * _shieldPoiseMultiplier;
            bool broken = !Health.IsDead && Poise.ApplyPoiseDamage(shieldPoise);
            if (Health.IsDead)
            {
                Motion.ResetMotion(FacingSign);
                VulnerabilityChanged?.Invoke(false);
                Enter(Dead, "Dead");
            }
            else if (broken) Enter(Stagger, "Stagger_Break", StaggerReason.GuardBreak);
            float stop = payload.HitstopDuration;
            var result = Health.IsDead ? DamageResult.Dead(hp, 0f, stop)
                : DamageResult.ShieldBlock(hp, shieldPoise, stop, broken);
            Hitstop(stop);
            OnDamaged?.Invoke(result);
            return result;
        }
    }
}
