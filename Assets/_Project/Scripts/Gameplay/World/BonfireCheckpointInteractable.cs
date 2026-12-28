using System;
using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.World
{
    /// <summary>
    /// 魂火篝火检查点：按 [E] 点亮/休整，设为新重生点并回复血瓶、血精与常规敌人。
    /// </summary>
    public sealed class BonfireCheckpointInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string checkpointId = "bonfire.entry";
        [SerializeField] private string unlitPromptKey = "[E] Light Bonfire";
        [SerializeField] private string litPromptKey = "[E] Rest at Bonfire";
        [SerializeField] private bool startsLit = false;
        [SerializeField] private Vector2 respawnOffset = new(0.8f, 0f);
        [SerializeField, Min(0f)] private float cooldownSeconds = 0.5f;
        private float _nextAllowedTime;

        public string CheckpointId => checkpointId;
        public bool IsLit { get; private set; }
        public Vector2 RespawnPosition => (Vector2)transform.position + respawnOffset;
        public string PromptKey => IsLit ? litPromptKey : unlitPromptKey;

        public event Action<BonfireCheckpointInteractable, bool> OnActivated;
        public event Action<bool> OnLitStateChanged;

        private void Awake() => SetLit(startsLit);

        public void Configure(string id, bool lit, Vector2 offset)
        {
            checkpointId = id;
            startsLit = lit;
            respawnOffset = offset;
            SetLit(lit);
        }

        public void SetLit(bool lit)
        {
            IsLit = lit;
            OnLitStateChanged?.Invoke(IsLit);
        }

        public void ResetToInitial() => SetLit(startsLit);

        public bool CanInteract(in InteractionContext ctx)
            => ctx.Actor is PlayerCombatController player && player && !player.Health.IsDead &&
               Time.unscaledTime >= _nextAllowedTime;

        public void Interact(in InteractionContext ctx)
        {
            if (!CanInteract(in ctx)) return;
            _nextAllowedTime = Time.unscaledTime + cooldownSeconds;
            bool firstLit = !IsLit;
            if (firstLit) SetLit(true);
            OnActivated?.Invoke(this, firstLit);
        }
    }
}
