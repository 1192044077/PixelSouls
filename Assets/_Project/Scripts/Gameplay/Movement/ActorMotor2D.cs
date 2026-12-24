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

        public int FacingSign => Model.FacingSign;
        public bool IsFrozenByHitstop => Model.IsFrozenByHitstop;
        public float CurrentVelocityX => Model.CurrentVelocityX;
        public event Action<int> OnFacingChanged;
        public event Action<float> OnHitstopTriggered;

        private void Awake() => TryGetComponent(out _body);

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
