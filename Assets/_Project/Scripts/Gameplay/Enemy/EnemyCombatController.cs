using System;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Movement;
using UnityEngine;

namespace PixelSoul.Gameplay.Enemy
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(ActorMotor2D), typeof(CapsuleCollider2D), typeof(Rigidbody2D))]
    [RequireComponent(typeof(HealthComponent), typeof(PoiseComponent))]
    public sealed class EnemyCombatController : MonoBehaviour, IDamageable, IParryReactionTarget,
        IEnemyCombatEventSource
    {
        [SerializeField] private EnemyConfigSO enemyConfig = null;
        [SerializeField] private Transform target = null;
        [SerializeField] private CombatHitbox2D hitbox = null;
        [SerializeField] private CombatHurtbox2D hurtbox = null;
        [SerializeField, Min(0f)] private float recoverDuration = .45f;
        [SerializeField, Min(0f)] private float attackCooldown = .45f;
        private IDamageable _targetActor;
        private EnemyCombatBrain _brain;
        private ActorMotor2D _motor;
        private Rigidbody2D _body;
        private CapsuleCollider2D _capsule;
        private HealthComponent _health;
        private PoiseComponent _poise;

        public EnemyStateId CurrentStateId => _brain.CurrentStateId;
        public int CurrentStateFrame => _brain.CurrentStateFrame;
        public HealthModel Health => _brain.Health;
        public PoiseModel Poise => _brain.Poise;
        public int FacingSign => _brain.FacingSign;
        public bool IsParriedStagger => _brain.IsParriedStagger;
        public bool CanReceiveDamage => _brain != null && _brain.CanReceiveDamage;
        public float CurrentActionDurationSeconds => _brain?.CurrentActionDurationSeconds ?? 0f;
        public event Action<int> OnFacingChanged;
        public event Action<string, bool> OnActionStarted;
        public event Action<float> OnHitstopStarted;
        public event Action<DamageResult> OnDamaged;
        public event Action<string, int> OnSlashVfxTriggered;
        public event Action<EnemyStateId, EnemyStateId> OnEnemyStateChanged;
        public event Action<bool> OnParriedStaggerChanged;

        private void OnValidate()
        {
            recoverDuration = CombatMath.Positive(recoverDuration);
            attackCooldown = CombatMath.Positive(attackCooldown);
        }

        private void Awake()
        {
            _motor = GetComponent<ActorMotor2D>();
            _body = GetComponent<Rigidbody2D>();
            _capsule = GetComponent<CapsuleCollider2D>();
            _health = GetComponent<HealthComponent>();
            _poise = GetComponent<PoiseComponent>();
            if (!hitbox) hitbox = GetComponentInChildren<CombatHitbox2D>(true);
            if (!hurtbox) hurtbox = GetComponentInChildren<CombatHurtbox2D>(true);
            if (hitbox) hitbox.SetOwner(this);
            if (hurtbox) hurtbox.Bind(this);
            _brain = new EnemyCombatBrain(enemyConfig, hitbox, recoverDuration, attackCooldown);
            _motor.enabled = false;
            _motor.Initialize(_brain.Motion.KnockbackDamping);
            _motor.ResetMotion();
            _health.Initialize(Health.MaxHealth);
            _poise.Initialize(Poise.MaxPoise, enemyConfig?.PoiseRegenDelay ?? 3.5f,
                enemyConfig?.PoiseRegenPerSecond ?? 12f);
            SetTarget(target, _targetActor);
            BindEvents();
        }

        public void SetTarget(Transform anchor, IDamageable actor = null)
        {
            target = anchor;
            _targetActor = actor ?? (anchor ? anchor.GetComponentInParent<IDamageable>() : null);
        }

        private bool TargetAlive()
        {
            if (!target || !target.gameObject.activeInHierarchy) return false;
            var actor = (_targetActor as CombatHurtbox2D)?.Owner ?? _targetActor;
            if (actor is UnityEngine.Object component && !component) return false;
            // Rolling temporarily disables damage reception without ending pursuit.
            if (actor is PlayerCombatController player) return !player.Health.IsDead;
            if (actor is PlayerCombatBrain brain) return !brain.Health.IsDead;
            return actor?.CanReceiveDamage == true;
        }

        private void BindEvents()
        {
            _brain.KnockbackApplied += _motor.ApplyKnockback;
            _brain.VulnerabilityChanged += vulnerable =>
            {
                if (hurtbox) hurtbox.SetVulnerable(vulnerable);
                _capsule.enabled = vulnerable;
                if (!vulnerable) _motor.ResetMotion(FacingSign);
            };
            _brain.OnFacingChanged += sign =>
            {
                _motor.SetFacing(sign);
                OnFacingChanged?.Invoke(sign);
            };
            _brain.OnHitstopStarted += duration =>
            {
                _motor.TriggerHitstop(duration);
                OnHitstopStarted?.Invoke(duration);
            };
            _brain.OnDamaged += result =>
            {
                _health.ApplyDamage(result.AppliedHealthDamage);
                if (!result.TriggeredDeath) _poise.ApplyPoiseDamage(result.AppliedPoiseDamage);
                OnDamaged?.Invoke(result);
            };
            _brain.OnActionStarted += (name, force) => OnActionStarted?.Invoke(name, force);
            _brain.OnSlashVfxTriggered += (id, sign) => OnSlashVfxTriggered?.Invoke(id, sign);
            _brain.OnEnemyStateChanged += (from, to) => OnEnemyStateChanged?.Invoke(from, to);
            _brain.OnParriedStaggerChanged += active => OnParriedStaggerChanged?.Invoke(active);
        }

        private void Start()
        {
            OnFacingChanged?.Invoke(FacingSign);
            if (CurrentStateId == EnemyStateId.Idle) OnActionStarted?.Invoke("Idle", true);
        }

        private void FixedUpdate()
        {
            var motion = _brain.Motion;
            _motor.SetDesiredMoveVelocity(motion.DesiredMoveVelocityX);
            if (motion.HasOverrideVelocity) _motor.SetOverrideVelocity(motion.OverrideVelocityX);
            else _motor.ClearOverrideVelocity();
            _motor.StepFixed(Time.fixedDeltaTime);
            float dx = target ? target.position.x - _body.position.x : 0f;
            _poise.Tick(_brain.StepFixed(Time.fixedDeltaTime, dx, TargetAlive()));
        }

        public DamageResult ApplyDamage(in DamagePayload payload)
            => _brain == null ? DamageResult.None() : _brain.ApplyDamage(in payload);

        public void OnParriedByDefender(float hitstopDuration) => _brain?.OnParriedByDefender(hitstopDuration);

        public void ResetForSandbox(Vector3 spawnPos, int facingSign)
        {
            transform.position = spawnPos;
            _body.position = spawnPos;
            _motor.ResetMotion(facingSign);
            _health.ResetFull();
            _poise.ResetFull();
            _brain.ResetForSandbox(facingSign);
        }
    }
}
