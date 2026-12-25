using System.Collections.Generic;
using PixelSoul.Core;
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

        public void TriggerHitstop(float duration) => _pause = Mathf.Max(_pause, duration);

        public void PlaySlash(string vfxId, int facingSign)
        {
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
                if (!_generated.TryGetValue(key, out var sprites))
                {
                    bool great = key == "vfx.slash.greatsword";
                    var trail = PixelConstants.ParseHex(great ? PixelConstants.HexAntiqueGold : "#879EA3");
                    if (data && data.TintHex != PixelConstants.HexBoneWhiteHighlight &&
                        ColorUtility.TryParseHtmlString(data.TintHex, out var tint)) trail = tint;
                    sprites = new Sprite[3];
                    for (int i = 0; i < sprites.Length; i++) sprites[i] = Crescent(i, great, trail);
                    _generated.Add(key, sprites);
                }
                _frames = sprites;
            }

            var offset = data ? data.LocalOffset : new Vector2(.85f, .8f);
            arc.flipX = facingSign < 0;
            arc.transform.localPosition = new Vector3(arc.flipX ? -offset.x : offset.x, offset.y, 0);
            _elapsed = 0;
            arc.sprite = _frames[0];
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float frozen = Mathf.Min(dt, _pause);
            _pause -= frozen;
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

        private static Sprite Crescent(int frame, bool great, Color32 trail)
        {
            int w = great ? 192 : 128, h = great ? 128 : 96;
            var pixels = new Color32[w * h];
            Color32 bone = PixelConstants.ParseHex(PixelConstants.HexBoneWhiteHighlight);
            Color32 edge = PixelConstants.ParseHex(PixelConstants.HexOutlineAndFog);
            // Sweep the tips down an ellipse. Taper the ribbon and leave a detached inner streak.
            float top = frame == 2 ? .32f : .94f;
            float bottom = frame == 0 ? -.1f : -.94f;
            for (int y = 1; y < h - 1; y++)
            {
                float v = (y + .5f) * 2 / h - 1;
                if (v <= bottom || v >= top) continue;
                float taper = Mathf.Sin(Mathf.PI * (v - bottom) / (top - bottom));
                float outer = w * (.9f * Mathf.Sqrt(1 - v * v) - .07f * v);
                float width = taper * w * (frame == 1 ? .105f : .058f);
                for (int x = 1; x < w - 1; x++)
                {
                    float d = outer - x;
                    if (d >= 0 && d < width)
                        pixels[y * w + x] = d < width * (frame == 2 ? .25f : .62f) ? bone : trail;
                    else if (d > width + 4 && d < width + 4 + 3 * taper && taper > .5f)
                        pixels[y * w + x] = trail;
                }
            }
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
            foreach (var sprites in _generated.Values)
                foreach (var sprite in sprites)
                {
                    Destroy(sprite.texture);
                    Destroy(sprite);
                }
        }
    }
}
