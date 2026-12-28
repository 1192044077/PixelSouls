using PixelSoul.Gameplay.World;
using UnityEngine;

namespace PixelSoul.Presentation.Cameras
{
    /// <summary>
    /// 桥接 Gameplay 关卡区段事件至 Presentation 2D 像素相机（保持严格单向依赖）。
    /// </summary>
    public sealed class DemoCameraZoneBridge : MonoBehaviour
    {
        [SerializeField] private DemoLevelCoordinator coordinator = null;
        [SerializeField] private PixelCameraFollow2D cameraFollow = null;

        private void OnEnable()
        {
            if (coordinator) coordinator.OnCameraZoneChanged += ApplyZone;
        }

        private void OnDisable()
        {
            if (coordinator) coordinator.OnCameraZoneChanged -= ApplyZone;
        }

        private void ApplyZone(CameraZoneSettings zone)
        {
            if (!cameraFollow) return;
            cameraFollow.SetBounds(zone.MinX, zone.MaxX, zone.MinY, zone.MaxY, zone.OffsetY, zone.FollowY, true);
        }
    }
}
