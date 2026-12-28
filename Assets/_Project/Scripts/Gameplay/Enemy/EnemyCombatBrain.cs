using System;
using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using UnityEngine;
using static PixelSoul.Gameplay.Enemy.EnemyStateId;
using MotionModel = PixelSoul.Gameplay.Movement.FlatGroundMotionModel;

namespace PixelSoul.Gameplay.Enemy
{
    public enum EnemyStateId { Idle, Chase, Attack, Recover, Stagger, Dead, Throw = 6, Retreat = 7, Executed = 8, GetUp = 9, Backstep = 10, ShieldAdvance = 11, ShieldGuard = 12 }

    public readonly struct EnemyProjectileSpawnRequest
    {
        public readonly int FacingSign;
        public readonly float TargetDeltaX, TargetDeltaY, Speed, Damage, PoiseDamage;
        public readonly bool CanBeParried;

        public EnemyProjectileSpawnRequest(int facingSign, float targetDeltaX, float targetDeltaY,
            float speed, float damage, float poiseDamage, bool canBeParried)
        {
            (FacingSign, TargetDeltaX, TargetDeltaY) = (facingSign, targetDeltaX, targetDeltaY);
            (Speed, Damage, PoiseDamage, CanBeParried) = (speed, damage, poiseDamage, canBeParried);
        }
    }

    public interface IEnemyCombatEventSource
    {
        float CurrentActionDurationSeconds { get; }
        // Legacy flat controllers have no projectile source.
        event Action<EnemyProjectileSpawnRequest> OnProjectileSpawnRequested { add { } remove { } }
        event Action<int> OnFacingChanged;
        event Action<string, bool> OnActionStarted;
        event Action<float> OnHitstopStarted;
        event Action<DamageResult> OnDamaged;
        event Action<string, int> OnSlashVfxTriggered;
        event Action<EnemyStateId, EnemyStateId> OnEnemyStateChanged;
        event Action<bool> OnParriedStaggerChanged;
    }

    public sealed partial class EnemyCombatBrain : IDamageable, IParryReactionTarget, IEnemyCombatEventSource, IExecutableTarget
    {
        private readonly IHitboxScanner _scanner;
        private readonly List<DamageResult> _results = new(16);
        private readonly AttackStepSpec _comboOpener, _comboMiddle, _comboFinisher, _rush, _thrust;
        private AttackStepSpec _lastOpening;
        private readonly List<AttackStepSpec> _patterns = new();
        private readonly float _speed, _detect, _range, _spacing, _damage, _poiseDamage;
        private readonly float _stagger, _parried, _multiplier, _poiseBreakMultiplier, _recover, _cooldown;
        private readonly float _backstabDamageMultiplier, _backstabPoiseMultiplier, _knockdownDuration, _getUpDuration;
        private readonly bool _canBeExecuted;
        private readonly EnemyAntiCheeseMode _mode;
        private readonly float _threshold, _grace, _throwRange, _throwCooldown, _retreatTol;
        private readonly float _projectileSpeed, _throwDamage, _throwPoise;
        private readonly float _crouchFrontDetect, _crouchBackDetect;
        private readonly int _windup, _recovery, _draw;
        private readonly bool _archer, _chain;
        private float _aimX, _aimY;
        private double _verticalCheeseElapsed;
        public float ThrowCooldownRemaining { get; private set; }
        public event Action<EnemyProjectileSpawnRequest> OnProjectileSpawnRequested;
        private double _elapsed;
        private float _flinchCooldown, _staggerDuration, _executionLockDuration;
        private int _nextPattern;
        private bool _impactStopped, _swingStarted, _executionImpactReceived;
        public HealthModel Health { get; }
        public PoiseModel Poise { get; }
        public MotionModel Motion { get; } = new();
        public int FacingSign => Motion.FacingSign;
        public bool CanReceiveDamage => !Health.IsDead && CurrentStateId != Executed && CurrentStateId != GetUp;
        public bool IsKnockdownProtected => !Health.IsDead && (CurrentStateId == Executed || CurrentStateId == GetUp);
        public EnemyStateId CurrentStateId { get; private set; }
        public int CurrentStateFrame { get; private set; }
        public AttackStepSpec ActiveAttackStep { get; private set; }
        public float CurrentActionDurationSeconds => CurrentStateId == Throw && _archer
            ? (CurrentStateFrame < _draw ? _draw : CurrentStateFrame < _windup ? _windup - _draw : _recovery)
                / (float)PixelConstants.CombatTargetFps
            : CurrentStateId == Stagger
            ? _staggerDuration : CurrentStateId == Executed ? (_executionImpactReceived ? _knockdownDuration : _executionLockDuration)
            : CurrentStateId == GetUp ? _getUpDuration : ActiveAttackStep?.DurationSeconds ?? 0f;
        public float AttackCooldownRemaining { get; private set; }
        public StaggerReason? CurrentStaggerReason { get; private set; }
        public bool IsParriedStagger => CurrentStaggerReason == StaggerReason.Parried;
        public bool IsPoiseBroken => CurrentStateId == Stagger &&
            CurrentStaggerReason is StaggerReason.PoiseBreak or StaggerReason.GuardBreak;
        public bool IsExecutable => _canBeExecuted && !Health.IsDead && CurrentStateId == Stagger &&
            (IsParriedStagger || IsPoiseBroken);
        public event Action<int> OnFacingChanged;
        public event Action<string, bool> OnActionStarted;
        public event Action<float> OnHitstopStarted;
        public event Action<DamageResult> OnDamaged;
        public event Action<string, int> OnSlashVfxTriggered;
        public event Action<EnemyStateId, EnemyStateId> OnEnemyStateChanged;
        public event Action<bool> OnParriedStaggerChanged;
        internal event Action<bool> VulnerabilityChanged;
        internal event Action<float> KnockbackApplied;

