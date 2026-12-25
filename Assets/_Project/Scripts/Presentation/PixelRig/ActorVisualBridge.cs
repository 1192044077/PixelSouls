using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Presentation.Vfx;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    public sealed class ActorVisualBridge : MonoBehaviour
    {
        [SerializeField] private PlayerCombatController player = null;
        [SerializeField] private EnemyCombatController enemy = null;
        [SerializeField] private Rig3DPixelPresenter presenter = null;
        [SerializeField] private SlashVfxPresenter slashVfxPresenter = null;
        private IActorVisual _visual;
        private int _parryFrame = -1;

        private void OnEnable()
        {
            _visual = presenter;
            if (player)
            {
                player.OnFacingChanged += Facing;
                player.OnActionStarted += ActionStarted;
                player.OnHitstopStarted += Hitstop;
                player.OnDamaged += Damaged;
                player.OnSlashVfxTriggered += Slash;
                player.OnParrySucceeded += Parry;
                player.OnWeaponEquipped += Equip;
                player.OnOffhandShieldChanged += Shield;
            }
            else if (enemy)
            {
                enemy.OnFacingChanged += Facing;
                enemy.OnActionStarted += ActionStarted;
                enemy.OnHitstopStarted += Hitstop;
                enemy.OnDamaged += Damaged;
                enemy.OnSlashVfxTriggered += Slash;
            }
        }

        private void OnDisable()
        {
            if (player)
            {
                player.OnFacingChanged -= Facing;
                player.OnActionStarted -= ActionStarted;
                player.OnHitstopStarted -= Hitstop;
                player.OnDamaged -= Damaged;
                player.OnSlashVfxTriggered -= Slash;
                player.OnParrySucceeded -= Parry;
                player.OnWeaponEquipped -= Equip;
                player.OnOffhandShieldChanged -= Shield;
            }
            else if (enemy)
            {
                enemy.OnFacingChanged -= Facing;
                enemy.OnActionStarted -= ActionStarted;
                enemy.OnHitstopStarted -= Hitstop;
                enemy.OnDamaged -= Damaged;
                enemy.OnSlashVfxTriggered -= Slash;
            }
        }

        private void Facing(int sign) => _visual.SetFacing(sign);
        private void ActionStarted(string state, bool force) => _visual.PlayAction(state, force,
            player ? player.CurrentActionDurationSeconds : enemy.CurrentActionDurationSeconds);
        private void Slash(string id, int sign) => slashVfxPresenter.PlaySlash(id, sign);
        private void Hitstop(float duration)
        {
            _visual.TriggerHitstop(duration);
            slashVfxPresenter.TriggerHitstop(duration);
        }

        private void Damaged(DamageResult result)
        {
            // PlayerCombatBrain emits success before damage. Keep the longer success flash.
            if (result.Outcome == DamageOutcome.Parried && _parryFrame == Time.frameCount) return;
            if (result.Outcome == DamageOutcome.Guarded) _visual.TriggerHitFlash(.06f);
            else if (result.Outcome is DamageOutcome.Hit or DamageOutcome.GuardBroken or
                     DamageOutcome.Dead or DamageOutcome.Parried) _visual.TriggerHitFlash(.12f);
        }

        private void Parry()
        {
            _parryFrame = Time.frameCount;
            _visual.TriggerHitFlash(.15f);
        }
        private void Equip(WeaponDataSO weapon) => _visual.EquipWeaponVisual(weapon);
        private void Shield(ShieldDataSO shield, bool visible) =>
            _visual.SetOffhandVisual(shield ? shield.Shield3DPrefab : null, visible);
    }
}
