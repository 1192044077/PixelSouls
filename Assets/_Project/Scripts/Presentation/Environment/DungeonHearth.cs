using UnityEngine;
using UnityEngine.Rendering.Universal;
using PixelSoul.Core;

namespace PixelSoul.Presentation.Environment
{
    // A visual clock only. No light, particle or animation callback drives combat.
    public sealed class DungeonHearth : MonoBehaviour
    {
        [SerializeField] private Light2D source;
        [SerializeField] private SpriteRenderer fire;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private SpriteRenderer[] motes;
        [SerializeField] private int offset;
        private int _tick = -1;
        private float _baseIntensity = -1f;

        public void Configure(Light2D lightSource, SpriteRenderer flame, Sprite[] animation,
            SpriteRenderer[] particles, int phase)
        {
            source = lightSource;
            fire = flame;
            frames = animation;
            motes = particles;
            offset = phase;
            _baseIntensity = lightSource ? lightSource.intensity : 0.32f;
        }

        private void Awake()
        {
            if (source != null) _baseIntensity = source.intensity;
        }

        private void Update()
        {
            int tick = Mathf.FloorToInt(Time.time * PixelConstants.CombatTargetFps) + offset;
            if (tick == _tick) return;
            _tick = tick;
            if (source != null)
            {
                if (_baseIntensity < 0f) _baseIntensity = source.intensity;
                float amp = _baseIntensity * 0.055f;
                source.intensity = _baseIntensity + amp * Mathf.Sin(tick * .43f) + amp * 0.45f * Mathf.Sin(tick * 1.17f);
            }
            if (fire != null && frames != null && frames.Length > 0)
                fire.sprite = frames[(tick / 2) % frames.Length];
            if (motes == null) return;
            for (int i = 0; i < motes.Length; i++)
            {
                bool spark = i < 4;
                int age = (tick + 17 * i) % (spark ? 26 : 72);
                int x = (spark ? 0 : ((i * 37 % 88) - 44)) +
                    Mathf.RoundToInt(Mathf.Sin(tick * (spark ? .16f : .05f) + i) * (spark ? 5 : 8));
                int y = spark ? age + 4 : 26 - age;
                motes[i].transform.localPosition = new Vector3(x, y, 0) / PixelConstants.PixelsPerUnit;
                motes[i].enabled = age > 2 && age < (spark ? 22 : 56);
            }
        }
    }
}
