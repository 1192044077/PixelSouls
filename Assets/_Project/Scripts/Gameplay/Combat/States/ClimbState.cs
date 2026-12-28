using System;
using PixelSoul.Core.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Combat.States
{
    public sealed class ClimbState : PlayerCombatStateBase
    {
        private readonly float _height, _baseY;
        // Extra travel is the step onto the lip and recovery, reversed on descent.
        private const float StepOver = .5f;
        private float _travel;
        public float ForwardStep => Mathf.SmoothStep(0, .5f, (_travel - _height) / .3f);
        public float TravelFromStart => _descending ? _height + StepOver - _travel : _travel;
        private readonly bool _descending;
        private readonly Action<float> _place;
        private readonly Action _release;
        private string _pose;
        private bool _finishing;
        public float Distance { get; private set; }
        public float Phase { get; private set; }
        public override CombatStateId StateId => CombatStateId.Climb;

        public ClimbState(PlayerCombatBrain brain, float height, bool descending,
            Action<float> place, Action release, float baseY = 0) : base(brain)
        {
            _height = height;
            _baseY = baseY;
            _descending = descending;
            _place = place;
            _release = release;
        }

        public override void Enter()
        {
            ResetClock();
            StopMoving();
            Brain.InputBuffer.Clear();
            Brain.Motion.SetVerticalOverride(0);
            _travel = _descending ? _height + StepOver : 0;
            Distance = _descending ? _height : 0;
            Brain.Motion.SetGroundedState(Distance == 0 || Distance == _height, Distance == _height, _baseY + Distance);
            _place(Distance);
            UpdatePose();
        }

        public override void FixedTick(float effectiveDt)
        {
            AdvanceClock(effectiveDt);
            if (Brain.InputBuffer.TryConsume(InputCommandType.Roll, Brain.InputClockTime))
            {
                Brain.ReturnToLocomotion();
                return;
            }
            float axis = Brain.CurrentInput.Move.y;
            bool mounting = StateElapsed < (_descending ? .48f : .16f);
            float direction = mounting ? (_descending ? -1 : 1) : Mathf.Abs(axis) < .3f ? 0 : Mathf.Sign(axis);
            if (direction > 0 && Distance >= _height - .5f) _finishing = true;
            if (_finishing) direction = 1;
            _travel = Mathf.Clamp(_travel + direction * 1.5f * effectiveDt, 0, _height + StepOver);
            Distance = Mathf.Min(_travel, _height);
            Brain.Motion.SetGroundedState(Distance == 0 || Distance == _height, Distance == _height, _baseY + Distance);
            UpdatePose();
            _place(Distance);
            if (Distance == 0 || _travel >= _height + StepOver) Brain.ReturnToLocomotion();
        }

        private void UpdatePose()
        {
            float top = Mathf.InverseLerp(_height - 1.5f, _height, Distance);
            string next = top > 0 ? "ClimbTop" : "Climb";
            // ClimbTop stops rising at 2/3. Keep the feet planted for the forward step.
            Phase = top > 0 ? (2f * top + Mathf.Clamp01((_travel - _height) / .375f)) / 3f
                : Mathf.Repeat((Distance - _height + 1.5f) / .5f, 1f);
            if (next == _pose) return;
            _pose = next;
            Brain.NotifyActionStarted(next, false);
        }

        public override void Exit()
        {
            Brain.Motion.ClearVerticalOverride();
            Brain.InputBuffer.Clear();
            _release();
        }
    }
}
