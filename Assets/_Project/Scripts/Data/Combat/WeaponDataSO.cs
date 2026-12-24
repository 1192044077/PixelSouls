using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelSoul.Data.Combat
{
    public enum WeaponArchetype
    {
        StraightSword = 0,
        Greatsword = 1
    }

    /// <summary>
    /// 武器只读配置资产。运行时严禁修改字段。
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon_New", menuName = "PixelSoul/Combat/Weapon Data")]
    public sealed class WeaponDataSO : ScriptableObject
    {
        [Header("Identity (Immutable Save Key)")]
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = "直剑";
        [SerializeField] private WeaponArchetype archetype = WeaponArchetype.StraightSword;

        [Header("Base Stats")]
        [SerializeField, Min(1f)] private float baseDamage = 20f;
        [SerializeField, Min(0f)] private float poiseDamage = 15f;
        [SerializeField, Min(0f)] private float equipWeight = 6f;

        [SerializeField, Range(0f, 1f)] private float guardDamageReduction = 0.85f;

        [Header("Move Set")]
        [SerializeField] private AttackStepSO[] lightComboSteps = Array.Empty<AttackStepSO>();
        [SerializeField] private AttackStepSO heavyAttackStep;

        [Header("Presentation Binding (Consumed by Presentation Only)")]
        [SerializeField] private GameObject weapon3DPrefab;
        [SerializeField] private AnimatorOverrideController rigOverrideController;

        public bool HasValidId => !string.IsNullOrWhiteSpace(id);
        public string Id => id;
        public string DisplayName => displayName;
        public WeaponArchetype Archetype => archetype;
        public float BaseDamage => baseDamage;
        public float PoiseDamage => poiseDamage;
        public float EquipWeight => equipWeight;
        public IReadOnlyList<AttackStepSO> LightComboSteps => Array.AsReadOnly(lightComboSteps ?? Array.Empty<AttackStepSO>());
        public AttackStepSO HeavyAttackStep => heavyAttackStep;
        public GameObject Weapon3DPrefab => weapon3DPrefab;
        public AnimatorOverrideController RigOverrideController => rigOverrideController;
        public float GuardDamageReduction => guardDamageReduction;

        private void OnValidate()
        {
            guardDamageReduction = float.IsNaN(guardDamageReduction) ? 0f : Mathf.Clamp01(guardDamageReduction);
        }
    }
}
