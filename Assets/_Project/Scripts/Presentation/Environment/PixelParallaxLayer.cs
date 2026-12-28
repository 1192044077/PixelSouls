using PixelSoul.Core;
using UnityEngine;

namespace PixelSoul.Presentation.Environment
{
    /// <summary>
    /// 轻量级整数像素吸附微视差层（严格对齐 1/64 虚拟像素网格，零亚像素抖动、零 GC 分配）。
    /// follow = 0 表示锁定世界坐标（前景建筑）；follow 越接近 1 表示越远（星夜/明月）。
    /// </summary>
    [DefaultExecutionOrder(70)]
    public sealed class PixelParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Vector2 referenceCameraPos = new Vector2(76f, 1.75f);
        [SerializeField] [Range(0f, 1f)] private float followX = 0.5f;
        [SerializeField] [Range(0f, 1f)] private float followY = 0f;

        private Vector3 _basePosition;
        private Camera _cachedCamera;
        private bool _initialized;

        public void Configure(Vector2 refCamPos, float parallaxFollowX, float parallaxFollowY)
        {
            referenceCameraPos = refCamPos;
            followX = Mathf.Clamp01(parallaxFollowX);
            followY = Mathf.Clamp01(parallaxFollowY);
        }

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                _basePosition = transform.localPosition;
                _initialized = true;
            }

            if (_cachedCamera == null)
                _cachedCamera = Camera.main;
            if (_cachedCamera == null)
                return;

            Vector3 camPos = _cachedCamera.transform.position;
            float ppu = PixelConstants.PixelsPerUnit;
            float offsetX = (camPos.x - referenceCameraPos.x) * followX;
            float offsetY = (camPos.y - referenceCameraPos.y) * followY;

            float snappedX = Mathf.Round((_basePosition.x + offsetX) * ppu) / ppu;
            float snappedY = Mathf.Round((_basePosition.y + offsetY) * ppu) / ppu;
            transform.localPosition = new Vector3(snappedX, snappedY, _basePosition.z);
        }
    }
}
