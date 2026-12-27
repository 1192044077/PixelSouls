using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Enemy
{
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        private const float Radius = .11f;
        private const float Lifetime = 3.2f;
        private readonly Collider2D[] _hits = new Collider2D[8];
        private Vector2 _velocity;
        public Vector2 Velocity => _velocity;
        public bool IsArrow { get; private set; }
        private float _gravity, _age;
        private DamagePayload _payload;
        private LayerMask _groundMask, _hurtboxMask;
        private bool _hitDone;

        public static Vector2 ComputeLaunchVelocity(float dx, float dy, float speed, float gravity)
        {
            float t = Mathf.Clamp(Mathf.Abs(dx) / Mathf.Max(1f, speed), .15f, 1.15f);
            // Give steep shots enough flight time to remain dodgeable.
            t = Mathf.Max(t, Mathf.Min(1.15f, Mathf.Abs(dy) / 10f));
            return Vector2.ClampMagnitude(new Vector2(dx / t, dy / t + .5f * gravity * t), 18f);
        }

        public void Launch(Vector2 origin, Vector2 initialVelocity, float gravity, float damage,
            float poiseDamage, bool canBeParried, object source, LayerMask groundMask, LayerMask hurtboxMask)
        {
            transform.position = origin;
            _velocity = initialVelocity;
            IsArrow = source is EnemyCombatController enemy && enemy.UsesLongbow;
            _gravity = gravity;
            _payload = new DamagePayload(damage, poiseDamage, 2f, initialVelocity.x < 0 ? -1 : 1,
                .06f, canBeParried, source);
            _groundMask = groundMask;
            _hurtboxMask = hurtboxMask;
            _age = 0;
            _hitDone = false;
        }

        private void FixedUpdate()
        {
            if (_hitDone) return;
            float dt = Time.fixedDeltaTime;
            _age += dt;
            Vector2 position = (Vector2)transform.position + _velocity * dt + Vector2.down * (.5f * _gravity * dt * dt);
            _velocity.y -= _gravity * dt;
            transform.position = position;
            if (_age >= Lifetime || (_age >= .08f && Physics2D.OverlapCircle(position, Radius, _groundMask)))
            {
                Finish();
                return;
            }
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(_hurtboxMask);
            int count = Physics2D.OverlapCircle(position, Radius, filter, _hits);
            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].TryGetComponent<CombatHurtbox2D>(out var box) ||
                    box.Owner == _payload.Source || box.Owner is EnemyCombatController || !box.CanReceiveDamage) continue;
                Finish();
                box.ApplyDamage(_payload);
                return;
            }
        }

        private void Finish()
        {
            _hitDone = true;
            Destroy(gameObject);
        }
    }
}
