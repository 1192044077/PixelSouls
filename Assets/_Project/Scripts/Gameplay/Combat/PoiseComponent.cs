using System;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    public sealed class PoiseModel
    {
        public float MaxPoise { get; }
        public float CurrentPoise { get; private set; }

        public PoiseModel(float maxPoise, float regenDelay, float regenPerSecond)
        {
            MaxPoise = CombatMath.Positive(maxPoise) > 0f ? maxPoise : 1f;
            _regenDelay = CombatMath.Positive(regenDelay);
            _regenPerSecond = CombatMath.Positive(regenPerSecond);
            ResetFull();
        }

        private readonly float _regenDelay;
        private readonly float _regenPerSecond;
        public float RegenDelayRemaining { get; private set; }

        public bool ApplyPoiseDamage(float amount, float hyperArmorMultiplier = 1f)
        {
            float damage = CombatMath.Positive(amount) * Math.Min(1f, CombatMath.Positive(hyperArmorMultiplier));
            if (damage <= 0f) return false;
            RegenDelayRemaining = _regenDelay;
            CurrentPoise -= damage;
            if (CurrentPoise > 0f) return false;
            CurrentPoise = MaxPoise;
            return true;
        }

        public void Tick(float deltaTime)
        {
            float dt = CombatMath.Positive(deltaTime);
            float wait = Math.Min(RegenDelayRemaining, dt);
            RegenDelayRemaining -= wait;
            CurrentPoise = Math.Min(MaxPoise, CurrentPoise + _regenPerSecond * (dt - wait));
        }

        public void ResetFull()
        {
            CurrentPoise = MaxPoise;
            RegenDelayRemaining = 0f;
        }
    }

    public sealed class PoiseComponent : MonoBehaviour
    {
        private PoiseModel _model;
        private PoiseModel Model => _model ??= new PoiseModel(30f, 3f, 15f);
        public event Action<float, float> OnPoiseChanged;
        public event Action OnPoiseBroken;
        public float CurrentPoise => Model.CurrentPoise;
        public float MaxPoise => Model.MaxPoise;
        public float RegenDelayRemaining => Model.RegenDelayRemaining;

        public void Initialize(float maxPoise, float regenDelay, float regenPerSecond)
        {
            _model = new PoiseModel(maxPoise, regenDelay, regenPerSecond);
            OnPoiseChanged?.Invoke(CurrentPoise, MaxPoise);
        }

        public bool ApplyPoiseDamage(float amount, float hyperArmorMultiplier = 1f)
        {
            float before = CurrentPoise;
            bool result = Model.ApplyPoiseDamage(amount, hyperArmorMultiplier);
            if (before != CurrentPoise) OnPoiseChanged?.Invoke(CurrentPoise, MaxPoise);
            if (result) OnPoiseBroken?.Invoke();
            return result;
        }

        public void Tick(float deltaTime)
        {
            float before = CurrentPoise;
            Model.Tick(deltaTime);
            if (before != CurrentPoise) OnPoiseChanged?.Invoke(CurrentPoise, MaxPoise);
        }

        public void ResetFull()
        {
            float before = CurrentPoise;
            Model.ResetFull();
            if (before != CurrentPoise) OnPoiseChanged?.Invoke(CurrentPoise, MaxPoise);
        }
    }
}
