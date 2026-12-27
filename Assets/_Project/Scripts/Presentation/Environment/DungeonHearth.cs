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

        public void Configure(Light2D lightSource, SpriteRenderer flame, Sprite[] animation,
            SpriteRenderer[] particles, int phase)
        {
            source = lightSource;
            fire = flame;
            frames = animation;
            motes = particles;
            offset = phase;
        }

        private void Update()
        {
            int tick = Mathf.FloorToInt(Time.time * PixelConstants.CombatTargetFps) + offset;
            if (tick == _tick) return;
            _tick = tick;
            source.intensity = .32f + .025f * Mathf.Sin(tick * .47f) + .012f * Mathf.Sin(tick * 1.62f);
            fire.sprite = frames[(tick / 2) % frames.Length];
            for (int i = 0; i < motes.Length; i++)
            {
                bool spark = i < 4;
                int age = (tick + 17*i) % (spark ? 28 : 106);
                int x = (spark ? 0 : (i * 73 % 263) - 131) +
                    Mathf.RoundToInt(Mathf.Sin(tick * (spark ? .17f : .04f) + i) * (spark ? 7 : 13));
                int y = spark ? age * 2 : 45 - age * 2;
                motes[i].transform.localPosition = new Vector3(x,y,0) / PixelConstants.PixelsPerUnit;
                motes[i].enabled = age > 2 && age < (spark ? 25 : 100);
            }
        }
    }
}
