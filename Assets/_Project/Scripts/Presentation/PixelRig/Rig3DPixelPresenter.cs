using System.Collections.Generic;
using PixelSoul.Data.Combat;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    public sealed class Rig3DPixelPresenter : MonoBehaviour, IActorVisual
    {
        [SerializeField] private PixelQuadController quadController = null;
        [SerializeField] private RigStudioPool pool = null;
        [SerializeField] private GameObject rigPrefab = null;
        [SerializeField] private bool isPlayerRig = true;
        [SerializeField] private bool useTint = false;
        [SerializeField] private Color tintOverride = default;
        [SerializeField] private GameObject initialWeaponPrefab = null;
        [SerializeField] private AnimatorOverrideController initialOverride = null;
        [SerializeField] private GameObject initialShieldPrefab = null;

        private readonly Dictionary<string, float> _lengths = new();
        private RigSlotHandle _slot;
        private bool _oneHanded = true;
        private GameObject _shield;

        private void Awake()
        {
            _slot = pool.AcquireSlot(rigPrefab, isPlayerRig, useTint ? tintOverride : (Color?)null);
            quadController.GetComponent<MeshRenderer>().sharedMaterial = _slot.QuadMaterial;
            if (initialWeaponPrefab)
            {
                _oneHanded = !initialOverride;
                _slot.Equiper.Equip(initialWeaponPrefab, initialOverride);
            }
            if (initialShieldPrefab) SetOffhandVisual(initialShieldPrefab, _oneHanded);
            CacheLengths();
        }

        private void CacheLengths()
        {
            _lengths.Clear();
            var controller = _slot.Animator.runtimeAnimatorController;
            if (!controller) return;
            foreach (var clip in controller.animationClips)
                if (clip) _lengths[clip.name] = clip.length;
            if (controller is AnimatorOverrideController overrides)
            {
                var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(overrides.overridesCount);
                overrides.GetOverrides(pairs);
                foreach (var pair in pairs)
                    if (pair.Key) _lengths[pair.Key.name] = (pair.Value ? pair.Value : pair.Key).length;
            }
        }

        public void PlayAction(string stateName, bool forceImmediateRefresh, float targetDurationSeconds = 0f)
        {
            var anim = _slot.Animator;
            if (!anim.runtimeAnimatorController) return;
            string state = stateName switch
            {
                "Enemy_Slash_Fast" or "Enemy_Throw" => "Attack_Light_01",
                "Enemy_Cleave_Slow" or "PlungeFall" or "PlungeLand" => "Attack_Heavy",
                "PlungeWindup" => "Guard",
                "Jump" => "Run",
                "Fall" => "Idle",
                _ => stateName ?? "Idle"
            };
            int hash = Animator.StringToHash(state);
            if (!anim.HasState(0, hash))
            {
                state = state.StartsWith("Attack_", System.StringComparison.Ordinal) ? "Attack_Light_01" : "Idle";
                hash = Animator.StringToHash(state);
                if (!anim.HasState(0, hash)) return;
            }
            anim.speed = targetDurationSeconds > .01f && _lengths.TryGetValue(state, out float length)
                ? Mathf.Clamp(length / targetDurationSeconds, .55f, 2.25f) : 1f;
            var weapon = _slot.Equiper.CurrentWeaponObject;
            if (weapon)
                weapon.transform.localRotation = state == "Guard" && _oneHanded && !_slot.Equiper.IsOffhandVisible
                    ? Quaternion.Euler(-35, 0, 0) : Quaternion.identity;
            anim.Play(hash, 0, 0f);
            if (forceImmediateRefresh) _slot.Stepper.ForceRefresh(0f);
        }

        public void EquipWeaponVisual(WeaponDataSO weapon)
        {
            _oneHanded = weapon && weapon.AllowsOffhand;
            _slot.Equiper.Equip(weapon?.Weapon3DPrefab, weapon?.RigOverrideController);
            _slot.Equiper.SetOffhandSuppressed(!_oneHanded);
            CacheLengths();
        }

        public void SetOffhandVisual(GameObject offhandPrefab, bool visible)
        {
            if (_shield != offhandPrefab)
            {
                _shield = offhandPrefab;
                _slot.Equiper.EquipOffhand(offhandPrefab);
            }
            _slot.Equiper.SetOffhandSuppressed(!visible);
        }

        public void SetFacing(int facingSign) => quadController.SetFacing(facingSign);
        public void TriggerHitstop(float duration) => _slot.Stepper.TriggerHitstop(duration);
        public void TriggerHitFlash(float duration) => quadController.TriggerHitFlash(duration);
        private void OnDestroy() => _slot?.Release();
    }
}
