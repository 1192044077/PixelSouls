using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using UnityEngine;

namespace PixelSoul.Presentation.Audio
{
    [DisallowMultipleComponent]
    public sealed class CombatAudioPresenter : MonoBehaviour
    {
        [SerializeField] private CombatSfxLibrary library = null;
        [SerializeField, Range(0f, 1f)] private float volume = .72f;
        private AudioSource _source;
        private PlayerCombatController _player;
        private Rigidbody2D _body;
        private string _action;
        private float _lastX, _distance;
        private int _flasks;
        private bool _airborne, _exhausted, _otherFoot;

        private void Awake()
        {
            _player = GetComponent<PlayerCombatController>();
            _body = GetComponent<Rigidbody2D>();
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            if (!library || !library.IsComplete())
            {
                Debug.LogError("Missing combat sound clips", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            _lastX = transform.position.x;
            if (_player) _player.OnFlasksChanged += FlasksChanged;
        }

        private void OnDisable()
        {
            if (_player) _player.OnFlasksChanged -= FlasksChanged;
            Clear();
        }

        public void Clear()
        {
            if (_source) _source.Stop();
            _action = null;
            _airborne = _exhausted = _otherFoot = false;
            _distance = 0;
            _lastX = transform.position.x;
        }

        private void Play(CombatCue cue, float gain)
        {
            if (!isActiveAndEnabled || !_source || volume <= 0f) return;
            _source.PlayOneShot(library[cue], volume * gain);
        }

        public void PlantSword() => Play(CombatCue.Land, .45f);
        public void SoulBurst() => Play(CombatCue.Break, .62f);

        public void ActionStarted(string action)
        {
            _action = action;
            _distance = 0;
            switch (action)
            {
                case "Roll": Play(CombatCue.Roll, .38f); break;
                case "Heal": Play(CombatCue.Flask, .36f); break;
                case "Execute": Play(CombatCue.Thrust, .62f); break;
                case "PlungeLand": _airborne = false; break;
            }
        }

        private void FlasksChanged(int left, int max)
        {
            if (left < _flasks && _action == "Heal") Play(CombatCue.Restore, .43f);
            _flasks = left;
        }

        public void Swing(bool great, bool plunge)
        {
            if (plunge)
            {
                Play(CombatCue.Plunge, great ? .83f : .61f);
                return;
            }
            bool heavy = _action is "Attack_Heavy" or "Enemy_Cleave_Slow";
            var cue = great ? (heavy ? CombatCue.Cleave : CombatCue.Sweep) :
                heavy ? CombatCue.Thrust : CombatCue.Slash;
            Play(cue, heavy ? .52f : .4f);
        }

        public void Impact(DamageResult result)
        {
            // The defender owns the only contact sound, including parry and death.
            switch (result.Outcome)
            {
                case DamageOutcome.Guarded: Play(CombatCue.Block, .68f); break;
                case DamageOutcome.GuardBroken: Play(CombatCue.Break, .85f); break;
                case DamageOutcome.Parried: Play(CombatCue.Parry, .84f); break;
                case DamageOutcome.Dead: Play(CombatCue.Death, .82f); break;
                case DamageOutcome.Hit:
                    if (!_player && (result.TriggeredExecution || result.TriggeredBackstab))
                        Play(CombatCue.Crush, .92f);
                    else
                        Play(_player ? CombatCue.Hurt :
                            result.HitstopDuration >= .09f ? CombatCue.Crush : CombatCue.Slice, .74f);
                    break;
            }
        }

        private void LateUpdate()
        {
            float x = transform.position.x;
            float travel = Mathf.Abs(x - _lastX);
            _lastX = x;
            if (_player)
            {
                bool exhausted = _player.Stamina.IsExhausted;
                if (exhausted && !_exhausted && !_player.Health.IsDead) Play(CombatCue.Exhaust, .39f);
                _exhausted = exhausted;
                bool air = !_player.IsGrounded;
                if (air && !_airborne && _body.velocity.y > 0f) Play(CombatCue.Jump, .12f);
                if (!air && _airborne && _action != "PlungeLand") Play(CombatCue.Land, .16f);
                _airborne = air;
                if (air) return;
            }

            // Distance keeps footsteps quiet against walls and during hitstop.
            bool sneak = _action == "CrouchWalk";
            if ((!sneak && _action != "Run") || travel > 1.5f) return;
            _distance += travel;
            float stride = sneak ? .97f : 1.55f;
            if (_distance < stride) return;
            _distance %= stride;
            _otherFoot = !_otherFoot;
            Play(sneak ? CombatCue.Sneak : _otherFoot ? CombatCue.Step1 : CombatCue.Step2,
                sneak ? .055f : _player ? .108f : .072f);
        }
    }
}
