using PixelSoul.Gameplay.World;
using PixelSoul.Presentation.Environment;
using UnityEngine;

namespace PixelSoul.Editor.Setup
{
    public static partial class DemoRuinKeepSceneBuilder
    {
        private static void BuildKeepBackdrop(Transform arena)
        {
            var backdrop = Child(arena, "KeepBackdrop", 0, 0).transform;
            var bossRef = new Vector2(KeepLayout.BossCenter, 1.75f);

            // 1. Single continuous night sky (Y = -3 .. +19, 8u periodic tiles) with gentle micro-parallax
            var skyLayer = CreateParallaxRoot(backdrop, "Parallax_Sky", bossRef, 0.85f, 0.0f);
            var skySprite = Art("Keep_SkyBase");
            for (int x = -24; x < 104; x += 8)
                PlaceSprite(skyLayer, skySprite, x * 64, -3 * 64, -60, false);

            // 2. Single iconic full moon — dead-center behind Boss Hall Grand Rose Window at (76, 3.65)
            //    and follows softly overhead when exploring Entry / Courtyard / Belfry.
            var moonLayer = CreateParallaxRoot(backdrop, "Parallax_Moon", bossRef, 0.94f, 0.78f);
            PlaceSprite(moonLayer, Art("Keep_Moon"), Mathf.RoundToInt((KeepLayout.BossCenter - 1.25f) * 64f),
                Mathf.RoundToInt((3.65f - 1.25f) * 64f), -58, false);

            // 3. Distant mountain ridges & far cathedral spires (Y = -1 .. +7, 16u periodic)
            //    Low vertical follow (0.10) ensures climbing to Belfry (+10) rises cleanly above the peaks!
            var mountainLayer = CreateParallaxRoot(backdrop, "Parallax_FarMountains", bossRef, 0.65f, 0.10f);
            var mountainSprite = Art("Keep_FarMountains");
            for (int x = -32; x < 112; x += 16)
                PlaceSprite(mountainLayer, mountainSprite, x * 64, -1 * 64, -55, false);

            // 4. Near valley pine forest (Y = -2 .. +4, 16u periodic, world-grounded Y)
            //    Visible through Entry & Courtyard arches, naturally below Ramparts & Belfry.
            var forestLayer = CreateParallaxRoot(backdrop, "Parallax_NearForest", bossRef, 0.35f, 0.0f);
            var forestSprite = Art("Keep_NearForest");
            for (int x = -32; x < 112; x += 16)
                PlaceSprite(forestLayer, forestSprite, x * 64, -2 * 64, -52, false);

            // 5. World-locked 4-tier Gothic Keep Architecture on exact 4u (256px) structural column grid
            var arch = Child(backdrop, "KeepArchitecture", 0, 0).transform;
            var foundation = Art("Keep_Foundation");
            var prisonA = Art("Keep_PrisonBay");
            var prisonB = Art("Keep_PrisonBayAlt");
            var approach = Art("Keep_ApproachParapet");
            var courtA = Art("Keep_CourtyardBayA");
            var courtB = Art("Keep_CourtyardBayB");
            var rampOpen = Art("Keep_RampartOpenBay");
            var upperGal = Art("Keep_UpperGalleryBay");
            var chapel = Art("Keep_ChapelBay");
            var chapelRoof = Art("Keep_ChapelRoof");
            var belfryParapet = Art("Keep_BelfryParapet");
            var bossNave = Art("Keep_BossNaveBay");

            // Tier -2 (Y = -10 .. -5): Solid continuous dark foundation ashlar across full keep
            for (int x = -16; x < 88; x += 4)
                PlaceSprite(arch, foundation, x * 64, -10 * 64, -42, true);

            // Tier -1 (Y = -5 .. 0): Underground Prison strictly inside [8..56]; solid foundation elsewhere
            for (int x = -16; x < 88; x += 4)
            {
                Sprite s = (x >= 8 && x < 56) ? (((x / 4) & 1) == 0 ? prisonA : prisonB) : foundation;
                PlaceSprite(arch, s, x * 64, -5 * 64, -40, true);
            }

            // Tier 0 (Y = 0 .. +5): West Approach (-16..4) -> Courtyard (4..56) -> Chapel (56..68) -> Boss Ash Hall (68..84)
            for (int x = -16; x < 0; x += 4)
                PlaceSprite(arch, approach, x * 64, 0, -40, true);
            PlaceSprite(arch, Art("Keep_ApproachGateEdge"), 0, 0, -40, true);

            for (int x = 4; x < 56; x += 4)
                PlaceSprite(arch, ((x / 4) & 1) == 0 ? courtA : courtB, x * 64, 0, -40, true);

            for (int x = 56; x < 68; x += 4)
                PlaceSprite(arch, chapel, x * 64, 0, -40, true);

            // Boss Ash Hall (68..84, double-height 7u cathedral nave with monumental center rose window at x = 76)
            PlaceSprite(arch, bossNave, 68 * 64, 0, -40, true);
            PlaceSprite(arch, Art("Keep_BossGrandWindow"), 72 * 64, 0, -40, true);
            PlaceSprite(arch, bossNave, 80 * 64, 0, -40, true);
            PlaceSprite(arch, foundation, 84 * 64, 0, -40, true);
            PlaceSprite(arch, foundation, 84 * 64, 5 * 64, -40, true);

            // Tier +1 (Y = +5 .. +10): Ramparts, Upper Gallery, authentic open-sky Breach (20..28), Chapel Roof
            PlaceSprite(arch, Art("Keep_RampartEndLeft"), 0 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, rampOpen, 4 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, rampOpen, 8 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, upperGal, 12 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, upperGal, 16 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, Art("Keep_RampartBreach"), 20 * 64, 5 * 64, -40, true); // spans 20..28 (gap 22..27)
            for (int x = 28; x < 44; x += 4)
                PlaceSprite(arch, upperGal, x * 64, 5 * 64, -40, true);
            PlaceSprite(arch, rampOpen, 44 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, rampOpen, 48 * 64, 5 * 64, -40, true);
            PlaceSprite(arch, Art("Keep_RampartEndRight"), 52 * 64, 5 * 64, -40, true);
            for (int x = 56; x < 68; x += 4)
                PlaceSprite(arch, chapelRoof, x * 64, 5 * 64, -40, true);

            // Tier +2 (Y = +10 .. +16): Open-air Belfry strictly over x = 12..44; pure starry sky outside
            PlaceSprite(arch, Art("Keep_BelfryEndLeft"), 12 * 64, 10 * 64, -40, true);
            PlaceSprite(arch, belfryParapet, 16 * 64, 10 * 64, -40, true);
            PlaceSprite(arch, belfryParapet, 20 * 64, 10 * 64, -40, true);
            PlaceSprite(arch, Art("Keep_BelfryTower"), 24 * 64, 10 * 64, -40, true); // spans 24..32, centered at x = 28
            PlaceSprite(arch, belfryParapet, 32 * 64, 10 * 64, -40, true);
            PlaceSprite(arch, belfryParapet, 36 * 64, 10 * 64, -40, true);
            PlaceSprite(arch, Art("Keep_BelfryEndRight"), 40 * 64, 10 * 64, -40, true);
        }

        private static Transform CreateParallaxRoot(Transform parent, string name, Vector2 refCam, float followX, float followY)
        {
            var go = Child(parent, name, 0, 0);
            var layer = go.AddComponent<PixelParallaxLayer>();
            layer.Configure(refCam, followX, followY);
            return go.transform;
        }
    }
}
