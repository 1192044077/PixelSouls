using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Data.Combat;
using PixelSoul.Gameplay.Combat.States;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    public sealed partial class Rig3DPixelPresenter : MonoBehaviour, IActorVisual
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
        private bool _offhandVisible;
        public bool UsesGreatsword => !_oneHanded;
        private bool _plunging, _plungeLanding;
        private float _healRecovery;
        private float _airSampleRemaining;
        private float _airSpeed;
        private Transform _leftToe, _rightToe, _leftFoot, _rightFoot;
        private Vector3 _cameraRest;
        private bool _groundSneak;
        private bool _broken, _deflected;
        private float _fallGrip;
        private float _breakRemaining, _riseRemaining;
        private float ExecutionContact => _oneHanded ? .38f : .705f;
        private string _lastState = string.Empty;

        private void Awake()
        {
            _slot = pool.AcquireSlot(rigPrefab, isPlayerRig, useTint ? tintOverride : (Color?)null);
            _slot.Stepper.OnBeforeStepRender += AdvancePose;
            _cameraRest = _slot.Camera.transform.localPosition;
            if (_slot.Animator.isHuman)
            {
                _leftToe = _slot.Animator.GetBoneTransform(HumanBodyBones.LeftToes);
                _rightToe = _slot.Animator.GetBoneTransform(HumanBodyBones.RightToes);
                _leftFoot = _slot.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                _rightFoot = _slot.Animator.GetBoneTransform(HumanBodyBones.RightFoot);
                _slot.Stepper.OnPoseSampled += AlignFeet;
            }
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

        internal void ResetForSandbox()
        {
            _slot.Stepper.ResetTiming();
            quadController.ClearFlash();
            _slot.Equiper.SetOffhandSuppressed(!_oneHanded || !_offhandVisible);
            if (_slot.Equiper.CurrentWeaponObject) _slot.Equiper.CurrentWeaponObject.SetActive(true);
            _lastState = string.Empty;
            _broken = _groundSneak = _plunging = _plungeLanding = false;
            _airSpeed = _riseRemaining = _breakRemaining = _healRecovery = 0f;
            _knight = null;
        }

        public void PlayAction(string stateName, bool forceImmediateRefresh, float targetDurationSeconds = 0f)
        {
            var anim = _slot.Animator;
            if (!anim.runtimeAnimatorController) return;
            string req = stateName ?? "Idle";
            _knight = req.StartsWith("Cinder_", System.StringComparison.Ordinal) ? GetComponent<PixelSoul.Gameplay.Enemy.EnemyCombatController>() : null;
            bool previousPlunge = _plunging;
            _plungeLanding = req == "PlungeLand";
            _plunging = req is "PlungeWindup" or "PlungeFall" or "PlungeLand";
            // Execution lock repeats the break event. Keep the current silhouette until contact.
            if (req == "Stagger_Break" && _broken)
            {
                _breakRemaining = float.PositiveInfinity;
                return;
            }
            bool fromBreak = _broken;
            if (req == "Executed") _fallGrip = _deflected ? 110f : -33f;
            _deflected = req == "Stagger_Parried";
            _broken = _deflected || req == "Stagger_Break";
            _breakRemaining = targetDurationSeconds;
            _riseRemaining = req == "GetUp" ? targetDurationSeconds : 0f;
            if (IsClimb(req) != IsClimb(_lastState) && _slot.Equiper.CurrentWeaponObject)
                _slot.Equiper.CurrentWeaponObject.SetActive(!IsClimb(req));
            if (HidesShield(req) != HidesShield(_lastState))
                _slot.Equiper.SetOffhandSuppressed(HidesShield(req) || !_oneHanded || !_offhandVisible);
            _groundSneak = req is "CrouchWalk" or "CrouchIdle" ||
                (req is "Idle" or "Run" && _lastState is "CrouchWalk" or "CrouchIdle");
            _healRecovery = req == "Heal" ? targetDurationSeconds * (10f / 15f) : 0f;
            float startNorm = 0f;
            float fixedSpeed = 0f;
            _airSpeed = 0f;
            string state = req switch
            {
                "Enemy_Slash_Fast" or "Enemy_Throw" or "AirAttack" => "Attack_Light_01",
                "Enemy_Cleave_Slow" or "Cinder_Thrust" or "Cinder_Rise" => "Attack_Heavy",
                "Cinder_Awaken" => "Attack_Light_03",
                "Cinder_Forward" or "Cinder_Counter" => "Attack_Light_01",
                "Cinder_Rush" => "Attack_Light_02",
                "Cinder_Sweep" or "Cinder_Return" or "Cinder_Slam" => "Attack_Light_01",
                "PlungeWindup" or "PlungeFall" or "PlungeLand" => _oneHanded ? "Plunge" : "Attack_Heavy",
                "Fall" => "Jump",
                "Stagger_Parried" => "Stagger",
                _ => req
            };
            // Hold the raised blade through arbitrarily long drops. Only the FSM's
            // active frame releases the contact pose and the rest of the clip.
            if (_plunging)
            {
                float raised = _oneHanded ? .456f : .561f;
                startNorm = req == "PlungeWindup" ? (_oneHanded ? .42f : .515f) :
                    req == "PlungeFall" ? raised : (_oneHanded ? .502f : .604f);
                if (req == "PlungeWindup" && _lengths.TryGetValue(state, out float lengthSeconds))
                    fixedSpeed = (raised - startNorm) * lengthSeconds * PixelConstants.CombatTargetFps / 2f;
            }
            else if ((req == "Jump" || req == "Fall") && _lengths.TryGetValue("Jump", out float jumpLength))
            {
                // Match the two sides of the tuck by knee angle on the retargeted knight.
                bool rising = req == "Jump";
                startNorm = rising ? .14f : (_oneHanded ? .66f : .635f);
                float endNorm = rising ? .29f : (_oneHanded ? .72f : .68f);
                _airSampleRemaining = (endNorm - startNorm) * jumpLength;
                _airSpeed = _airSampleRemaining / (rising ? .36f : .25f);
                fixedSpeed = _airSpeed;
            }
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
            bool comboChain = !_plunging && !previousPlunge && isAttack && _lastState.StartsWith("Attack_", System.StringComparison.Ordinal);
            if (comboChain) startNorm = Mathf.Max(startNorm, .14f);
            else if (isAttack && startNorm <= 0f) startNorm = .05f;

            // Skip the first swing of the two-part greatsword clip and the standing
            // intro of the fall. Match the fifth combat tick even at low render rates.
            if (state == "Execute")
            {
                startNorm = _oneHanded ? .055f : .36f;
                float lastWindup = _oneHanded ? .18f : .635f;
                fixedSpeed = _lengths[state] * (lastWindup - startNorm) * PixelConstants.CombatTargetFps /
                    (ExecuteState.ImpactFrame - 1);
            }
            if (state == "Executed") startNorm = .24f;
            if (state == "Bow_Aim") fixedSpeed = .9f; // Use only the start of the overdraw.
            if (state == "Bow_Release") startNorm = .12f;

            if (state == "Stagger" && targetDurationSeconds > 0f && targetDurationSeconds <= .25f)
                startNorm = .14f;
            if (req is "PlungeFall" or "PlungeLand")
                anim.speed = 0f;
            else if (fixedSpeed > 0f) anim.speed = fixedSpeed;
            else if (_broken) anim.speed = _deflected ? 1.25f : 1.7f;
            else if (targetDurationSeconds > .01f && _lengths.TryGetValue(state, out float length))
            {
                float span = Mathf.Max(.15f, length * (1f - startNorm));
                // Reach the drinking pose on the heal commit frame, then ease back to idle.
                float speed = span / (state == "Heal" ? targetDurationSeconds * .6f : targetDurationSeconds);
                anim.speed = state is "Heal" or "Roll" or "Stagger" or "Executed" or "GetUp"
                    ? speed : Mathf.Clamp(speed, .60f, 4.5f);
            }
            else
            {
                // 1.94 m over 37 intervals at 30 fps, matched to 1.89 u/s crouch speed.
                anim.speed = state == "CrouchWalk" ? 1.2f : 1f;
            }

            var weapon = _slot.Equiper.CurrentWeaponObject;
            if (weapon)
                weapon.transform.localRotation = state == "Guard" && _oneHanded && !_slot.Equiper.IsOffhandVisible
                        ? Quaternion.Euler(-35, 0, 0) : Quaternion.identity;

            bool guardHold = state is "Guard" or "Guard_Shield" && _lastState is "Parry" or "Parry_Shield";
            bool getUpBlend = state == "GetUp" && _lastState == "Executed";
            bool reaction = _broken || state is "Execute" or "Executed" || (fromBreak && state == "Dead");
            bool shieldTransition = req is "Shield_Walk" or "Shield_Bash" ||
                req == "Guard_Shield" && _lastState == "Shield_Walk";
            bool blend = shieldTransition || req is "Bow_Draw" or "Bow_Back" || req == "Heal" || reaction || comboChain || guardHold || getUpBlend ||
                state is "Idle" or "Run" or "CrouchIdle" or "CrouchWalk" or "Jump" &&
                !string.IsNullOrEmpty(_lastState) && _lastState != "Dead";
            string previousState = _lastState;
            _lastState = state;
            if (blend && req != "PlungeLand" && req != "Fall")
            {
                float fade = req == "Heal" ? .38f : getUpBlend ? .36f : reaction ? .105f : comboChain ? .055f : .08f;
                if (_airSpeed > 0f)
                {
                    // Keep the takeoff pose independent of the clip playback speed.
                    float sourceLength = Mathf.Max(.01f, anim.GetCurrentAnimatorStateInfo(0).length);
                    anim.CrossFade(hash, .085f * _airSpeed / sourceLength, 0, startNorm);
                }
                else
                {
                    if (previousPlunge || previousState == "Jump" || _groundSneak || previousState == "GetUp") fade = .16f;
                    else if (fromBreak || previousState is "Stagger" or "Stagger_Break" or "Roll" or "Execute") fade = .12f;
                    else if (!_oneHanded && state == "Idle" && previousState.StartsWith("Attack_", System.StringComparison.Ordinal))
                        fade = .15f;
                    float offset = _lengths.TryGetValue(state, out float seconds) ? startNorm * seconds : 0f;
                    // Fixed-time offsets are scaled by Animator.speed on this runtime.
                    if (state is "Execute" or "Executed") offset /= Mathf.Max(.01f, anim.speed);
                    anim.CrossFadeInFixedTime(hash, fade, 0, offset);
                }
                if (forceImmediateRefresh) _slot.Stepper.ForceRefresh(.035f);
            }
            else
            {
                anim.Play(hash, 0, startNorm);
                if (forceImmediateRefresh || req == "Fall") _slot.Stepper.ForceRefresh(0f);
            }
        }

        // Normalized contact poses sampled from the two weapon sets. The gameplay
        // window opens first, then the rig renders this pose before hitstop begins.
        public void AlignSwing(float remainingSeconds)
        {
            if (_knight)
            {
                _slot.Stepper.ForceRefresh();
                return;
            }
            float contact = _plunging ? (_oneHanded ? .54f : .646f) : _lastState switch
            {
                "Attack_Light_01" => _oneHanded ? .43f : .55f,
                "Attack_Light_02" => _oneHanded ? .48f : .46f,
                "Attack_Light_03" => .53f,
                "Attack_Heavy" => _oneHanded ? .46f : .63f,
                _ => 0f
            };
            if (contact == 0f || remainingSeconds <= 0f) return;
            var animator = _slot.Animator;
            if (_lengths.TryGetValue(_lastState, out float length))
                animator.speed = Mathf.Clamp(length * (1f - contact) / remainingSeconds, .6f, 4.5f);
            animator.Play(_lastState, 0, contact);
            _slot.Stepper.ForceRefresh();
        }

        private static bool HidesShield(string state) => IsClimb(state) || state is "Stagger_Parried" or "Roll" or "Heal" or "Plunge" or "PlungeWindup" or "PlungeFall" or "PlungeLand" or "Execute" or "Stagger_Break" or "Executed" or "GetUp";

        public void EquipWeaponVisual(WeaponDataSO weapon)
        {
            _oneHanded = weapon && weapon.AllowsOffhand;
            _slot.Equiper.Equip(weapon?.Weapon3DPrefab, weapon?.RigOverrideController);
            _slot.Equiper.SetOffhandSuppressed(!_oneHanded || !_offhandVisible || HidesShield(_lastState));
            CacheLengths();
        }

        public void SetOffhandVisual(GameObject offhandPrefab, bool visible)
        {
            if (_shield != offhandPrefab)
            {
                _shield = offhandPrefab;
                _slot.Equiper.EquipOffhand(offhandPrefab);
            }
            _offhandVisible = visible;
            _slot.Equiper.SetOffhandSuppressed(!visible || !_oneHanded || HidesShield(_lastState));
        }

        public void SetFacing(int facingSign) => quadController.SetFacing(facingSign);
        public void TriggerHitstop(float duration)
        {
            if (_lastState == "Execute" && !_slot.Stepper.IsInHitstop)
            {
                const int recovery = ExecuteState.TotalFrames - ExecuteState.ImpactFrame;
                _slot.Animator.Play("Execute", 0, ExecutionContact);
                _slot.Animator.speed = _lengths["Execute"] * (1f - ExecutionContact) * PixelConstants.CombatTargetFps / recovery;
                _slot.Stepper.ForceRefresh();
            }
            _slot.Stepper.TriggerHitstop(duration);
        }
        public void TriggerHitFlash(float duration) => quadController.TriggerHitFlash(duration);
        // Boot sole is about two pixels below the toes and six below the ankle.
        // Offset the isolated camera only, after retargeting and before rendering.
        private void AlignFeet()
        {
            if (_knight) PoseKnightBlade();
            else AlignBlade();
            if (_groundSneak && !_slot.Animator.IsInTransition(0))
            {
                var state = _slot.Animator.GetCurrentAnimatorStateInfo(0);
                _groundSneak = state.IsName("CrouchWalk") || state.IsName("CrouchIdle");
            }
            var position = _cameraRest;
            if ((IsClimb(_lastState) || _knight || _groundSneak || _broken || _lastState == "Execute" || (_plungeLanding && _oneHanded)) && _leftToe && _rightToe && _leftFoot && _rightFoot)
            {
                const float ppu = PixelConstants.PixelsPerUnit;
                float toes = Mathf.Min(_leftToe.position.y, _rightToe.position.y) - 2f / ppu;
                float ankles = Mathf.Min(_leftFoot.position.y, _rightFoot.position.y) - 6f / ppu;
                float sole = Mathf.Min(toes, ankles) - _slot.SlotRoot.transform.position.y;
                position.y += Mathf.Round(sole * ppu) / ppu;
            }
            _slot.Camera.transform.localPosition = position;
        }

        // Each weapon mesh points along local +Y. Correct the grip in the rig's
        // camera plane only, leaving root, facing and gameplay positions untouched.
        private void AlignBlade()
        {
            var weapon = _slot.Equiper.CurrentWeaponObject;
            if (!weapon || (!_broken && _lastState is not ("Execute" or "Executed" or "GetUp"))) return;
            var anim = _slot.Animator;
            var info = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
            float t = info.normalizedTime;
            float weight = 1f;
            float angle = 4f;
            if (_broken) angle = _deflected ? 110f : -33f;
            else if (_lastState == "Executed") angle = Mathf.Lerp(_fallGrip, 4f, Mathf.InverseLerp(.24f, .44f, t));
            else if (_lastState == "GetUp") weight = info.IsName("Idle") ? 0f : Mathf.Clamp01(1f - t * 1.4f);
            else if (_lastState == "Execute")
            {
                // The two-handed clip changes grip through its overhead arc. Keep the
                // edge leading through contact instead of flipping it at state entry.
                if (_oneHanded) angle = Mathf.Lerp(54f, -27f, Mathf.InverseLerp(.12f, .32f, t));
                else if (t < ExecutionContact)
                    angle = Mathf.Lerp(165f, -49f, Mathf.InverseLerp(.50f, ExecutionContact, t));
                else angle = Mathf.Lerp(-49f, -42f, Mathf.InverseLerp(ExecutionContact, .82f, t));
                weight = 1f - Mathf.InverseLerp(.82f, .99f, t);
            }
            if (anim.IsInTransition(0) && (_broken || _lastState == "Execute"))
                weight *= Mathf.Clamp01(anim.GetAnimatorTransitionInfo(0).normalizedTime);
            var grip = weapon.transform;
            grip.localRotation = Quaternion.identity;
            var camera = _slot.Camera.transform;
            var target = Quaternion.AngleAxis(angle, camera.forward) * camera.right;
            grip.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(grip.up, target), weight) * grip.rotation;
        }

        private static bool IsClimb(string state) => state is "Climb" or "ClimbTop";
        private PixelSoul.Gameplay.Combat.PlayerCombatController _climber;

        private void AdvancePose(float dt)
        {
            if (_lastState is "Climb" or "ClimbTop")
            {
                if (!_climber) _climber = GetComponent<PixelSoul.Gameplay.Combat.PlayerCombatController>();
                if (_climber)
                {
                    _slot.Animator.speed = 0;
                    _slot.Animator.Play(_lastState, 0, _climber.ClimbPhase);
                    return;
                }
            }
            if (_knight) SampleKnight();
            if (_broken && dt > 0f)
            {
                _breakRemaining -= dt;
                var info = _slot.Animator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(_lastState) && info.normalizedTime >= (_deflected ? .24f : .36f))
                {
                    float end = _deflected ? .43f : .61f;
                    float remaining = Mathf.Max(.12f, _breakRemaining - .28f);
                    _slot.Animator.speed = _breakRemaining <= .28f ? 1f :
                        Mathf.Max(0f, end - info.normalizedTime) * _lengths[_lastState] / remaining;
                }
            }
            if (_riseRemaining > 0f && dt > 0f)
            {
                _riseRemaining -= dt;
                if (_riseRemaining <= .42f)
                {
                    _riseRemaining = 0f;
                    _slot.Animator.speed = 1f;
                    _slot.Animator.CrossFadeInFixedTime("Idle", .38f, 0);
                }
            }
            // Hold the last airborne pose over long drops until gameplay reports landing.
            if (_airSpeed > 0f && dt > 0f)
            {
                float advance = Mathf.Min(_airSampleRemaining, dt * _airSpeed);
                _slot.Animator.speed = advance / dt;
                _airSampleRemaining -= advance;
            }

            if (_healRecovery <= 0f || dt <= 0f) return;
            _healRecovery -= dt;
            if (_healRecovery > .0001f) return;
            _healRecovery = 0f;
            _slot.Animator.speed = 1f;
            _slot.Animator.CrossFadeInFixedTime("Idle", .4f, 0);
        }

        private void OnDestroy()
        {
            if (_slot == null) return;
            _slot.Stepper.OnBeforeStepRender -= AdvancePose;
            _slot.Stepper.OnPoseSampled -= AlignFeet;
            _slot.Release();
        }
    }
}