        public EnemyCombatBrain(EnemyConfigSO config, IHitboxScanner hitboxScanner = null,
            float recoverDuration = .45f, float attackCooldown = .45f,
            EnemyAntiCheeseMode? antiCheeseOverride = null, bool? isBossFlatArenaOnly = null)
        {
            _mode = (isBossFlatArenaOnly ?? config?.IsBossFlatArenaOnly ?? false) ? EnemyAntiCheeseMode.None :
                antiCheeseOverride ?? config?.AntiCheeseMode ?? EnemyAntiCheeseMode.RangedThrow;
            (_threshold, _grace) = (config?.VerticalCheeseThreshold ?? 1.25f, config?.VerticalCheeseGraceSeconds ?? .65f);
            (_throwRange, _throwCooldown) = (config?.ThrowRange ?? 9.5f, config?.ThrowCooldownSeconds ?? 2.2f);
            (_windup, _recovery) = (config?.ThrowWindupFrames ?? 6, config?.ThrowRecoveryFrames ?? 5);
            (_throwDamage, _throwPoise) = (config?.ThrowDamage ?? 14f, config?.ThrowPoiseDamage ?? 12f);
            _awaken = AttackStepSpec.FromAsset(config?.Awakening);
            _forward = AttackStepSpec.FromAsset(config?.ForwardCut);
            _counter = AttackStepSpec.FromAsset(config?.CounterCut);
            _rise = AttackStepSpec.FromAsset(config?.RisingCut);
            _wave = AttackStepSpec.FromAsset(config?.GroundWave);
            _bash = AttackStepSpec.FromAsset(config?.ShieldBash);
            _shieldReduction = Mathf.Clamp01(config?.ShieldReduction ?? 0f);
            _shieldPoiseMultiplier = Mathf.Clamp01(config?.ShieldPoiseMultiplier ?? .65f);
            _bashRange = config?.BashRange ?? 0f;
            _chain = _bash == null && config?.ChainAttackPatterns == true;
            _archer = config?.UsesLongbow == true && _mode == EnemyAntiCheeseMode.RangedThrow;
            if (_archer)
            {
                _windup = Math.Max(2, _windup);
                _draw = Math.Clamp(config.DrawFrames, 1, _windup - 1);
            }
            _projectileSpeed = config?.ThrowProjectileSpeed ?? 8.5f;
            _retreatTol = config?.RetreatArriveTolerance ?? .25f;
            _scanner = hitboxScanner;
            _recover = CombatMath.Positive(recoverDuration);
            _cooldown = CombatMath.Positive(attackCooldown);
            Health = new HealthModel(config?.MaxHealth ?? 120f);
            Poise = new PoiseModel(config?.MaxPoise ?? 42f, config?.PoiseRegenDelay ?? 3.5f,
                config?.PoiseRegenPerSecond ?? 12f);
            (_speed, _detect) = (config?.MoveSpeed ?? 2.4f, config?.DetectRange ?? 7.5f);
            (_crouchFrontDetect, _crouchBackDetect) = (config?.CrouchFrontDetectRange ?? 3.6f, config?.CrouchBackDetectRange ?? .95f);
            (_range, _spacing) = (config?.AttackRange ?? 1.65f, config?.PreferredSpacing ?? 1.35f);
            (_damage, _poiseDamage) = (config?.BaseDamage ?? 20f, config?.BasePoiseDamage ?? 20f);
            (_stagger, _parried) = (config?.StaggerDuration ?? 2.2f, config?.ParriedStaggerDuration ?? 2.4f);
            _multiplier = config?.ParriedDamageMultiplier ?? 1.5f;
            _poiseBreakMultiplier = config?.PoiseBreakDamageMultiplier ?? 1.25f;
            _backstabDamageMultiplier = config?.BackstabDamageMultiplier ?? 1.75f;
            _backstabPoiseMultiplier = config?.BackstabPoiseMultiplier ?? 1.6f;
            _knockdownDuration = config?.KnockdownDuration ?? 1.9f;
            _getUpDuration = config?.GetUpDuration ?? 2.2f;
            _canBeExecuted = config?.CanBeExecuted ?? true;
            if (config != null)
                foreach (var asset in config.AttackPatterns)
                {
                    if (asset == null) continue;
                    var step = AttackStepSpec.FromAsset(asset);
                    _patterns.Add(step);
                    if (asset == config.RushAttack) _rush = step;
                    if (asset == config.ThrustAttack) _thrust = step;
                    if (!_chain && asset == config.ComboOpener)
                    {
                        _comboOpener = step;
                        _comboMiddle = AttackStepSpec.FromAsset(config.ComboMiddle);
                        _comboFinisher = AttackStepSpec.FromAsset(config.ComboFinisher);
                    }
                }
            if (_patterns.Count == 0)
            {
                _patterns.Add(SentinelStep("Enemy_Slash_Fast", 5, 2, 6, .9f, 1f, .06f, 2.6f));
                _patterns.Add(SentinelStep("Enemy_Cleave_Slow", 9, 3, 8, 1.7f, 1.9f, .1f, 3.4f));
            }
        }
        private static AttackStepSpec SentinelStep(string name, int windup, int active, int recovery,
            float damage, float poise, float stop, float speed)
            => new AttackStepSpec(name, windup, active, recovery, 0, 0, damage, 0f, stop, speed, poise,
                knockbackImpulse: 2.5f, hitboxOffset: new Vector2(.9f, .8f), hitboxSize: new Vector2(1.6f, 1f));

