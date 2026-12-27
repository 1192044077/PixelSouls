using System;
using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using UnityEngine;
using static PixelSoul.Gameplay.Combat.CombatMath;

namespace PixelSoul.Gameplay.Combat
{
    public enum CombatStateId { Locomotion = 0, Attack = 1, Roll = 2, GuardParry = 3, Heal = 4, Stagger = 5, Dead = 6, PlungeAttack = 7, AirAttack = 8, SwapWeapon = 9 }
    public enum StaggerReason { PoiseBreak = 0, GuardBreak = 1, Parried = 2, HardLanding = 3, Flinch = 4 }
    public enum WeaponSlot { Primary = 0, Secondary = 1 }

    public interface IInteractionHandler { bool TryInteract(); }

    public static class CombatEvents
    {
        // Protection covers repeat flinches only. Damage and poise still resolve.
        public const float FlinchCooldown = 6f / PixelConstants.CombatTargetFps;

        public static float FlinchDuration(float poiseDamage)
            => (poiseDamage >= 30f ? 3f : 2f) / PixelConstants.CombatTargetFps;

        public static AttackStepSpec CreateDefaultPlungeStep()
            => new AttackStepSpec("PlungeLand", 0, 3, 6, 9, 6, 1.8f, hitstopDuration: .11f,
                poiseDamageMultiplier: 1.8f, knockbackImpulse: 3.2f, canBeParried: false,
                hitboxOffset: new Vector2(.4f, .45f), hitboxSize: new Vector2(1.7f, 1.2f),
                slashVfxId: "vfx.slash.plunge");

        public static AttackStepSpec CreateDefaultAirAttackStep(WeaponArchetype archetype)
            => archetype == WeaponArchetype.Greatsword
                ? new AttackStepSpec("AirAttack", 3, 2, 4, 9, 9, 1.05f, 22f, .085f, 0f, 1.1f, 0, 0, 3.8f, true,
                    new Vector2(1.15f, .75f), new Vector2(1.9f, 1.3f), "vfx.slash.greatsword")
                : new AttackStepSpec("AirAttack", 2, 2, 3, 7, 7, .95f, 14f, .05f, 0f, .9f, 0, 0, 2.2f, true,
                    new Vector2(.9f, .7f), new Vector2(1.4f, 1.1f), "vfx.slash.straight");
    }

    public interface IHitboxScanner
    {
        void BeginSwing();
        int ScanAndApplyDamage(Vector2 localOffset, Vector2 size, int facingSign,
            in DamagePayload payload, List<DamageResult> results);
    }

    public interface IRollPassThroughHandler
    {
        void SetPassThrough(bool enabled);
        bool IsOverlappingEnemy();
        int ResolveExitPushDirection(int preferredFacingSign);
    }

    public interface IParryReactionTarget
    {
        void OnParriedByDefender(float hitstopDuration);
    }

    public interface ICombatEventSource
    {
        event Action<int> OnFacingChanged;
        event Action<string, bool> OnActionStarted;
        event Action<float> OnHitstopStarted;
        event Action<DamageResult> OnDamaged;
        event Action<WeaponDataSO> OnWeaponEquipped;
        event Action<WeaponSlot, WeaponSpec> OnWeaponSlotChanged;
        event Action<string, int> OnSlashVfxTriggered;
        event Action<CombatStateId, CombatStateId> OnCombatStateChanged;
        event Action OnParrySucceeded;
        event Action<LoadTier, float> OnLoadChanged;
        event Action<int, int> OnFlasksChanged;
    }

    public sealed class AttackStepSpec
    {
        public string AnimationStateName { get; }
        public int WindupFrames { get; }
        public int ActiveFrames { get; }
        public int RecoveryFrames { get; }
        public int ComboCancelFromFrame { get; }
        public int RollCancelFromFrame { get; }
        public float DamageMultiplier { get; }
        public float StaminaCost { get; }
        public float HitstopDuration { get; }
        public float ForwardLungeSpeed { get; }
        public float PoiseDamageMultiplier { get; }
        public int HyperArmorStartFrame { get; }
        public int HyperArmorEndFrameExclusive { get; }
        public float KnockbackImpulse { get; }
        public bool CanBeParried { get; }
        public Vector2 HitboxOffset { get; }
        public Vector2 HitboxSize { get; }
        public string SlashVfxId { get; }
        public int ActiveStartFrame => WindupFrames;
        public int ActiveEndFrameExclusive => WindupFrames + ActiveFrames;
        public int TotalFrames => ActiveEndFrameExclusive + RecoveryFrames;
        public float DurationSeconds => TotalFrames / PixelConstants.CombatTargetFps;
        public bool HasHyperArmor => HyperArmorEndFrameExclusive > HyperArmorStartFrame;

