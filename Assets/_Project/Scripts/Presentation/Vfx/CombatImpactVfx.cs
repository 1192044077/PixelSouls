using PixelSoul.Core;
using PixelSoul.Core.Combat;
using UnityEngine;

namespace PixelSoul.Presentation.Vfx
{
    // A reusable burst at the contact position. Sprites stay on the world pixel grid
    // even when the defender is knocked back during the last frames.
    internal sealed class CombatImpactVfx
    {
        private enum Burst { Light, Strong, Heavy, Block, Parry, Break, Fatal, Dust }
        private const int Size = 96;
        private const int FrameCount = 4;
        private readonly SpriteRenderer _renderer;
        private readonly Sprite[,] _frames = new Sprite[(int)Burst.Dust + 1, FrameCount];
        private readonly Texture2D _atlas;
        private Vector3 _origin;
        private Burst _burst;
        private float _start;

        public CombatImpactVfx(SpriteRenderer arc)
        {
            _renderer = new GameObject("Impact").AddComponent<SpriteRenderer>();
            _renderer.transform.SetParent(arc.transform.parent, false);
            _renderer.sharedMaterial = arc.sharedMaterial;
            _renderer.sortingLayerID = arc.sortingLayerID;
            _renderer.sortingOrder = arc.sortingOrder + 1;
            _atlas = new Texture2D(Size * FrameCount, Size * _frames.GetLength(0), TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Combat bursts"
            };
            var pixels = new Color32[Size * Size];
            for (int row = 0; row < _frames.GetLength(0); row++)
            for (int frame = 0; frame < FrameCount; frame++)
            {
                System.Array.Clear(pixels, 0, pixels.Length);
                Draw(pixels, (Burst)row, frame);
                _atlas.SetPixels32(frame * Size, row * Size, Size, Size, pixels);
            }
            _atlas.Apply(false, true);
            for (int row = 0; row < _frames.GetLength(0); row++)
            for (int frame = 0; frame < FrameCount; frame++)
                _frames[row, frame] = Sprite.Create(_atlas, new Rect(frame * Size, row * Size, Size, Size),
                    Vector2.one * .5f, PixelConstants.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        public int Play(DamageResult result, int facing, Vector3 feet)
        {
            // The existing contact event carries impact duration, independent of weapon identity.
            var burst = result.Outcome switch
            {
                DamageOutcome.Dead => Burst.Fatal,
                DamageOutcome.Guarded => Burst.Block,
                DamageOutcome.Parried => Burst.Parry,
                DamageOutcome.GuardBroken => Burst.Break,
                _ when result.TriggeredExecution => Burst.Fatal,
                _ when result.TriggeredBackstab || result.HitstopDuration >= .12f => Burst.Heavy,
                _ when result.HitstopDuration >= .09f => Burst.Strong,
                _ => Burst.Light
            };
            bool defense = burst is Burst.Block or Burst.Parry or Burst.Break;
            Show(burst, feet + new Vector3(facing * (defense ? .42f : .1f), .86f), facing);
            return burst switch
            {
                Burst.Parry or Burst.Break or Burst.Heavy or Burst.Fatal => 2,
                Burst.Strong => 1,
                _ => 0
            };
        }

        public void Land(Vector3 feet) => Show(Burst.Dust, feet, 1);

        private void Show(Burst burst, Vector3 position, int facing)
        {
            _burst = burst;
            _start = Time.time;
            _origin = position;
            _renderer.flipX = facing < 0;
            _renderer.sprite = _frames[(int)burst, 0];
            Tick();
        }

        public void Delay(float seconds)
        {
            if (_renderer.sprite) _start = Mathf.Min(Time.time, _start + seconds);
        }

        public void Tick()
        {
            if (!_renderer.sprite) return;
            int frame = Mathf.FloorToInt((Time.time - _start) * 20f);
            _renderer.sprite = frame >= FrameCount ? null : _frames[(int)_burst, frame];
            const float ppu = PixelConstants.PixelsPerUnit;
            _renderer.transform.position = new Vector3(Mathf.Round(_origin.x * ppu) / ppu,
                Mathf.Round(_origin.y * ppu) / ppu, _origin.z);
        }

        public void Clear() => _renderer.sprite = null;

        public void Dispose()
        {
            foreach (var sprite in _frames) Object.Destroy(sprite);
            Object.Destroy(_atlas);
            if (_renderer) Object.Destroy(_renderer.gameObject);
        }

        private static void Draw(Color32[] pixels, Burst burst, int frame)
        {
            Color32 white = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            Color32 gold = PixelConstants.ParseHex(PixelConstants.HexAntiqueGold);
            Color32 teal = PixelConstants.ParseHex(PixelConstants.HexSoulFireTeal);
            Color32 stone = PixelConstants.ParseHex(PixelConstants.HexRuinStoneMid);
            Color32 ink = PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog);
            bool dust = burst == Burst.Dust;
            bool parry = burst == Burst.Parry;
            bool broken = burst == Burst.Break;
            int rays = burst switch
            {
                Burst.Light => 6, Burst.Block => 5, Burst.Strong => 9, Burst.Heavy => 13, Burst.Fatal => 16, _ => 12
            };
            // Draw the complete outline pass first so crossing rays share an unbroken core.
            for (int border = 1; border >= 0; border--)
            {
                for (int i = 0; i < rays; i++)
                {
                    float angle = i * 2f * Mathf.PI / rays + (parry ? 0 : .38f);
                    float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                    if (dust) y = Mathf.Abs(y) * (i % 3 == 0 ? .65f : .3f);
                    if (burst == Burst.Fatal) { x = x * .72f - .27f; y *= .9f; }
                    if (broken) y = y * .6f - .25f;
                    if (burst == Burst.Block) x = Mathf.Abs(x);
                    if (burst is Burst.Light or Burst.Strong or Burst.Heavy) x = x * .8f - .2f;
                    float reach = 10 + (i * 7 % 9) + 8 * frame;
                    if (burst is Burst.Light or Burst.Block) reach *= .63f;
                    if (parry && i % 3 == 0) reach += 9;
                    if (burst == Burst.Fatal) reach += 6;
                    int length = dust || broken ? 4 : Mathf.Max(1, 12 - frame * 3);
                    int width = frame < 2 && (dust || broken || i % 3 == 0) ? 2 : 0;
                    Color32 tint = dust ? (i % 4 == 0 && frame < 2 ? gold : stone) : parry ? teal :
                        broken || burst == Burst.Block || i % 3 == 0 ? gold : white;
                    for (int j = 0; j < length; j++)
                    {
                        int px = Size / 2 + Mathf.RoundToInt(x * (reach - j));
                        int py = Size / 2 + Mathf.RoundToInt(y * (reach - j));
                        if (broken) py -= frame * frame * 2;
                        if (dust) py = Mathf.Max(3, py - frame * frame);
                        Color32 color = parry && j > length / 3 ? white : tint;
                        Dot(px, py, width * j / length + border, border == 1 ? ink : color);
                    }
                }
                if (!dust && !broken && frame == 0)
                    Dot(Size / 2, Size / 2, (parry ? 5 : 3) + border, border == 1 ? ink : white);
            }

            void Dot(int x, int y, int radius, Color32 color)
            {
                for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) > radius) continue;
                    if ((uint)(x + dx) < Size && (uint)(y + dy) < Size)
                        pixels[(y + dy) * Size + x + dx] = color;
                }
            }
        }
    }
}
