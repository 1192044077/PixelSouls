using System;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Core.StateMachine;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat.States;
using PixelSoul.Gameplay.Input;
using PixelSoul.Gameplay.Movement;
using Command = PixelSoul.Core.Combat.InputCommandType;

namespace PixelSoul.Gameplay.Combat
{
    public sealed class PlayerCombatBrain : IDamageable, IParryReactionTarget, ICombatEventSource
    {
        private readonly StateMachine<PlayerCombatStateBase> _machine = new();
        private readonly LocomotionState _locomotion;
        public bool StartClimb(ClimbState climb)
        {
            if (CurrentState != _locomotion || !Motion.IsGrounded || Health.IsDead) return false;
            if (Motion.SetFacing(1)) OnFacingChanged?.Invoke(1);
            _machine.ChangeState(climb);
            return true;
        }
        private readonly AttackState _attack;
        private readonly AirAttackState _airAttack;
        private readonly PlungeAttackState _plunge;
        private readonly SwapWeaponState _swapWeapon;
        private readonly ExecuteState _execute;
        private readonly IInteractionHandler _interaction;
        private readonly RollState _roll;
        private readonly GuardParryState _guard;
        private readonly HealState _heal;
        private readonly StaggerState _stagger;
        private float _flinchCooldown;
        private object _lastAttacker;
        private float _crossHitRemaining;
        private readonly DeadState _dead;
        private readonly Command[] _commands = { Command.Roll, Command.HeavyAttack, Command.LightAttack,
            Command.Heal, Command.SwapWeapon, Command.Jump, Command.Interact, Command.Parry };
        private bool _previousGuardHeld;
        private bool _captured;

        public CombatActorSpec Config { get; }
        public HealthModel Health { get; }
        public StaminaModel Stamina { get; }
        public PoiseModel Poise { get; }
        public FlatGroundMotionModel Motion { get; }
        public PlayerEquipmentModel Equipment { get; }
        public InputBuffer InputBuffer { get; } = new();
        public PlayerInputSnapshot CurrentInput { get; private set; }
        public double InputClockTime { get; private set; }
        public float ParryCooldownRemaining { get; private set; }
        public int RemainingFlasks { get; private set; }
        public int MaxFlasks => Config.MaxFlasks;
        public int FacingSign => Motion.FacingSign;
        public PlayerCombatStateBase CurrentState => _machine.CurrentState;
        public CombatStateId CurrentStateId => CurrentState.StateId;
        public bool IsCrouching => (CurrentState == _locomotion && Motion.IsGrounded && CurrentInput.CrouchHeld)
            || (CurrentState == _attack && _attack.IsStealthWindup);
        public bool HasUsedAirAttackThisJump { get; private set; }
        public float CurrentActionDurationSeconds => CurrentState == _attack ? _attack.CurrentStep.DurationSeconds :
            CurrentState == _plunge ? _plunge.LandingDuration :
            CurrentState == _airAttack ? (_airAttack.CurrentStep?.DurationSeconds ?? 0f) :
            CurrentState == _roll ? _roll.DurationSeconds :
            CurrentState == _stagger ? _stagger.RemainingDuration :
            CurrentState == _heal ? Config.HealTotalFrames / PixelConstants.CombatTargetFps :
            CurrentState == _swapWeapon ? _swapWeapon.PhaseDurationSeconds :
            CurrentState == _execute ? _execute.DurationSeconds : 0f;
        public int CurrentStateFrame => CurrentState.CurrentFrame;
        public bool CanReceiveDamage => !Health.IsDead && CurrentState != _dead && !CurrentState.IsInvulnerable;
        public IHitboxScanner HitboxScanner { get; }
        public IRollPassThroughHandler RollPassThrough { get; }
        public IExecutionProvider ExecutionProvider { get; }

        public event Action<ShieldDataSO, bool> OnOffhandShieldChanged;
        public event Action<int> OnFacingChanged;
        public event Action<float> OnDropThroughTriggered;
        public event Action OnJumpStarted;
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

        // Mirror operations into optional component hosts without advancing their own Update clocks.
        internal event Action<float> ActionSpent;
        internal event Action<float, float> StaminaTicked;
        internal event Action<float> PoiseTicked;
        internal event Action<float> KnockbackApplied;
        internal event Action<bool> VulnerabilityChanged;

