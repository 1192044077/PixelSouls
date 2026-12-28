using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using PixelSoul.Gameplay.Enemy;
using PixelSoul.UI.GameHud;
using UnityEditor;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class GameHudTests
    {
        [Test]
        public void HpTrailHoldsBrieflyThenDecaysAndSnapsUpOnHeal()
        {
            var trail = new HpTrailModel(1f);
            trail.NotifyDamageDrop(1f, 0.5f);
            trail.Tick(0.5f, 0.2f);
            Assert.AreEqual(1f, trail.DisplayedRatio, 0.001f);

            trail.Tick(0.5f, 0.1f); // clears remaining 0.08s hold
            trail.Tick(0.5f, 0.5f); // decays 0.275
            Assert.Less(trail.DisplayedRatio, 1f);
            Assert.Greater(trail.DisplayedRatio, 0.5f);

            trail.Tick(0.5f, 2f);
            Assert.AreEqual(0.5f, trail.DisplayedRatio, 0.001f);

            trail.Tick(0.95f, 0.016f);
            Assert.AreEqual(0.95f, trail.DisplayedRatio, 0.001f);
        }

        [Test]
        public void WorldBarVisibilityHidesIdleFullEnemiesAndBosses()
        {
            Assert.IsFalse(GameHudStateModel.ShouldShowWorldBar(EnemyStateId.Idle, 1f, 1f, false, false));
            Assert.IsTrue(GameHudStateModel.ShouldShowWorldBar(EnemyStateId.Chase, 1f, 1f, false, false));
            Assert.IsTrue(GameHudStateModel.ShouldShowWorldBar(EnemyStateId.Idle, 0.8f, 1f, false, false));
            Assert.IsFalse(GameHudStateModel.ShouldShowWorldBar(EnemyStateId.Dead, 0f, 1f, true, false));
            Assert.IsFalse(GameHudStateModel.ShouldShowWorldBar(EnemyStateId.Attack, 0.5f, 0.5f, false, true));

            Assert.IsTrue(GameHudStateModel.IsEliteEnemy("enemy.iron_warden"));
            Assert.IsTrue(GameHudStateModel.IsEliteEnemy("enemy.ash_duelist"));
            Assert.IsFalse(GameHudStateModel.IsEliteEnemy("enemy.hollow_guard"));
        }

        [Test]
        public void OverlappingEnemyBarsSeparateVerticallyWithoutStacking()
        {
            var slots = new List<EnemyBarSlot>
            {
                new EnemyBarSlot { Index = 0, CenterX = 400f, TopY = 220f, Width = 48f, Height = 11f },
                new EnemyBarSlot { Index = 1, CenterX = 412f, TopY = 218f, Width = 62f, Height = 14f },
                new EnemyBarSlot { Index = 2, CenterX = 700f, TopY = 220f, Width = 48f, Height = 11f }
            };
            GameHudStateModel.ResolveVerticalOverlap(slots);
            Assert.GreaterOrEqual(Mathf.Abs(slots[0].TopY - slots[1].TopY), 19f);
            Assert.AreEqual(220f, slots[2].TopY, 0.001f);
        }

        [Test]
        public void InteractPromptAdaptsToKeyboardAndGamepad()
        {
            Assert.AreEqual("[E] 处决", GameHudStateModel.FormatInteractPrompt("[E] EXECUTE", false));
            Assert.AreEqual("[↑] 处决", GameHudStateModel.FormatInteractPrompt("[E] EXECUTE", true));
            Assert.AreEqual("[E] 上下楼梯", GameHudStateModel.FormatInteractPrompt("[E] Stairs", false));
            Assert.AreEqual("[↑] 上下楼梯", GameHudStateModel.FormatInteractPrompt("[E] Stairs", true));
        }

        [Test]
        public void DebugToggleStartsHiddenAndCurtainsFadeAndResetCleanly()
        {
            var model = new GameHudStateModel();
            Assert.IsFalse(model.ShowDebugOverlay);
            model.ToggleDebugOverlay();
            Assert.IsTrue(model.ShowDebugOverlay);
            model.ToggleDebugOverlay();
            Assert.IsFalse(model.ShowDebugOverlay);

            model.TickPlayerAndEndState(0.5f, 0f, true, true, 0.4f, false, false);
            Assert.AreEqual(EndScreenKind.Death, model.EndScreen);
            Assert.Greater(model.EndScreenAlpha, 0.5f);

            model.ResetAll(1f, 1f);
            Assert.AreEqual(EndScreenKind.None, model.EndScreen);
            Assert.AreEqual(0f, model.EndScreenAlpha);

            model.TickPlayerAndEndState(1f, 0.8f, false, true, 0f, true, true);
            Assert.AreEqual(EndScreenKind.Victory, model.EndScreen);
            Assert.AreEqual(1f, model.EndScreenAlpha, 0.001f);
        }

        [Test]
        public void GeneratedHudArtAssetsUsePointUncompressedWaldgeistPaletteOnly()
        {
            var assets = AssetDatabase.LoadAssetAtPath<GameHudAssets>("Assets/_Project/Data/Config/GameHudAssets.asset");
            Assert.NotNull(assets, "Run PixelSoul/Phase 1C/Generate Game HUD Art and Bind Scenes.");

            var allowed = new HashSet<Color32>();
            foreach (string raw in File.ReadAllLines("Assets/Art/Palettes/waldgeist.hex"))
            {
                string hex = raw.Trim();
                if (string.IsNullOrEmpty(hex)) continue;
                if (!hex.StartsWith("#")) hex = "#" + hex;
                Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out Color parsed));
                allowed.Add((Color32)parsed);
            }

            var textures = new[]
            {
                assets.StraightSwordIcon, assets.GreatswordIcon, assets.WoodenShieldIcon,
                assets.FlaskFullIcon, assets.FlaskEmptyIcon, assets.SlotFrame,
                assets.DiamondCrest, assets.SoulFireCrest
            };
            foreach (var tex in textures)
            {
                Assert.NotNull(tex);
                Assert.AreEqual(FilterMode.Point, tex.filterMode, tex.name);
                Assert.AreEqual(1, tex.mipmapCount, tex.name);
                foreach (var px in tex.GetPixels32())
                {
                    if (px.a == 0) continue;
                    Assert.IsTrue(allowed.Contains(px),
                        $"{tex.name} contains off-palette color #{px.r:X2}{px.g:X2}{px.b:X2}");
                }
            }
        }
    }
}
