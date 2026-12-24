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
        }
    }
}