        public PlayerCombatBrain(CombatActorSpec config, PlayerEquipmentModel equipment,
            IHitboxScanner hitboxScanner = null, IRollPassThroughHandler rollPassThrough = null,
            IInteractionHandler interactionHandler = null, IExecutionProvider executionProvider = null)
        {
            Config = config ?? CombatActorSpec.Default;
            Equipment = equipment ?? new PlayerEquipmentModel(null, maxCarryWeight: Config.MaxCarryWeight);
            HitboxScanner = hitboxScanner;
            RollPassThrough = rollPassThrough;
            ExecutionProvider = executionProvider;
            Health = new HealthModel(Config.MaxHealth);
            Stamina = new StaminaModel(Config.MaxStamina, Config.StaminaRegenPerSecond,
                Config.StaminaRegenDelay, Config.ExhaustedRegenDelay, Config.MaxStaminaDebt);
            Poise = new PoiseModel(Config.MaxPoise, Config.PoiseRegenDelay, Config.PoiseRegenPerSecond);
            Motion = new FlatGroundMotionModel(Config.KnockbackDamping);
            RemainingFlasks = MaxFlasks;
            _locomotion = new LocomotionState(this);
            _interaction = interactionHandler;
            _plunge = new PlungeAttackState(this);
            _airAttack = new AirAttackState(this);
            _swapWeapon = new SwapWeaponState(this);
            _execute = new ExecuteState(this);
            _attack = new AttackState(this);
            _roll = new RollState(this);
            _guard = new GuardParryState(this);
            _heal = new HealState(this);
            _stagger = new StaggerState(this);
            _dead = new DeadState(this);
            _machine.Initialize(_locomotion);
            _machine.OnStateChanged += (a, b) => OnCombatStateChanged?.Invoke(a.StateId, b.StateId);
            Equipment.OnOffhandShieldChanged += (shield, active) =>
            {
                OnOffhandShieldChanged?.Invoke(shield, active);
                if (CurrentState == _guard) _guard.RefreshAction(true);
            };
            Equipment.OnWeaponEquipped += asset => OnWeaponEquipped?.Invoke(asset);
            Equipment.OnWeaponSlotChanged += (slot, weapon) => OnWeaponSlotChanged?.Invoke(slot, weapon);
            Equipment.OnLoadChanged += (tier, weight) => OnLoadChanged?.Invoke(tier, weight);
        }

        public void CaptureInput(in PlayerInputSnapshot snapshot, double currentTime)
        {
            if (Health.IsDead || double.IsNaN(currentTime) || double.IsInfinity(currentTime)) return;
            InputClockTime = currentTime;
            _captured = true;
            CurrentInput = snapshot;
            if (snapshot.LightAttackPressed) InputBuffer.Record(Command.LightAttack, currentTime);
            if (snapshot.HeavyAttackPressed) InputBuffer.Record(Command.HeavyAttack, currentTime);
            if (snapshot.RollPressed) InputBuffer.Record(Command.Roll, currentTime);
            if (snapshot.HealPressed) InputBuffer.Record(Command.Heal, currentTime);
            if (snapshot.SwapWeaponPressed) InputBuffer.Record(Command.SwapWeapon, currentTime);
            if (snapshot.JumpPressed) InputBuffer.Record(Command.Jump, currentTime);
            if (snapshot.InteractPressed) InputBuffer.Record(Command.Interact, currentTime);
            if (snapshot.GuardHeld && !_previousGuardHeld) InputBuffer.Record(Command.Parry, currentTime);
            _previousGuardHeld = snapshot.GuardHeld;
        }

        public void UpdateGroundState(bool grounded, bool onOneWayPlatform, float currentY,
            float airHeight = float.PositiveInfinity)
        {
            Motion.SetGroundedState(grounded, onOneWayPlatform, currentY, airHeight);
            Motion.RefreshCoyote(Config.CoyoteTimeSeconds);
            if (grounded) HasUsedAirAttackThisJump = false;
            // A ground combo must not consume buffered cancels after walking off a ledge.
            if (!grounded && (CurrentState == _guard || CurrentState == _attack || CurrentState == _swapWeapon))
                ReturnToLocomotion();
            Motion.ConsumeJustLanded();
        }

