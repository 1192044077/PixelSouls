using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    public sealed class StairPortalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string promptKey = "[E] Use Stairs";
        [SerializeField] private StairPortalInteractable destination = null;
        [SerializeField] private Vector2 arrivalOffset = Vector2.zero;
        [SerializeField, Min(0f)] private float cooldownSeconds = .35f;
        private float _nextAllowedTime;
        public string PromptKey => promptKey;

        public void Configure(StairPortalInteractable dest, string prompt, Vector2 offset)
        {
            destination = dest;
            promptKey = prompt;
            arrivalOffset = offset;
        }

        public bool CanInteract(in InteractionContext ctx) => CanInteractAt(ctx, Time.unscaledTime);
        public void Interact(in InteractionContext ctx) => InteractAt(ctx, Time.unscaledTime);

        public bool CanInteractAt(in InteractionContext ctx, float now)
            => destination && ctx.Actor != null && now >= _nextAllowedTime;

        public void InteractAt(in InteractionContext ctx, float now)
        {
            if (!CanInteractAt(ctx, now)) return;
            Vector2 arrival = (Vector2)destination.transform.position + destination.arrivalOffset;
            _nextAllowedTime = now + cooldownSeconds;
            destination._nextAllowedTime = now + destination.cooldownSeconds;
            if (ctx.Actor is PlayerCombatController player && player) player.TeleportTo(arrival);
        }
    }
}
