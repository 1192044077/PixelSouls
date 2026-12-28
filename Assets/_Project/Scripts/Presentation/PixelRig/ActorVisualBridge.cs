using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.Presentation.Vfx;
using PixelSoul.Presentation.Audio;
using PixelSoul.Presentation.Cameras;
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
        [SerializeField] private PixelCameraFollow2D view = null;
        private string _action;
        private CombatAudioPresenter _sound;

        private void OnEnable()
        {
            _visual = presenter;
            _sound = GetComponent<CombatAudioPresenter>();
            if (view && _sound) view.ViewReset += _sound.Clear;
            if (view) view.ViewReset += slashVfxPresenter.Clear;
            if (player)
            {
                player.OnFacingChanged += Facing;
                player.OnActionStarted += ActionStarted;
                player.OnHitstopStarted += Hitstop;
                player.OnDamaged += Damaged;
                player.OnSlashVfxTriggered += Slash;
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
            if (view && _sound) view.ViewReset -= _sound.Clear;
            if (view) view.ViewReset -= slashVfxPresenter.Clear;
            if (player)
            {
                player.OnFacingChanged -= Facing;
                player.OnActionStarted -= ActionStarted;
                player.OnHitstopStarted -= Hitstop;
                player.OnDamaged -= Damaged;
                player.OnSlashVfxTriggered -= Slash;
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
        private void ActionStarted(string state, bool force)
        {
            _action = state;
            if (_sound) _sound.ActionStarted(state);
            // Preserve the combat event name for audio, select the deflected pose only on the rig.
            if (enemy && state == "Stagger_Break" && enemy.IsParriedStagger) state = "Stagger_Parried";
            _visual.PlayAction(state, force,
                player ? player.CurrentActionDurationSeconds : enemy.CurrentActionDurationSeconds);
        }

        private int _rushFrame = -1;
        private void LateUpdate()
        {
            if (_action != "Cinder_Rush" || !enemy) { _rushFrame = -1; return; }
            int frame = enemy.CurrentStateFrame;
            if (frame == _rushFrame) return;
            _rushFrame = frame;
            if (frame is 5 or 8 or 10) slashVfxPresenter.RushDust(enemy.FacingSign);
        }

        private void Slash(string id, int sign)
        {
            float duration = player ? player.CurrentActionDurationSeconds : enemy.CurrentActionDurationSeconds;
            int frame = player ? player.CurrentStateFrame : enemy.CurrentStateFrame;
            if (_sound) _sound.Swing(presenter.UsesGreatsword, id == "vfx.slash.plunge");
            if (_action == "Cinder_Slam" && view) view.Impact(2, sign);
            presenter.AlignSwing(duration - (float)frame / PixelConstants.CombatTargetFps);
            slashVfxPresenter.PlaySlash(id, sign, _action, presenter.UsesGreatsword);
        }
        private void Hitstop(float duration)
        {
            _visual.TriggerHitstop(duration);
            slashVfxPresenter.TriggerHitstop(duration);
        }

        private void Damaged(DamageResult result)
        {
            // OnDamaged carries the parry result too. Play each resolved contact once.
            if (result.Outcome is DamageOutcome.None or DamageOutcome.Invulnerable) return;
            if (_sound) _sound.Impact(result);
            _visual.TriggerHitFlash(result.Outcome switch
            {
                DamageOutcome.Guarded => .06f,
                DamageOutcome.Parried => .15f,
                _ => .12f
            });
            int facing = player ? player.FacingSign : enemy.FacingSign;
            int kick = slashVfxPresenter.PlayImpact(result, facing);
            if (view && kick > 0) view.Impact(kick, -facing);
        }
        private void Equip(WeaponDataSO weapon) => _visual.EquipWeaponVisual(weapon);
        private void Shield(ShieldDataSO shield, bool visible) =>
            _visual.SetOffhandVisual(shield ? shield.Shield3DPrefab : null, visible);
    }
}
