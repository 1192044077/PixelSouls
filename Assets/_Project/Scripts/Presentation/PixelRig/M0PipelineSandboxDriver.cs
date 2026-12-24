using UnityEngine;
using UnityEngine.InputSystem;

namespace PixelSoul.Presentation.PixelRig
{
    /// <summary>
    /// M0 像素管线验收驱动器（仅用于 M0_PipelineVerify 场景）：
    /// - A / D 或左右方向键：测试 Quad.scale.x = ±4 转身与像素稳定性（不旋转 3D 模型）
    /// - 1 / 2：测试 WeaponVisualEquiper 瞬切直剑 / 双手大剑占位模型
    /// - Space：触发一次挥砍动作并调用 ForceRefresh()
    /// - H：测试 0.15s 实体级局部顿帧 + #E3DDD1 受击骨白闪光
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class M0PipelineSandboxDriver : MonoBehaviour
    {
        [Header("Pipeline References")]
        [SerializeField] private PixelQuadController quadController;
        [SerializeField] private PixelAnimatorStepper stepper;
        [SerializeField] private WeaponVisualEquiper weaponEquiper;
        [SerializeField] private Transform rigRightArmPivot;
        [SerializeField] private Animator rigAnimator;
        [SerializeField] private GameObject headgearToggleObject;

        [Header("Weapon Prefabs & Optional Overrides")]
        [SerializeField] private GameObject straightSwordPrefab;
        [SerializeField] private GameObject greatswordPrefab;
        [SerializeField] private GameObject woodenShieldPrefab;
        [SerializeField] private bool equipShieldInitially = true;
        private bool _shieldEquipped;
        private bool _isTwoHandedWeapon;

        private string GuardState => !_isTwoHandedWeapon && weaponEquiper != null &&
            weaponEquiper.IsOffhandVisible ? "Guard_Shield" : "Guard";

        public void ConfigureOffhandShield(GameObject shieldPrefab, bool equipInitially = true)
        {
            woodenShieldPrefab = shieldPrefab;
            equipShieldInitially = equipInitially;
        }
        [SerializeField] private AnimatorOverrideController straightSwordOverride;
        [SerializeField] private AnimatorOverrideController greatswordOverride;

        [Header("Preview Motion")]
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float swingSpeed = 4.5f;

        private static readonly string[] LightAttackStates = { "Attack_Light_01", "Attack_Light_02", "Attack_Light_03" };
        private bool _warnedKeyboard;
        private bool _loggedMovement;
        private bool _swingRequested;
        private bool _wasMoving;
        private bool _isGuarding;
        private int _comboIndex;
        private float _stepClock;
        private float _swingTimer;
        private float _actionLockTimer;

        private bool UsesAnimatorRig => rigAnimator != null && rigAnimator.runtimeAnimatorController != null;

        public void Configure(
            PixelQuadController quad,
            PixelAnimatorStepper animatorStepper,
            WeaponVisualEquiper equiper,
            Transform rightArmPivot,
            GameObject straightSword,
            GameObject greatsword)
        {
            Unsubscribe();
            quadController = quad;
            stepper = animatorStepper;
            weaponEquiper = equiper;
            rigRightArmPivot = rightArmPivot;
            straightSwordPrefab = straightSword;
            greatswordPrefab = greatsword;
            if (isActiveAndEnabled)
                Subscribe();
        }

        public void ConfigureRealRig(
            PixelQuadController quad,
            PixelAnimatorStepper animatorStepper,
            WeaponVisualEquiper equiper,
            Animator animator,
            GameObject straightSword,
            GameObject greatsword,
            AnimatorOverrideController straightOverride,
            AnimatorOverrideController greatOverride,
            GameObject headgear)
        {
            Configure(quad, animatorStepper, equiper, null, straightSword, greatsword);
            rigAnimator = animator;
            straightSwordOverride = straightOverride;
            greatswordOverride = greatOverride;
            headgearToggleObject = headgear;
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (stepper == null) return;
            stepper.OnBeforeStepRender -= HandleStepAnimate;
            stepper.OnBeforeStepRender += HandleStepAnimate;
        }

        private void Unsubscribe()
        {
            if (stepper != null)
                stepper.OnBeforeStepRender -= HandleStepAnimate;
        }

        private void Start()
        {
            if (weaponEquiper != null && straightSwordPrefab != null)
                weaponEquiper.Equip(straightSwordPrefab, straightSwordOverride);
            if (UsesAnimatorRig)
            {
                if (weaponEquiper != null && woodenShieldPrefab != null)
                {
                    if (equipShieldInitially) weaponEquiper.EquipOffhand(woodenShieldPrefab);
                    _shieldEquipped = weaponEquiper.HasOffhandEquipped;
                    weaponEquiper.SetOffhandSuppressed(false);
                }
                rigAnimator.Play("Idle", 0, 0f);
                stepper?.ForceRefresh(0f);
            }
            Trace($"isFocused={Application.isFocused}, keyboard={Keyboard.current != null}, timeScale={Time.timeScale}, A/D 移 1/2 切武器 3 装卸木盾 Space 轻击 F 重击 G 格挡 T 开关骑士盔 H 顿帧");
            CheckKeyboard();
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void Trace(string action)
        {
            var weapon = weaponEquiper != null ? weaponEquiper.CurrentWeaponObject : null;
            Debug.Log($"[M0] {action} Player2D_Root.position.x={transform.position.x:F2} " +
                $"FacingSign={quadController?.FacingSign} weapon={(weapon != null ? weapon.name : "none")}", this);
        }

        private void CheckKeyboard()
        {
            if (_warnedKeyboard || Keyboard.current != null) return;
            _warnedKeyboard = true;
            Debug.LogWarning("[M0] 未检测到键盘，请检查输入设备或重启编辑器激活 New Input System。", this);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                CheckKeyboard();
                return;
            }

            float moveX = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)
                moveX -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)
                moveX += 1f;

