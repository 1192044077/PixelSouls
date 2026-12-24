using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelSoul.Data.Combat
{
    [CreateAssetMenu(menuName = "PixelSoul/Combat/Enemy Config")]
    public sealed class EnemyConfigSO : ScriptableObject
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = "废墟哨兵";
        [SerializeField] private AttackStepSO[] attackPatterns = Array.Empty<AttackStepSO>();
        [SerializeField, Min(1f)] private float maxHealth = 120f;
        [SerializeField, Min(1f)] private float maxPoise = 35f;
        [SerializeField, Min(0f)] private float poiseRegenDelay = 3.5f;
        [SerializeField, Min(0f)] private float poiseRegenPerSecond = 12f;
        [SerializeField, Min(0f)] private float moveSpeed = 2.4f;
        [SerializeField, Min(0f)] private float detectRange = 7.5f;
        [SerializeField, Min(0f)] private float attackRange = 1.65f;
        [SerializeField, Min(0f)] private float preferredSpacing = 1.35f;
        [SerializeField, Min(0f)] private float baseDamage = 20f;
        [SerializeField, Min(0f)] private float basePoiseDamage = 20f;
        [SerializeField, Min(0f)] private float staggerDuration = 0.70f;
        [SerializeField, Min(0f)] private float parriedStaggerDuration = 1.40f;
        [SerializeField, Min(1f)] private float parriedDamageMultiplier = 1.50f;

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

        private static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, Finite(maxHealth));
            maxPoise = Mathf.Max(1f, Finite(maxPoise));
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
        }
    }
}
