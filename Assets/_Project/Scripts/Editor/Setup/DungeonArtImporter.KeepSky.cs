using System;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    internal sealed partial class DungeonArtImporter
    {
        private static readonly int[,] Bayer4 =
        {
            {  0,  8,  2, 10 },
            { 12,  4, 14,  6 },
            {  3, 11,  1,  9 },
            { 15,  7, 13,  5 }
        };

        private void DotWrap(int x, int y, int c)
        {
            if ((uint)y >= (uint)height) return;
            int wx = ((x % width) + width) % width;
            pixels[y * width + wx] = palette[c];
        }

        private void BoxWrap(int x, int y, int w, int h, int c)
        {
            int y0 = Mathf.Max(0, y);
            int y1 = Mathf.Min(height, y + h);
            for (int j = y0; j < y1; j++)
            for (int i = 0; i < w; i++)
            {
                int wx = (((x + i) % width) + width) % width;
                pixels[j * width + wx] = palette[c];
            }
        }

        private void DitherGradient(int y0, int y1, int bottomColor, int topColor)
        {
            int span = Math.Max(1, y1 - y0);
            for (int y = Math.Max(0, y0); y < Math.Min(height, y1); y++)
            {
                float t = (y - y0) / (float)span;
                int threshold = Mathf.Clamp((int)(t * 16f), 0, 16);
                int by = y & 3;
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = palette[Bayer4[by, x & 3] < threshold ? topColor : bottomColor];
            }
        }

        private void KeepSkyAssets()
        {
            BuildKeepSkyBase();
            BuildKeepMoon();
            BuildKeepFarMountains();
            BuildKeepNearForest();
        }

        // Single continuous sky spanning Y = -3 .. +19 (22u = 1408px), 512px (8u) periodic horizontally.
        private void BuildKeepSkyBase()
        {
            Begin(512, 1408);
            // Smooth Bayer-dithered cold gothic night gradient from misty horizon up to deep zenith.
            Box(0, 0, width, 160, 13);
            DitherGradient(160, 320, 13, 12);
            DitherGradient(320, 480, 12, 15);
            DitherGradient(480, 620, 15, 12);
            DitherGradient(620, 860, 12, 13);
            DitherGradient(860, 1140, 13, 14);
            Box(0, 1140, width, height - 1140, 14);

            // Periodic wispy high-altitude night clouds (only above Y = +3 => y_px >= 384).
            double twoPi = Math.PI * 2.0;
            for (int x = 0; x < width; x++)
            {
                double t = twoPi * x / width;
                int c1Top = 580 + (int)(20 * Math.Sin(t + 0.3) + 10 * Math.Cos(2 * t - 0.7) + 6 * Math.Sin(4 * t));
                int c1Bot = 532 + (int)(12 * Math.Sin(t - 0.5) + 7 * Math.Cos(3 * t + 0.4));
                if (c1Top > c1Bot)
                {
                    for (int y = c1Bot; y < c1Top; y++)
                    {
                        float f = (y - c1Bot) / (float)(c1Top - c1Bot);
                        if (f > 0.75f || (f > 0.45f && ((x + y) & 1) == 0))
                            Dot(x, y, 16);
                        else if (f > 0.2f)
                            Dot(x, y, 15);
                    }
                }

                // Soft moody high-altitude cirrus veil in Belfry sky (world Y = +12.5..+14.2, deep slate blues)
                int c2Top = 1090 + (int)(16 * Math.Sin(t - 1.1) + 9 * Math.Cos(2 * t + 0.8) + 4 * Math.Sin(5 * t));
                int c2Bot = 1010 + (int)(12 * Math.Sin(t + 0.4) + 6 * Math.Cos(3 * t));
                if (c2Top > c2Bot)
                {
                    for (int y = c2Bot; y < c2Top; y++)
                    {
                        float f = (y - c2Bot) / (float)(c2Top - c2Bot);
                        if (f > 0.55f && Bayer4[y & 3, x & 3] < 7) Dot(x, y, 15);
                        else if (f > 0.2f && Bayer4[y & 3, x & 3] < 6) Dot(x, y, 12);
                    }
                }
            }

            // Crisp stars strictly in open upper sky (Y > +4 => y_px > 450).
            var starRng = new System.Random(4091);
            for (int i = 0; i < 240; i++)
            {
                int sx = starRng.Next(width);
                int sy = 500 + starRng.Next(height - 520);
                int col = sy > 950 && starRng.Next(5) == 0 ? 20
                        : starRng.Next(3) == 0 ? 19 : 17;
                DotWrap(sx, sy, col);
                if (col == 20 && starRng.Next(3) == 0)
                {
                    DotWrap(sx - 1, sy, 18);
                    DotWrap(sx + 1, sy, 18);
                    DotWrap(sx, sy - 1, 18);
                    DotWrap(sx, sy + 1, 18);
                }
            }
            SaveKeep("Keep_SkyBase");
        }

        // Single iconic gothic full moon with dithered cold moonlight halo.
        private void BuildKeepMoon()
        {
            Begin(160, 160);
            int cx = 80, cy = 80;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int dx = x - cx, dy = y - cy;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist > 76f) continue;

                int b = Bayer4[y & 3, x & 3];
                if (dist <= 30f)
                {
                    Dot(x, y, 20);
                }
                else if (dist <= 34f)
                {
                    Dot(x, y, dist <= 32f ? 21 : 19);
                }
                else if (dist <= 50f)
                {
                    float t = 1f - (dist - 34f) / 16f;
                    if (b < (int)(t * 14f)) Dot(x, y, 18);
                    else if (b < (int)(t * 16f) + 3) Dot(x, y, 17);
                }
                else
                {
                    float t = 1f - (dist - 50f) / 26f;
                    if (b < (int)(t * 9f)) Dot(x, y, 16);
                }
            }

            // Subtle dark maria / craters inside the moon disc.
            var craterRng = new System.Random(9012);
            int[] craters = { -11, 7, 7,  6, -8, 9,  -4, -13, 5,  13, 9, 6,  -15, -5, 5 };
            for (int i = 0; i < craters.Length; i += 3)
            {
                int mx = cx + craters[i], my = cy + craters[i + 1], mr = craters[i + 2];
                for (int dy = -mr; dy <= mr; dy++)
                for (int dx = -mr; dx <= mr; dx++)
                {
                    if (dx * dx + dy * dy > mr * mr) continue;
                    int px = mx + dx, py = my + dy;
                    if ((px - cx) * (px - cx) + (py - cy) * (py - cy) > 29 * 29) continue;
                    if (craterRng.Next(3) != 0) Dot(px, py, 21);
                }
            }
            SaveKeep("Keep_Moon");
        }

        // Distant mountain ridges + far castle spires, strictly periodic over 1024px (16u).
        // Placed at world Y = -1 .. +7 so Belfry (+10) rises cleanly above the mountain peaks.
        private void BuildKeepFarMountains()
        {
            Begin(1024, 512);
            double twoPi = Math.PI * 2.0;

            // Back misty mountain range (peaks around y_px = 230..310 => world Y = +2.6..+3.8, keeping Boss moon clear!).
            for (int x = 0; x < width; x++)
            {
                double t = twoPi * x / width;
                int hFar = 256
                    + (int)(40 * Math.Sin(t + 0.8)
                    + 24 * Math.Cos(2 * t - 0.5)
                    + 14 * Math.Sin(3 * t + 1.5)
                    + 8 * Math.Cos(5 * t - 0.3)
                    + 4 * Math.Sin(9 * t + 0.7));
                Box(x, 0, 1, hFar, 15);
                if (hFar > 4)
                {
                    Dot(x, hFar - 1, 17);
                    Dot(x, hFar - 2, 16);
                    if ((x & 1) == 0) Dot(x, hFar - 3, 16);
                }
            }

            // Distant cathedral/fortress silhouettes perched on flanks (strictly clear of Boss Rose Window at x=76).
            DrawDistantSpireCluster(160, 224, 0.88f);
            DrawDistantSpireCluster(890, 210, 0.78f);

            // Mid darker ridge (peaks around y_px = 170..235 => world Y = +1.6..+2.7).
            for (int x = 0; x < width; x++)
            {
                double t = twoPi * x / width;
                int hMid = 192
                    + (int)(28 * Math.Sin(t - 1.2)
                    + 18 * Math.Cos(2 * t + 0.6)
                    + 11 * Math.Sin(4 * t - 0.8)
                    + 5 * Math.Cos(7 * t + 1.1));
                Box(x, 0, 1, hMid, 12);
                Dot(x, hMid - 1, 16);
                if ((x & 1) == 0) Dot(x, hMid - 2, 15);
            }

            // Soft horizon mist dither near base.
            for (int y = 0; y < 72; y++)
            {
                int thresh = (72 - y) * 10 / 72;
                int by = y & 3;
                for (int x = 0; x < width; x++)
                    if (Bayer4[by, x & 3] < thresh) Dot(x, y, 13);
            }
            SaveKeep("Keep_FarMountains");
        }

        // Grounded ruined Gothic citadel silhouette nestled in the mountain saddle (no needle-like spikes).
        private void DrawDistantSpireCluster(int centerX, int baseY, float scale)
        {
            int[] offsets = { -34, -14, 4, 24, 40 };
            int[] heights = { 34, 52, 68, 46, 30 };
            int[] widths  = { 18, 22, 26, 20, 16 };
            // Wide stepped fortress curtain wall linking the towers
            int wallW = (int)(92 * scale);
            int wallH = (int)(26 * scale);
            BoxWrap(centerX - wallW / 2, 0, wallW, baseY + wallH, 12);
            for (int i = 0; i < offsets.Length; i++)
            {
                int cx = centerX + (int)(offsets[i] * scale);
                int h = (int)(heights[i] * scale);
                int w = Math.Max(10, (int)(widths[i] * scale));
                int half = w / 2;
                BoxWrap(cx - half, 0, w, baseY + h, 12);
                BoxWrap(cx - half, 0, 2, baseY + h, 16); // subtle moonlit edge
                if (i == 1 || i == 2)
                {
                    int roofH = half + 8;
                    for (int r = 0; r < roofH; r++)
                    {
                        int rw = Math.Max(1, half * (roofH - r) / roofH);
                        BoxWrap(cx - rw, baseY + h + r, rw * 2 + 1, 1, 12);
                        DotWrap(cx - rw, baseY + h + r, 16);
                    }
                }
                else
                {
                    // Flat ruined battlements on flanking keep towers
                    for (int m = -half; m < half; m += 6)
                        BoxWrap(cx + m, baseY + h, 3, 4, 12);
                }
                if (i == 2)
                {
                    DotWrap(cx - 2, baseY + h - 14, 0);
                    DotWrap(cx + 3, baseY + h - 22, 1);
                }
            }
        }

        // Near valley pine forest silhouette, strictly periodic over 1024px (16u).
        // Placed at world Y = -2 .. +4 so it sits naturally outside Courtyard arches & below Ramparts.
        private void BuildKeepNearForest()
        {
            Begin(1024, 384);
            double twoPi = Math.PI * 2.0;

            // Back slate pine line (y_px = 140..270 => world Y = +0.2..+2.2).
            for (int x = 0; x < width; x++)
            {
                double t = twoPi * x / width;
                int ridge = 185 + (int)(22 * Math.Sin(t + 0.9) + 14 * Math.Cos(2 * t - 0.4) + 8 * Math.Sin(5 * t));
                Box(x, 0, 1, ridge, 13);
            }
            var treeRng = new System.Random(7731);
            for (int x = 0; x < width; x += 9 + treeRng.Next(8))
            {
                double t = twoPi * x / width;
                int ridge = 185 + (int)(22 * Math.Sin(t + 0.9) + 14 * Math.Cos(2 * t - 0.4) + 8 * Math.Sin(5 * t));
                int th = 44 + treeRng.Next(46);
                DrawWrapPine(x, ridge - 12, th, 13, 12);
            }

            // Foreground deep shadow pine line (y_px = 100..210 => world Y = -0.4..+1.3).
            for (int x = 0; x < width; x++)
            {
                double t = twoPi * x / width;
                int ridge = 132 + (int)(16 * Math.Sin(t - 0.7) + 10 * Math.Cos(3 * t + 0.5));
                Box(x, 0, 1, ridge, 14);
            }
            for (int x = 4; x < width; x += 11 + treeRng.Next(9))
            {
                double t = twoPi * x / width;
                int ridge = 132 + (int)(16 * Math.Sin(t - 0.7) + 10 * Math.Cos(3 * t + 0.5));
                int th = 38 + treeRng.Next(44);
                DrawWrapPine(x, ridge - 14, th, 14, 13);
            }

            // Valley ground mist wisps near y_px = 120..185
            for (int i = 0; i < 90; i++)
            {
                int mx = treeRng.Next(width);
                int my = 110 + treeRng.Next(85);
                int mw = 24 + treeRng.Next(56);
                for (int dx = 0; dx < mw; dx++)
                    if (((mx + dx + my) & 1) == 0) DotWrap(mx + dx, my, 12);
            }
            SaveKeep("Keep_NearForest");
        }

        private void DrawWrapPine(int cx, int baseY, int h, int bodyColor, int rimColor)
        {
            for (int i = 0; i < h; i++)
            {
                int tier = (i % 7);
                int w = Math.Max(0, (h - i) / 5 + (tier < 2 ? 2 : 0) - tier / 4);
                BoxWrap(cx - w, baseY + i, w * 2 + 1, 1, bodyColor);
                if (w >= 2 && i > h / 3)
                    DotWrap(cx - w, baseY + i, rimColor);
            }
        }
    }
}
