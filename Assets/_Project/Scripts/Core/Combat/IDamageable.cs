namespace PixelSoul.Core.Combat
{
    public enum DamageOutcome
    {
        None = 0, Hit = 1, Guarded = 2, GuardBroken = 3, Parried = 4, Invulnerable = 5, Dead = 6
    }

    public enum DamageSpecial : byte
    {
        None = 0, StealthAttempt = 1, Backstab = 2, Execution = 3
    }

    public readonly struct DamagePayload
    {
        public readonly float HealthDamage;
        public readonly float PoiseDamage;
        public readonly float KnockbackImpulse;
        public readonly int AttackDirection;
        public readonly float HitstopDuration;
        public readonly bool CanBeParried;
        public readonly object Source;
        public readonly DamageSpecial Special;

        public DamagePayload(float healthDamage, float poiseDamage, float knockbackImpulse,
            int attackDirection, float hitstopDuration, bool canBeParried, object source = null,
            DamageSpecial special = DamageSpecial.None)
        {
            HealthDamage = Sanitize(healthDamage);
            PoiseDamage = Sanitize(poiseDamage);
            KnockbackImpulse = Sanitize(knockbackImpulse);
            AttackDirection = attackDirection < 0 ? -1 : 1;
            HitstopDuration = Sanitize(hitstopDuration);
            CanBeParried = canBeParried;
            Source = source;
            Special = special;
        }

        internal static float Sanitize(float value) => value > 0f && value <= float.MaxValue ? value : 0f;
    }

    public readonly struct DamageResult
    {
        public readonly DamageOutcome Outcome;
        public readonly float AppliedHealthDamage;
        public readonly float AppliedPoiseDamage;
        public readonly float StaminaDrain;
        public readonly float HitstopDuration;
        public readonly DamageSpecial Special;
        public bool TriggeredParry => Outcome == DamageOutcome.Parried;
        public readonly bool TriggeredStagger;
        public bool TriggeredGuardBreak => Outcome == DamageOutcome.GuardBroken;
        public bool TriggeredDeath => Outcome == DamageOutcome.Dead;
        public bool TriggeredBackstab => Special == DamageSpecial.Backstab;
        public bool TriggeredExecution => Special == DamageSpecial.Execution;

        private DamageResult(DamageOutcome outcome, float health = 0f, float poise = 0f,
            float drain = 0f, float hitstop = 0f, bool stagger = false, DamageSpecial special = DamageSpecial.None)
        {
            Outcome = outcome;
            AppliedHealthDamage = DamagePayload.Sanitize(health);
            AppliedPoiseDamage = DamagePayload.Sanitize(poise);
            StaminaDrain = DamagePayload.Sanitize(drain);
            HitstopDuration = DamagePayload.Sanitize(hitstop);
            TriggeredStagger = stagger;
            Special = special;
        }

        public static DamageResult None() => default;
        public static DamageResult Invulnerable() => new(DamageOutcome.Invulnerable);
        public static DamageResult Parried(float hitstopDuration)
            => new(DamageOutcome.Parried, hitstop: hitstopDuration);

        public static DamageResult Hit(float healthDamage, float poiseDamage, float hitstopDuration,
            bool triggeredStagger = false, DamageSpecial special = DamageSpecial.None)
            => new(DamageOutcome.Hit, healthDamage, poiseDamage, hitstop: hitstopDuration, stagger: triggeredStagger, special: special);

        public static DamageResult Guarded(float healthDamage, float staminaDrain, float hitstopDuration)
            => new(DamageOutcome.Guarded, healthDamage, drain: staminaDrain, hitstop: hitstopDuration);

        public static DamageResult GuardBroken(float healthDamage, float staminaDrain, float hitstopDuration)
            => new(DamageOutcome.GuardBroken, healthDamage, drain: staminaDrain, hitstop: hitstopDuration, stagger: true);

        public static DamageResult ShieldBlock(float healthDamage, float poiseDamage, float hitstop, bool broken)
            => new(broken ? DamageOutcome.GuardBroken : DamageOutcome.Guarded,
                healthDamage, poiseDamage, hitstop: hitstop, stagger: broken);

        public static DamageResult Dead(float healthDamage, float poiseDamage, float hitstopDuration,
            float staminaDrain = 0f, DamageSpecial special = DamageSpecial.None)
            => new(DamageOutcome.Dead, healthDamage, poiseDamage, staminaDrain, hitstopDuration, special: special);
    }

    public interface IDamageable
    {
        bool CanReceiveDamage { get; }
        DamageResult ApplyDamage(in DamagePayload payload);
    }
}
