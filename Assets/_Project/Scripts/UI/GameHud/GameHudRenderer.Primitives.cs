using PixelSoul.UI.Palette;
using UnityEngine;

namespace PixelSoul.UI.GameHud
{
    public sealed partial class GameHudRenderer
    {
        private void DrawOrnateBar(int x, int y, int width, int innerHeight, float value, float trail,
            Texture2D fillMid, Texture2D fillTop, Texture2D fillBot,
            bool goldTrim, bool soulTrim = false, bool exhaustedOutline = false)
        {
            int totalH = innerHeight + 4;
            DrawRect(x, y, width, totalH, _ink);
            Texture2D trim = exhaustedOutline ? _exhausted : soulTrim ? _soul : goldTrim ? _gold : _ironEdge;
            Texture2D trimDark = exhaustedOutline ? _bloodDark : soulTrim ? _soulDark : goldTrim ? _goldDark : _ironMid;
            DrawRect(x + 1, y + 1, width - 2, 1, trim);
            DrawRect(x + 1, y + totalH - 2, width - 2, 1, trimDark);
            DrawRect(x + 1, y + 1, 1, totalH - 2, trim);
            DrawRect(x + width - 2, y + 1, 1, totalH - 2, trimDark);

            int innerX = x + 2, innerY = y + 2, innerW = width - 4;
            DrawRect(innerX, innerY, innerW, innerHeight, _panel);

            int trailW = Mathf.RoundToInt(Mathf.Clamp01(trail) * innerW);
            int fillW = Mathf.RoundToInt(Mathf.Clamp01(value) * innerW);
            if (trailW > fillW)
                DrawRect(innerX + fillW, innerY, trailW - fillW, innerHeight, _trail);

            if (fillW > 0)
            {
                DrawRect(innerX, innerY, fillW, innerHeight, fillMid);
                if (innerHeight >= 5)
                {
                    DrawRect(innerX, innerY, fillW, 1, fillTop);
                    DrawRect(innerX, innerY + innerHeight - 1, fillW, 1, fillBot);
                }
            }
        }

        private void DrawCompactPoiseBar(int x, int y, int width, int innerHeight, float poiseNorm, bool brokenFlash)
        {
            int totalH = innerHeight + 2;
            DrawRect(x, y, width, totalH, _ink);
            DrawRect(x + 1, y + 1, width - 2, innerHeight, _panel);
            if (brokenFlash && Mathf.FloorToInt(Time.unscaledTime * 8f) % 2 == 0)
            {
                DrawRect(x + 1, y + 1, width - 2, innerHeight, _bone);
                return;
            }
            int fillW = Mathf.RoundToInt(Mathf.Clamp01(poiseNorm) * (width - 2));
            if (fillW > 0) DrawRect(x + 1, y + 1, fillW, innerHeight, _gold);
        }

        private void DrawSlotBox(int x, int y, int size)
        {
            if (_assets && _assets.SlotFrame)
            {
                GUI.DrawTexture(new Rect(x, y, size, size), _assets.SlotFrame);
                return;
            }
            DrawFrame(x, y, size, size, goldTrim: true);
        }

        private void DrawSlotIcon(int x, int y, int size, Texture2D icon, float alpha)
        {
            if (!icon) return;
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            int pad = (size - 24) / 2;
            GUI.DrawTexture(new Rect(x + pad, y + pad, 24, 24), icon);
            GUI.color = old;
        }

        private void DrawCrest(int x, int y, bool soulFire)
        {
            Texture2D tex = _assets ? (soulFire ? _assets.SoulFireCrest : _assets.DiamondCrest) : null;
            if (tex)
            {
                GUI.DrawTexture(new Rect(x, y, 11, 11), tex);
                return;
            }
            DrawRect(x + 2, y + 2, 7, 7, _ink);
            DrawRect(x + 3, y + 3, 5, 5, soulFire ? _soul : _gold);
        }

        private void DrawFrame(int x, int y, int w, int h, bool goldTrim, bool soulTrim = false)
        {
            DrawRect(x, y, w, h, _ink);
            DrawRect(x + 1, y + 1, w - 2, h - 2, soulTrim ? _soul : goldTrim ? _gold : _ironEdge);
            DrawRect(x + 2, y + 2, w - 4, h - 4, _panel);
            DrawRect(x + 2, y + 2, 1, 1, _ironLight);
            DrawRect(x + w - 3, y + 2, 1, 1, _ironLight);
            DrawRect(x + 2, y + h - 3, 1, 1, _ironLight);
            DrawRect(x + w - 3, y + h - 3, 1, 1, _ironLight);
        }

        private void DrawRect(int x, int y, int w, int h, Texture2D tex)
        {
            if (w > 0 && h > 0) GUI.DrawTexture(new Rect(x, y, w, h), tex);
        }

        private void ShadowLabel(int x, int y, int w, int h, string text, GUIStyle style, Color color)
        {
            if (!_contentCache.TryGetValue(text, out var content))
                _contentCache[text] = content = new GUIContent(text);
            style.normal.textColor = WaldgeistColors.OutlineAndFog;
            style.Draw(new Rect(x + 1, y + 1, w, h), content, false, false, false, false);
            style.normal.textColor = color;
            style.Draw(new Rect(x, y, w, h), content, false, false, false, false);
        }

        private static GUIStyle Style(int size, TextAnchor align, Color color, FontStyle fontStyle)
        {
            var s = new GUIStyle { fontSize = size, alignment = align, fontStyle = fontStyle };
            s.normal.textColor = color;
            return s;
        }

        private static Texture2D Swatch(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixel(0, 0, color);
            tex.Apply(false, true);
            return tex;
        }

        public void Dispose()
        {
            Object.Destroy(_ink);
            Object.Destroy(_panel);
            Object.Destroy(_ironMid);
            Object.Destroy(_ironEdge);
            Object.Destroy(_ironLight);
            Object.Destroy(_gold);
            Object.Destroy(_goldDark);
            Object.Destroy(_bloodBright);
            Object.Destroy(_bloodMid);
            Object.Destroy(_bloodDark);
            Object.Destroy(_trail);
            Object.Destroy(_soul);
            Object.Destroy(_soulDark);
            Object.Destroy(_exhausted);
            Object.Destroy(_bone);
        }
    }
}
