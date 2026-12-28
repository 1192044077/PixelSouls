using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelSoul.Data.Combat
{
    public enum EnemyAntiCheeseMode { None = 0, RangedThrow = 1, RetreatToAnchor = 2 }

    [CreateAssetMenu(menuName = "PixelSoul/Combat/Enemy Config")]
    public sealed class EnemyConfigSO : ScriptableObject
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = "废墟哨兵";
        [SerializeField] private AttackStepSO shieldBash;
        [SerializeField, Range(0f, 1f)] private float shieldReduction = .85f;
        [SerializeField, Range(0f, 1f)] private float shieldPoiseMultiplier = .65f;
        [SerializeField, Min(0f)] private float bashRange = 1.15f;
        public AttackStepSO ShieldBash => shieldBash;
        public float ShieldReduction => shieldReduction;
        public float ShieldPoiseMultiplier => shieldPoiseMultiplier;
        public float BashRange => bashRange;
        [SerializeField] private AttackStepSO comboOpener;
        [SerializeField] private AttackStepSO comboFinisher;
        [SerializeField] private AttackStepSO comboMiddle;
        [SerializeField] private AttackStepSO rushAttack;
        [SerializeField] private AttackStepSO thrustAttack;
        [SerializeField] private AttackStepSO awakening, forwardCut, counterCut, risingCut, groundWave;
        public AttackStepSO Awakening => awakening;
        public AttackStepSO ForwardCut => forwardCut;
        public AttackStepSO CounterCut => counterCut;
        public AttackStepSO RisingCut => risingCut;
        public AttackStepSO GroundWave => groundWave;
        public AttackStepSO ComboMiddle => comboMiddle;
        public AttackStepSO RushAttack => rushAttack;
        public AttackStepSO ThrustAttack => thrustAttack;
        public AttackStepSO ComboOpener => comboOpener;
        public AttackStepSO ComboFinisher => comboFinisher;
        [SerializeField] private bool chainAttackPatterns;
        public bool ChainAttackPatterns => chainAttackPatterns;
        [SerializeField] private AttackStepSO[] attackPatterns = Array.Empty<AttackStepSO>();
        [SerializeField, Min(1f)] private float maxHealth = 120f;
        [SerializeField, Min(1f)] private float maxPoise = 42f;
        [SerializeField, Min(0f)] private float poiseRegenDelay = 3.5f;
        [SerializeField, Min(0f)] private float poiseRegenPerSecond = 12f;
        [SerializeField, Min(0f)] private float moveSpeed = 2.4f;
        [SerializeField, Min(0f)] private float detectRange = 7.5f;
        [SerializeField, Min(0f)] private float attackRange = 1.65f;
        [SerializeField, Min(0f)] private float preferredSpacing = 1.35f;
        [SerializeField, Min(0f)] private float baseDamage = 20f;
        [SerializeField, Min(0f)] private float basePoiseDamage = 20f;
        [SerializeField, Min(0f)] private float staggerDuration = 2.20f;
        [SerializeField, Min(0f)] private float parriedStaggerDuration = 2.40f;
        [SerializeField, Min(1f)] private float parriedDamageMultiplier = 1.50f;
        [SerializeField, Min(1f)] private float poiseBreakDamageMultiplier = 1.25f;
        [SerializeField, Min(1f)] private float backstabDamageMultiplier = 1.75f;
        [SerializeField, Min(1f)] private float backstabPoiseMultiplier = 1.60f;
        [SerializeField, Min(0f)] private float knockdownDuration = 1.90f;
        [SerializeField, Min(0f)] private float getUpDuration = 2.20f;
        [SerializeField] private bool canBeExecuted = true;
        [SerializeField] private bool isBossFlatArenaOnly = false;
        [SerializeField] private EnemyAntiCheeseMode antiCheeseMode = EnemyAntiCheeseMode.RangedThrow;
        [SerializeField, Min(0f)] private float verticalCheeseThreshold = 1.25f;
        [SerializeField, Min(0f)] private float verticalCheeseGraceSeconds = .65f;
        [SerializeField, Min(0f)] private float throwRange = 9.5f;
        [SerializeField, Min(0f)] private float throwCooldownSeconds = 2.2f;
        [SerializeField, Min(1)] private int throwWindupFrames = 6;
        [SerializeField, Min(1)] private int throwRecoveryFrames = 5;
        [SerializeField, Min(.1f)] private float throwProjectileSpeed = 8.5f;
        [SerializeField, Min(0f)] private float throwDamage = 14f;
        [SerializeField, Min(0f)] private float throwPoiseDamage = 12f;
        [SerializeField, Min(0f)] private float retreatArriveTolerance = .25f;
        [SerializeField, Min(0f)] private float crouchFrontDetectRange = 3.6f;
        [SerializeField, Min(0f)] private float crouchBackDetectRange = 0.95f;

        public float CrouchFrontDetectRange => crouchFrontDetectRange;
        public float CrouchBackDetectRange => crouchBackDetectRange;

        public bool IsBossFlatArenaOnly => isBossFlatArenaOnly;
        public EnemyAntiCheeseMode AntiCheeseMode => antiCheeseMode;
        public float VerticalCheeseThreshold => verticalCheeseThreshold;
        public float VerticalCheeseGraceSeconds => verticalCheeseGraceSeconds;
        [SerializeField] private bool usesLongbow;
        [SerializeField, Min(1)] private int drawFrames = 11;
        public bool UsesLongbow => usesLongbow;
        public int DrawFrames => drawFrames;
        public float ThrowRange => throwRange;
        public float ThrowCooldownSeconds => throwCooldownSeconds;
        public int ThrowWindupFrames => throwWindupFrames;
        public int ThrowRecoveryFrames => throwRecoveryFrames;
        public float ThrowProjectileSpeed => throwProjectileSpeed;
        public float ThrowDamage => throwDamage;
        public float ThrowPoiseDamage => throwPoiseDamage;
        public float RetreatArriveTolerance => retreatArriveTolerance;
        public string Id => id;
        public bool HasValidId => !string.IsNullOrWhiteSpace(id);
        public string DisplayName => displayName;
        public IReadOnlyList<AttackStepSO> AttackPatterns => Array.AsReadOnly(attackPatterns ?? Array.Empty<AttackStepSO>());
        public float MaxHealth => maxHealth;
        public float MaxPoise => maxPoise;
        public float PoiseRegenDelay => poiseRegenDelay;
        public float PoiseRegenPerSecond => poiseRegenPerSecond;
        public float MoveSpeed => moveSpeed;
        public float DetectRange => detectRange;
        public float AttackRange => attackRange;
        public float PreferredSpacing => preferredSpacing;
        public float BaseDamage => baseDamage;
        public float BasePoiseDamage => basePoiseDamage;
        public float StaggerDuration => staggerDuration;
        public float ParriedStaggerDuration => parriedStaggerDuration;
        public float ParriedDamageMultiplier => parriedDamageMultiplier;
        public float PoiseBreakDamageMultiplier => poiseBreakDamageMultiplier;
        public float BackstabDamageMultiplier => backstabDamageMultiplier;
        public float BackstabPoiseMultiplier => backstabPoiseMultiplier;
        public float KnockdownDuration => knockdownDuration;
        public float GetUpDuration => getUpDuration;
        public bool CanBeExecuted => canBeExecuted;

        private static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, Finite(maxHealth));
            maxPoise = Mathf.Max(1f, Finite(maxPoise));
            shieldReduction = Mathf.Clamp01(Finite(shieldReduction));
            shieldPoiseMultiplier = Mathf.Clamp01(Finite(shieldPoiseMultiplier));
            poiseRegenDelay = Mathf.Max(0f, Finite(poiseRegenDelay));
            poiseRegenPerSecond = Mathf.Max(0f, Finite(poiseRegenPerSecond));
            moveSpeed = Mathf.Max(0f, Finite(moveSpeed));
            detectRange = Mathf.Max(0f, Finite(detectRange));
            attackRange = Mathf.Clamp(Finite(attackRange), 0f, detectRange);
            preferredSpacing = Mathf.Clamp(Finite(preferredSpacing), 0f, attackRange);
            baseDamage = Mathf.Max(0f, Finite(baseDamage));
            basePoiseDamage = Mathf.Max(0f, Finite(basePoiseDamage));
            staggerDuration = Mathf.Max(0f, Finite(staggerDuration));
            parriedStaggerDuration = Mathf.Max(0f, Finite(parriedStaggerDuration));
            parriedDamageMultiplier = Mathf.Max(1f, Finite(parriedDamageMultiplier));
            poiseBreakDamageMultiplier = Mathf.Max(1f, Finite(poiseBreakDamageMultiplier));
            backstabDamageMultiplier = Mathf.Max(1f, Finite(backstabDamageMultiplier));
            backstabPoiseMultiplier = Mathf.Max(1f, Finite(backstabPoiseMultiplier));
            knockdownDuration = Mathf.Max(0f, Finite(knockdownDuration));
            getUpDuration = Mathf.Max(0f, Finite(getUpDuration));
            verticalCheeseThreshold = Mathf.Max(0f, Finite(verticalCheeseThreshold));
            verticalCheeseGraceSeconds = Mathf.Max(0f, Finite(verticalCheeseGraceSeconds));
            throwRange = Mathf.Max(0f, Finite(throwRange));
            throwCooldownSeconds = Mathf.Max(0f, Finite(throwCooldownSeconds));
            throwWindupFrames = Mathf.Max(usesLongbow ? 2 : 1, throwWindupFrames);
            if (usesLongbow) drawFrames = Mathf.Clamp(drawFrames, 1, throwWindupFrames - 1);
            throwRecoveryFrames = Mathf.Max(1, throwRecoveryFrames);
            throwProjectileSpeed = Mathf.Max(.1f, Finite(throwProjectileSpeed));
            throwDamage = Mathf.Max(0f, Finite(throwDamage));
            throwPoiseDamage = Mathf.Max(0f, Finite(throwPoiseDamage));
            retreatArriveTolerance = Mathf.Max(0f, Finite(retreatArriveTolerance));
            crouchFrontDetectRange = Mathf.Clamp(Finite(crouchFrontDetectRange), 0f, detectRange);
            crouchBackDetectRange = Mathf.Clamp(Finite(crouchBackDetectRange), 0f, crouchFrontDetectRange);
        }
    }
}
