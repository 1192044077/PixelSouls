using System;
using System.Collections.Generic;
using PixelSoul.Core.Interaction;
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
    public sealed partial class PlayerCombatController : MonoBehaviour, IDamageable, IParryReactionTarget,
        ICombatEventSource, IRollPassThroughHandler, IInteractionHandler, IExecutionProvider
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
        [SerializeField] private bool enableVerticalPhysics = false;
        [SerializeField] private float interactRadius = 1.25f;
        private Rigidbody2D _body;
        private int _groundMask, _oneWayMask;
        private float _dropThroughTimer;
        private readonly List<Collider2D> _ignoredOneWay = new(4);
        private readonly Collider2D[] _nearby = new Collider2D[16];
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[16];
        public bool IsGrounded => _brain?.Motion.IsGrounded ?? true;
        public bool IsOnOneWayPlatform => _brain?.Motion.IsOnOneWayPlatform ?? false;
        public bool IsCrouching => _brain != null && _brain.IsCrouching;
        public string CurrentInteractPrompt { get; private set; } = string.Empty;
        public event Action<Vector2> OnTeleported;
        private IPlayerInputSource _inputSource;
        private PlayerCombatBrain _brain;
        private readonly ContactPoint2D[] _bodyContacts = new ContactPoint2D[12];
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
        public event Action OnBackstabLanded;
        public event Action OnExecutionStarted;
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
            _groundMask = LayerMask.GetMask(PixelConstants.LayerGround);
            var config = CombatActorSpec.FromAsset(actorConfig);
            var loadout = equipment.BuildModel(config.MaxCarryWeight);
            if (enableVerticalPhysics)
                loadout.SetLoadout(InstantImpact(loadout.PrimaryWeapon), InstantImpact(loadout.SecondaryWeapon), config.MaxCarryWeight);
            _brain = new PlayerCombatBrain(config, loadout, hitbox, this, interactionHandler: this, executionProvider: this);
            _body = GetComponent<Rigidbody2D>();
            if (enableVerticalPhysics)
            {
                _oneWayMask = LayerMask.GetMask(PixelConstants.LayerOneWayPlatform);
                _brain.OnDropThroughTriggered += BeginDropThrough;
            }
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

        // AttackStepSO.OnValidate clamps windup to one. Plunge already winds up in air.
        private static WeaponSpec InstantImpact(WeaponSpec w)
        {
            var p = w?.PlungeAttackStep;
            if (p == null || p.AnimationStateName != "PlungeLand" || p.WindupFrames == 0) return w;
            var landing = new AttackStepSpec(p.AnimationStateName, 0, p.ActiveFrames, p.RecoveryFrames,
                p.ComboCancelFromFrame, p.RollCancelFromFrame, p.DamageMultiplier, p.StaminaCost, p.HitstopDuration,
                p.ForwardLungeSpeed, p.PoiseDamageMultiplier, p.HyperArmorStartFrame, p.HyperArmorEndFrameExclusive,
                p.KnockbackImpulse, p.CanBeParried, p.HitboxOffset, p.HitboxSize, p.SlashVfxId);
            return new WeaponSpec(w.Id, w.DisplayName, w.Archetype, w.BaseDamage, w.PoiseDamage, w.EquipWeight,
                w.GuardDamageReduction, w.LightComboSteps, w.HeavyAttackStep, w.SourceAsset, w.AllowsOffhand, landing);
        }

        private void BindEvents()
        {
            _brain.OnOffhandShieldChanged += (shield, active) => OnOffhandShieldChanged?.Invoke(shield, active);
            _brain.ActionSpent += cost => stamina.TryConsumeAction(cost);
            _brain.StaminaTicked += stamina.Tick;
            _brain.PoiseTicked += poise.Tick;
            _brain.KnockbackApplied += motor.ApplyKnockback;
            _brain.OnFacingChanged += sign => { motor.SetFacing(sign); OnFacingChanged?.Invoke(sign); };
            _brain.OnHitstopStarted += dt => { motor.TriggerHitstop(dt); OnHitstopStarted?.Invoke(dt); };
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
            _brain.OnBackstabLanded += () => OnBackstabLanded?.Invoke();
            _brain.OnExecutionStarted += () => OnExecutionStarted?.Invoke();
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
            if (!enableVerticalPhysics && snapshot.JumpPressed)
                _brain.InputBuffer.TryConsume(InputCommandType.Jump, Time.unscaledTimeAsDouble);
            RefreshActiveInteractable();
            if (debugShield && _inputSource is UnityInputSource input && input.DebugToggleShieldPressed)
                ToggleOffhandShield(debugShield);
        }

        private void FixedUpdate()
        {
            var motion = _brain.Motion;
            if (_brain.CurrentState is States.RollState roll) roll.PrepareVelocity(Time.fixedDeltaTime);
            motor.SetDesiredMoveVelocity(motion.DesiredMoveVelocityX);
            if (motion.HasOverrideVelocity) motor.SetOverrideVelocity(motion.OverrideVelocityX);
            else motor.ClearOverrideVelocity();
            float dt = Time.fixedDeltaTime;
            if (!enableVerticalPhysics) { motor.StepFixed(dt); _brain.StepFixed(dt); return; }
            if (_dropThroughTimer > 0f && !motion.IsFrozenByHitstop && (_dropThroughTimer -= dt) <= 0f)
                RestorePlatforms();
            if (CurrentStateId == CombatStateId.Climb)
            {
                _brain.StepFixed(dt);
                _body.velocity = Vector2.zero;
                return;
            }
            ProbeGround();
            _brain.StepFixed(dt);
            if (CurrentStateId == CombatStateId.Climb) { _body.velocity = Vector2.zero; return; }
            float movingDt = motor.StepFixedVertical(dt, motion.CurrentVelocityY);
            if (!motion.IsGrounded && movingDt > 0f && motion.CurrentVelocityY < 0f)
            {
                int count = bodyCollider.GetContacts(_bodyContacts);
                for (int i = 0; i < count; i++)
                {
                    var contact = _bodyContacts[i];
                    if (contact.normal.y < .35f || (_enemyMask & (1 << contact.collider.gameObject.layer)) == 0)
                        continue;
                    float dx = bodyCollider.bounds.center.x - contact.collider.bounds.center.x;
                    var slide = FlatGroundMotionModel.SlideOffEnemy(dx, FacingSign,
                        _body.velocity, movingDt / dt);
                    if (ExitBlocked(contact.collider, slide.x < 0f ? -1 : 1))
                        slide.x = -slide.x;
                    _body.velocity = slide;
                    break;
                }
            }
        }

        private void ProbeGround()
        {
            var motion = _brain.Motion;
            Bounds bounds = bodyCollider.bounds;
            var feet = new Vector2(bounds.center.x, bounds.min.y);
            var size = new Vector2(bounds.size.x * .85f, .02f);
            bool grounded = false, oneWay = false;
            float height = float.PositiveInfinity;
            if (motion.CurrentVelocityY > .05f)
            {
                var head = new Vector2(feet.x, bounds.max.y - .02f);
                if (Physics2D.BoxCast(head, size, 0, Vector2.up, .08f, _groundMask))
                    StopVertical();
            }
            if (motion.CurrentVelocityY <= .1f)
            {
                var origin = feet + Vector2.up * .03f;
                var hit = Physics2D.BoxCast(origin, size, 0, Vector2.down, .10f, _groundMask);
                grounded = hit && hit.normal.y > .5f;
                if (!grounded && _dropThroughTimer <= 0f)
                {
                    hit = Physics2D.BoxCast(origin, size, 0, Vector2.down, .10f, _oneWayMask);
                    grounded = oneWay = hit && hit.point.y <= feet.y + .12f &&
                        hit.collider.bounds.max.y <= feet.y + .12f && hit.normal.y > .5f;
                }
                // Settle the last few pixels before the brain cancels downward velocity.
                if (grounded && hit.distance > .04f)
                    _body.position += Vector2.down * (hit.distance - .03f);
            }
            if (!grounded)
            {
                int count = Physics2D.RaycastNonAlloc(feet, Vector2.down, _hits, 20f, _groundMask | _oneWayMask);
                for (int i = 0; i < count; i++)
                {
                    var hit = _hits[i];
                    if (_ignoredOneWay.Contains(hit.collider) || hit.collider.bounds.max.y > feet.y + .12f) continue;
                    height = Mathf.Min(height, hit.distance);
                }
            }
            _brain.UpdateGroundState(grounded, oneWay, _body.position.y, height);
        }
        private void StopVertical()
        {
            _brain.Motion.SetVerticalOverride(0f);
            _brain.Motion.ClearVerticalOverride();
        }

        private void BeginDropThrough(float duration)
        {
            if (duration <= 0f) return;
            _dropThroughTimer = duration;
            var bounds = bodyCollider.bounds;
            int count = Physics2D.OverlapBoxNonAlloc(bounds.center, (Vector2)bounds.size + Vector2.up * .24f,
                0f, _nearby, _oneWayMask);
            for (int i = 0; i < count; i++)
            {
                var platform = _nearby[i];
                if (Physics2D.GetIgnoreCollision(bodyCollider, platform)) continue;
                Physics2D.IgnoreCollision(bodyCollider, platform);
                _ignoredOneWay.Add(platform);
            }
        }
        private void RestorePlatforms()
        {
            foreach (var platform in _ignoredOneWay)
                if (platform && bodyCollider) Physics2D.IgnoreCollision(bodyCollider, platform, false);
            _ignoredOneWay.Clear();
            _dropThroughTimer = 0f;
        }
        private void OnDestroy() => RestorePlatforms();

        private InteractionContext Context => new(this, _body.position, FacingSign);
        private IInteractable RefreshActiveInteractable()
        {
            if (CurrentStateId == CombatStateId.Climb)
            {
                CurrentInteractPrompt = string.Empty;
                return null;
            }
            if (IsGrounded && (CurrentStateId == CombatStateId.Locomotion || CurrentStateId == CombatStateId.GuardParry) &&
                TryFindExecutionTarget(out _))
            {
                CurrentInteractPrompt = "[E] EXECUTE";
                return null;
            }
            if (!enableVerticalPhysics)
            {
                CurrentInteractPrompt = string.Empty;
                return null;
            }
            var ctx = Context;
            int count = Physics2D.OverlapCircleNonAlloc(ctx.ActorPosition, interactRadius, _nearby);
            float nearest = float.PositiveInfinity;
            IInteractable best = null;
            for (int i = 0; i < count; i++)
            {
                var col = _nearby[i];
                if (!col.TryGetComponent<IInteractable>(out var candidate) || !candidate.CanInteract(ctx)) continue;
                float distance = (col.ClosestPoint(ctx.ActorPosition) - ctx.ActorPosition).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = candidate;
            }
            CurrentInteractPrompt = best?.PromptKey ?? string.Empty;
            return best;
        }
        public bool TryFindExecutionTarget(out ExecutionCandidate candidate)
        {
            candidate = default;
            if (!IsGrounded || !_body) return false;
            Vector2 pos = _body.position;
            int count = Physics2D.OverlapCircleNonAlloc(pos, 1.65f, _nearby, _enemyMask);
            float bestDist = float.PositiveInfinity;
            IExecutableTarget bestTarget = null;
            int bestFacing = FacingSign;
            for (int i = 0; i < count; i++)
            {
                var target = _nearby[i]?.GetComponentInParent<IExecutableTarget>();
                if (target == null || !target.IsExecutable) continue;
                Vector2 tPos = _nearby[i].transform.position;
                float dx = tPos.x - pos.x, dy = tPos.y - pos.y;
                if (Mathf.Abs(dx) > 1.55f || Mathf.Abs(dy) > .65f) continue;
                if (Physics2D.Linecast(pos + Vector2.up * .8f, tPos + Vector2.up * .8f, _groundMask)) continue;
                float dist = Mathf.Abs(dx);
                if (dist >= bestDist) continue;
                bestDist = dist;
                bestTarget = target;
                bestFacing = dist < .05f ? FacingSign : (dx > 0f ? 1 : -1);
            }
            if (bestTarget == null) return false;
            candidate = new ExecutionCandidate(bestTarget, bestFacing);
            return true;
        }
        public void AlignForExecution(IExecutableTarget target, int facingSign)
        {
            if (!_body || !(target is Component comp)) return;
            Vector2 pos = _body.position;
            float desiredX = comp.transform.position.x - facingSign * .85f;
            float delta = desiredX - pos.x;
            if (Mathf.Abs(delta) < .03f) return;
            var wallHit = Physics2D.Raycast(pos + Vector2.up * .8f, new Vector2(Mathf.Sign(delta), 0f),
                Mathf.Abs(delta) + .38f, _groundMask);
            if (wallHit) desiredX = wallHit.point.x - Mathf.Sign(delta) * .38f;
            if (enableVerticalPhysics && !Physics2D.Raycast(new Vector2(desiredX, pos.y + .1f), Vector2.down,
                .45f, _groundMask | _oneWayMask)) return;
            _body.position = new Vector2(desiredX, pos.y);
            transform.position = new Vector3(desiredX, transform.position.y, transform.position.z);
            Physics2D.SyncTransforms();
        }
        public bool TryInteract()
        {
            var best = RefreshActiveInteractable();
            if (best == null) return false;
            best.Interact(Context);
            return true;
        }

        public void TeleportTo(Vector2 targetPosition)
        {
            RestorePlatforms();
            transform.position = new Vector3(targetPosition.x, targetPosition.y, transform.position.z);
            if (!_body) _body = GetComponent<Rigidbody2D>();
            _body.position = targetPosition;
            _body.velocity = Vector2.zero;
            if (_brain != null)
            {
                StopVertical();
                _brain.Motion.SetGroundedState(true, false, targetPosition.y, 0f);
                _brain.Motion.ConsumeJustLanded();
            }
            CurrentInteractPrompt = string.Empty;
            OnTeleported?.Invoke(targetPosition);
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
            int direction = Mathf.Approximately(dx, 0f) ? preferredFacingSign : dx < 0f ? -1 : 1;
            return ExitBlocked(_overlap, direction) ? -direction : direction;
        }

        private bool ExitBlocked(Collider2D enemy, int direction)
        {
            var body = bodyCollider.bounds;
            var other = enemy.bounds;
            float dx = body.center.x - other.center.x;
            float distance = body.extents.x + other.extents.x - dx * direction + .04f;
            // Inset the probe to ignore floor contact and the wall behind us.
            var size = new Vector2(body.size.x-.04f, body.size.y-.12f);
            return distance > 0f && Physics2D.CapsuleCast(body.center, size, bodyCollider.direction,
                0f, Vector2.right * direction, distance, _groundMask);
        }

        public event Action OnSandboxReset;

        public void ResetForSandbox(int facingSign = 1)
        {
            RestorePlatforms();
            motor.ResetMotion(facingSign);
            health.ResetFull();
            stamina.ResetFull();
            poise.ResetFull();
            OnSandboxReset?.Invoke();
            _brain.ResetForSandbox(facingSign);
        }
        public void EquipOffhandShield(ShieldDataSO shield) => Equipment.EquipOffhandShield(ShieldSpec.FromAsset(shield));
        public void ToggleOffhandShield(ShieldDataSO shield)
            => EquipOffhandShield(Equipment.OffhandShield == null ? shield : null);
        public void CycleDebugBagWeight()
        {
            Equipment.ClearRollPreview();
            float weight = Equipment.ExtraBagWeight;
            Equipment.SetExtraBagWeight(weight < 10f ? 10f : weight < 20f ? 20f : 0f);
        }
    }
}
