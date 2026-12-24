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

        [Header("Placeholder Weapon Prefabs")]
        [SerializeField] private GameObject straightSwordPrefab;
        [SerializeField] private GameObject greatswordPrefab;

        [Header("Preview Motion")]
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float swingSpeed = 4.5f;

        private bool _warnedKeyboard;
        private bool _loggedMovement;
        private bool _swingRequested;
        private float _stepClock;
        private float _swingTimer;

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
                weaponEquiper.Equip(straightSwordPrefab, null);
            Trace($"isFocused={Application.isFocused}, keyboard={Keyboard.current != null}, timeScale={Time.timeScale}, A/D 移动 1/2 换武器 Space 挥砍 H 顿帧");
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

            if (Mathf.Abs(moveX) > 0.01f && (stepper == null || !stepper.IsInHitstop))
            {
                var pos = transform.position;
                pos.x = Mathf.Clamp(pos.x + moveX * moveSpeed * Time.deltaTime, -8f, 8f);
                transform.position = pos;
                quadController?.SetFacing(moveX > 0f ? 1 : -1);
                if (!_loggedMovement)
                {
                    Trace("Move");
                    _loggedMovement = true;
                }
            }

            if (kb.digit1Key.wasPressedThisFrame)
            {
                if (weaponEquiper != null && straightSwordPrefab != null)
                    weaponEquiper.Equip(straightSwordPrefab, null);
                Trace("1");
            }
            if (kb.digit2Key.wasPressedThisFrame)
            {
                if (weaponEquiper != null && greatswordPrefab != null)
                    weaponEquiper.Equip(greatswordPrefab, null);
                Trace("2");
            }

            if (kb.spaceKey.wasPressedThisFrame)
            {
                Trace("Space");
                _swingRequested = true;
                if (stepper == null || !stepper.IsInHitstop)
                    BeginSwing();
                stepper?.ForceRefresh(0f);
            }

            if (kb.hKey.wasPressedThisFrame)
            {
                Trace("H");
                stepper?.TriggerHitstop(0.15f);
                quadController?.TriggerHitFlash(0.15f);
            }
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
