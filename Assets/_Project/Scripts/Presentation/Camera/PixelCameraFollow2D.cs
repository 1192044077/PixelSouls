using PixelSoul.Core;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

// The singular namespace Camera would shadow UnityEngine.Camera in PixelRig.
namespace PixelSoul.Presentation.Cameras
{
    [DefaultExecutionOrder(60)]
    public sealed class PixelCameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField] private float minX = -6.5f;
        [SerializeField] private float maxX = 6.5f;
        [SerializeField] private bool followY = false;
        [SerializeField] private float minY = 1.5f;
        [SerializeField] private float maxY = 6.5f;
        [SerializeField] private float offsetY = 1.6f;
        [SerializeField] private PlayerCombatController teleportSource = null;
        private float _y, _velocityY;
        private float _x;
        private float _velocity;

        private void OnEnable()
        {
            _x = transform.position.x;
            _y = transform.position.y;
            if (teleportSource) teleportSource.OnTeleported += SnapToTarget;
        }

        private void OnDisable()
        {
            if (teleportSource) teleportSource.OnTeleported -= SnapToTarget;
        }

        private void SnapToTarget(Vector2 position)
        {
            _velocity = _velocityY = 0;
            _x = Mathf.Clamp(position.x, minX, maxX);
            _y = Mathf.Clamp(position.y + offsetY, minY, maxY);
            ApplyPosition();
        }

        private void LateUpdate()
        {
            if (!target) return;
            float goal = Mathf.Clamp(target.position.x, minX, maxX);
            _x = Mathf.SmoothDamp(_x, goal, ref _velocity, .16f);
            if (followY)
                _y = Mathf.SmoothDamp(_y, Mathf.Clamp(target.position.y + offsetY, minY, maxY), ref _velocityY, .16f);
            ApplyPosition();
        }

        private void ApplyPosition()
        {
            const float ppu = PixelConstants.PixelsPerUnit;
            var pos = transform.position;
            pos.x = Mathf.Round(Mathf.Clamp(_x, minX, maxX) * ppu) / ppu;
            if (followY) pos.y = Mathf.Round(_y * ppu) / ppu;
            transform.position = pos;
        }
    }
}
