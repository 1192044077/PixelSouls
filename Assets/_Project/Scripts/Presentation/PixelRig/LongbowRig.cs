using UnityEngine;

namespace PixelSoul.Presentation.PixelRig
{
    // Sample only after the humanoid pose has been retargeted, including during forced refreshes.
    public sealed class LongbowRig : MonoBehaviour
    {
        [SerializeField] private Transform bow, upper, lower, shaft;
        private Transform _hand, _drawHand;
        private Animator _animator;
        private PixelAnimatorStepper _stepper;

        private void OnEnable()
        {
            _animator = GetComponentInChildren<Animator>();
            _stepper = GetComponentInParent<PixelAnimatorStepper>();
            if (!_stepper) return;
            _hand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _drawHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _stepper.OnPoseSampled += Pose;
        }

        private void OnDisable()
        {
            if (_stepper) _stepper.OnPoseSampled -= Pose;
        }

        private void Pose()
        {
            var state = _animator.IsInTransition(0)
                ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);
            bool hidden = state.IsName("Dead") || state.IsName("Executed") || state.IsName("GetUp");
            bow.gameObject.SetActive(!hidden);
            upper.gameObject.SetActive(!hidden);
            lower.gameObject.SetActive(!hidden);
            bool draw = state.IsName("Bow_Draw");
            bool aim = state.IsName("Bow_Aim");
            bool release = state.IsName("Bow_Release");
            float t = state.normalizedTime;
            bool nocked = aim || (draw && t > .54f);
            shaft.gameObject.SetActive(nocked);
            if (hidden) return;

            float raised = aim ? 1f : draw ? Mathf.SmoothStep(0,1,t*1.35f) :
                release ? 1f-Mathf.SmoothStep(0,1,t) : 0f;
            var grip = _hand.TransformPoint(0,.065f,0);
            bow.SetPositionAndRotation(grip, Quaternion.AngleAxis(Mathf.Lerp(-32,0,raised), Vector3.forward));
            Vector3 rest = grip - bow.right * .244f;
            Vector3 fingers = _drawHand.TransformPoint(0,.055f,0);
            float pull = aim ? 1f : draw ? Mathf.InverseLerp(.56f,.76f,t) : 0f;
            var nock = Vector3.Lerp(rest, fingers, pull);
            Span(upper, rest + bow.up*.612f, nock, .014f);
            Span(lower, rest - bow.up*.612f, nock, .014f);
            if (nocked) Span(shaft, nock, nock + (grip-nock).normalized*.84f, .023f);
        }

        private static void Span(Transform strip, Vector3 a, Vector3 b, float width)
        {
            strip.SetPositionAndRotation((a+b)*.5f, Quaternion.FromToRotation(Vector3.up,b-a));
            strip.localScale = new Vector3(width, (b-a).magnitude, width);
        }
    }
}
