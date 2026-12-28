using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using PixelSoul.Core.Interaction;
using PixelSoul.Gameplay.World;
using PixelSoul.UI.GameHud;
using UnityEditor;
using UnityEngine;

namespace PixelSoul.Tests.EditMode
{
    [TestFixture]
    public sealed class DemoLevelTests
    {
        [Test]
        public void BonfireSessionTracksRespawnAndPreservesProgressOnDeath()
        {
            var session = new DemoLevelSession("bonfire.entry", new Vector2(-8.5f, 0f));
            Assert.IsTrue(session.IsCheckpointLit("bonfire.entry"));
            Assert.IsFalse(session.IsCheckpointLit("bonfire.preboss"));
            Assert.AreEqual(new Vector2(-8.5f, 0f), session.RespawnPosition);

            Assert.IsTrue(session.MarkShortcutUnlocked());
            Assert.IsFalse(session.MarkShortcutUnlocked());

            Assert.IsTrue(session.ActivateCheckpoint("bonfire.preboss", new Vector2(32.35f, 0f)));
            Assert.IsFalse(session.ActivateCheckpoint("bonfire.preboss", new Vector2(32.35f, 0f)));
            Assert.AreEqual("bonfire.preboss", session.ActiveCheckpointId);
            Assert.AreEqual(new Vector2(32.35f, 0f), session.RespawnPosition);

            Assert.IsTrue(session.TryEnterBossArena());
            Assert.IsFalse(session.TryEnterBossArena());
            Assert.IsTrue(session.BossEncounterActive);

            // Respawn at latest bonfire clears BossEncounterActive while preserving lit bonfire & shortcut.
            session.PrepareRespawnAtCheckpoint();
            Assert.IsFalse(session.BossEncounterActive);
            Assert.IsTrue(session.IsCheckpointLit("bonfire.preboss"));
            Assert.IsTrue(session.ShortcutUnlocked);
            Assert.AreEqual(new Vector2(32.35f, 0f), session.RespawnPosition);

            // Re-entering and defeating boss marks BossDefeated.
            Assert.IsTrue(session.TryEnterBossArena());
            session.MarkBossDefeated();
            Assert.IsTrue(session.BossDefeated);
            Assert.IsFalse(session.TryEnterBossArena());

            // Full reset restores initial bonfire and locks shortcut again.
            session.ResetFullRun("bonfire.entry", new Vector2(-8.5f, 0f));
            Assert.IsFalse(session.BossDefeated);
            Assert.IsFalse(session.ShortcutUnlocked);
            Assert.IsFalse(session.IsCheckpointLit("bonfire.preboss"));
            Assert.AreEqual("bonfire.entry", session.ActiveCheckpointId);
        }

        [Test]
        public void OneWayShortcutStairsUnlockFromUpperSide()
        {
            var lowerObj = new GameObject("LowerShortcut");
            var upperObj = new GameObject("UpperShortcut");
            try
            {
                var lower = lowerObj.AddComponent<StairPortalInteractable>();
                var upper = upperObj.AddComponent<StairPortalInteractable>();
                lower.Configure(upper, "[E] Upper Floor", Vector2.zero, locked: true, unlocksDest: false,
                    lockedPrompt: "[E] Locked Shortcut");
                upper.Configure(lower, "[E] Lower Floor", Vector2.zero, locked: false, unlocksDest: true);

                int lockedAttempts = 0, unlocks = 0;
                lower.OnLockedAttempt += () => lockedAttempts++;
                lower.OnUnlocked += () => unlocks++;

                var ctx = new InteractionContext(new object(), Vector2.zero, 1);
                Assert.IsTrue(lower.IsLocked);
                Assert.AreEqual("[E] Locked Shortcut", lower.PromptKey);
                lower.InteractAt(ctx, 1f);
                Assert.AreEqual(1, lockedAttempts);
                Assert.IsTrue(lower.IsLocked);

                upper.InteractAt(ctx, 2f);
                Assert.AreEqual(1, unlocks);
                Assert.IsFalse(lower.IsLocked);
                Assert.AreEqual("[E] Upper Floor", lower.PromptKey);

                lower.ResetLockState();
                Assert.IsTrue(lower.IsLocked);
            }
            finally
            {
                Object.DestroyImmediate(lowerObj);
                Object.DestroyImmediate(upperObj);
            }
        }

        [Test]
        public void DemoPromptsFormatForKeyboardAndGamepad()
        {
            Assert.AreEqual("[E] 点亮魂火", GameHudStateModel.FormatInteractPrompt("[E] Light Bonfire", false));
            Assert.AreEqual("[↑] 点亮魂火", GameHudStateModel.FormatInteractPrompt("[E] Light Bonfire", true));
            Assert.AreEqual("[E] 于魂火休整", GameHudStateModel.FormatInteractPrompt("[E] Rest at Bonfire", false));
            Assert.AreEqual("[E] 穿过雾门", GameHudStateModel.FormatInteractPrompt("[E] Traverse Fog", false));
            Assert.AreEqual("[↑] 穿过雾门", GameHudStateModel.FormatInteractPrompt("[E] Traverse Fog", true));
            Assert.AreEqual("[E] 捷径从上层锁住", GameHudStateModel.FormatInteractPrompt("[E] Locked Shortcut", false));
        }

        [Test]
        public void DemoPropsUsePointWaldgeistPaletteOnly()
        {
            var allowed = new HashSet<Color32>();
            foreach (string raw in File.ReadAllLines("Assets/Art/Palettes/waldgeist.hex"))
            {
                string hex = raw.Trim();
                if (string.IsNullOrEmpty(hex)) continue;
                if (!hex.StartsWith("#")) hex = "#" + hex;
                Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out Color parsed));
                allowed.Add((Color32)parsed);
            }

            foreach (string name in new[] { "BonfireBase.png", "BonfireSoulFlame.png", "BossFogGate.png" })
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Dungeon/" + name);
                Assert.NotNull(tex, "Run PixelSoul/Phase 1C/Build Demo Ruin Keep.");
                Assert.AreEqual(FilterMode.Point, tex.filterMode, name);
                Assert.AreEqual(1, tex.mipmapCount, name);
                foreach (var px in tex.GetPixels32())
                {
                    if (px.a == 0) continue;
                    var opaque = new Color32(px.r, px.g, px.b, 255);
                    Assert.IsTrue(allowed.Contains(opaque),
                        $"{name} contains off-palette RGB #{px.r:X2}{px.g:X2}{px.b:X2}");
                }
            }
        }
    }
}