        public AttackStepSpec(string animationStateName, int windupFrames, int activeFrames, int recoveryFrames,
            int comboCancelFromFrame, int rollCancelFromFrame, float damageMultiplier = 1f,
            float staminaCost = 0f, float hitstopDuration = 0f, float forwardLungeSpeed = 0f,
            float poiseDamageMultiplier = 1f, int hyperArmorStartFrame = 0, int hyperArmorEndFrameExclusive = 0,
            float knockbackImpulse = 0f, bool canBeParried = true, Vector2 hitboxOffset = default,
            Vector2 hitboxSize = default, string slashVfxId = "")
        {
            AnimationStateName = animationStateName ?? string.Empty;
            WindupFrames = Math.Min(int.MaxValue / 3, Math.Max(0, windupFrames));
            ActiveFrames = Math.Min(int.MaxValue / 3, Math.Max(1, activeFrames));
            RecoveryFrames = Math.Min(int.MaxValue / 3, Math.Max(1, recoveryFrames));
            ComboCancelFromFrame = Math.Min(TotalFrames, Math.Max(ActiveEndFrameExclusive, comboCancelFromFrame));
            RollCancelFromFrame = Math.Min(TotalFrames, Math.Max(ActiveEndFrameExclusive, rollCancelFromFrame));
            DamageMultiplier = Math.Max(.1f, Positive(damageMultiplier));
            StaminaCost = Positive(staminaCost);
            HitstopDuration = Positive(hitstopDuration);
            ForwardLungeSpeed = Finite(forwardLungeSpeed);
            PoiseDamageMultiplier = Positive(poiseDamageMultiplier);
            HyperArmorStartFrame = Math.Min(TotalFrames, Math.Max(0, hyperArmorStartFrame));
            HyperArmorEndFrameExclusive = Math.Min(TotalFrames, Math.Max(HyperArmorStartFrame, hyperArmorEndFrameExclusive));
            KnockbackImpulse = Positive(knockbackImpulse);
            CanBeParried = canBeParried;
            HitboxOffset = new Vector2(Finite(hitboxOffset.x), Finite(hitboxOffset.y));
            HitboxSize = new Vector2(Math.Max(.01f, Positive(hitboxSize.x)), Math.Max(.01f, Positive(hitboxSize.y)));
            SlashVfxId = slashVfxId ?? string.Empty;
        }

        private static float Finite(float x) => Math.Abs(x) <= float.MaxValue ? x : 0f;
        public bool IsActiveFrame(int frame) => frame >= ActiveStartFrame && frame < ActiveEndFrameExclusive;
        public bool IsHyperArmorFrame(int frame) => frame >= HyperArmorStartFrame && frame < HyperArmorEndFrameExclusive;
        public AttackPhase GetPhase(int frame)
        {
            if (frame < ActiveStartFrame) return AttackPhase.Windup;
            if (IsActiveFrame(frame)) return AttackPhase.Active;
            return frame < TotalFrames ? AttackPhase.Recovery : AttackPhase.Finished;
        }

        public static AttackStepSpec FromAsset(AttackStepSO a) => a == null ? null :
            new AttackStepSpec(a.AnimationStateName, a.WindupFrames, a.ActiveFrames, a.RecoveryFrames,
                a.ComboCancelFromFrame, a.RollCancelFromFrame, a.DamageMultiplier, a.StaminaCost,
                a.HitstopDuration, a.ForwardLungeSpeed, a.PoiseDamageMultiplier, a.HyperArmorStartFrame,
                a.HyperArmorEndFrameExclusive, a.KnockbackImpulse, a.CanBeParried, a.HitboxOffset,
                a.HitboxSize, a.SlashVfxId);
    }

