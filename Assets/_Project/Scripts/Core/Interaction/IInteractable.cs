using UnityEngine;

namespace PixelSoul.Core.Interaction
{
    public readonly struct InteractionContext
    {
        public object Actor { get; }
        public Vector2 ActorPosition { get; }
        public int FacingSign { get; }

        public InteractionContext(object actor, Vector2 actorPosition, int facingSign)
        {
            Actor = actor;
            ActorPosition = actorPosition;
            FacingSign = facingSign;
        }
    }

    public interface IInteractable
    {
        string PromptKey { get; }
        bool CanInteract(in InteractionContext ctx);
        void Interact(in InteractionContext ctx);
    }
}