        public float StepFixed(float fixedDt)
        {
            // Update supplies unscaled timestamps. Also age inputs across consecutive fixed ticks.
            if (!_captured) InputClockTime += CombatMath.Positive(fixedDt);
            _captured = false;
            if (CurrentState == _roll) _roll.PrepareVelocity(fixedDt);
            Motion.Step(fixedDt, out float dt);
            if (dt <= 0f) return 0f;
            _crossHitRemaining = Math.Max(0f, _crossHitRemaining - dt);
            if (_crossHitRemaining <= 0f) _lastAttacker = null;
            _flinchCooldown = Math.Max(0f, _flinchCooldown - dt);
            Motion.TickVerticalTimers(dt);
            if (Motion.IsGrounded && CurrentState == _plunge) Motion.ClearVerticalOverride();
            Motion.StepVertical(dt, Config.Gravity, Config.FallGravityMultiplier, Config.MaxFallSpeed);
            if (CurrentState != _guard)
                ParryCooldownRemaining = Math.Max(0f, ParryCooldownRemaining - dt);
            if (!Health.IsDead)
            {
                Poise.Tick(dt);
                PoiseTicked?.Invoke(dt);
            }
            _machine.FixedTick(dt);
            return dt;
        }
        internal void FaceInput()
        {
            float x = CurrentInput.Move.x;
            if (x != 0f && Motion.SetFacing(x < 0f ? -1 : 1)) OnFacingChanged?.Invoke(FacingSign);
        }
        internal void NotifyFacingChanged() => OnFacingChanged?.Invoke(FacingSign);
        internal void NotifyBackstabLanded() => OnBackstabLanded?.Invoke();
        internal void NotifyExecutionStarted() => OnExecutionStarted?.Invoke();
        internal void NotifyActionStarted(string name, bool forceImmediateRefresh)
            => OnActionStarted?.Invoke(name, forceImmediateRefresh);
        internal void NotifySlashVfx(string id) => OnSlashVfxTriggered?.Invoke(id, FacingSign);
        internal void SetVulnerable(bool value) => VulnerabilityChanged?.Invoke(value);
        internal void ReturnToLocomotion() => _machine.ChangeState(_locomotion);
        internal void StartParryCooldown() => ParryCooldownRemaining = Config.ParryCooldownSeconds;
        internal void Regenerate(float dt, float multiplier)
        {
            Stamina.Tick(dt, multiplier);
            StaminaTicked?.Invoke(dt, multiplier);
        }
        internal bool SpendAction(float cost)
        {
            if (!Stamina.TryConsumeAction(cost)) return false;
            ActionSpent?.Invoke(cost);
            return true;
        }
        internal bool TryBufferedAction(bool allowParry)
        {
            _commands[_commands.Length - 1] = allowParry ? Command.Parry : Command.None;
            bool canPlunge = Motion.CurrentAirHeight >= Config.PlungeMinAirHeight;
            var command = Motion.IsGrounded ? InputBuffer.TryConsumeMostRecent(InputClockTime, _commands) :
                InputBuffer.TryConsumeMostRecent(InputClockTime, Motion.CoyoteTimeRemaining > 0f ? Command.Jump : Command.None,
                    !HasUsedAirAttackThisJump ? Command.LightAttack : Command.None, canPlunge ? Command.HeavyAttack : Command.None);
            switch (command)
            {
                case Command.Interact: return TryStartExecution() || _interaction?.TryInteract() == true;
                case Command.Jump:
                    if (CurrentInput.CrouchHeld && Motion.TryStartDropThrough(Config.DropThroughDuration))
                        OnDropThroughTriggered?.Invoke(Config.DropThroughDuration);
                    else if (Motion.TryJump(Config.JumpVelocity)) OnJumpStarted?.Invoke();
                    else return false;
                    if (CurrentState == _guard) ReturnToLocomotion();
                    else _locomotion.RefreshMotion(true);
                    return true;
                case Command.Roll: return TryStartRoll();
                case Command.LightAttack: return TryAttack(false);
                case Command.HeavyAttack: return TryAttack(true);
                case Command.Heal:
                    if (RemainingFlasks == 0) return false;
                    _machine.ChangeState(_heal);
                    return true;
                case Command.SwapWeapon: return TrySwapWeapon();
                case Command.Parry:
                    EnterGuardParry(true);
                    return true;
                default: return false;
            }
        }
        internal bool TrySwapWeapon()
        {
            if (!Motion.IsGrounded || Equipment.SecondaryWeapon == null) return false;
            _machine.ChangeState(_swapWeapon);
            return true;
        }
        internal bool PerformWeaponSwap() => Equipment.TrySwapSlot();
        internal bool TryStartRoll()
        {
            if (!Motion.IsGrounded || !SpendAction(Equipment.CurrentRollSpec.StaminaCost)) return false;
            _machine.ChangeState(_roll);
            return true;
        }
        internal bool TryStartExecution()
        {
            if (!Motion.IsGrounded || ExecutionProvider == null) return false;
            if (!ExecutionProvider.TryFindExecutionTarget(out var candidate) ||
                candidate.Target == null || !candidate.Target.IsExecutable) return false;
            _execute.Configure(candidate.Target, candidate.DesiredFacingSign);
            _machine.ChangeState(_execute);
            return true;
        }
        private bool TryAttack(bool heavy)
        {
            if (!Motion.IsGrounded) return heavy ? TryStartPlunge() : TryStartAirAttack();
            var weapon = Equipment.ActiveWeapon;
            if (weapon == null || (!heavy && weapon.LightComboSteps.Count == 0)) return false;
            var step = heavy ? weapon.HeavyAttackStep : weapon.LightComboSteps[0];
            if (step == null || !SpendAction(step.StaminaCost)) return false;
            bool fromCrouch = IsCrouching;
            _attack.Configure(step, heavy, 0, fromCrouch);
            _machine.ChangeState(_attack);
            return true;
        }
        private bool TryStartAirAttack()
        {
            if (HasUsedAirAttackThisJump) return false;
            var step = CombatEvents.CreateDefaultAirAttackStep(Equipment.ActiveWeapon?.Archetype ?? WeaponArchetype.StraightSword);
            float cost = step.StaminaCost > 0f ? step.StaminaCost : Config.AirAttackStaminaCost;
            if (!SpendAction(cost)) return false;
            HasUsedAirAttackThisJump = true;
            _airAttack.Configure(step);
            _machine.ChangeState(_airAttack);
            return true;
        }
        private bool TryStartPlunge()
        {
            if (Motion.CurrentAirHeight < Config.PlungeMinAirHeight || !SpendAction(Config.PlungeStaminaCost)) return false;
            _machine.ChangeState(_plunge);
            return true;
        }

