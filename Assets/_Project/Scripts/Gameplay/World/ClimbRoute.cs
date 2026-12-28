using System;
using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    public sealed class ClimbRoute : MonoBehaviour, IInteractable
    {
        [SerializeField] private BoxCollider2D hatch;
        [SerializeField] private GameObject line;
        [SerializeField] private GameObject coil;
        [SerializeField] private bool startsCoiled;
        [SerializeField] private string shortcutId;

        public BoxCollider2D Hatch => hatch;
        public float Height => hatch.bounds.max.y - transform.position.y;
        public bool Deployed => line.activeSelf;
        public string PromptKey { get; private set; }
        public event Action<string> Opened;

        public void Configure(BoxCollider2D platform, GameObject art, GameObject roll, string id)
        {
            hatch = platform;
            line = art;
            coil = roll;
            shortcutId = id;
            startsCoiled = !string.IsNullOrEmpty(id);
            ResetRoute();
        }

        public void ResetRoute() => SetLine(!startsCoiled);
        private void SetLine(bool deployed)
        {
            line.SetActive(deployed);
            if (coil) coil.SetActive(!deployed);
        }

        public bool CanInteract(in InteractionContext ctx)
        {
            if (ctx.Actor is not PlayerCombatController p || !p || !p.IsGrounded ||
                p.CurrentStateId != CombatStateId.Locomotion) return false;
            Vector2 local = ctx.ActorPosition - (Vector2)transform.position;
            if (Mathf.Abs(local.x) > .78f) return false;
            bool above = Mathf.Abs(local.y - Height) < .22f;
            if (!above && (Mathf.Abs(local.y) > .22f || !Deployed)) return false;
            PromptKey = !Deployed ? "[E] 放下铁链" : above ? "[E] 沿链下行" : "[E] 攀登铁链";
            return true;
        }

        public void Interact(in InteractionContext ctx)
        {
            if (!CanInteract(ctx)) return;
            if (!Deployed)
            {
                SetLine(true);
                Opened?.Invoke(shortcutId);
                return;
            }
            ((PlayerCombatController)ctx.Actor).TryClimb(this, ctx.ActorPosition.y > transform.position.y + .5f);
        }
    }
}