        private void Enter(EnemyStateId state, string action, StaggerReason? reason = null)
        {
            var previous = CurrentStateId;
            bool wasParried = IsParriedStagger;
            if (state != ShieldAdvance && state != ShieldGuard) _turnDelay = 0;
            CurrentStateId = state;
            CurrentStaggerReason = reason;
            if (reason == StaggerReason.Parried) _staggerDuration = _parried;
            if (reason is StaggerReason.PoiseBreak or StaggerReason.GuardBreak) _staggerDuration = _stagger;
            if (state != Attack) ActiveAttackStep = null;
            _elapsed = CurrentStateFrame = 0;
            Motion.SetDesiredMoveVelocity(0f);
            Motion.ClearOverrideVelocity();
            if (wasParried != IsParriedStagger) OnParriedStaggerChanged?.Invoke(IsParriedStagger);
            if (state != previous) OnEnemyStateChanged?.Invoke(previous, state);
            OnActionStarted?.Invoke(action, true);
        }
        public float StepFixed(float fixedDt, float targetDeltaX, bool targetAlive)
            => StepFixed(fixedDt, targetDeltaX, targetAlive, 0f, 0f, false);
        public float StepFixed(float fixedDt, float targetDeltaX, bool targetAlive, float targetDeltaY,
            float homeDeltaX = 0f, bool targetCrouching = false)
        {
            Motion.Step(fixedDt, out float dt);
            if (dt <= 0f || Health.IsDead) return 0f;
            _flinchCooldown = Math.Max(0f, _flinchCooldown - dt);
            Poise.Tick(dt);
            AttackCooldownRemaining = Math.Max(0f, AttackCooldownRemaining - dt);
            ThrowCooldownRemaining = Math.Max(0f, ThrowCooldownRemaining - dt);
            int before = CurrentStateFrame;
            _elapsed += dt;
            CurrentStateFrame = (int)Math.Floor(_elapsed * PixelConstants.CombatTargetFps + 1e-6);
            switch (CurrentStateId)
            {
                case Throw:
                    if (_archer)
                    {
                        if (!targetAlive || (before < _draw && Math.Abs(targetDeltaY) > _threshold * 2f))
                        {
                            Enter(Idle, "Idle");
                            break;
                        }
                        if (before < _draw && CurrentStateFrame >= _draw)
                        {
                            // Commit before release. A late dodge or roll through evades the arrow.
                            _aimX = FacingSign * Math.Max(.85f, FacingSign * targetDeltaX);
                            _aimY = targetDeltaY;
                            if (CurrentStateFrame < _windup) OnActionStarted?.Invoke("Bow_Aim", true);
                        }
                        if (before < _windup && CurrentStateFrame >= _windup)
                        {
                            OnActionStarted?.Invoke("Bow_Release", true);
                            OnProjectileSpawnRequested?.Invoke(new EnemyProjectileSpawnRequest(FacingSign,
                                _aimX, _aimY, _projectileSpeed, _throwDamage, _throwPoise, true));
                        }
                    }
                    else if (before < _windup && CurrentStateFrame >= _windup)
                        OnProjectileSpawnRequested?.Invoke(new EnemyProjectileSpawnRequest(FacingSign,
                            targetDeltaX, targetDeltaY, _projectileSpeed, _throwDamage, _throwPoise, true));
                    if (CurrentStateId == Throw && CurrentStateFrame >= (long)_windup + _recovery)
                    {
                        ThrowCooldownRemaining = _throwCooldown;
                        Enter(Recover, "Idle");
                    }
                    break;
                case Attack:
                    AdvanceAttack(before, targetDeltaX, targetDeltaY, targetAlive &&
                        (_mode == EnemyAntiCheeseMode.None || Math.Abs(targetDeltaY) <= _threshold));
                    break;
                case Stagger:
                    if (_elapsed + 1e-6 >= _staggerDuration)
                        Enter(Idle, "Idle");
                    break;
                case Executed:
                    if (_executionImpactReceived)
                    {
                        if (_elapsed + 1e-6 >= _knockdownDuration)
                        {
                            if (_getUpDuration > 0f) Enter(GetUp, "GetUp");
                            else
                            {
                                VulnerabilityChanged?.Invoke(true);
                                Enter(Idle, "Idle");
                            }
                        }
                    }
                    else if (_elapsed + 1e-6 >= _executionLockDuration + .25f)
                        EndExecution(true);
                    break;
                case GetUp:
                    if (_elapsed + 1e-6 >= _getUpDuration)
                    {
                        VulnerabilityChanged?.Invoke(true);
                        Enter(Idle, "Idle");
                    }
                    break;
                case Recover:
                    if (_elapsed + 1e-6 >= RecoveryTime(_recover)) Enter(Idle, "Idle");
                    break;
                default: TrackHeight(dt, targetDeltaX, targetDeltaY, targetAlive, homeDeltaX, targetCrouching); break;
            }
            return dt;
        }
        private void Face(float dx)
        {
            if (dx != 0f && Motion.SetFacing(dx < 0f ? -1 : 1)) OnFacingChanged?.Invoke(FacingSign);
        }
        private float EffectiveDetectRange(float dx, bool targetCrouching)
        {
            if (CurrentStateId != Idle || !targetCrouching) return _detect;
            bool inFront = dx == 0f || (dx > 0f ? 1 : -1) == FacingSign;
            return inFront ? _crouchFrontDetect : _crouchBackDetect;
        }
        private void TrackHeight(float dt, float dx, float dy, bool alive, float home, bool targetCrouching)
        {
            float detectRange = EffectiveDetectRange(dx, targetCrouching);
            bool detected = alive && Math.Abs(dx) <= detectRange;
            if (_archer)
            {
                TrackArcher(dx, dy, home, detected);
                return;
            }
            bool elevated = Math.Abs(dy) > _threshold && _mode != EnemyAntiCheeseMode.None;
            if (!detected || !elevated) _verticalCheeseElapsed = 0;
            if (CurrentStateId == Retreat && detected && !elevated)
            {
                Face(dx);
                Enter(Chase, "Run");
                return;
            }
            if (CurrentStateId != Retreat)
            {
                if (!detected || !elevated) { Track(dx, alive, detectRange, dt); return; }
                Face(dx);
                if (CurrentStateId != Idle) Enter(Idle, "Idle");
                _verticalCheeseElapsed += dt;
                if (_verticalCheeseElapsed + 1e-6 < _grace) return;
                if (_mode == EnemyAntiCheeseMode.RangedThrow && Math.Abs(dx) <= _throwRange)
                {
                    if (ThrowCooldownRemaining <= 0f) Enter(Throw, "Enemy_Throw");
                    return;
                }
            }
            if (Math.Abs(home) <= _retreatTol)
            {
                if (CurrentStateId != Idle) Enter(Idle, "Idle");
                return;
            }
            Face(home);
            if (CurrentStateId != Retreat) Enter(Retreat, "Run");
            Motion.SetDesiredMoveVelocity(FacingSign * Math.Min(_speed, Math.Abs(home) / dt));
        }
        private void TrackArcher(float dx, float dy, float home, bool detected)
        {
            if (!detected || Math.Abs(dy) > _threshold * 2f)
            {
                if (CurrentStateId != Idle) Enter(Idle, "Idle");
                return;
            }
            Face(dx);
            if (Math.Abs(dx) > _throwRange)
            {
                if (CurrentStateId != Chase) Enter(Chase, "Run");
                Motion.SetDesiredMoveVelocity(FacingSign * _speed);
            }
            else if (ThrowCooldownRemaining <= 0f) Enter(Throw, "Bow_Draw");
            else if (Math.Abs(dx) < _spacing && home * FacingSign < 1.5f)
            {
                if (CurrentStateId != Backstep) Enter(Backstep, "Bow_Back");
                Motion.SetDesiredMoveVelocity(-FacingSign * _speed);
            }
            else if (CurrentStateId != Idle) Enter(Idle, "Idle");
        }

