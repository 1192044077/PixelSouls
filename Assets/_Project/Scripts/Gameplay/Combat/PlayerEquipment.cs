using System;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    public sealed class PlayerEquipmentModel
    {
        public WeaponSpec PrimaryWeapon { get; private set; }
        public WeaponSpec SecondaryWeapon { get; private set; }
        public WeaponSlot ActiveSlot { get; private set; }
        public float ExtraBagWeight { get; private set; }
        public float MaxCarryWeight { get; private set; } = 40f;
        public RollTierTable RollTierTable { get; }
        public WeaponSpec ActiveWeapon => ActiveSlot == WeaponSlot.Secondary
            ? SecondaryWeapon ?? PrimaryWeapon : PrimaryWeapon;
        public bool CanSwap => PrimaryWeapon != null && SecondaryWeapon != null;
        public float TotalEquippedWeaponWeight => (PrimaryWeapon?.EquipWeight ?? 0f) + (SecondaryWeapon?.EquipWeight ?? 0f);
        public ShieldSpec OffhandShield { get; private set; }
        public bool IsOffhandActive => ActiveWeapon?.AllowsOffhand == true && OffhandShield != null;
        public float EffectiveGuardDamageReduction => IsOffhandActive
            ? OffhandShield.GuardDamageReduction : ActiveWeapon?.GuardDamageReduction ?? .85f;
        public float EffectiveGuardStaminaDrainMultiplier => IsOffhandActive
            ? OffhandShield.GuardStaminaDrainMultiplier : 1f;
        public float TotalEquippedWeight => TotalEquippedWeaponWeight + (OffhandShield?.EquipWeight ?? 0f);
        public float TotalLoadWeight => LoadTierCalculator.ComputeTotalLoadWeight(TotalEquippedWeight, ExtraBagWeight);
        public LoadTier CurrentLoadTier => RollTierTable.EvaluateTier(TotalLoadWeight, MaxCarryWeight);
        public LoadTier? RollPreview { get; private set; }
        public RollTierSpec CurrentRollSpec => RollTierTable.GetSpec(RollPreview ?? CurrentLoadTier);

        // Only the sandbox HUD requests a preview. Weight and load events stay real.
        public void CycleRollPreview()
        {
            RollPreview = RollPreview switch
            {
                null => LoadTier.Light,
                LoadTier.Light => LoadTier.Medium,
                LoadTier.Medium => LoadTier.Heavy,
                _ => (LoadTier?)null
            };
        }

        public void ClearRollPreview() => RollPreview = null;

        public event Action<WeaponSlot, WeaponSpec> OnWeaponSlotChanged;
        public event Action<ShieldDataSO, bool> OnOffhandShieldChanged;
        public event Action<WeaponDataSO> OnWeaponEquipped;
        public event Action<LoadTier, float> OnLoadChanged;

        public PlayerEquipmentModel(WeaponSpec primary, WeaponSpec secondary = null, float maxCarryWeight = 40f,
            RollTierTable rollTierTable = null, float extraBagWeight = 0f, ShieldSpec offhandShield = null)
        {
            RollTierTable = rollTierTable ?? RollTierTable.CreatePhase1ADefault();
            OffhandShield = offhandShield;
            SetLoadout(primary, secondary, maxCarryWeight, extraBagWeight);
        }

        public void EquipOffhandShield(ShieldSpec shield)
        {
            if (OffhandShield == shield) return;
            float before = TotalLoadWeight;
            OffhandShield = shield;
            OnOffhandShieldChanged?.Invoke(shield?.SourceAsset, IsOffhandActive);
            if (before != TotalLoadWeight) OnLoadChanged?.Invoke(CurrentLoadTier, TotalLoadWeight);
        }

        public bool TrySwapSlot()
        {
            if (!CanSwap) return false;
            ActiveSlot = ActiveSlot == WeaponSlot.Primary ? WeaponSlot.Secondary : WeaponSlot.Primary;
            NotifyWeapon();
            return true;
        }

        private void NotifyWeapon()
        {
            OnWeaponSlotChanged?.Invoke(ActiveSlot, ActiveWeapon);
            OnWeaponEquipped?.Invoke(ActiveWeapon?.SourceAsset);
            if (OffhandShield != null) OnOffhandShieldChanged?.Invoke(OffhandShield.SourceAsset, IsOffhandActive);
        }

        public void SetExtraBagWeight(float weight)
        {
            float next = CombatMath.Positive(weight);
            if (next == ExtraBagWeight) return;
            ExtraBagWeight = next;
            OnLoadChanged?.Invoke(CurrentLoadTier, TotalLoadWeight);
        }

        public void SetLoadout(WeaponSpec primary, WeaponSpec secondary, float maxCarryWeight, float extraBagWeight = 0f)
        {
            float weight = TotalLoadWeight;
            var tier = CurrentLoadTier;
            bool changed = ActiveSlot != WeaponSlot.Primary || PrimaryWeapon != primary;
            PrimaryWeapon = primary;
            SecondaryWeapon = secondary;
            ActiveSlot = WeaponSlot.Primary;
            MaxCarryWeight = CombatMath.Positive(maxCarryWeight) > 0f ? maxCarryWeight : 40f;
            ExtraBagWeight = CombatMath.Positive(extraBagWeight);
            if (changed) NotifyWeapon();
            if (weight != TotalLoadWeight || tier != CurrentLoadTier)
                OnLoadChanged?.Invoke(CurrentLoadTier, TotalLoadWeight);
        }
    }

    public sealed class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private WeaponDataSO primaryWeapon = null;
        [SerializeField] private WeaponDataSO secondaryWeapon = null;
        [SerializeField] private ShieldDataSO offhandShield = null;
        [SerializeField] private LoadTierConfigSO loadTierConfig = null;

        public PlayerEquipmentModel BuildModel(float maxCarryWeight)
            => new PlayerEquipmentModel(WeaponSpec.FromAsset(primaryWeapon), WeaponSpec.FromAsset(secondaryWeapon),
                maxCarryWeight, RollTierTable.FromAsset(loadTierConfig), offhandShield: ShieldSpec.FromAsset(offhandShield));
    }
}
