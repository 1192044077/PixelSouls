using System;
using System.Collections.Generic;
using PixelSoul.Core;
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
        IEnemyCombatEventSource, IExecutableTarget
    {
        [SerializeField] private EnemyConfigSO enemyConfig = null;
        [SerializeField] private Transform target = null;
        [SerializeField] private CombatHitbox2D hitbox = null;
        [SerializeField] private CombatHurtbox2D hurtbox = null;
        [SerializeField, Min(0f)] private float recoverDuration = .45f;
        [SerializeField, Min(0f)] private float attackCooldown = .45f;
        [SerializeField] private int initialFacingSign = -1;
        [SerializeField] private bool startsDormant = false;
        public int InitialFacingSign => initialFacingSign < 0 ? -1 : 1;
        public bool StartsDormant => startsDormant;
        public bool IsEncounterActive { get; private set; } = true;
        private IDamageable _targetActor;
        private EnemyCombatBrain _brain;
        private ActorMotor2D _motor;
        private Rigidbody2D _body;
        private CapsuleCollider2D _capsule;
        private HealthComponent _health;
        private PoiseComponent _poise;

        private float _homeX;
        private readonly List<EnemyProjectile2D> _activeProjectiles = new();
        public AttackStepSpec ActiveAttackStep => _brain?.ActiveAttackStep;
        public bool IsAwakened => _brain?.IsAwakened == true;
        public float WaveDistance => _brain?.WaveDistance ?? 0f;
        public string EnemyId => enemyConfig ? enemyConfig.Id : string.Empty;
        public bool IsArenaBoss => enemyConfig && enemyConfig.IsBossFlatArenaOnly;
        public bool UsesLongbow => enemyConfig && enemyConfig.UsesLongbow;
        public string DisplayName => enemyConfig && !string.IsNullOrWhiteSpace(enemyConfig.DisplayName)
            ? enemyConfig.DisplayName : "Ruin Sentinel";
        public event Action<EnemyProjectileSpawnRequest> OnProjectileSpawnRequested;
        public event Action<EnemyProjectile2D> OnProjectileSpawned;
        public EnemyStateId CurrentStateId => _brain.CurrentStateId;
        public int CurrentStateFrame => _brain.CurrentStateFrame;
        public HealthModel Health => _brain.Health;
        public PoiseModel Poise => _brain.Poise;
        public int FacingSign => _brain.FacingSign;
        public bool IsParriedStagger => _brain.IsParriedStagger;
        public bool IsPoiseBroken => _brain != null && _brain.IsPoiseBroken;
        public bool IsExecutable => _brain != null && _brain.IsExecutable;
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
            _homeX = transform.position.x;
            IsEncounterActive = !startsDormant;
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
            _brain.OnProjectileSpawnRequested += SpawnProjectile;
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

        private bool TargetCrouching()
        {
            var actor = (_targetActor as CombatHurtbox2D)?.Owner ?? _targetActor;
            if (actor is PlayerCombatController player) return player.IsCrouching;
            if (actor is PlayerCombatBrain brain) return brain.IsCrouching;
            return false;
        }

        private void FixedUpdate()
        {
            var motion = _brain.Motion;
            _motor.SetDesiredMoveVelocity(motion.DesiredMoveVelocityX);
            if (motion.HasOverrideVelocity) _motor.SetOverrideVelocity(motion.OverrideVelocityX);
            else _motor.ClearOverrideVelocity();
            _motor.StepFixed(Time.fixedDeltaTime);
            float dx = target ? target.position.x - _body.position.x : 0f;
            float dy = target ? target.position.y - _body.position.y : 0f;
            float homeDx = _homeX - _body.position.x;
            _poise.Tick(_brain.StepFixed(Time.fixedDeltaTime, dx, IsEncounterActive && TargetAlive(), dy, homeDx, TargetCrouching()));
        }

        private void SpawnProjectile(EnemyProjectileSpawnRequest req)
        {
            OnProjectileSpawnRequested?.Invoke(req);
            float gravity = UsesLongbow ? 4f : 12f;
            float reach = UsesLongbow ? .66f : .45f;
            float height = UsesLongbow ? 1.25f : 1.15f;
            var origin = _body.position + new Vector2(req.FacingSign * reach, height);
            float aimDx = req.TargetDeltaX - req.FacingSign * reach;
            if (Mathf.Abs(aimDx) < .2f || Mathf.Sign(aimDx) != req.FacingSign) aimDx = req.TargetDeltaX;
            float aimY = req.TargetDeltaY - (UsesLongbow ? .475f : .375f);
            var velocity = EnemyProjectile2D.ComputeLaunchVelocity(aimDx, aimY, req.Speed, gravity);
            var projectile = new GameObject(UsesLongbow ? "LongbowArrow" : "SentinelStone").AddComponent<EnemyProjectile2D>();
            projectile.Launch(origin, velocity, gravity, req.Damage, req.PoiseDamage, req.CanBeParried,
                this, LayerMask.GetMask(PixelConstants.LayerGround), LayerMask.GetMask(PixelConstants.LayerHurtbox));
            _activeProjectiles.RemoveAll(p => !p);
            _activeProjectiles.Add(projectile);
            OnProjectileSpawned?.Invoke(projectile);
        }

        private void OnDestroy() => ClearProjectiles();

        private void ClearProjectiles()
        {
            foreach (var projectile in _activeProjectiles)
            {
                if (!projectile) continue;
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
            _activeProjectiles.Clear();
        }

        public DamageResult ApplyDamage(in DamagePayload payload)
            => _brain == null ? DamageResult.None() : _brain.ApplyDamage(in payload);

        public void OnParriedByDefender(float hitstopDuration) => _brain?.OnParriedByDefender(hitstopDuration);
        public bool TryBeginExecution(int attackerFacingSign, float lockDurationSeconds)
            => _brain != null && _brain.TryBeginExecution(attackerFacingSign, lockDurationSeconds);
        public DamageResult ApplyExecutionDamage(in DamagePayload payload)
            => _brain == null ? DamageResult.None() : _brain.ApplyExecutionDamage(in payload);
        public void EndExecution(bool cancelled = false) => _brain?.EndExecution(cancelled);

        public event Action OnSandboxReset;

        public void SetEncounterActive(bool active) => IsEncounterActive = active;

        public void ResetForSandbox(Vector3 spawnPos, int facingSign)
        {
            ClearProjectiles();
            _homeX = spawnPos.x;
            IsEncounterActive = !startsDormant;
            transform.position = spawnPos;
            _body.position = spawnPos;
            _motor.ResetMotion(facingSign);
            _health.ResetFull();
            _poise.ResetFull();
            OnSandboxReset?.Invoke();
            _brain.ResetForSandbox(facingSign);
        }
    }
}
