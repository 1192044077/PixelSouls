using System;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Gameplay.Enemy
{
    public sealed partial class EnemyCombatBrain
    {
        private readonly AttackStepSpec _awaken, _forward, _counter, _rise, _wave;
        private bool IsAwakening => _awaken != null && ActiveAttackStep == _awaken;
        public bool IsAwakened { get; private set; }

        private float RecoveryTime(float normal) => IsAwakened ? normal * .7f : normal;

        // Sample once, two frames after the damaging window. A missed branch
        // cannot reacquire a target later in the original recovery.
        private bool TryKnightFollowUp(AttackStepSpec step, int before, int end, float dx)
        {
            int link = step.ActiveEndFrameExclusive + 2;
            if (!IsAwakened || before >= link || end < link) return false;
            if (step == _rush && Math.Abs(dx) <= 2.6f)
            {
                var cut = dx * FacingSign < 0 ? _counter : _forward;
                if (cut == null) return false;
                Face(dx);
                BeginSwing(cut, dx);
                return true;
            }
            if (step != _thrust || _rise == null) return false;
            BeginSwing(_rise, dx);
            return true;
        }

        private bool CanReachNextCut(float dx, float dy)
        {
            float ahead = dx * FacingSign;
            return _awaken == null || (ahead >= 0f && ahead <= 2.25f && Math.Abs(dy) <= 1.45f);
        }

        // The wave travels during slam recovery. One fresh target set covers its entire path.
        private int WaveStart => _comboFinisher.ActiveStartFrame + _wave.WindupFrames;
        private float WaveX(int tick) => _wave.HitboxOffset.x +
            tick * _wave.ForwardLungeSpeed / PixelConstants.CombatTargetFps;
        public float WaveDistance
        {
            get
            {
                if (!IsAwakened || _wave == null || ActiveAttackStep != _comboFinisher || _comboFinisher == null)
                    return 0;
                int tick = CurrentStateFrame - WaveStart;
                return tick >= 0 && tick < _wave.ActiveFrames ? WaveX(tick) : 0;
            }
        }

        private void AdvanceWave(int before, int end)
        {
            if (_wave == null || _scanner == null) return;
            int start = WaveStart;
            for (int frame = Math.Max(start, before == end ? end : before + 1);
                 frame <= end && frame < start + _wave.ActiveFrames; frame++)
            {
                if (before < start && frame == start) _scanner.BeginSwing();
                var center = new Vector2(WaveX(frame-start), _wave.HitboxOffset.y);
                var payload = new DamagePayload(_damage * _wave.DamageMultiplier, _poiseDamage * _wave.PoiseDamageMultiplier,
                    _wave.KnockbackImpulse, FacingSign, _wave.HitstopDuration, false, this);
                _results.Clear();
                _scanner.ScanAndApplyDamage(center, _wave.HitboxSize, FacingSign, in payload, _results);
            }
        }
    }
}
