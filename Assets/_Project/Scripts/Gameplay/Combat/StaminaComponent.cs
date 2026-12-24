using System;
using PixelSoul.Data.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    public sealed class StaminaModel
    {
        public float MaxStamina { get; }
        public float CurrentStamina { get; private set; }

        public StaminaModel(float maxStamina, float regenPerSecond, float regenDelay, float exhaustedRegenDelay, float maxDebt)
        {
            MaxStamina = CombatMath.Positive(maxStamina) > 0f ? maxStamina : 1f;
            _regenPerSecond = CombatMath.Positive(regenPerSecond);
            _regenDelay = CombatMath.Positive(regenDelay);
            _exhaustedRegenDelay = Math.Max(_regenDelay, CombatMath.Positive(exhaustedRegenDelay));
            _maxDebt = -CombatMath.Positive(-maxDebt);
            ResetFull();
        }

        private readonly float _regenPerSecond;
        private readonly float _regenDelay;
        private readonly float _exhaustedRegenDelay;
        private readonly float _maxDebt;
        public bool IsExhausted => CurrentStamina <= 0f;
        public bool CanSpendAction => CurrentStamina > 0f;
        public float RegenDelayRemaining { get; private set; }

        public bool TryConsumeAction(float cost)
        {
            if (!CanSpendAction || !(cost >= 0f && cost <= float.MaxValue)) return false;
            if (cost > 0f) Spend(cost);
            return true;
        }

        public bool ConsumeGuardDamage(float cost)
        {
            if (CombatMath.Positive(cost) == 0f) return false;
            Spend(cost);
            return IsExhausted;
        }

        private void Spend(float cost)
        {
            CurrentStamina = Math.Max(_maxDebt, CurrentStamina - cost);
            RegenDelayRemaining = Math.Max(RegenDelayRemaining, IsExhausted ? _exhaustedRegenDelay : _regenDelay);
        }

        public void Tick(float deltaTime, float regenMultiplier = 1f)
        {
            float dt = CombatMath.Positive(deltaTime);
            float wait = Math.Min(RegenDelayRemaining, dt);
            RegenDelayRemaining -= wait;
            double gain = (double)_regenPerSecond * CombatMath.Positive(regenMultiplier) * (dt - wait);
            CurrentStamina = Math.Min(MaxStamina, CurrentStamina + (float)gain);
        }

        public void ResetFull()
        {
            CurrentStamina = MaxStamina;
            RegenDelayRemaining = 0f;
        }
    }

    public sealed class StaminaComponent : MonoBehaviour
    {
        private StaminaModel _model;
        private StaminaModel Model => _model ??= new StaminaModel(100f, 32f, 0.60f, 1f, -25f);
        public event Action<float, float> OnStaminaChanged;
        public float CurrentStamina => Model.CurrentStamina;
        public float MaxStamina => Model.MaxStamina;
        public float RegenDelayRemaining => Model.RegenDelayRemaining;
        public bool IsExhausted => Model.IsExhausted;
        public bool CanSpendAction => Model.CanSpendAction;

        public void Initialize(CombatActorConfigSO config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            _model = new StaminaModel(config.MaxStamina, config.StaminaRegenPerSecond,
                config.StaminaRegenDelay, config.ExhaustedRegenDelay, config.MaxStaminaDebt);
            OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
        }

        public bool TryConsumeAction(float cost)
        {
            float before = CurrentStamina;
            bool result = Model.TryConsumeAction(cost);
            if (before != CurrentStamina) OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
            return result;
        }

        public bool ConsumeGuardDamage(float cost)
        {
            float before = CurrentStamina;
            bool result = Model.ConsumeGuardDamage(cost);
            if (before != CurrentStamina) OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
            return result;
        }

        public void Tick(float deltaTime, float regenMultiplier = 1f)
        {
            float before = CurrentStamina;
            Model.Tick(deltaTime, regenMultiplier);
            if (before != CurrentStamina) OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
        }

        public void ResetFull()
        {
            float before = CurrentStamina;
            Model.ResetFull();
            if (before != CurrentStamina) OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
        }
    }
}
