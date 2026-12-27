using System;
using PixelSoul.Core.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Movement
{
    public sealed class FlatGroundMotionModel
    {
        private readonly HitstopClock _clock = new();
        public int FacingSign { get; private set; } = 1;
        public float DesiredMoveVelocityX { get; private set; }
        public bool HasOverrideVelocity { get; private set; }
        public float OverrideVelocityX { get; private set; }
        public float KnockbackVelocityX { get; private set; }
        public float KnockbackDamping { get; }
        public bool IsFrozenByHitstop => _clock.IsFrozen;
        public float CurrentVelocityX { get; private set; }

        public bool IsGrounded { get; private set; } = true;
        public bool IsOnOneWayPlatform { get; private set; }
        public float CurrentVelocityY { get; private set; }
        public float CoyoteTimeRemaining { get; private set; }
        public float DropThroughRemaining { get; private set; }
        public float PeakAirY { get; private set; }
        public float LastLandingFallHeight { get; private set; }
        public bool JustLanded { get; private set; }
        public float CurrentAirHeight { get; private set; }
        public bool HasVerticalOverride { get; private set; }
        public float OverrideVelocityY { get; private set; }

        // A capsule can balance indefinitely on another capsule. Keep the target in
        // front on a centred drop and limit downward pressure until the bodies clear.
        public static Vector2 SlideOffEnemy(float dx, int facing, Vector2 velocity, float movingFraction)
        {
            float side = Mathf.Abs(dx) > .025f ? Mathf.Sign(dx) : -facing;
            float speed = Mathf.Max(velocity.x * side, 3.6f * movingFraction);
            return new Vector2(side * speed, Mathf.Max(velocity.y, -2f * movingFraction));
        }

        private static float Positive(float value) => Math.Max(0f, Finite(value));

        public void SetGroundedState(bool grounded, bool onOneWayPlatform, float currentY,
            float airHeight = float.PositiveInfinity)
        {
            currentY = Finite(currentY);
            if (grounded && !IsGrounded)
            {
                JustLanded = true;
                LastLandingFallHeight = Positive(PeakAirY - currentY);
            }
            if (!grounded) JustLanded = false;
            PeakAirY = grounded || IsGrounded ? currentY : Math.Max(PeakAirY, currentY);
            CurrentAirHeight = grounded ? 0f : (float.IsPositiveInfinity(airHeight) ? float.PositiveInfinity : Positive(airHeight));
            if (grounded && CurrentVelocityY < 0f) CurrentVelocityY = 0f;
            IsOnOneWayPlatform = grounded && onOneWayPlatform;
            IsGrounded = grounded;
        }

        public bool ConsumeJustLanded()
        {
            bool landed = JustLanded;
            JustLanded = false;
            return landed;
        }

        public void RefreshCoyote(float duration)
        {
            if (IsGrounded) CoyoteTimeRemaining = Positive(duration);
        }

        public void TickVerticalTimers(float dt)
        {
            dt = Positive(dt);
            if (!IsGrounded) CoyoteTimeRemaining = Positive(CoyoteTimeRemaining - dt);
            DropThroughRemaining = Positive(DropThroughRemaining - dt);
        }

        public bool TryJump(float jumpVelocity)
        {
            if (!IsGrounded && CoyoteTimeRemaining <= 0f) return false;
            CurrentVelocityY = Positive(jumpVelocity);
            IsGrounded = IsOnOneWayPlatform = JustLanded = false;
            CoyoteTimeRemaining = 0f;
            return true;
        }

        public bool TryStartDropThrough(float duration)
        {
            if (!IsGrounded || !IsOnOneWayPlatform) return false;
            DropThroughRemaining = Positive(duration);
            IsGrounded = IsOnOneWayPlatform = JustLanded = false;
            CoyoteTimeRemaining = 0f;
            CurrentVelocityY = Math.Min(CurrentVelocityY, -1.5f);
            return true;
        }

        public void SetVerticalOverride(float vy)
        {
            HasVerticalOverride = true;
            CurrentVelocityY = OverrideVelocityY = Finite(vy);
        }

        public void ClearVerticalOverride()
        {
            HasVerticalOverride = false;
            OverrideVelocityY = 0f;
        }

        public float StepVertical(float effectiveDt, float gravity, float fallGravityMultiplier, float maxFallSpeed)
        {
            if (Positive(effectiveDt) == 0f) return 0f;
            if (HasVerticalOverride) return CurrentVelocityY = OverrideVelocityY;
            if (IsGrounded && CurrentVelocityY <= 0f) return CurrentVelocityY = 0f;
            float scale = CurrentVelocityY < 0f ? Positive(fallGravityMultiplier) : 1f;
            return CurrentVelocityY = Math.Max(-Positive(maxFallSpeed),
                CurrentVelocityY - Positive(gravity) * scale * effectiveDt);
        }

        public float IntegrateVerticalForSimulation(float effectiveDt, float gravity, float fallGravityMultiplier,
            float maxFallSpeed, float currentY)
        {
            float vy = StepVertical(effectiveDt, gravity, fallGravityMultiplier, maxFallSpeed);
            float nextY = currentY + vy * Positive(effectiveDt);
            PeakAirY = Math.Max(PeakAirY, Math.Max(currentY, nextY));
            return nextY;
        }

        public FlatGroundMotionModel(float knockbackDamping = 18f)
        {
            KnockbackDamping = Math.Max(0f, Finite(knockbackDamping));
        }

        private static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;

        public bool SetFacing(int sign)
        {
            int next = sign < 0 ? -1 : 1;
            if (FacingSign == next) return false;
            FacingSign = next;
            return true;
        }

        public void SetDesiredMoveVelocity(float vx) => DesiredMoveVelocityX = Finite(vx);

        public void SetOverrideVelocity(float vx)
        {
            HasOverrideVelocity = true;
            OverrideVelocityX = Finite(vx);
        }

        public void ClearOverrideVelocity()
        {
            HasOverrideVelocity = false;
            OverrideVelocityX = 0f;
        }

        public void ApplyKnockback(float impulseX)
            => KnockbackVelocityX = Finite(KnockbackVelocityX + Finite(impulseX));

        public void TriggerHitstop(float duration)
        {
            _clock.Trigger(duration);
            if (_clock.IsFrozen) CurrentVelocityX = 0f;
        }

        public float Step(float deltaTime, out float effectiveLogicDt)
        {
            effectiveLogicDt = _clock.Step(deltaTime);
            if (effectiveLogicDt <= 0f) return CurrentVelocityX = 0f;

            float decay = KnockbackDamping * effectiveLogicDt;
            KnockbackVelocityX = KnockbackVelocityX > 0f
                ? Math.Max(0f, KnockbackVelocityX - decay)
                : Math.Min(0f, KnockbackVelocityX + decay);
            float move = HasOverrideVelocity ? OverrideVelocityX : DesiredMoveVelocityX;
            CurrentVelocityX = Finite(move + KnockbackVelocityX);
            return CurrentVelocityX;
        }

        public void ResetMotion(int facingSign = 1)
        {
            SetFacing(facingSign);
            _clock.Clear();
            ClearVerticalOverride();
            IsGrounded = true;
            IsOnOneWayPlatform = JustLanded = false;
            CurrentVelocityY = CoyoteTimeRemaining = DropThroughRemaining = 0f;
            PeakAirY = CurrentAirHeight = LastLandingFallHeight = 0f;
            ClearOverrideVelocity();
            DesiredMoveVelocityX = KnockbackVelocityX = CurrentVelocityX = 0f;
        }
    }

    public sealed class ActorMotor2D : MonoBehaviour
    {
        [SerializeField] private bool autoStepInFixedUpdate = false;
        [SerializeField, Min(0f)] private float knockbackDamping = 18f;
        private Rigidbody2D _body;
        private FlatGroundMotionModel _model;
        private FlatGroundMotionModel Model => _model ??= new FlatGroundMotionModel(knockbackDamping);

        public bool IsGrounded => Model.IsGrounded;
        public float CurrentVelocityY => Model.CurrentVelocityY;
        public float CurrentAirHeight => Model.CurrentAirHeight;
        public void SetGroundedState(bool grounded, bool onOneWayPlatform, float currentY,
            float airHeight = float.PositiveInfinity)
            => Model.SetGroundedState(grounded, onOneWayPlatform, currentY, airHeight);
        public bool TryJump(float jumpVelocity) => Model.TryJump(jumpVelocity);
        public bool TryStartDropThrough(float duration) => Model.TryStartDropThrough(duration);

        public int FacingSign => Model.FacingSign;
        public bool IsFrozenByHitstop => Model.IsFrozenByHitstop;
        public float CurrentVelocityX => Model.CurrentVelocityX;
        public event Action<int> OnFacingChanged;
        public event Action<float> OnHitstopTriggered;

        private void Awake()
        {
            if (TryGetComponent(out _body) && _body.bodyType == RigidbodyType2D.Dynamic)
                _body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void Initialize(float damping)
        {
            knockbackDamping = damping > 0f && damping <= float.MaxValue ? damping : 0f;
            int facing = _model != null ? _model.FacingSign : 1;
            _model = new FlatGroundMotionModel(knockbackDamping);
            _model.SetFacing(facing);
        }

        private void FixedUpdate()
        {
            if (autoStepInFixedUpdate) StepFixed(Time.fixedDeltaTime);
        }

        public bool SetFacing(int sign)
        {
            if (!Model.SetFacing(sign)) return false;
            OnFacingChanged?.Invoke(FacingSign);
            return true;
        }

        public void SetDesiredMoveVelocity(float vx) => Model.SetDesiredMoveVelocity(vx);
        public void SetOverrideVelocity(float vx) => Model.SetOverrideVelocity(vx);
        public void ClearOverrideVelocity() => Model.ClearOverrideVelocity();
        public void ApplyKnockback(float impulseX) => Model.ApplyKnockback(impulseX);

        public void TriggerHitstop(float duration)
        {
            if (!(duration > 0f && duration <= float.MaxValue)) return;
            Model.TriggerHitstop(duration);
            if (_body != null) _body.velocity = Vector2.zero;
            OnHitstopTriggered?.Invoke(duration);
        }

        public float StepFixedVertical(float fixedDt, float verticalVelocity)
        {
            float vx = Model.Step(fixedDt, out float dt);
            if (_body)
                _body.velocity = dt > 0f ? new Vector2(vx, verticalVelocity) * (dt / fixedDt) : Vector2.zero;
            return dt;
        }

        public float StepFixed(float fixedDt)
        {
            float vx = Model.Step(fixedDt, out float dt);
            // Physics integrates the entire fixed step, including any frozen fraction.
            if (_body != null)
                _body.velocity = dt > 0f ? new Vector2(vx * (dt / fixedDt), _body.velocity.y) : Vector2.zero;
            return dt;
        }

        public void ResetMotion(int facingSign = 1)
        {
            int previous = FacingSign;
            Model.ResetMotion(facingSign);
            if (_body != null) _body.velocity = Vector2.zero;
            if (previous != FacingSign) OnFacingChanged?.Invoke(FacingSign);
        }
    }
}