    public sealed class ShieldSpec
    {
        public string Id { get; }
        public float EquipWeight { get; }
        public float GuardDamageReduction { get; }
        public float GuardStaminaDrainMultiplier { get; }
        public ShieldDataSO SourceAsset { get; }

        public ShieldSpec(string id, float equipWeight, float guardDamageReduction,
            float guardStaminaDrainMultiplier, ShieldDataSO sourceAsset = null)
        {
            Id = id ?? string.Empty;
            EquipWeight = Positive(equipWeight);
            GuardDamageReduction = Math.Min(1f, Positive(guardDamageReduction));
            GuardStaminaDrainMultiplier = Positive(guardStaminaDrainMultiplier);
            SourceAsset = sourceAsset;
        }

        public static ShieldSpec FromAsset(ShieldDataSO a) => a == null ? null :
            new ShieldSpec(a.Id, a.EquipWeight, a.GuardDamageReduction, a.GuardStaminaDrainMultiplier, a);
    }

    public sealed class WeaponSpec
    {
        public string Id { get; }
        public string DisplayName { get; }
        public WeaponArchetype Archetype { get; }
        public float BaseDamage { get; }
        public float PoiseDamage { get; }
        public float EquipWeight { get; }
        public float GuardDamageReduction { get; }
        public IReadOnlyList<AttackStepSpec> LightComboSteps { get; }
        public AttackStepSpec HeavyAttackStep { get; }
        public AttackStepSpec PlungeAttackStep { get; }
        public bool AllowsOffhand { get; }
        public WeaponDataSO SourceAsset { get; }

        public WeaponSpec(string id, string displayName, WeaponArchetype archetype, float baseDamage,
            float poiseDamage, float equipWeight, float guardDamageReduction,
            IEnumerable<AttackStepSpec> lightComboSteps, AttackStepSpec heavyAttackStep, WeaponDataSO sourceAsset = null,
            bool? allowsOffhand = null, AttackStepSpec plungeAttackStep = null)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Archetype = archetype;
            AllowsOffhand = allowsOffhand ?? (archetype == WeaponArchetype.StraightSword);
            BaseDamage = Positive(baseDamage);
            PoiseDamage = Positive(poiseDamage);
            EquipWeight = Positive(equipWeight);
            GuardDamageReduction = Math.Min(1f, Positive(guardDamageReduction));
            var steps = new List<AttackStepSpec>();
            if (lightComboSteps != null)
                foreach (var step in lightComboSteps)
                {
                    if (step == null) break;
                    steps.Add(step);
                }
            LightComboSteps = steps.AsReadOnly();
            HeavyAttackStep = heavyAttackStep;
            PlungeAttackStep = plungeAttackStep;
            SourceAsset = sourceAsset;
        }

