using PixelSoul.Core;
using UnityEngine;

// The singular namespace Camera would shadow UnityEngine.Camera in PixelRig.
namespace PixelSoul.Presentation.Cameras
{
    public sealed class PixelCameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField] private float minX = -6.5f;
        [SerializeField] private float maxX = 6.5f;
        private float _x;
        private float _velocity;

        private void OnEnable() => _x = transform.position.x;

        private void LateUpdate()
        {
            if (!target) return;
            float goal = Mathf.Clamp(target.position.x, minX, maxX);
            _x = Mathf.SmoothDamp(_x, goal, ref _velocity, .16f);
            const float ppu = PixelConstants.PixelsPerUnit;
            var pos = transform.position;
            pos.x = Mathf.Round(Mathf.Clamp(_x, minX, maxX) * ppu) / ppu;
            transform.position = pos;
        }
    }
}
