using System;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    internal sealed partial class DungeonArtImporter
    {
        private void KeepUpperAndBossAssets()
        {
            BuildKeepRampartOpenBay();
            BuildKeepUpperGalleryBay();
            BuildKeepRampartBreach();
            BuildKeepRampartEndCap(true);
            BuildKeepRampartEndCap(false);
            BuildKeepBelfryParapet();
            BuildKeepBelfryEndCap(true);
            BuildKeepBelfryEndCap(false);
            BuildKeepBelfryTower();
            BuildKeepChapelBay();
            BuildKeepChapelRoof();
            BuildKeepBossNaveBay();
            BuildKeepBossGrandWindow();
        }

        // Exposed Rampart battlement bay (Y = +5 .. +10, where NO Belfry sits above).
        private void BuildKeepRampartOpenBay()
        {
            Begin(256, 320);
            // Solid parapet wall up to y = 128 (~2.0u), crowned with authentic Gothic crenellations.
            AshlarWall(0, 0, width, 128, false);
            Box(0, 126, width, 3, 11);
            Box(0, 128, width, 1, 17);
            // Twin narrow Gothic arrow-slit embrasures opening to night sky.
            foreach (int sx in new[] { 84, 172 })
            {
                ClearRect(sx - 4, 48, 9, 54);
                Box(sx - 6, 46, 2, 58, 14);
                Box(sx + 5, 46, 2, 58, 14);
                Box(sx - 7, 46, 1, 58, 17);
                Box(sx - 6, 104, 13, 4, 11);
            }
            // Crenellated merlons
            foreach (int mx in new[] { 34, 104, 174 })
            {
                AshlarWall(mx, 129, 44, 34, false);
                Box(mx, 160, 44, 3, 11);
                Box(mx + 1, 162, 42, 1, 17);
            }
            // Taller weathered structural piers on the 256px grid rising cleanly above merlons
            SplitBayPiers(0, 206, false);
            Box(0, 204, 24, 3, 11);
            Box(width - 24, 204, 24, 3, 11);
            Box(width - 24, 206, 24, 1, 17);
            for (int i = 0; i < 4; i++) Ivy(46 + i * 48, 128, 16 + (Hash2(i, 19) % 28));
            SaveKeep("Keep_RampartOpenBay");
        }

        // Upper Keep Gothic gallery supporting the Belfry above (Y = +5 .. +10, x = 14..22 & 26..46).
        private void BuildKeepUpperGalleryBay()
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, 256, false);
            // Twin tall pointed cloister lancet openings revealing mountain ridges & sky
            foreach (int cx in new[] { 82, 174 })
            {
                DrawPointedArchOpening(cx, 38, 152, 34, 54, true);
                // Delicate stone central mullion + transom bar
                Box(cx - 2, 38, 4, 164, 14);
                Box(cx - 1, 38, 2, 162, 12);
                Box(cx - 34, 108, 68, 4, 14);
                Box(cx - 34, 110, 68, 1, 11);
            }
            // Low gallery sill
            Box(0, 0, width, 20, 14);
            Box(0, 4, width, 14, 13);
            Box(0, 17, width, 2, 11);
            SplitBayPiers(0, 256, false);
            FloorCornice(250, false);
            for (int i = 0; i < 4; i++) Ivy(50 + i * 48, 248, 14 + (Hash2(i, 31) % 24));
            SaveKeep("Keep_UpperGalleryBay");
        }

        // Authentic open-sky broken wall breach spanning 2 bays (512x320 = 8u, world x = 20..28).
        // Intact masonry at left (x=20..22, px 0..128) & right (x=27..28, px 448..512);
        // jagged broken opening directly behind BrokenGantry (x=22..27, px 128..448) reveals real sky!
        private void BuildKeepRampartBreach()
        {
            Begin(512, 320);
            // Left intact wall segment (px 0..136) tapering into jagged broken masonry edge
            for (int y = 0; y < 256; y++)
            {
                int jagged = 128 + (int)(12 * Math.Sin(y * 0.085)) + (Hash2(y >> 3, 7) % 14);
                if (y < 48) jagged += (48 - y) / 3;
                AshlarWall(0, y, jagged, 1, false);
                Dot(jagged, y, 14);
                if (jagged > 2) Dot(jagged - 1, y, 11);
            }
            // Small narrow lancet on intact left segment (cx = 76)
            DrawPointedArchOpening(76, 46, 154, 24, 42, true);
            Box(75, 46, 2, 148, 14);

            // Right jagged broken masonry edge (px 448..512 => world x = 27..28)
            for (int y = 0; y < 256; y++)
            {
                int w = 64 + (int)(10 * Math.Cos(y * 0.078)) + (Hash2(y >> 3, 13) % 12);
                if (y < 48) w += (48 - y) / 3;
                int xStart = width - w;
                AshlarWall(xStart, y, w, 1, false);
                Dot(xStart - 1, y, 14);
                Dot(xStart, y, 17);
            }
            // Exposed broken timber support beams jutting from torn edges into the breach
            Beam(116, 36, 178, 60, 5, 14);
            Beam(118, 38, 176, 62, 2, 7);
            Beam(456, 36, 396, 60, 5, 14);
            Beam(454, 38, 398, 62, 2, 7);

            // Spanning Gothic stone bridge arch at y = 212..256 holding the Belfry deck across the breach
            AshlarWall(0, 212, width, 44, false);
            DrawPointedArchOpening(288, 0, 176, 134, 68, true);

            // Low floor sill on intact left & right segments + jagged rubble teeth along broken floor lip
            Box(0, 0, 132, 20, 14);
            Box(0, 4, 130, 14, 13);
            Box(width - 68, 0, 68, 20, 14);
            Box(width - 66, 4, 66, 14, 13);
            for (int x = 132; x < width - 68; x += 12)
            {
                int rh = 4 + (Hash2(x, 99) % 8);
                Box(x, 0, 10, rh, 14);
                Box(x + 1, 1, 8, Math.Max(1, rh - 2), 13);
                Dot(x + 2, rh - 1, 11);
            }

            SplitBayPiers(0, 256, false);
            FloorCornice(250, false);
            for (int i = 0; i < 8; i++)
                Ivy(132 + i * 42, 242 - Math.Abs(i - 3) * 4, 16 + (Hash2(i, 41) % 28));
            SaveKeep("Keep_RampartBreach");
        }

        // Ruined tapering parapet end-caps for west (x=3..4 on [0..4] tile) and east (x=52..56) Rampart edges.
        private void BuildKeepRampartEndCap(bool left)
        {
            Begin(256, 320);
            int maxDist = left ? 64 : 180;
            for (int x = 0; x < width; x++)
            {
                int distFromKeep = left ? (width - 1 - x) : x;
                if (distFromKeep > maxDist) continue;
                int step = distFromKeep < 36 ? 136
                         : distFromKeep < 64 ? 92
                         : distFromKeep < 120 ? 110
                         : 68 - (distFromKeep - 120) / 2;
                int h = Math.Max(0, step + (Hash2(x >> 4, left ? 3 : 8) % 8));
                if (h <= 0) continue;
                AshlarWall(x, 0, 1, h, false);
                Dot(x, h, 14);
                Dot(x, h - 1, 17);
            }
            if (left)
            {
                for (int y = 0; y < 206; y++)
                {
                    int ry = y % 20;
                    for (int i = 0; i < 24; i++)
                    {
                        int c = ry == 0 || i < 2 ? 14 : i == 2 ? 17 : i < 6 ? 11 : 12;
                        Dot(width - 24 + i, y, c);
                    }
                }
            }
            else
            {
                for (int y = 0; y < 206; y++)
                {
                    int ry = y % 20;
                    for (int x = 0; x < 24; x++)
                    {
                        int c = ry == 0 || x >= 22 ? 14 : x >= 18 ? 13 : 12;
                        Dot(x, y, c);
                    }
                }
            }
            SaveKeep(left ? "Keep_RampartEndLeft" : "Keep_RampartEndRight");
        }

        // Open-air Belfry parapet (Y = +10 .. +16, 256x384) — matches dark Waldgeist masonry below!
        private void BuildKeepBelfryParapet()
        {
            Begin(256, 384);
            // Low gothic stone balustrade (y = 0..76) with pierced quatrefoil/lancet openings
            AshlarWall(0, 0, width, 68, false);
            Box(0, 66, width, 3, 11);
            Box(0, 68, width, 1, 17);
            foreach (int mx in new[] { 38, 108, 178 })
            {
                AshlarWall(mx, 69, 40, 24, false);
                Box(mx, 90, 40, 3, 11);
                Box(mx + 1, 92, 38, 1, 17);
            }
            // Matching weathered corner piers rising cleanly to y = 132 with carved finials
            SplitBayPiers(0, 128, false);
            Box(0, 126, 24, 3, 11);
            Box(width - 24, 126, 24, 3, 11);
            Box(width - 24, 128, 24, 1, 17);
            for (int i = 0; i < 3; i++) Ivy(56 + i * 68, 68, 12 + (Hash2(i, 53) % 18));
            SaveKeep("Keep_BelfryParapet");
        }

        private void BuildKeepBelfryEndCap(bool left)
        {
            Begin(256, 384);
            // Left cap sits at x=12..16 (BelfryWest starts at x=13 => px 64); right cap sits at x=40..44 (BellEnd ends at x=44 => px 256).
            int x0 = left ? 64 : 0;
            int w = left ? 192 : 256;
            AshlarWall(x0, 0, w, 68, false);
            Box(x0, 66, w, 3, 11);
            Box(x0, 68, w, 1, 17);
            // Corner turret pinnacle marking the Belfry edge cleanly
            int px = left ? 88 : 232;
            FullPier(px, 0, 176, false);
            for (int r = 0; r < 42; r++)
            {
                int hw = Math.Max(1, 22 * (42 - r) / 42);
                Box(px - hw, 176 + r, hw * 2 + 1, 1, 12);
                Dot(px - hw, 176 + r, 17);
                Dot(px + hw, 176 + r, 14);
            }
            Box(px, 218, 1, 12, 17);
            if (left)
                for (int y = 0; y < 128; y++)
                for (int i = 0; i < 24; i++)
                    Dot(width - 24 + i, y, (y % 20 == 0 || i < 2) ? 14 : i == 2 ? 17 : i < 6 ? 11 : 12);
            else
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 24; x++)
                    Dot(x, y, (y % 20 == 0 || x >= 22) ? 14 : x >= 18 ? 13 : 12);
            SaveKeep(left ? "Keep_BelfryEndLeft" : "Keep_BelfryEndRight");
        }

        // Grand Gothic Belfry Bell-Gable (512x384, centered at x = 28) in unified dark Waldgeist masonry.
        private void BuildKeepBelfryTower()
        {
            Begin(512, 384);
            // Low continuous parapet connecting both ends seamlessly to Keep_BelfryParapet
            AshlarWall(0, 0, width, 68, false);
            Box(0, 66, width, 3, 11);
            Box(0, 68, width, 1, 17);
            SplitBayPiers(0, 128, false);

            // Central Gothic Bell-Gable masonry frame (x = 128..384, rising to peaked gable at y = 344)
            for (int y = 0; y < 344; y++)
            {
                int halfSpan = y < 220 ? 128 : Math.Max(10, 128 - (y - 220));
                int lx = 256 - halfSpan;
                AshlarWall(lx, y, halfSpan * 2, 1, false);
                Dot(lx, y, 14);
                Dot(lx + 1, y, 17);
                Dot(lx + 2, y, 11);
                Dot(256 + halfSpan - 1, y, 14);
            }
            // Stone cross finial atop bell-gable apex
            Box(254, 344, 4, 28, 14);
            Box(255, 344, 2, 26, 17);
            Box(246, 358, 20, 4, 14);
            Box(247, 360, 18, 2, 17);

            // Open pointed Gothic bell arch cutting cleanly through to starry sky
            DrawPointedArchOpening(256, 68, 198, 84, 96, true);
            FullPier(152, 0, 232, false);
            FullPier(360, 0, 232, false);

            // Heavy weathered oak bell-yoke beam across arch
            Box(166, 224, 180, 16, 14);
            Box(168, 226, 176, 11, 7);
            Box(168, 234, 176, 3, 2);
            Box(246, 212, 20, 32, 14);
            Box(249, 214, 14, 28, 7);
            Box(250, 216, 4, 24, 2);

            // Tarnished antique-bronze & dark-iron Great Bell silhouetted against night sky
            int bellTop = 212;
            for (int dy = 0; dy < 72; dy++)
            {
                int py = bellTop - dy;
                float t = dy / 71f;
                int hw = (int)(20 + 28 * t * t + 6 * Math.Sin(t * Math.PI));
                for (int dx = -hw; dx <= hw; dx++)
                {
                    int c = Math.Abs(dx) >= hw - 2 ? 14
                          : dx < -hw / 2 ? 1
                          : dx == -hw / 2 + 2 ? 0
                          : dx < 6 ? 8
                          : 14;
                    Dot(256 + dx, py, c);
                }
            }
            // Bell sound-bow rim & iron clapper
            Box(206, 136, 100, 8, 14);
            Box(209, 138, 94, 4, 8);
            Box(212, 141, 46, 2, 0);
            Disc(256, 132, 7, 14);
            Disc(255, 133, 4, 1);

            for (int i = 0; i < 6; i++)
                Ivy(176 + i * 32, 224 + (i % 2) * 14, 14 + (Hash2(i, 61) % 24));
            SaveKeep("Keep_BelfryTower");
        }

        // Pre-Boss Chapel Antechamber (Y = 0 .. +5, x = 56..68): solemn twin lancet windows.
        private void BuildKeepChapelBay()
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, 256, false);
            foreach (int cx in new[] { 84, 172 })
            {
                DrawPointedArchOpening(cx, 54, 166, 24, 46, true);
                Box(cx - 1, 54, 2, 158, 14);
                foreach (int ty in new[] { 92, 134, 174 }) Box(cx - 24, ty, 48, 3, 14);
            }
            Box(0, 0, width, 22, 14);
            Box(0, 4, width, 16, 13);
            Box(0, 19, width, 2, 11);
            SplitBayPiers(0, 256, false);
            FloorCornice(250, false);
            SaveKeep("Keep_ChapelBay");
        }

        // Pitched Gothic Chapel exterior roof/clerestory above Pre-Boss Chapel (Y = +5 .. +10, x = 56..68).
        private void BuildKeepChapelRoof()
        {
            Begin(256, 320);
            AshlarWall(0, 0, width, 128, false);
            // Sloped dark slate cathedral roof tiles up to y = 224
            for (int y = 128; y < 224; y++)
            {
                int row = (y - 128) / 8;
                for (int x = 0; x < width; x++)
                {
                    bool tileEdge = ((y - 128) % 8 == 0) || ((x + row * 8) % 16 == 0);
                    int c = tileEdge ? 14 : (y > 216 ? 17 : y > 180 ? 12 : 13);
                    Dot(x, y, c);
                }
            }
            Box(0, 224, width, 4, 14);
            Box(0, 226, width, 2, 11);
            SplitBayPiers(0, 132, false);
            SaveKeep("Keep_ChapelRoof");
        }

        // Ash Hall Boss Arena flanking vaulted cathedral bay (256x448 = 4u x 7u, Y = 0..+7).
        private void BuildKeepBossNaveBay()
        {
            Begin(256, 448);
            AshlarWall(0, 0, width, 448, false);
            // Tall solemn cathedral lancet windows
            foreach (int cx in new[] { 86, 170 })
            {
                DrawPointedArchOpening(cx, 72, 236, 26, 56, true);
                Box(cx - 1, 72, 2, 220, 14);
                for (int ty = 112; ty < 260; ty += 36) Box(cx - 26, ty, 52, 3, 14);
            }
            // High gothic rib vaulting ceiling (y = 330..448)
            Box(0, 384, width, 64, 14);
            for (int x = 0; x < width; x++)
            {
                int d = Math.Abs(x - 128);
                int ribY = 390 - (d * d) / 190;
                Box(x, ribY, 1, 448 - ribY, 13);
                Dot(x, ribY, 14);
                Dot(x, ribY + 1, 11);
                Dot(x, ribY + 2, 12);
            }
            Box(0, 0, width, 24, 14);
            Box(0, 4, width, 18, 13);
            Box(0, 21, width, 2, 11);
            SplitBayPiers(0, 384, false);
            SaveKeep("Keep_BossNaveBay");
        }

        // Ash Hall Boss Arena monumental center bay (512x448 = 8u x 7u, centered at x = 76.0).
        // Frames the ONE full moon directly inside a soaring Gothic pointed rose window behind Cinder Knight!
        private void BuildKeepBossGrandWindow()
        {
            Begin(512, 448);
            AshlarWall(0, 0, width, 448, false);

            // Monumental central pointed Gothic window opening (cx = 256, cy_rose = 234 => world x=76, y=3.65!)
            DrawPointedArchOpening(256, 52, 214, 138, 146, true);

            // Delicate Gothic stone tracery: 4 vertical lancet mullions up to rose ring + circular rose wheel!
            int roseCx = 256, roseCy = 234, roseR = 68;
            foreach (int mx in new[] { 164, 210, 302, 348 })
            {
                for (int y = 52; y < 340; y++)
                {
                    if (!InsidePointedArch(mx, y, 256, 214, 138, 146)) continue;
                    int dx = mx - roseCx, dy = y - roseCy;
                    if (dx * dx + dy * dy < roseR * roseR) continue;
                    Box(mx - 2, y, 5, 1, 14);
                    Dot(mx - 1, y, 17);
                    Dot(mx, y, 12);
                }
            }
            // Horizontal stone transom bar below rose
            for (int x = 118; x <= 394; x++)
            {
                if (!InsidePointedArch(x, 152, 256, 214, 138, 146)) continue;
                Box(x, 149, 1, 6, 14);
                Dot(x, 153, 17);
                Dot(x, 152, 12);
            }

            // Circular Rose Window stone frame (hollow center keeps full moon 100% unobstructed!)
            for (int dy = -roseR - 4; dy <= roseR + 4; dy++)
            for (int dx = -roseR - 4; dx <= roseR + 4; dx++)
            {
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist >= roseR - 5f && dist <= roseR + 3f)
                    Dot(roseCx + dx, roseCy + dy, dist < roseR - 3f || dist > roseR + 1f ? 14 : dx < 0 ? 17 : 12);
                else if (dist >= 44f && dist <= 49f)
                    Dot(roseCx + dx, roseCy + dy, dist < 45.5f || dist > 47.5f ? 14 : 12);
            }
            // 12 delicate radial tracery spokes ONLY in outer ring [48..65] so the moon core shines unobstructed!
            for (int s = 0; s < 12; s++)
            {
                double ang = s * Math.PI / 6.0;
                int x0 = roseCx + (int)(Math.Cos(ang) * 47.0);
                int y0 = roseCy + (int)(Math.Sin(ang) * 47.0);
                int x1 = roseCx + (int)(Math.Cos(ang) * 65.0);
                int y1 = roseCy + (int)(Math.Sin(ang) * 65.0);
                Beam(x0, y0, x1, y1, 3, 14);
                Beam(x0, y0, x1, y1, 1, 17);
            }

            // Soaring vaulted cathedral roof silhouette above window
            for (int x = 0; x < width; x++)
            {
                int d = Math.Abs(x - 256);
                int ribY = 414 - (d * d) / 480;
                Box(x, ribY, 1, 448 - ribY, 13);
                Dot(x, ribY, 14);
                Dot(x, ribY + 1, 11);
            }

            // Cathedral plinth & flanking colossal piers
            Box(0, 0, width, 24, 14);
            Box(0, 4, width, 18, 13);
            Box(0, 21, width, 2, 11);
            SplitBayPiers(0, 400, false);
            HangingBanner(72, 290, 68);
            HangingBanner(440, 290, 68);
            SaveKeep("Keep_BossGrandWindow");
        }
    }
}