        public static WeaponSpec FromAsset(WeaponDataSO a)
        {
            if (a == null) return null;
            var steps = new List<AttackStepSpec>();
            foreach (var step in a.LightComboSteps) steps.Add(AttackStepSpec.FromAsset(step));
            return new WeaponSpec(a.Id, a.DisplayName, a.Archetype, a.BaseDamage, a.PoiseDamage, a.EquipWeight,
                a.GuardDamageReduction, steps, AttackStepSpec.FromAsset(a.HeavyAttackStep), a, a.AllowsOffhand,
                AttackStepSpec.FromAsset(a.PlungeAttackStep));
        }
    }

    public sealed class CombatActorSpec
    {
        public float JumpVelocity { get; }
        public float Gravity { get; }
        public float FallGravityMultiplier { get; }
        public float MaxFallSpeed { get; }
        public float CoyoteTimeSeconds { get; }
        public float DropThroughDuration { get; }
        public float HardLandingHeightThreshold { get; }
        public float HardLandingRecoveryDuration { get; }
        public float PlungeMinAirHeight { get; }
        public int PlungeWindupFrames { get; }
        public float PlungeFallSpeed { get; }
        public float PlungeStaminaCost { get; }
        public float CrouchMoveSpeedMultiplier { get; }
        public int SwapSheathFrames { get; }
        public int SwapDrawFrames { get; }
        public float AirAttackStaminaCost { get; }
        public float MaxHealth { get; }
        public float MaxStamina { get; }
        public float StaminaRegenPerSecond { get; }
        public float StaminaRegenDelay { get; }
        public float ExhaustedRegenDelay { get; }
        public float MaxStaminaDebt { get; }
        public float GuardStaminaRegenMultiplier { get; }
        public float GuardStaminaDrainFactor { get; }
        public float MaxPoise { get; }
        public float PoiseRegenDelay { get; }
        public float PoiseRegenPerSecond { get; }
        public float MoveSpeed { get; }
        public float GuardMoveSpeedMultiplier { get; }
        public float HealMoveSpeedMultiplier { get; }
        public float KnockbackDamping { get; }
        public float MaxCarryWeight { get; }
        public int MaxFlasks { get; }
        public float FlaskHealAmount { get; }
        public int HealTotalFrames { get; }
        public int HealApplyFrame { get; }
        public int ParryWindowFrames { get; }
        public float ParryCooldownSeconds { get; }
        public float ParryHitstopDuration { get; }
        public float StaggerDuration { get; }
        public float GuardBreakStaggerDuration { get; }

        public static CombatActorSpec Default => new CombatActorSpec();
        public static CombatActorSpec FromAsset(CombatActorConfigSO asset)
            => asset == null ? Default : new CombatActorSpec(asset);

        private CombatActorSpec(CombatActorConfigSO a = null)
        {
            JumpVelocity = Math.Max(.1f, Positive(a?.JumpVelocity ?? 9.2f));
            Gravity = Math.Max(.1f, Positive(a?.Gravity ?? 24f));
            FallGravityMultiplier = Math.Max(1f, Positive(a?.FallGravityMultiplier ?? 1.45f));
            MaxFallSpeed = Math.Max(1f, Positive(a?.MaxFallSpeed ?? 16f));
            CoyoteTimeSeconds = Math.Max(0f, Positive(a?.CoyoteTimeSeconds ?? .08f));
            DropThroughDuration = Math.Max(.05f, Positive(a?.DropThroughDuration ?? .25f));
            HardLandingHeightThreshold = Math.Max(.5f, Positive(a?.HardLandingHeightThreshold ?? 3.5f));
            HardLandingRecoveryDuration = Math.Max(0f, Positive(a?.HardLandingRecoveryDuration ?? .35f));
            PlungeMinAirHeight = Math.Max(0f, Positive(a?.PlungeMinAirHeight ?? .35f));
            PlungeWindupFrames = Math.Max(1, a?.PlungeWindupFrames ?? 2);
            PlungeFallSpeed = Math.Max(1f, Positive(a?.PlungeFallSpeed ?? 14.5f));
            PlungeStaminaCost = Math.Max(0f, Positive(a?.PlungeStaminaCost ?? 20f));
            CrouchMoveSpeedMultiplier = Math.Min(1f, Positive(a?.CrouchMoveSpeedMultiplier ?? .45f));
            SwapSheathFrames = Math.Max(1, a?.SwapSheathFrames ?? 3);
            SwapDrawFrames = Math.Max(1, a?.SwapDrawFrames ?? 3);
            AirAttackStaminaCost = Math.Max(0f, Positive(a?.AirAttackStaminaCost ?? 14f));
            MaxHealth = Math.Max(1f, Positive(a?.MaxHealth ?? 100f));
            MaxStamina = Math.Max(1f, Positive(a?.MaxStamina ?? 100f));
            StaminaRegenPerSecond = Positive(a?.StaminaRegenPerSecond ?? 32f);
            StaminaRegenDelay = Positive(a?.StaminaRegenDelay ?? 0.60f);
            ExhaustedRegenDelay = Math.Max(StaminaRegenDelay, Positive(a?.ExhaustedRegenDelay ?? 1f));
            MaxStaminaDebt = -Positive(-(a?.MaxStaminaDebt ?? -25f));
            GuardStaminaRegenMultiplier = Math.Min(1f, Positive(a?.GuardStaminaRegenMultiplier ?? 0.25f));
            GuardStaminaDrainFactor = Positive(a?.GuardStaminaDrainFactor ?? 0.85f);
            MaxPoise = Math.Max(1f, Positive(a?.MaxPoise ?? 30f));
            PoiseRegenDelay = Positive(a?.PoiseRegenDelay ?? 3f);
            PoiseRegenPerSecond = Positive(a?.PoiseRegenPerSecond ?? 15f);
            MoveSpeed = Positive(a?.MoveSpeed ?? 4.2f);
            GuardMoveSpeedMultiplier = Math.Min(1f, Positive(a?.GuardMoveSpeedMultiplier ?? 0.45f));
            HealMoveSpeedMultiplier = Math.Min(1f, Positive(a?.HealMoveSpeedMultiplier ?? 0.25f));
            KnockbackDamping = Positive(a?.KnockbackDamping ?? 18f);
            MaxCarryWeight = Math.Max(1f, Positive(a?.MaxCarryWeight ?? 40f));
            MaxFlasks = Math.Max(0, a?.MaxFlasks ?? 3);
            FlaskHealAmount = Positive(a?.FlaskHealAmount ?? 45f);
            HealTotalFrames = Math.Max(1, a?.HealTotalFrames ?? 15);
            HealApplyFrame = Math.Min(HealTotalFrames - 1, Math.Max(0, a?.HealApplyFrame ?? 9));
            ParryWindowFrames = Math.Max(1, a?.ParryWindowFrames ?? 2);
            ParryCooldownSeconds = Positive(a?.ParryCooldownSeconds ?? 0.25f);
            ParryHitstopDuration = Positive(a?.ParryHitstopDuration ?? 0.12f);
            StaggerDuration = Positive(a?.StaggerDuration ?? 0.65f);
            GuardBreakStaggerDuration = Positive(a?.GuardBreakStaggerDuration ?? 1.10f);
        }
    }

    public sealed class RollTierTable
    {
        public RollTierSpec Light { get; }
        public RollTierSpec Medium { get; }
        public RollTierSpec Heavy { get; }

        private RollTierTable(RollTierSpec light, RollTierSpec medium, RollTierSpec heavy)
        {
            Light = light;
            Medium = medium;
            Heavy = heavy;
        }

        public static RollTierTable CreatePhase1ADefault() => new RollTierTable(
            Tier(LoadTier.Light, .35f, 7, 0, 8.2f, 20f, 1f),
            Tier(LoadTier.Medium, .70f, 9, 1, 6.6f, 24f, .90f),
            Tier(LoadTier.Heavy, 999f, 12, 2, 4.6f, 32f, .65f));

        private static RollTierSpec Tier(LoadTier tier, float ratio, int frames, int start,
            float speed, float cost, float regen) => new RollTierSpec
        {
            Tier = tier, MaxLoadRatio = ratio, TotalFrames = frames, IFrameStartFrame = start,
            IFrameEndFrame = 5, RollSpeed = speed, StaminaCost = cost, StaminaRegenMultiplier = regen
        };

        public static RollTierTable FromAsset(LoadTierConfigSO asset)
        {
            if (asset == null || !asset.TryValidate(out _)) return CreatePhase1ADefault();
            foreach (var t in asset.Tiers)
                if (Positive(t.RollSpeed) == 0f || Positive(t.StaminaCost) != t.StaminaCost ||
                    Positive(t.StaminaRegenMultiplier) != t.StaminaRegenMultiplier)
                    return CreatePhase1ADefault();
            return new RollTierTable(asset.GetSpec(LoadTier.Light), asset.GetSpec(LoadTier.Medium),
                asset.GetSpec(LoadTier.Heavy));
        }

        public LoadTier EvaluateTier(float totalWeight, float maxCarryWeight)
            => LoadTierCalculator.EvaluateTier(totalWeight, maxCarryWeight, Light.MaxLoadRatio, Medium.MaxLoadRatio);
        public RollTierSpec GetSpec(LoadTier tier)
            => tier == LoadTier.Light ? Light : tier == LoadTier.Medium ? Medium : Heavy;
    }
}
