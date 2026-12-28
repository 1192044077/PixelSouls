using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using NUnit.Framework;
using PixelSoul.Core.Interaction;
using PixelSoul.Core.Combat;
using PixelSoul.Gameplay.Combat;
using PixelSoul.Gameplay.Combat.States;
using PixelSoul.Gameplay.Input;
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
        public void ClimbHoldsReversesAndReleases()
        {
            var brain = new PlayerCombatBrain(null, null);
            brain.UpdateGroundState(true, false, -5);
            float y = 0;
            int releases = 0;
            Assert.IsTrue(brain.StartClimb(new ClimbState(brain, 5, false,
                h => y = h, () => releases++, -5)));
            void Move(float axis, int steps)
            {
                var input = new SoulslikeInputResolver().Resolve(new RawCombatInputState(climbAxis: axis));
                brain.CaptureInput(input, 1);
                for (int i = 0; i < steps; i++) brain.StepFixed(.02f);
            }
            Move(1, 40);
            float held = y;
            Assert.That(held, Is.InRange(1f, 3f));
            Move(0, 20);
            Assert.AreEqual(held, y);
            Move(-1, 5);
            Assert.Less(y, held);
            Move(1, 180);
            Assert.AreEqual(5, y);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
            Assert.AreEqual(1, releases);
        }

        [TestCase("roll")]
        [TestCase("damage")]
        [TestCase("reset")]
        public void InterruptedClimbRestoresPhysics(string reason)
        {
            var brain = new PlayerCombatBrain(null, null);
            brain.UpdateGroundState(true, true, 5);
            int released = 0;
            brain.StartClimb(new ClimbState(brain, 5, true, _ => { }, () => released++));
            for (int i = 0; i < 15; i++) brain.StepFixed(.02f);
            if (reason == "damage") brain.ApplyDamage(new DamagePayload(1, 0, 0, 1, 0, false));
            else if (reason == "reset") brain.ResetForSandbox();
            else
            {
                brain.CaptureInput(new SoulslikeInputResolver().Resolve(new RawCombatInputState(spacePressed: true)), 2);
                brain.StepFixed(.02f);
            }
            Assert.AreNotEqual(CombatStateId.Climb, brain.CurrentStateId);
            Assert.IsFalse(brain.Motion.HasVerticalOverride);
            Assert.AreEqual(1, released);
        }

        [Test]
        public void ChainTopPlantsFeetBeforeRestoringMovement()
        {
            var brain = new PlayerCombatBrain(null, null);
            brain.UpdateGroundState(true, false, 0);
            var climb = new ClimbState(brain, 5, false, _ => { }, () => { });
            Assert.IsTrue(brain.StartClimb(climb));
            brain.CaptureInput(new SoulslikeInputResolver().Resolve(new RawCombatInputState(climbAxis: 1)), 1);
            for (int i = 0; i < 170; i++) brain.StepFixed(.02f);
            Assert.AreEqual(5, climb.Distance);
            Assert.AreSame(climb, brain.CurrentState);
            Assert.That(climb.Phase, Is.InRange(.66f, .85f));
            for (int i = 0; i < 20; i++) brain.StepFixed(.02f);
            Assert.AreEqual(1, climb.Phase);
            Assert.AreEqual(.5f, climb.ForwardStep);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
        }

        [Test]
        public void ChainDescentReachesLowerFloor()
        {
            var brain = new PlayerCombatBrain(null, null);
            brain.UpdateGroundState(true, true, 5);
            var climb = new ClimbState(brain, 5, true, _ => { }, () => { });
            Assert.IsTrue(brain.StartClimb(climb));
            brain.CaptureInput(new SoulslikeInputResolver().Resolve(new RawCombatInputState(climbAxis: -1)), 1);
            for (int i = 0; i < 190; i++) brain.StepFixed(.02f);
            Assert.AreEqual(0, climb.Distance);
            Assert.AreEqual(CombatStateId.Locomotion, brain.CurrentStateId);
        }

        [Test]
        public void KeepLocksAreIndependentAcrossRetries()
        {
            var run = new DemoLevelSession("entry", Vector2.zero);
            foreach (string id in new[] { "BellShortcut", "CourtShortcut", "courtyard" })
            {
                Assert.IsFalse(run.IsOpen(id));
                Assert.IsTrue(run.MarkShortcutUnlocked(id));
                Assert.IsFalse(run.MarkShortcutUnlocked(id));
                run.PrepareRespawnAtCheckpoint();
                Assert.IsTrue(run.IsOpen(id));
            }
            run.ResetFullRun("entry", Vector2.zero);
            Assert.IsFalse(run.ShortcutUnlocked);
        }

        [Test]
        public void ContinuousKeepHasClimbRoutesAndSolidFootings()
        {
            const string path = "Assets/_Project/Scenes/Demo_RuinKeep.scene";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool wasLoaded = scene.isLoaded;
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var arena = roots.Single(o => o.name == "Environment2D");
                Assert.IsEmpty(arena.GetComponentsInChildren<StairPortalInteractable>());
                var deck = arena.GetComponentInChildren<UnityEngine.Tilemaps.TilemapRenderer>();
                Assert.AreEqual(UnityEngine.Tilemaps.TilemapRenderer.Mode.Individual, deck.mode,
                    "Chunk rebuilds cause a first-cull error in Tuanjie 1.11.2.");
                var routes = arena.GetComponentsInChildren<ClimbRoute>();
                var sprites = arena.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.sprite).Select(sr => sr.sprite.name).ToArray();
                Assert.AreEqual(6, sprites.Count(name => name == "ForgedChain"));
                Assert.AreEqual(2, sprites.Count(name => name == "BoundChain"));
                CollectionAssert.IsEmpty(sprites.Intersect(new[] { "Ladder", "ClimbRope", "Coil" }));
                Assert.AreEqual(6, routes.Length);
                CollectionAssert.AreEquivalent(new[] { "RampartRoute", "PrisonRoute", "ArmoryRoute",
                    "BelfryRoute", "BellShortcutRoute", "CourtShortcutRoute" }, routes.Select(r => r.name));
                foreach (string removed in new[] { "CellThreshold", "VaultThreshold", "WestSpur" })
                    Assert.IsNull(arena.transform.Find(removed));
                Assert.AreEqual(2, routes.Count(route => !route.Deployed));
                foreach (var route in routes)
                {
                    var hatch = route.Hatch;
                    Assert.IsTrue(hatch.usedByEffector);
                    float lip = hatch.transform.position.x + hatch.size.x * .5f;
                    Assert.That(lip - route.transform.position.x, Is.EqualTo(.625f).Within(.001f));
                    Assert.AreEqual(KeepLayout.Pitch, hatch.transform.position.y + hatch.size.y / 2 - route.transform.position.y);
                }
                var ground = arena.GetComponentsInChildren<BoxCollider2D>()
                    .Where(c => c.gameObject.layer == LayerMask.NameToLayer(PixelSoul.Core.PixelConstants.LayerGround))
                    .ToArray();
                foreach (var point in routes.Select(a => a.transform).Concat(roots.Where(o => o.name.StartsWith("Enemy_")).Select(o => o.transform)))
                {
                    var pos = point.position;
                    Assert.IsTrue(ground.Any(c => Mathf.Abs(c.transform.position.x - pos.x) < c.size.x / 2f &&
                        Mathf.Approximately(c.transform.position.y + c.size.y / 2f, pos.y)), point.name);
                }
            }
            finally { if (!wasLoaded) EditorSceneManager.CloseScene(scene, true); }
        }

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

        [Test]
        public void KeepBackdropIsUnifiedSeamlessAndWaldgeistOnly()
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

            string[] keepTextures =
            {
                "Keep_SkyBase", "Keep_Moon", "Keep_FarMountains", "Keep_NearForest",
                "Keep_Foundation", "Keep_PrisonBay", "Keep_PrisonBayAlt", "Keep_ApproachParapet", "Keep_ApproachGateEdge",
                "Keep_CourtyardBayA", "Keep_CourtyardBayB", "Keep_RampartOpenBay", "Keep_UpperGalleryBay",
                "Keep_RampartBreach", "Keep_RampartEndLeft", "Keep_RampartEndRight",
                "Keep_BelfryParapet", "Keep_BelfryEndLeft", "Keep_BelfryEndRight", "Keep_BelfryTower",
                "Keep_ChapelBay", "Keep_ChapelRoof", "Keep_BossNaveBay", "Keep_BossGrandWindow"
            };
            foreach (string name in keepTextures)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Environment/Dungeon/" + name + ".png");
                Assert.NotNull(tex, "Missing Keep backdrop texture: " + name);
                Assert.AreEqual(FilterMode.Point, tex.filterMode, name);
                Assert.AreEqual(1, tex.mipmapCount, name);
                var data = tex.GetPixels32();
                for (int i = 0; i < data.Length; i++)
                {
                    if (data[i].a == 0) continue;
                    var opaque = new Color32(data[i].r, data[i].g, data[i].b, 255);
                    Assert.IsTrue(allowed.Contains(opaque),
                        $"{name} contains off-palette RGB #{data[i].r:X2}{data[i].g:X2}{data[i].b:X2}");
                }
            }

            const string scenePath = "Assets/_Project/Scenes/Demo_RuinKeep.scene";
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
            bool wasLoaded = scene.isLoaded;
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var arena = scene.GetRootGameObjects().Single(o => o.name == "Environment2D");
                var spriteNames = arena.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.sprite).Select(sr => sr.sprite.name).ToArray();
                CollectionAssert.IsEmpty(spriteNames.Intersect(new[] { "Valley", "Arcade", "Undercroft", "BellSky", "BellStone", "Breach" }),
                    "Demo_RuinKeep should use unified Keep_* modular backdrop instead of legacy mismatched strips.");
                Assert.AreEqual(1, spriteNames.Count(n => n == "Keep_Moon"), "There must be exactly one moon in the sky.");
                Assert.AreEqual(1, spriteNames.Count(n => n == "Keep_BossGrandWindow"));
                Assert.AreEqual(1, spriteNames.Count(n => n == "Keep_BelfryTower"));
                Assert.AreEqual(1, spriteNames.Count(n => n == "Keep_RampartBreach"));
            }
            finally { if (!wasLoaded) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
