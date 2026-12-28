using PixelSoul.Gameplay.Enemy;
using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    public sealed partial class Rig3DPixelPresenter
    {
        private EnemyCombatController _knight;

        internal Vector2 ProjectBone(HumanBodyBones bone) =>
            ProjectPoint(_slot.Animator.GetBoneTransform(bone).position);

        internal Vector2 BladePoint(float fraction)
        {
            var grip = _slot.Equiper.CurrentWeaponObject.transform;
            return ProjectPoint(grip.position + grip.up * (fraction * 1.19f * grip.lossyScale.y));
        }

        private Vector2 ProjectPoint(Vector3 point)
        {
            var p = point - _slot.Camera.transform.position;
            return new Vector2(p.x, p.y + 1.0625f);
        }

        // Source frame numbers are one-based. Share one continuous take across the
        // three strikes, with a pause overhead before releasing the last cut.
        private void SampleKnight()
        {
            var step = _knight.ActiveAttackStep;
            if (step == null) return;
            int f = _knight.CurrentStateFrame;
            float Span(int a, int b, float x, float y) => Mathf.Lerp(x, y, Mathf.InverseLerp(a, b, f));
            float pose = step.AnimationStateName switch
            {
                "Cinder_Awaken" => ((f < 7 ? Span(0,7,1,28) : f < 11 ? Span(7,11,28,75)
                    : f < 20 ? Span(11,20,75,100) : Span(20,step.TotalFrames-1,100,145)) - 1) / 144,
                "Cinder_Counter" => ((f < 6 ? Span(0,6,9,26) : Span(6,20,26,40)) - 1) / 106,
                "Cinder_Forward" => ((f < 5 ? Span(0,5,43,55) : Span(5,18,55,66)) - 1) / 106,
                // Continue the extended thrust take while the hands dip and lift.
                "Cinder_Rise" => ((f < 7 ? Span(0,7,42,50) : Span(7,20,50,80)) - 1) / 79,
                "Cinder_Rush" => ((f < 6 ? Span(0,5,1,22) : f < 10 ? Span(5,10,22,38)
                    : f < 14 ? Span(10,14,38,46) : Span(14,25,46,65)) - 1) / 64,
                "Cinder_Thrust" => ((f < 11 ? Span(0,10,1,20) : f < 14 ? Span(11,14,20,31)
                    : f < 19 ? Span(14,19,31,44) : Span(19,30,44,80)) - 1) / 79,
                "Cinder_Sweep" => ((f < 8 ? Span(0,8,1,26) : Span(8,14,26,40)) - 1) / 106,
                "Cinder_Return" => ((f < 5 ? Span(0,5,40,55) : Span(5,12,55,79)) - 1) / 106,
                _ => ((f < 5 ? Span(0,5,79,91) : f < 10 ? Span(5,10,91,94) :
                    f < 12 ? Span(10,12,94,101) : Span(20,32,101,107)) - 1) / 106
            };
            _slot.Animator.speed = 0f;
            _slot.Animator.Play(_lastState, 0, pose);
        }

        private void PoseKnightBlade()
        {
            var step = _knight.ActiveAttackStep;
            var weapon = _slot.Equiper.CurrentWeaponObject;
            if (step == null || !weapon) return;
            var grip = weapon.transform;
            grip.localRotation = Quaternion.identity;
            int f = _knight.CurrentStateFrame;
            float T(int a, int b) => Mathf.InverseLerp(a, b, f);
            float weight = 1f;
            float angle;
            switch (step.AnimationStateName)
            {
                case "Cinder_Awaken":
                    float plant = T(7,11) - T(21,29);
                    var hilt = _slot.SlotRoot.transform.position + new Vector3(.57f,1.22f,0);
                    Reach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                        hilt, plant, -1f);
                    Reach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                        hilt + Vector3.up*.14f, plant, 1f);
                    angle = Mathf.Lerp(38f,-90f,plant);
                    weight = T(0,3) * (1-T(26,32));
                    break;
                case "Cinder_Rise":
                    float dip = T(0,3);
                    float lift = T(4,8);
                    angle = -32f*dip + 106f*lift;
                    weight = 1-T(10,20);
                    var front = _slot.SlotRoot.transform.position + new Vector3(.66f-.07f*dip,1.04f-.28f*dip+lift*.65f,0);
                    var axis = Quaternion.AngleAxis(angle,Vector3.forward) * Vector3.right;
                    Reach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                        front, weight, -1f);
                    Reach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                        front-axis*.15f, weight, 1f);
                    break;
                case "Cinder_Counter":
                    angle = Mathf.Lerp(43f,-24f,T(5,8));
                    weight = T(2,4) * (1-T(8,12));
                    break;
                case "Cinder_Thrust":
                    // Retain the authored lunge and solve both arms onto one horizontal hilt.
                    float extension = T(11,14) - T(18,26);
                    weight = T(0,4) * (1 - T(25,30));
                    var root = _slot.SlotRoot.transform.position;
                    var point = root + new Vector3(.08f + .58f * extension, 1.04f, 0);
                    Reach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                        point, weight, -1f);
                    Reach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                        point - Vector3.right * .16f, weight, 1f);
                    angle = 0;
                    break;
                case "Cinder_Rush":
                    // Swing through depth at the midpoint so the sliding cut stays low in profile.
                    if (f == 9)
                    {
                        var across = new Vector3(0,-.24f,-1f).normalized;
                        grip.rotation = Quaternion.FromToRotation(grip.up, across) * grip.rotation;
                        return;
                    }
                    angle = f <= 8 ? 211f : 6f;
                    weight = T(0,4) * (1 - T(11,15));
                    break;
                case "Cinder_Sweep":
                case "Cinder_Return":
                case "Cinder_Forward":
                    bool back = step.AnimationStateName != "Cinder_Sweep";
                    int hit = step.ActiveStartFrame;
                    angle = Mathf.Lerp(35f,-25f,T(hit-1,hit+2)) * (back ? -1 : 1);
                    weight = T(hit-3,hit) * (1 - T(hit+1,hit+4));
                    break;
                default:
                    // Fold forward from the spine and drive the hands beyond the front knee.
                    float drive = T(9,12) * (1 - T(20,30));
                    var spine = _slot.Animator.GetBoneTransform(HumanBodyBones.Spine);
                    spine.rotation = Quaternion.AngleAxis(-38f * drive, Vector3.forward) * spine.rotation;
                    var impact = _slot.SlotRoot.transform.position + new Vector3(.64f,.91f,0);
                    Reach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                        impact, drive, -1f);
                    Reach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                        impact + new Vector3(-.12f,.11f,0), drive, 1f);
                    float height = grip.position.y - _slot.SlotRoot.transform.position.y;
                    float ground = -Mathf.Asin(Mathf.Clamp01(height / (1.19f * grip.lossyScale.y))) * Mathf.Rad2Deg;
                    angle = Mathf.Lerp(124f, ground, T(9,12));
                    weight = T(0,4) * (1 - T(21,32));
                    break;
            }
            var target = Quaternion.AngleAxis(angle, Vector3.forward) * Vector3.right;
            grip.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(grip.up, target), weight)
                * grip.rotation;
        }

        private void Reach(HumanBodyBones arm, HumanBodyBones forearm, HumanBodyBones hand,
            Vector3 target, float weight, float side)
        {
            if (weight <= 0) return;
            var upper = _slot.Animator.GetBoneTransform(arm);
            var lower = _slot.Animator.GetBoneTransform(forearm);
            var wrist = _slot.Animator.GetBoneTransform(hand);
            var shoulder = upper.position;
            float a = Vector3.Distance(shoulder, lower.position);
            float b = Vector3.Distance(lower.position, wrist.position);
            var delta = Vector3.Lerp(wrist.position, target, weight) - shoulder;
            var axis = delta.normalized;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b) + .001f, a+b-.001f);
            float x = (a*a + d*d - b*b)/(2*d);
            var pole = Vector3.Lerp(lower.position - shoulder, new Vector3(-.3f,-.6f,side), weight);
            var elbow = axis*x + Vector3.ProjectOnPlane(pole, axis).normalized * Mathf.Sqrt(Mathf.Max(0, a*a-x*x));
            upper.rotation = Quaternion.FromToRotation(lower.position-shoulder, elbow) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(wrist.position-lower.position, axis*d-elbow) * lower.rotation;
        }
    }
}
