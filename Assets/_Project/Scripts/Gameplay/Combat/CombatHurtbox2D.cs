using PixelSoul.Core.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    public sealed class CombatHurtbox2D : MonoBehaviour, IDamageable
    {
        private IDamageable _owner;
        internal IDamageable Owner => _owner;
        public Collider2D Collider { get; private set; }
        public bool IsVulnerable { get; private set; } = true;
        public bool CanReceiveDamage => IsVulnerable && _owner != null && _owner.CanReceiveDamage;

        private void Awake() => Collider = GetComponent<Collider2D>();
        public void Bind(IDamageable owner) => _owner = owner;
        public void SetVulnerable(bool vulnerable) => IsVulnerable = vulnerable;

        public DamageResult ApplyDamage(in DamagePayload payload)
        {
            if (_owner == null) return DamageResult.None();
            return IsVulnerable ? _owner.ApplyDamage(in payload) : DamageResult.Invulnerable();
        }
    }
}