        internal void EnterGuardParry(bool fromTap)
        {
            _guard.ConfigureEntry(fromTap);
            _machine.ChangeState(_guard);
        }
        internal void UseFlask()
        {
            RemainingFlasks--;
            Health.Heal(Config.FlaskHealAmount);
            OnFlasksChanged?.Invoke(RemainingFlasks, MaxFlasks);
        }
        internal void TriggerHitstop(float duration)
        {
            if (CombatMath.Positive(duration) == 0f) return;
            Motion.TriggerHitstop(duration);
            OnHitstopStarted?.Invoke(duration);
        }

        private void Stagger(StaggerReason reason, float duration)
        {
            if (CurrentState == _stagger) { _stagger.Restart(reason, duration); return; }
            _stagger.Configure(reason, duration);
            _machine.ChangeState(_stagger);
        }

        public void OnParriedByDefender(float hitstopDuration)
        {
            if (Health.IsDead) return;
            if (CurrentState == _attack) _attack.MarkParried();
            TriggerHitstop(Math.Max(CombatMath.Positive(hitstopDuration), Config.ParryHitstopDuration));
            Stagger(StaggerReason.Parried, Config.GuardBreakStaggerDuration);
        }
        internal void OnAttackParried(float duration) => OnParriedByDefender(duration);

