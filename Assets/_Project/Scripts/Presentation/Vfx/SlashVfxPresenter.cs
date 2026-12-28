using System.Collections.Generic;
using PixelSoul.Core;
using PixelSoul.Core.Combat;
using PixelSoul.Data.Combat;
using UnityEngine;

namespace PixelSoul.Presentation.Vfx
{
    public sealed class SlashVfxPresenter : MonoBehaviour
    {
        [SerializeField] private SlashVfxDataSO[] vfxLibrary = null;
        [SerializeField] private SpriteRenderer arc = null;
        private readonly Dictionary<string, Sprite[]> _generated = new();
        private IReadOnlyList<Sprite> _frames;
        private float _elapsed, _fps, _pause;
        private CombatImpactVfx _impact;
        private Vector3 _offset;

        private void Awake() => _impact = new CombatImpactVfx(arc);

        public int PlayImpact(DamageResult result, int facing) =>
            _impact.Play(result, facing, transform.position);

        public void Clear()
        {
            _frames = null;
            _pause = _elapsed = 0f;
            arc.sprite = null;
            _impact?.Clear();
        }

        private void OnDisable() => Clear();

        public void TriggerHitstop(float duration) => _pause = Mathf.Max(_pause, duration);

        public void PlaySlash(string vfxId, int facingSign, string action = null, bool greatsword = false)
        {
            bool thrust = action == "Cinder_Thrust";
            bool slam = action == "Cinder_Slam";
            bool plunge = slam || vfxId == "vfx.slash.plunge";
            bool heavy = action is "Attack_Heavy" or "Enemy_Cleave_Slow";
            bool reverse = action is "Attack_Light_03" or "Cinder_Return" or "Cinder_Forward" or "Cinder_Rise" ||
                action == "Attack_Light_02" && vfxId == "vfx.slash.greatsword";
            if (plunge) _impact.Land(transform.position + (slam ? Vector3.right * (1.4f * facingSign) : Vector3.zero));
            SlashVfxDataSO data = null;
            if (vfxLibrary != null)
                foreach (var entry in vfxLibrary)
                {
                    if (!entry) continue;
                    if (!data) data = entry;
                    if (entry.VfxId == vfxId) { data = entry; break; }
                }

            _fps = PixelConstants.CombatTargetFps;
            if (data && data.HasSpriteFrames)
            {
                _frames = data.Frames;
                _fps = data.Fps;
            }
            else
            {
                string key = data ? data.VfxId : "vfx.slash.straight";
                string variant = thrust ? "cinder.thrust" : slam ? "cinder.slam" : plunge ? vfxId + (greatsword ? ".great" : ".straight") :
                    heavy ? key + ".heavy" : key;
                if (!_generated.TryGetValue(variant, out var sprites))
                {
                    bool great = plunge ? greatsword : key == "vfx.slash.greatsword";
                    var trail = PixelConstants.ParseHex(great ? PixelConstants.HexAntiqueGold : "#879EA3");
                    if (data && data.TintHex != PixelConstants.HexBoneWhiteHighlight &&
                        ColorUtility.TryParseHtmlString(data.TintHex, out var tint)) trail = tint;
                    sprites = new Sprite[3];
                    for (int i = 0; i < sprites.Length; i++) sprites[i] = thrust ? Pierce(i, trail) : plunge
                        ? Downstroke(i, great, trail, slam) : Crescent(i, great, heavy, trail);
                    _generated.Add(variant, sprites);
                }
                _frames = sprites;
            }

            var offset = data ? data.LocalOffset : new Vector2(.85f, .8f);
            // The overhead cleave passes closer to the body than the wide light sweep.
            if (heavy && vfxId == "vfx.slash.greatsword" && !(data && data.HasSpriteFrames))
                offset.x -= 14f / PixelConstants.PixelsPerUnit;
            if (plunge && !(data && data.HasSpriteFrames))
                offset = new Vector2(48f, 80f) / PixelConstants.PixelsPerUnit;
            if (thrust) offset = new Vector2(.96875f, 1.234375f);
            if (slam) offset = new Vector2(1.015625f, 1.171875f);
            arc.flipX = facingSign < 0;
            arc.flipY = reverse && !(data && data.HasSpriteFrames);
            _offset = new Vector3(arc.flipX ? -offset.x : offset.x, offset.y, 0);
            _elapsed = 0;
            arc.sprite = _frames[0];
            AlignArc();
        }

        private void LateUpdate()
        {
            if (_pause <= 0f) _impact.Tick();
            if (_frames != null) AlignArc();
        }

        private void AlignArc()
        {
            const float ppu = PixelConstants.PixelsPerUnit;
            var position = transform.position + _offset;
            position.x = Mathf.Round(position.x * ppu) / ppu;
            position.y = Mathf.Round(position.y * ppu) / ppu;
            arc.transform.position = position;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float frozen = Mathf.Min(dt, _pause);
            _pause -= frozen;
            if (frozen > 0f) _impact.Delay(frozen);
            if (_frames == null) return;
            _elapsed += dt - frozen;
            int frame = Mathf.FloorToInt(_elapsed * _fps);
            if (frame < _frames.Count) arc.sprite = _frames[frame];
            else
            {
                arc.sprite = null;
                _frames = null;
            }
        }

