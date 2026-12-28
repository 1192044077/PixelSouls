using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PixelSoul.Editor.Setup
{
    internal sealed partial class DungeonArtImporter
    {
        internal void KeepBackdrop()
        {
            Directory.CreateDirectory(Art);
            KeepSkyAssets();
            BuildKeepFoundation();
            BuildKeepPrisonBay(false);
            BuildKeepPrisonBay(true);
            BuildKeepApproachParapet();
            BuildKeepApproachGateEdge();
            BuildKeepCourtyardBay(true);
            BuildKeepCourtyardBay(false);
            KeepUpperAndBossAssets();
            BuildTorchStandard();
            for (int i = 0; i < 4; i++) { Stone(i); Save("Stone" + i, true); }
            AssetDatabase.SaveAssets();
        }

        private void SaveKeep(string name)
        {
            string path = Art + name + ".png";
            var t = new Texture2D(width, height, TextureFormat.RGBA32, false);
            t.SetPixels32(pixels);
            t.Apply();
            byte[] bytes = t.EncodeToPNG();
            Object.DestroyImmediate(t);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))
            {
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 64;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.isReadable = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.BottomLeft;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }

        private void ClearRect(int x, int y, int w, int h)
        {
            int y0 = Mathf.Max(0, y), y1 = Mathf.Min(height, y + h);
            int x0 = Mathf.Max(0, x), x1 = Mathf.Min(width, x + w);
            var clear = new Color32(0, 0, 0, 0);
            for (int j = y0; j < y1; j++)
            for (int i = x0; i < x1; i++)
                pixels[j * width + i] = clear;
        }

        private void ClearDot(int x, int y)
        {
            if ((uint)x < (uint)width && (uint)y < (uint)height)
                pixels[y * width + x] = new Color32(0, 0, 0, 0);
        }

        private static int Hash2(int a, int b)
        {
            int h = a * 374761393 + b * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7FFFFFFF;
        }

        // Seamless 32x16 running-bond ashlar masonry wrapping cleanly over any multiple of 32px.
        private void AshlarWall(int x0, int y0, int w, int h, bool deepDark = false)
        {
            int x1 = Math.Min(width, x0 + w);
            int y1 = Math.Min(height, y0 + h);
            for (int y = Math.Max(0, y0); y < y1; y++)
            {
                int row = y >> 4;
                int ry = y & 15;
                int xOff = (row & 1) * 16;
                for (int x = Math.Max(0, x0); x < x1; x++)
                {
                    int bx = (x + xOff) >> 5;
                    int rx = (x + xOff) & 31;
                    if (ry == 0 || rx == 0)
                    {
                        pixels[y * width + x] = palette[14];
                        continue;
                    }
                    int hsh = Hash2(bx & 7, row);
                    int baseC = deepDark
                        ? (hsh % 5 == 0 ? 12 : 13)
                        : (hsh % 4 == 0 ? 12 : hsh % 7 == 0 ? 29 : 13);
                    int c = baseC;
                    if (ry == 15) c = deepDark ? 12 : (hsh % 3 == 0 ? 11 : 12);
                    else if (rx == 1) c = deepDark ? 12 : 12;
                    else if (rx >= 30 || ry == 1) c = 14;
                    else if (Hash2(x, y) % 29 == 0) c = 14;
                    pixels[y * width + x] = palette[c];
                }
            }
        }

        // Seamless half-piers at left [0..23] and right [width-24..width-1] fuse across bays into one 48px pier.
        private void SplitBayPiers(int y0, int y1, bool deepDark = false)
        {
            int bodyC = deepDark ? 13 : 12;
            int hiC = deepDark ? 12 : 11;
            int rimC = deepDark ? 11 : 17;
            for (int y = Math.Max(0, y0); y < Math.Min(height, y1); y++)
            {
                int ry = y % 20;
                bool seam = ry == 0;
                // Left half-pier (right half of shared pier): x = 0..23
                for (int x = 0; x < 24; x++)
                {
                    int c = seam || x >= 22 ? 14 : x >= 18 ? 13 : ry == 19 ? hiC : bodyC;
                    if (!seam && x == 17 && ry > 1) c = 13;
                    Dot(x, y, c);
                }
                // Right half-pier (left half of shared pier): x = width-24..width-1
                int rx0 = width - 24;
                for (int i = 0; i < 24; i++)
                {
                    int x = rx0 + i;
                    int c = seam || i < 2 ? 14 : i == 2 ? rimC : i < 6 ? hiC : ry == 19 ? hiC : bodyC;
                    Dot(x, y, c);
                }
            }
            // Pier base plinth & capital mouldings at y0 and y1-14
            foreach (int my in new[] { y0, y1 - 14 })
            {
                if (my < 0 || my + 12 >= height) continue;
                Box(0, my, 27, 12, 14);
                Box(0, my + 2, 24, 8, bodyC);
                Box(0, my + 9, 25, 2, hiC);
                Box(width - 27, my, 27, 12, 14);
                Box(width - 24, my + 2, 24, 8, bodyC);
                Box(width - 25, my + 9, 25, 2, hiC);
                Box(width - 25, my + 10, 8, 1, rimC);
            }
        }

        // Full 48px centered interior pier at cx.
        private void FullPier(int cx, int y0, int y1, bool deepDark = false)
        {
            int bodyC = deepDark ? 13 : 12;
            int hiC = deepDark ? 12 : 11;
            int rimC = deepDark ? 11 : 17;
            for (int y = Math.Max(0, y0); y < Math.Min(height, y1); y++)
            {
                int ry = y % 20;
                bool seam = ry == 0;
                for (int dx = -24; dx < 24; dx++)
                {
                    int c = seam || dx <= -23 || dx >= 22 ? 14
                        : dx == -22 ? rimC
                        : dx < -17 ? hiC
                        : dx >= 17 ? 13
                        : ry == 19 ? hiC : bodyC;
                    Dot(cx + dx, y, c);
                }
            }
        }

        // Continuous moulded floor entablature & slab backing at y = 250..319 (behind Deck tilemap y = baseY-1..baseY).
        private void FloorCornice(int yBase = 250, bool deepDark = false)
        {
            AshlarWall(0, yBase + 16, width, height - (yBase + 16), true);
            Box(0, yBase, width, 18, 14);
            Box(0, yBase + 4, width, 11, deepDark ? 13 : 12);
            Box(0, yBase + 13, width, 2, deepDark ? 12 : 11);
            Box(0, yBase + 15, width, 1, deepDark ? 11 : 17);
            // Repeating dentil corbels every 16px (wraps cleanly across 256px)
            for (int x = 0; x < width; x += 16)
            {
                Box(x + 2, yBase - 6, 10, 7, 14);
                Box(x + 3, yBase - 4, 8, 5, deepDark ? 13 : 12);
                Box(x + 3, yBase, 7, 1, deepDark ? 12 : 11);
            }
        }

        // Gothic pointed arch distance helper: returns true if (x, y) lies inside arch opening.
        private static bool InsidePointedArch(int x, int y, int cx, int springY, int halfW, int archH)
        {
            int dx = Math.Abs(x - cx);
            if (dx > halfW || y < 0) return false;
            if (y <= springY) return true;
            // Pointed arch via two circular arcs centered horizontally offset inward
            float dy = y - springY;
            if (dy > archH) return false;
            float r = (halfW * halfW + archH * archH) / (2f * halfW);
            float centerOffset = r - halfW;
            float distSq = (dx + centerOffset) * (dx + centerOffset) + dy * dy;
            return distSq <= r * r;
        }

        private void DrawPointedArchOpening(int cx, int baseY, int springY, int halfW, int archH, bool cutTransparent, int fillColor = 14)
        {
            int outerW = halfW + 16;
            int outerH = archH + 18;
            for (int y = baseY; y <= springY + outerH + 2; y++)
            for (int x = cx - outerW - 2; x <= cx + outerW + 2; x++)
            {
                bool inner = InsidePointedArch(x, y, cx, springY, halfW, archH);
                if (inner)
                {
                    if (cutTransparent) ClearDot(x, y);
                    else Dot(x, y, fillColor);
                    continue;
                }
                bool inFrame = InsidePointedArch(x, y, cx, springY, outerW, outerH);
                if (!inFrame) continue;

                bool innerRim = InsidePointedArch(x, y, cx, springY, halfW + 2, archH + 2);
                bool outerRim = !InsidePointedArch(x, y, cx, springY, outerW - 2, outerH - 2);
                int dx = x - cx;
                int dy = y - springY;
                bool joint = y > springY && ((int)(Math.Atan2(dy, Math.Abs(dx)) * 12.0 / Math.PI) != (int)(Math.Atan2(dy + 1, Math.Abs(dx)) * 12.0 / Math.PI));
                int c = outerRim || joint ? 14
                      : innerRim ? (dx < 0 ? 17 : 11)
                      : dx < 0 ? 11 : 12;
                Dot(x, y, c);
            }
        }

        private void HangingBanner(int cx, int topY, int length)
        {
            Box(cx - 20, topY, 40, 4, 14);
            Box(cx - 19, topY + 2, 38, 1, 0);
            for (int dx = -15; dx <= 15; dx++)
            {
                int swallow = Math.Abs(dx) < 6 ? (6 - Math.Abs(dx)) * 2 : 0;
                int h = length - swallow - (Hash2(cx + dx, topY) % 4);
                int c = Math.Abs(dx) >= 14 ? 14
                      : Math.Abs(dx) == 13 ? 1
                      : Math.Abs(dx) == 12 ? 0
                      : dx < -4 ? 4 : dx > 6 ? 5 : 4;
                Box(cx + dx, topY - h, 1, h, c);
            }
            // Antique gold diamond crest motif
            for (int dy = -12; dy <= 12; dy++)
            {
                int hw = 10 - Math.Abs(dy) * 10 / 12;
                if (hw <= 0) continue;
                int py = topY - 26 + dy;
                Dot(cx - hw, py, 0);
                Dot(cx + hw, py, 1);
            }
            Box(cx, topY - 36, 1, 20, 0);
        }

        // Solid dark bedrock/foundation ashlar used below Y = -5 and outside underground Prison bounds.
        private void BuildKeepFoundation()
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, height, true);
            SplitBayPiers(0, 320, true);
            for (int y = 0; y < 320; y += 64)
            {
                Box(0, y, width, 3, 14);
                Box(0, y + 3, width, 1, 12);
            }
            SaveKeep("Keep_Foundation");
        }

        // Underground Prison & Armory vaulted cell bay (Y = -5 .. 0): 100% enclosed, ZERO blue sky!
        private void BuildKeepPrisonBay(bool alt)
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, 256, true);
            DrawPointedArchOpening(128, 12, 134, 78, 86, false, 14);

            // Dim recessed back cell wall stonework inside the arch (strictly underground dark slate).
            for (int y = 16; y < 216; y++)
            for (int x = 52; x <= 204; x++)
            {
                if (!InsidePointedArch(x, y, 128, 134, 76, 84)) continue;
                int row = y >> 4;
                int ry = y & 15;
                int rx = (x + (row & 1) * 14) & 31;
                if (y < 140 && ry > 1 && rx > 1 && Hash2(x >> 5, row) % 3 == 0)
                    Dot(x, y, 13);
            }

            // Heavy wrought-iron vertical cell bars + horizontal crossbars.
            for (int x = 60; x <= 196; x += 17)
            {
                for (int y = 14; y <= 218; y++)
                {
                    if (!InsidePointedArch(x, y, 128, 134, 77, 85)) continue;
                    Dot(x - 1, y, 14);
                    Dot(x, y, 12);
                    Dot(x + 1, y, 11);
                    Dot(x + 2, y, 14);
                }
            }
            foreach (int barY in new[] { 62, 124 })
            {
                Box(50, barY, 156, 5, 14);
                Box(51, barY + 2, 154, 2, 12);
                Box(51, barY + 3, 154, 1, 11);
            }

            // Optional hanging prison chains/shackles inside alt bay.
            if (alt)
            {
                for (int k = 0; k < 2; k++)
                {
                    int cx = k == 0 ? 86 : 168;
                    int len = k == 0 ? 64 : 46;
                    for (int dy = 0; dy < len; dy += 5)
                    {
                        Box(cx - 2, 196 - dy, 4, 4, 14);
                        Dot(cx - 1, 197 - dy, 11);
                        Dot(cx, 198 - dy, 12);
                    }
                }
            }

            // Low dungeon stone sill at floor level
            Box(0, 0, width, 14, 14);
            Box(0, 4, width, 9, 13);
            Box(0, 12, width, 2, 12);
            SplitBayPiers(0, 256, true);
            FloorCornice(250, true);
            for (int i = 0; i < 6; i++)
                Ivy(40 + i * 36 + (alt ? 11 : 0), 248, 14 + (Hash2(i, alt ? 3 : 1) % 30));
            SaveKeep(alt ? "Keep_PrisonBayAlt" : "Keep_PrisonBay");
        }

        // West Approach outer ruin parapet (Y = 0 .. +5, x = -14 .. 6): open sky above low ruined wall.
        private void BuildKeepApproachParapet()
        {
            Begin(256, 320);
            // Low ruined curtain wall (y = 0..84) + crenellated merlons (y = 84..116)
            AshlarWall(0, 0, width, 86, false);
            Box(0, 84, width, 3, 11);
            Box(0, 86, width, 1, 17);
            int[] merlons = { 26, 86, 146, 198 };
            foreach (int mx in merlons)
            {
                int mw = 36;
                int mh = 26 + (Hash2(mx, 9) % 8);
                AshlarWall(mx, 86, mw, mh, false);
                Box(mx, 86 + mh - 3, mw, 3, 11);
                Box(mx + 1, 86 + mh - 1, mw - 2, 1, 17);
            }
            // Broken weathered pier stumps on the 256px grid
            SplitBayPiers(0, 152, false);
            for (int i = 0; i < 4; i++) Ivy(38 + i * 54, 86, 18 + (i * 7 % 22));
            SaveKeep("Keep_ApproachParapet");
        }

        // Transition bay at x = 0..4 right before Courtyard (x = 4): adds stepped stone corbel bracket
        // supporting the cantilevered Rampart deck overhang at x = 3..4, Y = 4..5.
        private void BuildKeepApproachGateEdge()
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, 86, false);
            Box(0, 84, width, 3, 11);
            Box(0, 86, width, 1, 17);
            foreach (int mx in new[] { 26, 86, 146 })
            {
                int mh = 26 + (Hash2(mx, 9) % 8);
                AshlarWall(mx, 86, 36, mh, false);
                Box(mx, 86 + mh - 3, 36, 3, 11);
                Box(mx + 1, 86 + mh - 1, 34, 1, 17);
            }
            // Right-side stepped cantilevered corbel arch supporting Rampart (px 192..256, y = 180..320)
            for (int step = 0; step < 5; step++)
            {
                int sx = 236 - step * 11;
                int sy = 192 + step * 14;
                AshlarWall(sx, sy, width - sx, 16, false);
                Box(sx, sy, width - sx, 2, 14);
                Box(sx, sy + 2, 2, 14, 17);
            }
            AshlarWall(192, 256, 64, 64, true);
            Box(192, 252, 64, 6, 14);
            Box(193, 254, 63, 2, 11);
            SplitBayPiers(0, 152, false);
            // Full right half-pier rises all the way up to support the Keep corner at x = 4
            for (int y = 152; y < 256; y++)
            {
                int ry = y % 20;
                for (int i = 0; i < 24; i++)
                    Dot(width - 24 + i, y, (ry == 0 || i < 2) ? 14 : i == 2 ? 17 : i < 6 ? 11 : 12);
            }
            for (int i = 0; i < 3; i++) Ivy(38 + i * 54, 86, 18 + (i * 7 % 22));
            SaveKeep("Keep_ApproachGateEdge");
        }

        // Keep Courtyard open Gothic cloister arcade (Y = 0 .. +5, x = 6 .. 56).
        private void BuildKeepCourtyardBay(bool withBanner)
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, 256, false);
            DrawPointedArchOpening(128, 16, 142, 86, 94, true);

            // Low parapet stone curb across bottom of arch opening
            Box(0, 0, width, 18, 14);
            Box(0, 3, width, 13, 13);
            Box(0, 15, width, 2, 11);
            Box(0, 17, width, 1, 17);

            // Delicate sagging wrought-iron chain across upper arch opening
            for (int j = 0; j < 34; j++)
            {
                int cx = 44 + j * 5;
                int cy = 192 - (int)(26 * Math.Sin(j * Math.PI / 33.0));
                Box(cx, cy, 4, 3, 14);
                Dot(cx + 1, cy + 1, 11);
                if ((j & 1) == 0) Dot(cx + 1, cy + 2, 17);
            }

            SplitBayPiers(0, 256, false);
            FloorCornice(250, false);

            if (withBanner)
            {
                // Half-banners on the left/right edges fuse cleanly on the shared pier!
                // Hang banner centered slightly inside arch pier or directly on left pier edge:
                HangingBanner(128, 246, 52);
            }
            else
            {
                // Hanging wrought-iron censer chain at arch apex
                for (int dy = 0; dy < 42; dy += 4)
                {
                    Box(126, 232 - dy, 4, 4, 14);
                    Dot(127, 233 - dy, 11);
                }
                Box(122, 182, 12, 10, 14);
                Box(124, 184, 8, 6, 12);
                Box(125, 186, 6, 2, 1);
            }

            for (int i = 0; i < 6; i++)
            {
                int ix = 48 + i * 32;
                int iy = 236 - Math.Abs(ix - 128) / 4;
                Ivy(ix, iy, 12 + (Hash2(ix, withBanner ? 5 : 2) % 26));
            }
            SaveKeep(withBanner ? "Keep_CourtyardBayA" : "Keep_CourtyardBayB");
        }

        private void BuildTorchStandard()
        {
            Begin(16, 120);
            Box(4, 0, 8, 120, 14);
            Box(6, 1, 4, 118, 11);
            Box(6, 1, 1, 118, 31);
            foreach (int y in new[] { 1, 9, 82, 103 })
            {
                Box(0, y, 16, 7, 14);
                Box(2, y + 2, 12, 4, 11);
                Box(2, y + 5, 10, 1, 28);
            }
            SaveKeep("TorchStandard");
        }
    }
}
