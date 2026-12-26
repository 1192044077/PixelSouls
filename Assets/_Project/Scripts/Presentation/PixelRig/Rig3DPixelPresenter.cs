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
        private string _lastState = string.Empty;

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
            string req = stateName ?? "Idle";
            float startNorm = 0f;
            float fixedSpeed = 0f;
            string state = req switch
            {
                "Enemy_Slash_Fast" or "Enemy_Throw" or "AirAttack" => "Attack_Light_01",
                "Enemy_Cleave_Slow" => "Attack_Heavy",
                "PlungeWindup" => "Plunge",
                "PlungeFall" => "Plunge",
                "PlungeLand" => "Plunge",
                "Fall" => "Jump",
                _ => req
            };
            if (req == "PlungeWindup") { startNorm = .18f; fixedSpeed = 1.15f; }
            else if (req == "PlungeFall") { startNorm = .36f; fixedSpeed = .12f; }
            else if (req == "PlungeLand") { startNorm = .42f; }
            else if (req == "Jump") { startNorm = .12f; fixedSpeed = 1.0f; }
            else if (req == "Fall") { startNorm = .46f; fixedSpeed = .25f; }
            else if (req == "AirAttack") { startNorm = .12f; }

            int hash = Animator.StringToHash(state);
            if (!anim.HasState(0, hash))
            {
                state = state.StartsWith("Attack_", System.StringComparison.Ordinal) || state == "Plunge"
                    ? "Attack_Light_01" : "Idle";
                hash = Animator.StringToHash(state);
                if (!anim.HasState(0, hash)) return;
            }

            bool isAttack = state.StartsWith("Attack_", System.StringComparison.Ordinal);
            bool comboChain = isAttack && _lastState.StartsWith("Attack_", System.StringComparison.Ordinal);
            if (comboChain) startNorm = Mathf.Max(startNorm, .14f);
            else if (isAttack && startNorm <= 0f) startNorm = .05f;

            if (fixedSpeed > 0f)
            {
                anim.speed = fixedSpeed;
            }
            else if (targetDurationSeconds > .01f && _lengths.TryGetValue(state, out float length))
            {
                float span = Mathf.Max(.15f, length * (1f - startNorm));
                anim.speed = Mathf.Clamp(span / targetDurationSeconds, .60f, 4.5f);
            }
            else
            {
                anim.speed = state == "CrouchWalk" ? .95f : 1f;
            }

            var weapon = _slot.Equiper.CurrentWeaponObject;
            if (weapon)
                weapon.transform.localRotation = state == "Guard" && _oneHanded && !_slot.Equiper.IsOffhandVisible
                    ? Quaternion.Euler(-35, 0, 0) : Quaternion.identity;

            bool blend = comboChain ||
                state is "Idle" or "Run" or "CrouchIdle" or "CrouchWalk" or "Jump" &&
                !string.IsNullOrEmpty(_lastState) && _lastState != "Dead" && _lastState != "Stagger";
            if (blend && req != "PlungeLand")
            {
                anim.CrossFadeInFixedTime(hash, comboChain ? .055f : .08f, 0, startNorm);
                if (forceImmediateRefresh) _slot.Stepper.ForceRefresh(.035f);
            }
            else
            {
                anim.Play(hash, 0, startNorm);
                if (forceImmediateRefresh) _slot.Stepper.ForceRefresh(0f);
            }
            _lastState = state;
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
