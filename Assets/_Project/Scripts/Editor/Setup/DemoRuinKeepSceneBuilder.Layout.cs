using System.Linq;
using PixelSoul.Core;
using PixelSoul.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace PixelSoul.Editor.Setup
{
    public static partial class DemoRuinKeepSceneBuilder
    {
        private static void RebuildEnvironment(Transform arena, out BonfireCheckpointInteractable entry,
            out BonfireCheckpointInteractable chapel, out BossArenaGateInteractable fog, out KeepPortcullis gate)
        {
            foreach (Transform child in arena.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            var ambient = Child(arena, "Global Light 2D", 0, 0).AddComponent<Light2D>();
            ambient.lightType = Light2D.LightType.Global;
            ambient.color = PixelConstants.ParseHex("#879EA3");
            ambient.intensity = 0.72f;

            var grid = Child(arena, "Walkable stone", 0, 0).AddComponent<Grid>();
            var map = Child(grid.transform, "Deck", 0, 0).AddComponent<Tilemap>();
            map.tileAnchor = Vector3.zero;
            var renderer = map.gameObject.AddComponent<TilemapRenderer>();
            // Tuanjie 1.11.2: rebuilding chunks during the first GameView cull invalidates
            // renderer transforms. Individual mode keeps this small static deck out of that path.
            renderer.mode = TilemapRenderer.Mode.Individual;
            renderer.sharedMaterial = Mat(true);
            renderer.sortingOrder = -5;
            var tiles = Enumerable.Range(0, 4).Select(i => Get<Tile>(DungeonArtImporter.Tiles + "Stone" + i + ".asset")).ToArray();

            void Deck(string name, int left, int right, int baseY)
            {
                for (int x = left; x < right; x++)
                    map.SetTile(new Vector3Int(x, baseY - 1, 0), tiles[(x + baseY - 1) & 3]);
                Surface(arena, name, (left + right) * .5f, baseY - .5f, right - left, 1);
            }

            // Flush grates span the chain wells. All other stone has solid collision.
            Deck("Entry", -14, 11, 0);
            Deck("Courtyard", 13, 44, 0);
            Deck("Chapel", 46, 86, 0);
            Deck("Prison", 6, 56, -5);
            Deck("Rampart", 3, 5, 5);
            Deck("Parapet", 7, 22, 5);
            Deck("UpperKeep", 27, 36, 5);
            Deck("EastSpur", 38, 56, 5);
            Deck("BelfryWest", 13, 15, 10);
            Deck("BellWalk", 17, 39, 10);
            Deck("BellEnd", 41, 44, 10);
            map.CompressBounds();

            BuildKeepBackdrop(arena);
            Wall(arena, -13, -6, 17);
            Wall(arena, 84, -6, 17);
            Wall(arena, 6, -5, 4);
            Wall(arena, 55, -5, 4);
            Wall(arena, 67, 4, 12);
            OneWayBridge(arena, "BrokenGantry", 24.5f, 5.75f, "BridgeWest");
            OneWayBridge(arena, "CellWalk", 29.5f, -3.75f, "BridgeEast");
            OneWayBridge(arena, "TowerWalk", 21, 11.25f, "BridgeWest");

            Route(arena, "Rampart", 6, 0);
            Route(arena, "Prison", 12, -5);
            Route(arena, "BellShortcut", 16, 5, true);
            Route(arena, "Belfry", 40, 5);
            Route(arena, "CourtShortcut", 37, 0, true);
            Route(arena, "Armory", 45, -5);

            var frames = Enumerable.Range(0, 4).Select(i => Art("Fire" + i)).ToArray();
            var mote = Art("Mote");
            int phase = 0;
            foreach (int x in new[] { -5, 2, 9, 18, 27, 34, 42, 55, 64, 71, 80 })
                AddTorch(arena, x, 0, frames, mote, ref phase);
            foreach (int x in new[] { 9, 19, 30, 39, 50 })
                AddTorch(arena, x, -5, frames, mote, ref phase);
            foreach (int x in new[] { 10, 18, 30, 43, 53 })
                AddTorch(arena, x, 5, frames, mote, ref phase);
            foreach (int x in new[] { 20, 32, 42 })
                AddTorch(arena, x, 10, frames, mote, ref phase);

            gate = BuildGate(arena);
            entry = CreateBonfire(arena, "Bonfire_Entry", -9.5f, 0, "bonfire.entry", true);
            chapel = CreateBonfire(arena, "Bonfire_PreBoss", 61.5f, 0, "bonfire.preboss", false);
            fog = CreateFogGate(arena, 66.2f, KeepLayout.FogX, new Vector2(69.8f, 0));
        }

        private static void Route(Transform arena, string name, int x, int y, bool locked = false)
        {
            var root = Child(arena, name + "Route", x * 64 + 24, y * 64);
            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.offset = new Vector2(0, 2.5f);
            trigger.size = new Vector2(1.5f, 5.5f);
            var hatch = Child(root.transform, "Hatch", -24, 312);
            hatch.layer = LayerMask.NameToLayer(PixelConstants.LayerOneWayPlatform);
            var box = hatch.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2, .25f);
            box.usedByEffector = true;
            hatch.AddComponent<PlatformEffector2D>().surfaceArc = 160;
            PlaceSprite(hatch.transform, Art("ChainGrate"), 0, -8, -3);
            PlaceSprite(root.transform, Art("ChainAnchor"), 26, 301, -1);
            var line = PlaceSprite(root.transform, Art("ForgedChain"), 16, 0, -2);
            var coil = locked ? PlaceSprite(root.transform, Art("BoundChain"), 16, 320, 0).gameObject : null;
            root.AddComponent<ClimbRoute>().Configure(box, line.gameObject, coil, locked ? name : "");
        }

        private static void Wall(Transform arena, int x, int y, int height)
        {
            Surface(arena, "Masonry", x + .5f, y + height * .5f, 1, height);
            var sr = PlaceSprite(arena, Art("Buttress"), x * 64, y * 64, 3, true);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(1, height);
        }

        private static KeepPortcullis BuildGate(Transform arena)
        {

            var root = Child(arena, "CourtGate", 31 * 64 + 32, 0);
            var gate = root.AddComponent<KeepPortcullis>();
            var trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.5f, 2);
            trigger.offset = Vector2.up;
            var bars = Child(root.transform, "Ironwork", 0, 0);
            Surface(bars.transform, "Stop", 0, 2, .75f, 4);
            void Iron(int x, int y, int w, int h, string color, int order)
            {
                var line = PlaceSprite(bars.transform, Art("Mote"), x, y, order);
                line.color = PixelConstants.ParseHex(color);
                line.transform.localScale = new Vector3(w, h, 1);
            }
            for (int x = -26; x <= 22; x += 12)
            {
                Iron(x, 0, 6, 256, "#0B1016", 4);
                Iron(x + 1, 0, 1, 256, "#879EA3", 5);
            }
            foreach (int y in new[] { 13, 80, 181, 236 })
            {
                Iron(-31, y, 62, 9, "#0B1016", 6);
                Iron(-30, y + 7, 60, 1, "#A6884A", 7);
                for (int x = -24; x <= 24; x += 12) Iron(x, y + 3, 2, 2, "#A6884A", 7);
            }
            gate.Bind(bars);
            return gate;
        }
    }
}
