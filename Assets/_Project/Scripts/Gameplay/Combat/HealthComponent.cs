using System;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    internal static class CombatMath
    {
        public static float Positive(float value) => value > 0f && value <= float.MaxValue ? value : 0f;
    }

    public sealed class HealthModel
    {
        public float MaxHealth { get; }
        public float CurrentHealth { get; private set; }

        public HealthModel(float maxHealth)
        {
            MaxHealth = CombatMath.Positive(maxHealth) > 0f ? maxHealth : 1f;
            ResetFull();
        }

        public bool IsDead => CurrentHealth <= 0f;
        public float Normalized => CurrentHealth / MaxHealth;

        public float ApplyDamage(float amount)
        {
            float before = CurrentHealth;
            CurrentHealth = Math.Max(0f, before - CombatMath.Positive(amount));
            return before - CurrentHealth;
        }

        public float Heal(float amount)
        {
            if (IsDead) return 0f;
            float before = CurrentHealth;
            CurrentHealth = Math.Min(MaxHealth, before + CombatMath.Positive(amount));
            return CurrentHealth - before;
        }

        public void ResetFull()
        {
            CurrentHealth = MaxHealth;
        }
    }

    public sealed class HealthComponent : MonoBehaviour
    {
        private HealthModel _model;
        private HealthModel Model => _model ??= new HealthModel(100f);
        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;
        public float CurrentHealth => Model.CurrentHealth;
        public float MaxHealth => Model.MaxHealth;
        public bool IsDead => Model.IsDead;
        public float Normalized => Model.Normalized;

        public void Initialize(float maxHealth)
        {
            _model = new HealthModel(maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public float ApplyDamage(float amount)
        {
            float before = CurrentHealth;
            float result = Model.ApplyDamage(amount);
            if (before != CurrentHealth) OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            if (result > 0f && IsDead) OnDied?.Invoke();
            return result;
        }

        public float Heal(float amount)
        {
            float before = CurrentHealth;
            float result = Model.Heal(amount);
            if (before != CurrentHealth) OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            return result;
        }

        public void ResetFull()
        {
            float before = CurrentHealth;
            Model.ResetFull();
            if (before != CurrentHealth) OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }
    }
}
