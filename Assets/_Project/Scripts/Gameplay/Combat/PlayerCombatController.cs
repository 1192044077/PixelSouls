using System;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.Movement;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(PlayerEquipment), typeof(ActorMotor2D), typeof(CapsuleCollider2D))]
    [RequireComponent(typeof(HealthComponent), typeof(StaminaComponent), typeof(PoiseComponent))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerCombatController : MonoBehaviour, IDamageable, IParryReactionTarget,
        ICombatEventSource, IRollPassThroughHandler
    {
        [SerializeField] private CombatActorConfigSO actorConfig = null;
        [SerializeField] private ShieldDataSO debugShield = null;
        [SerializeField] private PlayerEquipment equipment = null;
        [SerializeField] private ActorMotor2D motor = null;
        [SerializeField] private HealthComponent health = null;
        [SerializeField] private StaminaComponent stamina = null;
        [SerializeField] private PoiseComponent poise = null;
        [SerializeField] private CombatHitbox2D hitbox = null;
        [SerializeField] private CombatHurtbox2D hurtbox = null;
        [SerializeField] private MonoBehaviour inputSourceBehaviour = null;
        [SerializeField] private CapsuleCollider2D bodyCollider = null;
        private IPlayerInputSource _inputSource;
        private PlayerCombatBrain _brain;
        private int _playerLayer, _rollingLayer, _enemyMask;
        private Collider2D _overlap;

        public CombatStateId CurrentStateId => _brain.CurrentStateId;
        public float CurrentActionDurationSeconds => _brain?.CurrentActionDurationSeconds ?? 0f;
        public int CurrentStateFrame => _brain.CurrentStateFrame;
        public HealthModel Health => _brain.Health;
        public StaminaModel Stamina => _brain.Stamina;
        public PoiseModel Poise => _brain.Poise;
        public PlayerEquipmentModel Equipment => _brain.Equipment;
        public int RemainingFlasks => _brain.RemainingFlasks;
        public int MaxFlasks => _brain.MaxFlasks;
        public int FacingSign => _brain.FacingSign;
        public bool CanReceiveDamage => _brain != null && _brain.CanReceiveDamage;

        public event Action<ShieldDataSO, bool> OnOffhandShieldChanged;
        public event Action<int> OnFacingChanged;
        public event Action<string, bool> OnActionStarted;
        public event Action<float> OnHitstopStarted;
        public event Action<DamageResult> OnDamaged;
        public event Action<WeaponDataSO> OnWeaponEquipped;
        public event Action<WeaponSlot, WeaponSpec> OnWeaponSlotChanged;
        public event Action<string, int> OnSlashVfxTriggered;
        public event Action<CombatStateId, CombatStateId> OnCombatStateChanged;
        public event Action OnParrySucceeded;
        public event Action<LoadTier, float> OnLoadChanged;
        public event Action<int, int> OnFlasksChanged;

        private void Awake()
        {
            if (!equipment) equipment = GetComponent<PlayerEquipment>();
            if (!motor) motor = GetComponent<ActorMotor2D>();
            if (!health) health = GetComponent<HealthComponent>();
            if (!stamina) stamina = GetComponent<StaminaComponent>();
            if (!poise) poise = GetComponent<PoiseComponent>();
            if (!bodyCollider) bodyCollider = GetComponent<CapsuleCollider2D>();
            if (!hitbox) hitbox = GetComponentInChildren<CombatHitbox2D>(true);
            if (!hurtbox) hurtbox = GetComponentInChildren<CombatHurtbox2D>(true);
            _inputSource = inputSourceBehaviour as IPlayerInputSource ?? GetComponent<IPlayerInputSource>();
            _playerLayer = LayerMask.NameToLayer(PixelConstants.LayerPlayer);
            _rollingLayer = LayerMask.NameToLayer(PixelConstants.LayerPlayerRolling);
            _enemyMask = LayerMask.GetMask(PixelConstants.LayerEnemy);

            var config = CombatActorSpec.FromAsset(actorConfig);
            _brain = new PlayerCombatBrain(config, equipment.BuildModel(config.MaxCarryWeight), hitbox, this);
            // Take sole ownership of stepping, even when autoStepInFixedUpdate was serialized on.
            motor.enabled = false;
            motor.Initialize(config.KnockbackDamping);
            motor.ResetMotion();
            health.Initialize(config.MaxHealth);
            if (actorConfig) stamina.Initialize(actorConfig);
            else stamina.ResetFull();
            poise.Initialize(config.MaxPoise, config.PoiseRegenDelay, config.PoiseRegenPerSecond);
            if (hitbox) hitbox.SetOwner(this);
            if (hurtbox)
            {
                hurtbox.Bind(this);
                _brain.VulnerabilityChanged += hurtbox.SetVulnerable;
            }
            BindEvents();
        }

        private void BindEvents()
        {
            _brain.OnOffhandShieldChanged += (shield, active) => OnOffhandShieldChanged?.Invoke(shield, active);
            _brain.ActionSpent += cost => stamina.TryConsumeAction(cost);
            _brain.StaminaTicked += stamina.Tick;
            _brain.PoiseTicked += poise.Tick;
            _brain.KnockbackApplied += motor.ApplyKnockback;
            _brain.OnFacingChanged += sign =>
            {
                motor.SetFacing(sign);
                OnFacingChanged?.Invoke(sign);
            };
            _brain.OnHitstopStarted += duration =>
            {
                motor.TriggerHitstop(duration);
                OnHitstopStarted?.Invoke(duration);
            };
            _brain.OnDamaged += result =>
            {
                health.ApplyDamage(result.AppliedHealthDamage);
                if (result.StaminaDrain > 0f) stamina.ConsumeGuardDamage(result.StaminaDrain);
                if (result.Outcome == DamageOutcome.Hit) poise.ApplyPoiseDamage(result.AppliedPoiseDamage);
                OnDamaged?.Invoke(result);
            };
            _brain.OnFlasksChanged += (left, max) =>
            {
                health.Heal(Health.CurrentHealth - health.CurrentHealth);
                OnFlasksChanged?.Invoke(left, max);
            };
            _brain.OnActionStarted += (name, refresh) => OnActionStarted?.Invoke(name, refresh);
            _brain.OnWeaponEquipped += asset => OnWeaponEquipped?.Invoke(asset);
            _brain.OnWeaponSlotChanged += (slot, weapon) => OnWeaponSlotChanged?.Invoke(slot, weapon);
            _brain.OnSlashVfxTriggered += (id, sign) => OnSlashVfxTriggered?.Invoke(id, sign);
            _brain.OnCombatStateChanged += (from, to) => OnCombatStateChanged?.Invoke(from, to);
            _brain.OnParrySucceeded += () => OnParrySucceeded?.Invoke();
            _brain.OnLoadChanged += (tier, weight) => OnLoadChanged?.Invoke(tier, weight);
        }

        private void Start()
        {
            OnFacingChanged?.Invoke(FacingSign);
            OnWeaponSlotChanged?.Invoke(Equipment.ActiveSlot, Equipment.ActiveWeapon);
            OnWeaponEquipped?.Invoke(Equipment.ActiveWeapon?.SourceAsset);
            OnOffhandShieldChanged?.Invoke(Equipment.OffhandShield?.SourceAsset, Equipment.IsOffhandActive);
            OnLoadChanged?.Invoke(Equipment.CurrentLoadTier, Equipment.TotalLoadWeight);
            OnFlasksChanged?.Invoke(RemainingFlasks, MaxFlasks);
            OnActionStarted?.Invoke("Idle", true);
        }

        private void Update()
        {
            var snapshot = _inputSource?.ReadFrameSnapshot() ?? default;
            _brain.CaptureInput(in snapshot, Time.unscaledTimeAsDouble);
            if (debugShield && _inputSource is UnityInputSource input && input.DebugToggleShieldPressed)
                ToggleOffhandShield(debugShield);
        }

        private void FixedUpdate()
        {
            // Both models integrate the same pre-tick intent. New actions affect the next interval.
            var motion = _brain.Motion;
            motor.SetDesiredMoveVelocity(motion.DesiredMoveVelocityX);
            if (motion.HasOverrideVelocity) motor.SetOverrideVelocity(motion.OverrideVelocityX);
            else motor.ClearOverrideVelocity();
            motor.StepFixed(Time.fixedDeltaTime);
            _brain.StepFixed(Time.fixedDeltaTime);
        }

        public DamageResult ApplyDamage(in DamagePayload payload)
            => _brain == null ? DamageResult.None() : _brain.ApplyDamage(in payload);
        public void OnParriedByDefender(float hitstopDuration) => _brain?.OnParriedByDefender(hitstopDuration);

        public void SetPassThrough(bool enabled)
        {
            int layer = enabled ? _rollingLayer : _playerLayer;
            if (layer >= 0) bodyCollider.gameObject.layer = layer;
            if (!enabled) _overlap = null;
        }

        public bool IsOverlappingEnemy()
        {
            var anchor = bodyCollider.transform;
            Vector3 scale = anchor.lossyScale;
            Vector2 size = Vector2.Scale(bodyCollider.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            _overlap = Physics2D.OverlapCapsule(anchor.TransformPoint(bodyCollider.offset), size,
                bodyCollider.direction, anchor.eulerAngles.z, _enemyMask);
            return _overlap != null;
        }

        public int ResolveExitPushDirection(int preferredFacingSign)
        {
            if (!_overlap) return preferredFacingSign;
            float dx = bodyCollider.bounds.center.x - _overlap.bounds.center.x;
            return Mathf.Approximately(dx, 0f) ? preferredFacingSign : dx < 0f ? -1 : 1;
        }

        public void ResetForSandbox(int facingSign = 1)
        {
            motor.ResetMotion(facingSign);
            health.ResetFull();
            stamina.ResetFull();
            poise.ResetFull();
            _brain.ResetForSandbox(facingSign);
        }

        public void EquipOffhandShield(ShieldDataSO shield) => Equipment.EquipOffhandShield(ShieldSpec.FromAsset(shield));

        public void ToggleOffhandShield(ShieldDataSO shield)
            => EquipOffhandShield(Equipment.OffhandShield == null ? shield : null);

        public void CycleDebugBagWeight()
        {
            float weight = Equipment.ExtraBagWeight;
            Equipment.SetExtraBagWeight(weight < 10f ? 10f : weight < 20f ? 20f : 0f);
        }
    }
}
