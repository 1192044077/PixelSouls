using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat
{
    public sealed class CombatHitbox2D : MonoBehaviour, IHitboxScanner
    {
        [SerializeField] private LayerMask targetLayers = default;
        [SerializeField] private Transform anchorRoot = null;
        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
        private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>(16);
        private IDamageable _owner;

        private void Awake() => Reset();
        private void Reset()
        {
            if (targetLayers.value == 0) targetLayers = LayerMask.GetMask(PixelConstants.LayerHurtbox);
            if (anchorRoot == null) anchorRoot = transform;
        }

        public void SetOwner(IDamageable owner) => _owner = owner;
        public void BeginSwing() => _hitTargets.Clear();

        public int ScanAndApplyDamage(Vector2 localOffset, Vector2 size, int facingSign,
            in DamagePayload payload, List<DamageResult> results)
        {
            int facing = facingSign < 0 ? -1 : 1;
            Vector2 center = (Vector2)anchorRoot.position + new Vector2(localOffset.x * facing, localOffset.y);
            int count = Physics2D.OverlapBoxNonAlloc(center, size, 0f, _overlapBuffer, targetLayers);
            int applied = 0;
            for (int i = 0; i < count; i++)
            {
                var collider = _overlapBuffer[i];
                if (collider == null) continue;
                IDamageable target = collider.GetComponent<CombatHurtbox2D>()
                    ?? collider.GetComponent<IDamageable>() ?? collider.GetComponentInParent<IDamageable>();
                if (target == null || !target.CanReceiveDamage) continue;
                var actor = (target as CombatHurtbox2D)?.Owner ?? target;
                if (actor == _owner || target == _owner || !_hitTargets.Add(actor)) continue;
                var result = target.ApplyDamage(in payload);
                results.Add(result);
                applied++;
                if (result.TriggeredParry) break;
            }
            return applied;
        }
    }
}