        private void Track(float dx, bool alive, float detectRange, float dt)
        {
            float distance = Math.Abs(dx);
            if (!alive || !(distance <= detectRange))
            {
                if (CurrentStateId != Idle) Enter(Idle, "Idle");
                return;
            }
            if (_bash != null)
            {
                TrackShield(dx, dt);
                return;
            }
            Face(dx);
            if (CurrentStateId == Idle) Enter(Chase, "Run");
            if (_awaken != null && !IsAwakened && Health.Normalized < .5f)
            {
                IsAwakened = true;
                _lastOpening = null;
                BeginSwing(_awaken, dx);
                return;
            }
            if (distance <= _range && AttackCooldownRemaining <= 0f)
            {
                if (_rush != null && _thrust != null && _comboOpener != null)
                    TrackKnight(dx, distance);
                else StartSwing(_chain ? 0 : _nextPattern, dx);
                return;
            }
            Motion.SetDesiredMoveVelocity(distance > _spacing ? _speed * FacingSign : 0f);
        }

        private void TrackKnight(float dx, float distance)
        {
            // Close the gap on foot after a missed rush. Never repeat it across the arena.
            if (distance > 3.65f && _lastOpening == _rush)
            {
                Motion.SetDesiredMoveVelocity(_speed * FacingSign);
                return;
            }
            var next = _thrust;
            if (distance <= 2.2f && _lastOpening != _comboOpener) next = _comboOpener;
            else if (distance > 3.65f || (distance > 2.2f && _lastOpening == _thrust)) next = _rush;
            _lastOpening = next;
            BeginSwing(next, dx);
        }

