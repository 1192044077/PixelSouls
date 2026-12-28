using System;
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
        [SerializeField] private bool startsLocked = false;
        [SerializeField] private bool unlockDestinationOnUse = false;
        [SerializeField] private string lockedPromptKey = "[E] Locked Shortcut";
        private float _nextAllowedTime;

        public bool IsLocked { get; private set; }
        public string PromptKey => IsLocked ? lockedPromptKey : promptKey;
        public event Action OnUnlocked;
        public event Action OnLockedAttempt;

        private void Awake() => IsLocked = startsLocked;

        public void Configure(StairPortalInteractable dest, string prompt, Vector2 offset,
            bool locked = false, bool unlocksDest = false, string lockedPrompt = "[E] Locked Shortcut")
        {
            destination = dest;
            promptKey = prompt;
            arrivalOffset = offset;
            startsLocked = locked;
            unlockDestinationOnUse = unlocksDest;
            lockedPromptKey = lockedPrompt;
            IsLocked = locked;
        }

        public void Unlock()
        {
            if (!IsLocked) return;
            IsLocked = false;
            OnUnlocked?.Invoke();
        }

        public void ResetLockState() => IsLocked = startsLocked;

        public bool CanInteract(in InteractionContext ctx) => CanInteractAt(ctx, Time.unscaledTime);
        public void Interact(in InteractionContext ctx) => InteractAt(ctx, Time.unscaledTime);

        public bool CanInteractAt(in InteractionContext ctx, float now)
            => destination && ctx.Actor != null && now >= _nextAllowedTime;

        public void InteractAt(in InteractionContext ctx, float now)
        {
            if (!CanInteractAt(ctx, now)) return;
            if (IsLocked)
            {
                _nextAllowedTime = now + cooldownSeconds;
                OnLockedAttempt?.Invoke();
                return;
            }
            if (unlockDestinationOnUse && destination.IsLocked) destination.Unlock();
            Vector2 arrival = (Vector2)destination.transform.position + destination.arrivalOffset;
            _nextAllowedTime = now + cooldownSeconds;
            destination._nextAllowedTime = now + destination.cooldownSeconds;
            if (ctx.Actor is PlayerCombatController player && player) player.TeleportTo(arrival);
        }
    }
}
