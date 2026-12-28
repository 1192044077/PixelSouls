using System;
using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    public sealed class KeepPortcullis : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject bars = null;
        public bool Open => bars && !bars.activeSelf;
        public event Action Opened;
        public string PromptKey { get; private set; } = "[E] 从礼堂侧开启";

        public void Bind(GameObject obstacle) => bars = obstacle;
        public void ResetGate() => bars.SetActive(true);

        public bool CanInteract(in InteractionContext ctx)
        {
            if (!bars || Open || ctx.Actor is not PlayerCombatController actor || !actor || actor.Health.IsDead)
                return false;
            PromptKey = ctx.ActorPosition.x > transform.position.x ? "[E] 升起铁闸" : "[E] 从礼堂侧开启";
            return true;
        }

        public void Interact(in InteractionContext ctx)
        {
            if (!CanInteract(ctx) || ctx.ActorPosition.x <= transform.position.x) return;
            bars.SetActive(false);
            Opened?.Invoke();
        }
    }
}