        // Blade-tip arc in pixels from the feet. The bright leading edge arrives
        // with the hit, then the upper ribbon breaks up towards the ground.
        internal SpriteRenderer Arc => arc;
        public void RushDust(int facing) => _impact.Land(transform.position - Vector3.right * (.55f * facing));

        private static Sprite Pierce(int frame, Color32 trail)
        {
            const int width = 128, height = 32;
            var pixels = new Color32[width * height];
            var light = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            for (int x = 6 + 24 * frame; x < 125; x++)
            {
                int r = Mathf.RoundToInt((3 - frame) * Mathf.Sin(Mathf.PI * x / 125));
                for (int y = -r; y <= r; y++)
                    pixels[(16+y)*width+x] = y == 0 || x > 95 ? light : trail;
                if (frame == 0 && x > 22 && x < 93)
                {
                    pixels[(16 + (117-x)/10)*width+x] = trail;
                    pixels[(16 - (117-x)/10)*width+x] = trail;
                }
            }
            return OutlinedSprite(pixels, width, height);
        }

        private static Sprite Downstroke(int frame, bool great, Color32 trail, bool slam)
        {
            const int w = 160, h = 160;
            var pixels = new Color32[w * h];
            Color32 bone = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            float radius = slam ? 87f : great ? 101f : 58f;
            float end = slam ? -.82f : great ? -.31f : -.51f;
            float start = frame == 0 ? 1.68f : frame == 1 ? .85f : .08f;
            for (int y = 2; y < h - 2; y++)
            for (int x = 2; x < w - 2; x++)
            {
                float u = (x - 32f) / radius;
                float v = (y - (great ? 69f : 65f)) / (great ? 86f : 72f);
                float t = (Mathf.Atan2(v, u) - end) / (start - end);
                if (t <= 0 || t >= 1) continue;
                float depth = (1f - Mathf.Sqrt(u * u + v * v)) * radius;
                float width = Mathf.Sin(Mathf.PI * Mathf.Pow(t, .68f)) * (great ? 10 : 7) * (1f - frame * .35f);
                if (depth >= 0 && depth < width)
                    pixels[y * w + x] = depth < width * .55f && frame < 2 ? bone : trail;
                else if (frame == 0 && depth > width + 4 && depth < width + 6 && t > .1f && t < .64f)
                    pixels[y * w + x] = trail;
            }
            return OutlinedSprite(pixels, w, h);
        }

        private static Sprite Crescent(int frame, bool great, bool heavy, Color32 trail)
        {
            int w = great ? 152 : 96;
            int h = great ? 124 : 88;
            if (heavy) { w += 20; h += 24; }
            var pixels = new Color32[w * h];
            Color32 bone = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            // Sweep the tips down an ellipse. Taper the ribbon and leave a detached inner streak.
            float top = frame switch { 0 => .97f, 1 => .76f, _ => .12f };
            float bottom = frame == 0 ? -.25f : -.94f;
            for (int y = 1; y < h - 1; y++)
            {
                float v = (y + .5f) * 2 / h - 1;
                if (v <= bottom || v >= top) continue;
                float taper = Mathf.Sin(Mathf.PI * (v - bottom) / (top - bottom));
                float outer = w * (.07f + .75f * Mathf.Sqrt(1 - v * v) - .07f * v);
                float width = taper * (heavy ? 11 : great ? 8 : 5) * (frame == 2 ? .38f : 1f);
                for (int x = 1; x < w - 1; x++)
                {
                    float d = outer - x;
                    if (d >= 0 && d < width)
                        pixels[y * w + x] = d < width * (frame == 2 ? .25f : .62f) ? bone : trail;
                    else if (d > width + 4 && d < width + 4 + 3 * taper && taper > .5f)
                        pixels[y * w + x] = trail;
                }
            }
            return OutlinedSprite(pixels, w, h);
        }

        private static Sprite OutlinedSprite(Color32[] pixels, int w, int h)
        {
            Color32 edge = PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog);
            var filled = (Color32[])pixels.Clone();
            for (int i = w + 1; i < pixels.Length - w - 1; i++)
            {
                if (filled[i].a == 0) continue;
                Outline(i - 1); Outline(i + 1); Outline(i - w); Outline(i + w);
            }
            void Outline(int index)
            {
                if (pixels[index].a == 0) pixels[index] = edge;
            }

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f),
                PixelConstants.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private void OnDestroy()
        {
            _impact?.Dispose();
            foreach (var sprites in _generated.Values)
                foreach (var sprite in sprites)
                {
                    Destroy(sprite.texture);
                    Destroy(sprite);
                }
        }
    }
}