            bool moving = Mathf.Abs(moveX) > 0.01f;
            if (moving && (stepper == null || !stepper.IsInHitstop))
            {
                var pos = transform.position;
                pos.x = Mathf.Clamp(pos.x + moveX * moveSpeed * Time.deltaTime, -6.75f, 6.75f);
                transform.position = pos;
                quadController?.SetFacing(moveX > 0f ? 1 : -1);
                if (!_loggedMovement)
                {
                    Trace("Move");
                    _loggedMovement = true;
                }
            }

            if (UsesAnimatorRig && (stepper == null || !stepper.IsInHitstop))
            {
                if (_actionLockTimer > 0f)
                {
                    _actionLockTimer -= Time.deltaTime;
                    if (_actionLockTimer <= 0f)
                        PlayRigState(moving ? "Run" : "Idle", true);
                }
                else if (!_isGuarding && kb.gKey.isPressed)
                {
                    _isGuarding = true;
                    PlayRigState(GuardState, true);
                }
                else if (_isGuarding && !kb.gKey.isPressed)
                {
                    _isGuarding = false;
                    PlayRigState(moving ? "Run" : "Idle", true);
                }
                else if (!_isGuarding && moving != _wasMoving)
                {
                    PlayRigState(moving ? "Run" : "Idle", true);
                }
            }
            _wasMoving = moving;

            if ((kb.digit1Key.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame) && weaponEquiper != null)
            {
                _isTwoHandedWeapon = kb.digit2Key.wasPressedThisFrame;
                weaponEquiper.SetOffhandSuppressed(_isTwoHandedWeapon);
                weaponEquiper.Equip(_isTwoHandedWeapon ? greatswordPrefab : straightSwordPrefab,
                    _isTwoHandedWeapon ? greatswordOverride : straightSwordOverride);
                _actionLockTimer = 0f;
                PlayRigState(_isGuarding ? GuardState : moving ? "Run" : "Idle", true);
                Trace(_isTwoHandedWeapon ? "2" : "1");
            }
            if (kb.digit3Key.wasPressedThisFrame && weaponEquiper != null && woodenShieldPrefab != null)
            {
                _shieldEquipped = !_shieldEquipped;
                if (_shieldEquipped) weaponEquiper.EquipOffhand(woodenShieldPrefab);
                else weaponEquiper.ClearOffhand();
                if (_isGuarding) PlayRigState(GuardState, true);
                Trace("3");
            }

            if (kb.tKey.wasPressedThisFrame && headgearToggleObject != null)
            {
                headgearToggleObject.SetActive(!headgearToggleObject.activeSelf);
                stepper?.ForceRefresh(0f);
                Trace($"ToggleHeadgear={headgearToggleObject.activeSelf}");
            }

            if (kb.fKey.wasPressedThisFrame && UsesAnimatorRig)
            {
                _isGuarding = false;
                _actionLockTimer = 1.15f;
                PlayRigState("Attack_Heavy", true);
                Trace("Heavy");
            }
            else if (kb.spaceKey.wasPressedThisFrame)
            {
                Trace("Space");
                if (UsesAnimatorRig)
                {
                    _isGuarding = false;
                    string state = LightAttackStates[_comboIndex % LightAttackStates.Length];
                    _comboIndex++;
                    _actionLockTimer = 0.75f;
                    PlayRigState(state, true);
                }
                else
                {
                    _swingRequested = true;
                    if (stepper == null || !stepper.IsInHitstop)
                        BeginSwing();
                    stepper?.ForceRefresh(0f);
                }
            }

            if (kb.hKey.wasPressedThisFrame)
            {
                Trace("H");
                stepper?.TriggerHitstop(0.15f);
                quadController?.TriggerHitFlash(0.15f);
            }
        }

        private void PlayRigState(string stateName, bool immediate)
        {
            if (!UsesAnimatorRig) return;
            // The borrowed horizontal bind points into the side camera. Show the blade in profile.
            if (weaponEquiper != null && weaponEquiper.CurrentWeaponObject != null)
                weaponEquiper.CurrentWeaponObject.transform.localRotation =
                    stateName == "Guard" && !_isTwoHandedWeapon
                        ? Quaternion.Euler(-35f, 0f, 0f) : Quaternion.identity;
            rigAnimator.Play(stateName, 0, 0f);
            if (immediate) stepper?.ForceRefresh(0f);
        }

        private void BeginSwing()
        {
            _swingRequested = false;
            _swingTimer = 0.45f;
            if (rigRightArmPivot != null)
                rigRightArmPivot.localRotation = Quaternion.Euler(0f, 0f, 65f);
        }

        private void HandleStepAnimate(float dt)
        {
            if (rigRightArmPivot == null)
                return;

            if (_swingRequested)
                BeginSwing();
            if (dt <= 0f && _swingTimer > 0f)
                return;
            _stepClock += dt;

            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - dt);
                float t = 1f - (_swingTimer / 0.45f);
                float swingAngle = Mathf.Lerp(65f, -110f, t);
                rigRightArmPivot.localRotation = Quaternion.Euler(0f, 0f, swingAngle);
            }
            else
            {
                float idleAngle = Mathf.Sin(_stepClock * swingSpeed) * 14f - 18f;
                rigRightArmPivot.localRotation = Quaternion.Euler(0f, 0f, idleAngle);
            }
        }
    }
}