        public DamageResult ApplyDamage(in DamagePayload payload)
        {
            if (Health.IsDead || CurrentState == _dead) return DamageResult.None();
            if (CurrentState.IsInvulnerable) return DamageResult.Invulnerable();
            bool guarded = CurrentState.IsGuardActive && payload.AttackDirection == -FacingSign;
            // A second actor cannot stack a hit inside the first two combat ticks.
            // Keep deliberate guards, same-source combos and source-less hazards intact.
            if (!guarded && _lastAttacker != null && payload.Source != null &&
                !ReferenceEquals(_lastAttacker, payload.Source))
                return DamageResult.Invulnerable();
            DamageResult result;
            if (guarded && CurrentState.IsParryWindowActive && payload.CanBeParried)
            {
                TriggerHitstop(Config.ParryHitstopDuration);
                OnParrySucceeded?.Invoke();
                (payload.Source as IParryReactionTarget)?.OnParriedByDefender(Config.ParryHitstopDuration);
                result = DamageResult.Parried(Config.ParryHitstopDuration);
            }
            else result = ResolveHit(in payload, guarded);
            if (CurrentState is ClimbState) ReturnToLocomotion();
            OnDamaged?.Invoke(result);
            return result;
        }

        private DamageResult ResolveHit(in DamagePayload payload, bool guarded)
        {
            float reduction = guarded ? Equipment.EffectiveGuardDamageReduction : 0f;
            float hp = Health.ApplyDamage(payload.HealthDamage * (1f - reduction));
            float drain = guarded && !Health.IsDead ?
                payload.PoiseDamage * Config.GuardStaminaDrainFactor * Equipment.EffectiveGuardStaminaDrainMultiplier : 0f;
            bool broken = guarded && Stamina.ConsumeGuardDamage(drain);
            if (!guarded || !Health.IsDead)
            {
                float impulse = payload.KnockbackImpulse * payload.AttackDirection * (guarded ? .5f : 1f);
                Motion.ApplyKnockback(impulse);
                KnockbackApplied?.Invoke(impulse);
            }
            float stop = payload.HitstopDuration;
            TriggerHitstop(stop);
            if (Health.IsDead)
            {
                _machine.ChangeState(_dead);
                return DamageResult.Dead(hp, guarded ? 0f : payload.PoiseDamage, stop);
            }
            if (guarded)
            {
                if (!broken) return DamageResult.Guarded(hp, drain, stop);
                Stagger(StaggerReason.GuardBreak, Config.GuardBreakStaggerDuration);
                return DamageResult.GuardBroken(hp, drain, stop);
            }

            float multiplier = CurrentState.IsHyperArmorActive ? .5f : 1f;
            bool staggered = Poise.ApplyPoiseDamage(payload.PoiseDamage, multiplier);
            if (hp > 0f && payload.Source != null)
            {
                _lastAttacker = payload.Source;
                _crossHitRemaining = 2f / PixelConstants.CombatTargetFps;
            }
            // A fresh break can still upgrade a flinch, but cannot reset a break in progress.
            if (staggered && CurrentState == _stagger && _stagger.Reason == StaggerReason.PoiseBreak)
                staggered = false;
            if (staggered) Stagger(StaggerReason.PoiseBreak, Config.StaggerDuration);
            else if (hp > 0f && payload.PoiseDamage > 0f && _flinchCooldown <= 0f &&
                     CurrentState != _stagger && !CurrentState.IsHyperArmorActive)
            {
                _flinchCooldown = CombatEvents.FlinchCooldown;
                Stagger(StaggerReason.Flinch, CombatEvents.FlinchDuration(payload.PoiseDamage));
                staggered = true;
            }
            return DamageResult.Hit(hp, payload.PoiseDamage * multiplier, stop, staggered);
        }

        public void ResetForSandbox(int facingSign = 1)
        {
            _lastAttacker = null;
            _crossHitRemaining = 0f;
            _flinchCooldown = 0f;
            Health.ResetFull();
            Stamina.ResetFull();
            Poise.ResetFull();
            int previous = FacingSign;
            Motion.ResetMotion(facingSign);
            Equipment.ClearRollPreview();
            InputBuffer.Clear();
            HasUsedAirAttackThisJump = false;
            InputClockTime = 0;
            CurrentInput = default;
            _captured = _previousGuardHeld = false;
            RemainingFlasks = MaxFlasks;
            if (CurrentState == _locomotion) _locomotion.Enter();
            else ReturnToLocomotion();
            ParryCooldownRemaining = 0f;
            SetVulnerable(true);
            if (previous != FacingSign) OnFacingChanged?.Invoke(FacingSign);
            OnFlasksChanged?.Invoke(RemainingFlasks, MaxFlasks);
        }
    }
}
