using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    /// <summary>
    /// 2D 逻辑实体上的投影 Quad 控制器：
    /// 严格锁定投影缩放为 (±4, 4, 1)，转身只翻转 Quad.localScale.x，严禁旋转离屏 3D 模型；
    /// 同时通过 MaterialPropertyBlock 驱动受击骨白闪光（零材质实例化泄漏）。
    /// </summary>
    [DefaultExecutionOrder(55)]
    public sealed class PixelQuadController : MonoBehaviour
    {
        private static readonly int HitFlashAmountId = Shader.PropertyToID("_HitFlashAmount");

        [SerializeField] private Transform quadTransform;
        [SerializeField] private MeshRenderer quadRenderer;
        [SerializeField] private float projectionScale = PixelConstants.QuadProjectionScale;
        [SerializeField] private bool snapToPixelGrid = true;

        private MaterialPropertyBlock _propertyBlock;
        private Vector3 _baseLocalPosition;
        private bool _hasBaseLocalPosition;
        private float _hitFlashRemaining;
        private float _hitFlashDuration;
        private int _facingSign = 1;

        public int FacingSign => _facingSign;

        public void Configure(Transform targetQuad, MeshRenderer targetRenderer)
        {
            quadTransform = targetQuad;
            quadRenderer = targetRenderer;
            CacheBaseLocalPosition();
            ApplyScale();
        }

        private void Awake()
        {
            projectionScale = PixelConstants.QuadProjectionScale;
            if (quadRenderer == null && quadTransform != null)
                quadRenderer = quadTransform.GetComponent<MeshRenderer>();

            _propertyBlock = new MaterialPropertyBlock();
            CacheBaseLocalPosition();
            ApplyScale();
        }

        private void CacheBaseLocalPosition()
        {
            if (quadTransform == null) return;
            _baseLocalPosition = quadTransform.localPosition;
            _hasBaseLocalPosition = true;
        }

        private void OnValidate() => projectionScale = PixelConstants.QuadProjectionScale;

        private void OnDisable() => ClearFlash();

        internal void ClearFlash()
        {
            _hitFlashRemaining = _hitFlashDuration = 0f;
            _propertyBlock?.Clear();
            if (quadRenderer != null)
                quadRenderer.SetPropertyBlock(null);
        }

        private void Update()
        {
            if (_hitFlashRemaining <= 0f)
                return;

            _hitFlashRemaining -= Time.deltaTime;
            float normalized = _hitFlashDuration > 0f
                ? Mathf.Clamp01(_hitFlashRemaining / _hitFlashDuration)
                : 0f;

            if (_hitFlashRemaining <= 0f)
                ClearFlash();
            else
                SetHitFlash(normalized);
        }

        private void LateUpdate()
        {
            if (!snapToPixelGrid || quadTransform == null || quadTransform.parent == null)
                return;

            if (!_hasBaseLocalPosition)
                CacheBaseLocalPosition();

            const float ppu = PixelConstants.PixelsPerUnit;
            Vector3 world = quadTransform.parent.TransformPoint(_baseLocalPosition);
            world.x = Mathf.Round(world.x * ppu) / ppu;
            world.y = Mathf.Round(world.y * ppu) / ppu;
            quadTransform.position = world;
        }

        public void SetFacing(int facingSign)
        {
            int clamped = facingSign < 0 ? -1 : 1;
            if (_facingSign == clamped)
                return;

            _facingSign = clamped;
            ApplyScale();
        }

        public void TriggerHitFlash(float duration)
        {
            _hitFlashDuration = Mathf.Max(0.01f, duration);
            _hitFlashRemaining = _hitFlashDuration;
            SetHitFlash(1f);
        }

        private void ApplyScale()
        {
            if (quadTransform == null)
            {
                Debug.LogError("Missing VisualQuad transform. Projection scale skipped.", this);
                return;
            }

            float scale = Mathf.Abs(projectionScale);
            quadTransform.localScale = new Vector3(_facingSign * scale, scale, 1f);
        }

        private void SetHitFlash(float amount)
        {
            if (quadRenderer == null)
                return;

            _propertyBlock ??= new MaterialPropertyBlock();
            quadRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetFloat(HitFlashAmountId, amount);
            quadRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
