using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Data.Combat
{
    public enum AttackPhase { Windup, Active, Recovery, Finished }

    /// <summary>
    /// 单段攻击招式的 12 FPS 确定性帧数据（只读配置，驱动 Gameplay 状态机，不依赖 3D FBX AnimationEvent）。
    /// </summary>
    [CreateAssetMenu(fileName = "Step_NewAttack", menuName = "PixelSoul/Combat/Attack Step")]
    public sealed class AttackStepSO : ScriptableObject
    {
        [Header("Action & Timing (12 FPS)")]
        [SerializeField] private string animationStateName = "Attack_01";
        [SerializeField, Min(1)] private int windupFrames = 3;
        [SerializeField, Min(1)] private int activeFrames = 2;
        [SerializeField, Min(1)] private int recoveryFrames = 4;
        [SerializeField, Min(0)] private int comboCancelFromFrame = 6;
        [SerializeField, Min(0)] private int rollCancelFromFrame = 7;

        [Header("Combat Values")]
        [SerializeField, Min(0.1f)] private float damageMultiplier = 1f;
        [SerializeField, Min(0f)] private float staminaCost = 18f;
        [SerializeField, Min(0f)] private float hitstopDuration = 0.05f;
        [SerializeField] private float forwardLungeSpeed = 3.5f;

        [SerializeField, Min(0f)] private float poiseDamageMultiplier = 1f;
        [SerializeField, Min(0)] private int hyperArmorStartFrame = 0;
        [SerializeField, Min(0)] private int hyperArmorEndFrameExclusive = 0;
        [SerializeField, Min(0f)] private float knockbackImpulse = 2.5f;
        [SerializeField] private bool canBeParried = true;

        [Header("2D Hitbox (Mirrored by Facing)")]
        [SerializeField] private Vector2 hitboxOffset = new(0.85f, 0.75f);
        [SerializeField] private Vector2 hitboxSize = new(1.2f, 0.9f);

        [Header("Presentation Binding (Read by Presentation Only)")]
        [SerializeField] private string slashVfxId = "vfx.slash.straight_01";

        public string AnimationStateName => animationStateName;
        public int WindupFrames => windupFrames;
        public int ActiveFrames => activeFrames;
        public int RecoveryFrames => recoveryFrames;
        public int TotalFrames => windupFrames + activeFrames + recoveryFrames;
        public int ActiveStartFrame => windupFrames;
        public int ActiveEndFrameExclusive => windupFrames + activeFrames;
        public int ComboCancelFromFrame => comboCancelFromFrame;
        public int RollCancelFromFrame => rollCancelFromFrame;
        public float DurationSeconds => TotalFrames / PixelConstants.CombatTargetFps;

        public float DamageMultiplier => damageMultiplier;
        public float StaminaCost => staminaCost;
        public float HitstopDuration => hitstopDuration;
        public float ForwardLungeSpeed => forwardLungeSpeed;
        public Vector2 HitboxOffset => hitboxOffset;
        public Vector2 HitboxSize => hitboxSize;
        public string SlashVfxId => slashVfxId;

        public float PoiseDamageMultiplier => poiseDamageMultiplier;
        public int HyperArmorStartFrame => hyperArmorStartFrame;
        public int HyperArmorEndFrameExclusive => hyperArmorEndFrameExclusive;
        public float KnockbackImpulse => knockbackImpulse;
        public bool CanBeParried => canBeParried;
        public bool HasHyperArmor => hyperArmorEndFrameExclusive > hyperArmorStartFrame;

        public bool IsHyperArmorFrame(int frameIndex)
            => HasHyperArmor && frameIndex >= hyperArmorStartFrame && frameIndex < hyperArmorEndFrameExclusive;

        public bool IsActiveFrame(int frameIndex)
            => frameIndex >= ActiveStartFrame && frameIndex < ActiveEndFrameExclusive;

        public AttackPhase GetPhase(int frameIndex)
        {
            if (frameIndex < ActiveStartFrame) return AttackPhase.Windup;
            if (IsActiveFrame(frameIndex)) return AttackPhase.Active;
            return frameIndex < TotalFrames ? AttackPhase.Recovery : AttackPhase.Finished;
        }

        private void OnValidate()
        {
            windupFrames = Mathf.Max(1, windupFrames);
            activeFrames = Mathf.Max(1, activeFrames);
            recoveryFrames = Mathf.Max(1, recoveryFrames);
            comboCancelFromFrame = Mathf.Clamp(comboCancelFromFrame, 0, TotalFrames);
            rollCancelFromFrame = Mathf.Clamp(rollCancelFromFrame, 0, TotalFrames);
            poiseDamageMultiplier = Mathf.Max(0f, poiseDamageMultiplier);
            knockbackImpulse = Mathf.Max(0f, knockbackImpulse);
            hyperArmorStartFrame = Mathf.Clamp(hyperArmorStartFrame, 0, TotalFrames);
            hyperArmorEndFrameExclusive = Mathf.Clamp(hyperArmorEndFrameExclusive, hyperArmorStartFrame, TotalFrames);
            hitboxSize = Vector2.Max(hitboxSize, Vector2.one * 0.01f);
        }
    }
}
