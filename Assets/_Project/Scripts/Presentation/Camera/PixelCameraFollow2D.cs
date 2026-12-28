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
        [SerializeField, Range(0, 2)] private int maxImpactPixels = 2;
        private int _kick;
        private float _impactStart;
        public event System.Action ViewReset;

        public void Impact(int pixels, int direction)
        {
            int amplitude = Mathf.Min(maxImpactPixels, pixels);
            if (amplitude <= 0 || amplitude < Mathf.Abs(_kick) && Time.time - _impactStart < .04f) return;
            _kick = direction < 0 ? -amplitude : amplitude;
            _impactStart = Time.time;
        }

        private void OnEnable()
        {
            _x = transform.position.x;
            _y = transform.position.y;
            if (teleportSource) teleportSource.OnTeleported += SnapToTarget;
        }

        private void OnDisable()
        {
            _kick = 0;
            ApplyPosition();
            if (teleportSource) teleportSource.OnTeleported -= SnapToTarget;
        }

        public void SetBounds(float newMinX, float newMaxX, float newMinY, float newMaxY,
            float newOffsetY, bool newFollowY, bool snapImmediately = true)
        {
            minX = newMinX;
            maxX = newMaxX;
            minY = newMinY;
            maxY = newMaxY;
            offsetY = newOffsetY;
            followY = newFollowY;
            _velocity = _velocityY = 0f;
            if (snapImmediately)
            {
                _kick = 0;
                _x = target ? Mathf.Clamp(target.position.x, minX, maxX) : minX;
                _y = followY && target ? Mathf.Clamp(target.position.y + offsetY, minY, maxY) : minY;
                var pos = transform.position;
                pos.y = Mathf.Round(_y * PixelConstants.PixelsPerUnit) / PixelConstants.PixelsPerUnit;
                transform.position = pos;
                ApplyPosition();
            }
        }

        private void SnapToTarget(Vector2 position)
        {
            _kick = 0;
            ViewReset?.Invoke();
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
            float age = Time.time - _impactStart;
            // Give the heavier two-pixel kick one extra settling step.
            float settle = Mathf.Abs(_kick) == 2 ? .115f : .08f;
            if (age >= settle) _kick = 0;
            int offset = age < .04f ? _kick : -System.Math.Sign(_kick);
            if (age >= .08f && Mathf.Abs(_kick) == 2) offset = System.Math.Sign(_kick);
            pos.x = Mathf.Round(Mathf.Clamp(_x + offset / ppu, minX, maxX) * ppu) / ppu;
            if (followY) pos.y = Mathf.Round(_y * ppu) / ppu;
            transform.position = pos;
        }
    }
}
