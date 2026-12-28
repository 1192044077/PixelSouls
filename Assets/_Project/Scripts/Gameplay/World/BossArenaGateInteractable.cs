using System;
using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    /// <summary>
    /// Boss 房雾门：按 [E] 从外侧穿过进入纯平地 Boss 房，随后封闭雾门防逃课；击败或重生后解封。
    /// </summary>
    public sealed class BossArenaGateInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string promptKey = "[E] Traverse Fog";
        [SerializeField] private Vector2 arenaEntryPosition = new(40f, 0f);
        [SerializeField] private BoxCollider2D blockingCollider = null;
        [SerializeField] private GameObject fogVisualRoot = null;
        [SerializeField] private float approachSideSign = -1f; // -1: player approaches from left

        public bool IsSealed { get; private set; }
        public bool IsCleared { get; private set; }
        public Vector2 ArenaEntryPosition => arenaEntryPosition;
        public string PromptKey => promptKey;

        public event Action<BossArenaGateInteractable> OnTraversed;

        public void Configure(Vector2 entryPos, BoxCollider2D blocker, GameObject visualRoot, float sideSign = -1f)
        {
            arenaEntryPosition = entryPos;
            blockingCollider = blocker;
            fogVisualRoot = visualRoot;
            approachSideSign = sideSign < 0f ? -1f : 1f;
            SetGateState(sealedArena: false, cleared: false);
        }

        public void SetGateState(bool sealedArena, bool cleared)
        {
            IsSealed = sealedArena;
            IsCleared = cleared;
            // Blocking wall is active whenever the boss is not defeated (player must interact [E] to traverse,
            // and cannot walk back out once sealed inside).
            if (blockingCollider) blockingCollider.enabled = !cleared;
            if (fogVisualRoot) fogVisualRoot.SetActive(!cleared);
        }

        public bool CanInteract(in InteractionContext ctx)
        {
            if (IsSealed || IsCleared) return false;
            if (!(ctx.Actor is PlayerCombatController player) || !player || player.Health.IsDead) return false;
            float dx = ctx.ActorPosition.x - transform.position.x;
            return approachSideSign < 0f ? dx <= 0.35f : dx >= -0.35f;
        }

        public void Interact(in InteractionContext ctx)
        {
            if (!CanInteract(in ctx)) return;
            if (ctx.Actor is PlayerCombatController player && player)
                player.TeleportTo(arenaEntryPosition);
            SetGateState(sealedArena: true, cleared: false);
            OnTraversed?.Invoke(this);
        }
    }
}
