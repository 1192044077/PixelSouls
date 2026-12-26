using UnityEngine;

namespace PixelSoul.Data.Combat
{
    [CreateAssetMenu(menuName = "PixelSoul/Combat/Actor Config")]
    public sealed class CombatActorConfigSO : ScriptableObject
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(1f)] private float maxStamina = 100f;
        [SerializeField, Min(0f)] private float staminaRegenPerSecond = 32f;
        [SerializeField, Min(0f)] private float staminaRegenDelay = 0.60f;
        [SerializeField, Min(0f)] private float exhaustedRegenDelay = 1f;
        [SerializeField] private float maxStaminaDebt = -25f;
        [SerializeField, Range(0f, 1f)] private float guardStaminaRegenMultiplier = 0.25f;
        [SerializeField, Min(0f)] private float guardStaminaDrainFactor = 0.85f;
        [SerializeField, Min(1f)] private float maxPoise = 30f;
        [SerializeField, Min(0f)] private float poiseRegenDelay = 3f;
        [SerializeField, Min(0f)] private float poiseRegenPerSecond = 15f;
        [SerializeField, Min(0f)] private float moveSpeed = 4.2f;
        [SerializeField, Range(0f, 1f)] private float guardMoveSpeedMultiplier = 0.45f;
        [SerializeField, Range(0f, 1f)] private float healMoveSpeedMultiplier = 0.25f;
        [SerializeField, Min(0f)] private float knockbackDamping = 18f;
        [SerializeField, Min(1f)] private float maxCarryWeight = 40f;
        [SerializeField, Min(0)] private int maxFlasks = 3;
        [SerializeField, Min(0f)] private float flaskHealAmount = 45f;
        [SerializeField, Min(1)] private int healTotalFrames = 10;
        [SerializeField, Min(0)] private int healApplyFrame = 6;
        [SerializeField, Min(1)] private int parryWindowFrames = 2;
        [SerializeField, Min(0f)] private float parryCooldownSeconds = 0.25f;
        [SerializeField, Min(0f)] private float parryHitstopDuration = 0.12f;
        [SerializeField, Min(0f)] private float staggerDuration = 0.65f;
        [SerializeField, Min(0f)] private float guardBreakStaggerDuration = 1.10f;
        [SerializeField, Min(.1f)] private float jumpVelocity = 9.2f;
        [SerializeField, Min(.1f)] private float gravity = 24f;
        [SerializeField, Min(1f)] private float fallGravityMultiplier = 1.45f;
        [SerializeField, Min(1f)] private float maxFallSpeed = 16f;
        [SerializeField, Min(0f)] private float coyoteTimeSeconds = .08f;
        [SerializeField, Min(.05f)] private float dropThroughDuration = .25f;
        [SerializeField, Min(.5f)] private float hardLandingHeightThreshold = 3.5f;
        [SerializeField, Min(0f)] private float hardLandingRecoveryDuration = .35f;
        [SerializeField, Min(0f)] private float plungeMinAirHeight = .35f;
        [SerializeField, Min(1)] private int plungeWindupFrames = 2;
        [SerializeField, Min(1f)] private float plungeFallSpeed = 14.5f;
        [SerializeField, Min(0f)] private float plungeStaminaCost = 20f;
        [SerializeField, Range(0f, 1f)] private float crouchMoveSpeedMultiplier = 0.45f;
        [SerializeField, Min(1)] private int swapSheathFrames = 3;
        [SerializeField, Min(1)] private int swapDrawFrames = 3;
        [SerializeField, Min(0f)] private float airAttackStaminaCost = 14f;

        public float CrouchMoveSpeedMultiplier => crouchMoveSpeedMultiplier;
        public int SwapSheathFrames => swapSheathFrames;
        public int SwapDrawFrames => swapDrawFrames;
        public float AirAttackStaminaCost => airAttackStaminaCost;

        public float JumpVelocity => jumpVelocity;
        public float Gravity => gravity;
        public float FallGravityMultiplier => fallGravityMultiplier;
        public float MaxFallSpeed => maxFallSpeed;
        public float CoyoteTimeSeconds => coyoteTimeSeconds;
        public float DropThroughDuration => dropThroughDuration;
        public float HardLandingHeightThreshold => hardLandingHeightThreshold;
        public float HardLandingRecoveryDuration => hardLandingRecoveryDuration;
        public float PlungeMinAirHeight => plungeMinAirHeight;
        public int PlungeWindupFrames => plungeWindupFrames;
        public float PlungeFallSpeed => plungeFallSpeed;
        public float PlungeStaminaCost => plungeStaminaCost;
        public float MaxHealth => maxHealth;
        public float MaxStamina => maxStamina;
        public float StaminaRegenPerSecond => staminaRegenPerSecond;
        public float StaminaRegenDelay => staminaRegenDelay;
        public float ExhaustedRegenDelay => exhaustedRegenDelay;
        public float MaxStaminaDebt => maxStaminaDebt;
        public float GuardStaminaRegenMultiplier => guardStaminaRegenMultiplier;
        public float GuardStaminaDrainFactor => guardStaminaDrainFactor;
        public float MaxPoise => maxPoise;
        public float PoiseRegenDelay => poiseRegenDelay;
        public float PoiseRegenPerSecond => poiseRegenPerSecond;
        public float MoveSpeed => moveSpeed;
        public float GuardMoveSpeedMultiplier => guardMoveSpeedMultiplier;
        public float HealMoveSpeedMultiplier => healMoveSpeedMultiplier;
        public float KnockbackDamping => knockbackDamping;
        public float MaxCarryWeight => maxCarryWeight;
        public int MaxFlasks => maxFlasks;
        public float FlaskHealAmount => flaskHealAmount;
        public int HealTotalFrames => healTotalFrames;
        public int HealApplyFrame => healApplyFrame;
        public int ParryWindowFrames => parryWindowFrames;
        public float ParryCooldownSeconds => parryCooldownSeconds;
        public float ParryHitstopDuration => parryHitstopDuration;
        public float StaggerDuration => staggerDuration;
        public float GuardBreakStaggerDuration => guardBreakStaggerDuration;

        private static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, Finite(maxHealth));
            maxStamina = Mathf.Max(1f, Finite(maxStamina));
            staminaRegenPerSecond = Mathf.Max(0f, Finite(staminaRegenPerSecond));
            staminaRegenDelay = Mathf.Max(0f, Finite(staminaRegenDelay));
            exhaustedRegenDelay = Mathf.Max(staminaRegenDelay, Finite(exhaustedRegenDelay));
            maxStaminaDebt = Mathf.Min(0f, Finite(maxStaminaDebt));
            guardStaminaRegenMultiplier = Mathf.Clamp01(Finite(guardStaminaRegenMultiplier));
            guardStaminaDrainFactor = Mathf.Max(0f, Finite(guardStaminaDrainFactor));
            maxPoise = Mathf.Max(1f, Finite(maxPoise));
            poiseRegenDelay = Mathf.Max(0f, Finite(poiseRegenDelay));
            poiseRegenPerSecond = Mathf.Max(0f, Finite(poiseRegenPerSecond));
            moveSpeed = Mathf.Max(0f, Finite(moveSpeed));
            guardMoveSpeedMultiplier = Mathf.Clamp01(Finite(guardMoveSpeedMultiplier));
            healMoveSpeedMultiplier = Mathf.Clamp01(Finite(healMoveSpeedMultiplier));
            knockbackDamping = Mathf.Max(0f, Finite(knockbackDamping));
            maxCarryWeight = Mathf.Max(1f, Finite(maxCarryWeight));
            maxFlasks = Mathf.Max(0, maxFlasks);
            flaskHealAmount = Mathf.Max(0f, Finite(flaskHealAmount));
            healTotalFrames = Mathf.Max(1, healTotalFrames);
            healApplyFrame = Mathf.Clamp(healApplyFrame, 0, healTotalFrames - 1);
            parryWindowFrames = Mathf.Max(1, parryWindowFrames);
            parryCooldownSeconds = Mathf.Max(0f, Finite(parryCooldownSeconds));
            parryHitstopDuration = Mathf.Max(0f, Finite(parryHitstopDuration));
            staggerDuration = Mathf.Max(0f, Finite(staggerDuration));
            guardBreakStaggerDuration = Mathf.Max(0f, Finite(guardBreakStaggerDuration));
            jumpVelocity = Mathf.Max(.1f, Finite(jumpVelocity));
            gravity = Mathf.Max(.1f, Finite(gravity));
            fallGravityMultiplier = Mathf.Max(1f, Finite(fallGravityMultiplier));
            maxFallSpeed = Mathf.Max(1f, Finite(maxFallSpeed));
            coyoteTimeSeconds = Mathf.Max(0f, Finite(coyoteTimeSeconds));
            dropThroughDuration = Mathf.Max(.05f, Finite(dropThroughDuration));
            hardLandingHeightThreshold = Mathf.Max(.5f, Finite(hardLandingHeightThreshold));
            hardLandingRecoveryDuration = Mathf.Max(0f, Finite(hardLandingRecoveryDuration));
            plungeMinAirHeight = Mathf.Max(0f, Finite(plungeMinAirHeight));
            plungeWindupFrames = Mathf.Max(1, plungeWindupFrames);
            plungeFallSpeed = Mathf.Max(1f, Finite(plungeFallSpeed));
            plungeStaminaCost = Mathf.Max(0f, Finite(plungeStaminaCost));
            crouchMoveSpeedMultiplier = Mathf.Clamp01(Finite(crouchMoveSpeedMultiplier));
            swapSheathFrames = Mathf.Max(1, swapSheathFrames);
            swapDrawFrames = Mathf.Max(1, swapDrawFrames);
            airAttackStaminaCost = Mathf.Max(0f, Finite(airAttackStaminaCost));
        }
    }
}