        private void StartSwing(int index, float dx)
        {
            _nextPattern = (index + 1) % _patterns.Count;
            BeginSwing(_patterns[index], dx);
        }

        private void BeginSwing(AttackStepSpec step, float dx)
        {
            ActiveAttackStep = step;
            _impactStopped = _swingStarted = false;
            Enter(Attack, ActiveAttackStep.AnimationStateName);
            if (ActiveAttackStep.IsActiveFrame(0)) Scan(dx);
        }

        private void AdvanceAttack(int before, float dx, float dy, bool canContinue)
        {
            var step = ActiveAttackStep;
            int end = CurrentStateFrame;
            int first = before == end ? end : before + 1;
            for (int frame = Math.Max(first, step.ActiveStartFrame);
                 frame <= end && frame < step.ActiveEndFrameExclusive; frame++)
            {
                CurrentStateFrame = frame;
                Scan(dx);
                if (CurrentStateId != Attack) return;
                if (Motion.IsFrozenByHitstop)
                {
                    if (frame < end) _elapsed = (double)frame / PixelConstants.CombatTargetFps;
                    return;
                }
            }
            CurrentStateFrame = end;
            if (!step.IsActiveFrame(end)) Motion.ClearOverrideVelocity();
            // Approach before the first damaging frame. The motor still resolves walls.
            if (end < step.ActiveStartFrame && (step == _rush || step == _thrust))
            {
                bool rush = step == _rush;
                int travel = rush ? 5 : 3;
                if (end >= step.ActiveStartFrame - travel)
                {
                    float remaining = Math.Max(0f, dx * FacingSign - (rush ? 1.15f : 1.35f));
                    float speed = Math.Min(rush ? 10.2f : 7.6f, remaining * PixelConstants.CombatTargetFps);
                    Motion.SetOverrideVelocity(speed * FacingSign);
                }
            }
            if (_awaken != null && step == _awaken && end < 4)
                Motion.SetOverrideVelocity(-1.75f * FacingSign);
            if (IsAwakened && step == _comboFinisher) AdvanceWave(before, end);
            if (step == _rise && end >= step.ActiveStartFrame-3 && end < step.ActiveStartFrame)
            {
                float space = Math.Max(0f, dx * FacingSign - .9f);
                Motion.SetOverrideVelocity(FacingSign * Math.Min(step.ForwardLungeSpeed, space * PixelConstants.CombatTargetFps));
            }
            if (canContinue && TryKnightFollowUp(step, before, end, dx)) return;
            if (end < step.TotalFrames) return;
            // Keep facing through the chain so rolling behind the attacker is safe.
            if ((step == _comboOpener || step == _comboMiddle) && _comboFinisher != null && canContinue && CanReachNextCut(dx, dy))
            {
                BeginSwing(step == _comboOpener ? _comboMiddle ?? _comboFinisher : _comboFinisher, dx);
                return;
            }
            if (_chain && _nextPattern != 0 && canContinue)
            {
                StartSwing(_nextPattern, dx);
                return;
            }
            AttackCooldownRemaining = RecoveryTime(_cooldown);
            Enter(Recover, "Idle");
        }
        private void Scan(float dx)
        {
            var step = ActiveAttackStep;
            if (!_swingStarted)
            {
                _swingStarted = true;
                _scanner?.BeginSwing();
                if (step != _bash) OnSlashVfxTriggered?.Invoke(step.SlashVfxId, FacingSign);
            }
            float lunge = step == _rise ? 0f : step.ForwardLungeSpeed;
            if ((_chain || _rush != null) && dx * FacingSign <= _spacing) lunge = 0f;
            Motion.SetOverrideVelocity(lunge * FacingSign);
            if (_scanner == null) return;
            var payload = new DamagePayload(_damage * step.DamageMultiplier, _poiseDamage * step.PoiseDamageMultiplier,
                step.KnockbackImpulse, IsAwakening ? (dx < 0 ? -1 : 1) : FacingSign, step.HitstopDuration, step.CanBeParried, this);
            _results.Clear();
            _scanner.ScanAndApplyDamage(step.HitboxOffset, step.HitboxSize, FacingSign, in payload, _results);
            // A live defender can synchronously stagger us during the scan.
            if (CurrentStateId != Attack) return;
            bool hit = false;
            foreach (var result in _results)
            {
                if (result.TriggeredParry)
                {
                    OnParriedByDefender(result.HitstopDuration);
                    return;
                }
                if (result.Outcome is DamageOutcome.Hit or DamageOutcome.Guarded or
                    DamageOutcome.GuardBroken or DamageOutcome.Dead) hit = true;
            }
            if (hit && !_impactStopped)
            {
                _impactStopped = true;
                Hitstop(step.HitstopDuration);
            }
        }
        private void Hitstop(float duration)
        {
            if (CombatMath.Positive(duration) == 0f) return;
            Motion.TriggerHitstop(duration);
            OnHitstopStarted?.Invoke(duration);
        }
        public void OnParriedByDefender(float hitstopDuration)
        {
            if (Health.IsDead || IsAwakening || IsParriedStagger || IsKnockdownProtected) return;
            Hitstop(hitstopDuration);
            Enter(Stagger, "Stagger_Break", StaggerReason.Parried);
        }
        public bool TryBeginExecution(int attackerFacingSign, float lockDurationSeconds)
        {
            if (!IsExecutable) return false;
            Face(-attackerFacingSign);
            _executionImpactReceived = false;
            _executionLockDuration = Math.Max(.1f, CombatMath.Positive(lockDurationSeconds));
            Motion.ResetMotion(FacingSign);
            VulnerabilityChanged?.Invoke(false);
            // Hold staggered posture during attacker's thrust windup; collapse starts on impact frame.
            Enter(Executed, "Stagger_Break");
            return true;
        }
        public DamageResult ApplyExecutionDamage(in DamagePayload payload)
        {
            if (Health.IsDead || CurrentStateId != Executed) return DamageResult.None();
            _executionImpactReceived = true;
            float hp = Health.ApplyDamage(payload.HealthDamage);
            float stop = payload.HitstopDuration;
            DamageResult result;
            if (Health.IsDead)
            {
                Motion.ResetMotion(FacingSign);
                VulnerabilityChanged?.Invoke(false);
                Enter(Dead, "Dead");
                result = DamageResult.Dead(hp, payload.PoiseDamage, stop, special: DamageSpecial.Execution);
            }
            else
            {
                Poise.ResetFull();
                _elapsed = CurrentStateFrame = 0;
                _executionLockDuration = _knockdownDuration;
                OnActionStarted?.Invoke("Executed", true);
                result = DamageResult.Hit(hp, payload.PoiseDamage, stop, true, DamageSpecial.Execution);
            }
            Hitstop(stop);
            OnDamaged?.Invoke(result);
            return result;
        }
        public void EndExecution(bool cancelled = false)
        {
            if (CurrentStateId != Executed) return;
            if (Health.IsDead)
            {
                VulnerabilityChanged?.Invoke(false);
                Enter(Dead, "Dead");
                return;
            }
            // Normal post-impact exit lets the enemy finish its full knockdown + get-up cycle.
            if (!cancelled && _executionImpactReceived) return;
            _executionImpactReceived = false;
            VulnerabilityChanged?.Invoke(true);
            Enter(Idle, "Idle");
        }
        public DamageResult ApplyDamage(in DamagePayload payload)
        {
            if (Health.IsDead || IsKnockdownProtected) return DamageResult.None();
            if (IsShieldRaised && payload.AttackDirection == -FacingSign)
                return BlockWithShield(in payload);
            bool backstab = payload.Special == DamageSpecial.StealthAttempt &&
                CurrentStateId == Idle && payload.AttackDirection == FacingSign;
            float dmgMult = backstab ? _backstabDamageMultiplier :
                IsParriedStagger ? _multiplier : IsPoiseBroken ? _poiseBreakMultiplier : 1f;
            float poiseDmg = payload.PoiseDamage * (backstab ? _backstabPoiseMultiplier : 1f);
            bool protectedCast = IsAwakening;
            if (protectedCast)
            {
                dmgMult = .1f;
                poiseDmg = 0f;
            }
            float hp = Health.ApplyDamage(payload.HealthDamage * dmgMult);
            float stop = protectedCast ? 0f : backstab ? Math.Max(payload.HitstopDuration, .12f) : payload.HitstopDuration;
            var special = backstab ? DamageSpecial.Backstab : DamageSpecial.None;
            DamageResult result;
            if (Health.IsDead)
            {
                Motion.ResetMotion(FacingSign);
                VulnerabilityChanged?.Invoke(false);
                Enter(Dead, "Dead");
                result = DamageResult.Dead(hp, poiseDmg, stop, special: special);
            }
            else if (protectedCast)
            {
                result = DamageResult.Hit(hp, 0f, 0f, false, special);
            }
            else
            {
                float impulse = payload.KnockbackImpulse * payload.AttackDirection;
                Motion.ApplyKnockback(impulse);
                KnockbackApplied?.Invoke(impulse);
                bool broken = Poise.ApplyPoiseDamage(poiseDmg) && !IsPoiseBroken && !IsParriedStagger;
                if (broken) Enter(Stagger, "Stagger_Break", StaggerReason.PoiseBreak);
                bool flinch = !broken && hp > 0f && poiseDmg > 0f &&
                    CurrentStateId != Stagger && _flinchCooldown <= 0f &&
                    ActiveAttackStep?.IsHyperArmorFrame(CurrentStateFrame) != true;
                if (flinch)
                {
                    _flinchCooldown = CombatEvents.FlinchCooldown;
                    _staggerDuration = CombatEvents.FlinchDuration(poiseDmg);
                    Enter(Stagger, "Stagger", StaggerReason.Flinch);
                }
                else if (!broken && CurrentStateId == Idle)
                {
                    Face(-payload.AttackDirection);
                    Enter(Chase, "Run");
                }
                result = DamageResult.Hit(hp, poiseDmg, stop, broken || flinch, special);
            }
            Hitstop(stop);
            OnDamaged?.Invoke(result);
            return result;
        }

        public void ResetForSandbox(int facingSign = 1)
        {
            int previous = FacingSign;
            Motion.ResetMotion(facingSign);
            _flinchCooldown = _executionLockDuration = 0f;
            _executionImpactReceived = false;
            Health.ResetFull();
            Poise.ResetFull();
            _verticalCheeseElapsed = 0;
            ThrowCooldownRemaining = AttackCooldownRemaining = 0f;
            _lastWasBash = false;
            _nextPattern = 0;
            IsAwakened = false;
            _lastOpening = null;
            Enter(Idle, "Idle");
            VulnerabilityChanged?.Invoke(true);
            if (previous != FacingSign) OnFacingChanged?.Invoke(FacingSign);
        }
    }
}
