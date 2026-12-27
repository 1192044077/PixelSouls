using PixelSoul.Gameplay.Enemy;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    public sealed partial class Rig3DPixelPresenter
    {
        private EnemyCombatController _slam;

        // Sample the raised sword, pause, then drive the downstroke from the combat clock.
        private void SampleSlam()
        {
            var step = _slam.ActiveAttackStep;
            if (step == null) return;
            int frame = _slam.CurrentStateFrame;
            int relative = frame - step.ActiveStartFrame;
            float pose = relative < -3 ? Mathf.Lerp(.05f, .55f, Mathf.InverseLerp(0, step.ActiveStartFrame - 7, frame))
                : relative < 0 ? Mathf.Lerp(.55f, .66f, (relative + 3) / 3f)
                : Mathf.Lerp(.66f, .99f, Mathf.InverseLerp(step.ActiveEndFrameExclusive + 6, step.TotalFrames, frame));
            _slot.Animator.speed = 0f;
            _slot.Animator.Play("Attack_Heavy", 0, pose);
        }

        private void GroundSlamBlade()
        {
            var step = _slam.ActiveAttackStep;
            var weapon = _slot.Equiper.CurrentWeaponObject;
            if (step == null || !weapon) return;
            int frame = _slam.CurrentStateFrame;
            var grip = weapon.transform;
            grip.localRotation = Quaternion.identity;
            if (frame < step.ActiveStartFrame)
            {
                float raise = Mathf.InverseLerp(8, step.ActiveStartFrame - 7, frame);
                float swing = Mathf.InverseLerp(step.ActiveStartFrame - 3, step.ActiveStartFrame, frame);
                var raised = Quaternion.AngleAxis(Mathf.Lerp(125f, -47f, swing), Vector3.forward) * Vector3.right;
                grip.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(grip.up, raised), raise)
                    * grip.rotation;
                return;
            }
            float weight = 1f - Mathf.InverseLerp(step.ActiveEndFrameExclusive + 5, step.TotalFrames - 2, frame);
            float height = grip.position.y - _slot.SlotRoot.transform.position.y;
            float length = 1.19f * grip.lossyScale.y;
            float angle = -Mathf.Asin(Mathf.Clamp01(height / length)) * Mathf.Rad2Deg;
            var target = Quaternion.AngleAxis(angle, Vector3.forward) * Vector3.right;
            grip.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(grip.up, target), weight)
                * grip.rotation;
        }
    }
}
