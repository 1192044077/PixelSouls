using System;
using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    /// <summary>
    /// 12 FPS 离屏抽帧控制器与局部顿帧驱动器。
    /// 禁用 Animator 与 RigCamera 的每帧自动更新，按 targetFps 同步步进并手动 Render，
    /// 消除 60 FPS 皮影戏感，并原生支持实体级局部顿帧与切招零延迟刷新。
    /// </summary>
    public sealed class PixelAnimatorStepper : MonoBehaviour
    {
        [SerializeField] private Animator rigAnimator;
        [SerializeField] private Camera rigCamera;
        [SerializeField, Min(1f)] private float targetFps = PixelConstants.CombatTargetFps;

        private const int MaxCatchUpStepsPerFrame = 4;
        private bool _hasPendingRefresh;
        private bool _hasRenderedOnce;
        private int _lastRenderFrame = -1;
        private float _timer;
        private float _hitstopTimer;

        /// <summary>
        /// 每次执行 12 FPS 步进前回调（供 M0 占位骨架或程序化微动画与抽帧同步）。
        /// </summary>
        public event Action<float> OnBeforeStepRender;
        public event Action OnPoseSampled;

        public bool IsInHitstop => _hitstopTimer > 0f;
        public float TargetFps => targetFps;

        public void Configure(Animator animator, Camera cameraToStep, float fps = PixelConstants.CombatTargetFps)
        {
            rigAnimator = animator;
            ApplyRuntimeSkinningFlags();
            rigCamera = cameraToStep;
            targetFps = Mathf.Max(1f, fps);
        }

        // ForceRefresh may render multiple poses during the same Unity frame.
        private void ApplyRuntimeSkinningFlags()
        {
            if (rigAnimator == null) return;
            foreach (var smr in rigAnimator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                smr.forceMatrixRecalculationPerRender = true;
            }
        }

        private void Awake()
        {
            ApplyRuntimeSkinningFlags();
            if (rigAnimator != null)
                rigAnimator.enabled = false;

            if (rigCamera != null)
                rigCamera.enabled = false;
        }

        private void Start()
        {
            if (!_hasRenderedOnce)
                ForceRefresh();
        }

        private void Update()
        {
            if (IsInHitstop)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - Time.deltaTime);
                if (!IsInHitstop && _hasPendingRefresh)
                    ForceRefresh();
                return;
            }

            if (_lastRenderFrame == Time.frameCount)
                return;

            float interval = 1f / Mathf.Max(1f, targetFps);
            _timer += Time.deltaTime;
            if (_timer < interval)
                return;

            for (int i = 0; i < MaxCatchUpStepsPerFrame && _timer >= interval; i++)
            {
                _timer -= interval;
                Advance(interval);
                if (IsInHitstop)
                {
                    _hasPendingRefresh = true;
                    return;
                }
            }
            _timer %= interval;
            RenderPose();
        }

        public void ForceRefresh(float deltaTime = 0f)
        {
            if (IsInHitstop)
            {
                _hasPendingRefresh = true;
                return;
            }
            _hasPendingRefresh = false;
            _timer = 0f;
            Advance(deltaTime);
            RenderPose();
        }

        internal void ResetTiming()
        {
            _hitstopTimer = _timer = 0f;
            _hasPendingRefresh = false;
        }

        public void TriggerHitstop(float duration)
        {
            if (duration > _hitstopTimer)
                _hitstopTimer = duration;
        }

        private void Advance(float dt)
        {
            OnBeforeStepRender?.Invoke(dt);

            if (rigAnimator != null && rigAnimator.runtimeAnimatorController != null)
                rigAnimator.Update(dt);
            OnPoseSampled?.Invoke();
        }

        private void RenderPose()
        {
            if (rigCamera == null)
                return;
            rigCamera.Render();
            _lastRenderFrame = Time.frameCount;
            _hasRenderedOnce = true;
        }
    }
}
