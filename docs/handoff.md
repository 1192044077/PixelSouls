# PixelSoul — External Agent Handoff Brief (Phase 1C-5 / 1C-6)

> **Purpose**: Fast, high-signal onboarding document for GPT / Codex sessions taking over **Phase 1C-5 (Dungeon Environment Art & 2D Lighting)** and **Phase 1C-6 (Playable Demo `Demo_RuinKeep.scene`)**.
> **Rule #1 (`AGENTS.md` §4)**: Before modifying any code, assets, scenes, or packages, **present a concrete plan + file list and wait for explicit user approval**.

---

## 1. Current Verified Baseline

- **Engine**: Tuanjie `1.11.2` (Unity `2022.3.62t19`) + URP `14.2.0-t1` (`Universal 2D`).
- **Verified Code Baseline**: Phase 1C-6E on `master` (check `git rev-parse --short HEAD` before starting a batch).
- **Verified Quality Gate**: **`271 / 271` EditMode tests PASSED**, **0 Console Errors / 0 Warnings**, **Windows x64 Standalone Demo build (`Builds/Windows/PixelSoulDemo.exe`) verified with 0 errors**, **`AC_Hero_StraightSword` `25` states / `25` clips** (`AOC_Hero_Greatsword` `25` overrides).
- **Completed Milestones**:
  - **M0**: Full layered `asmdef` architecture (`Core → Data → Gameplay → Presentation | UI → App`), `AGENTS.md`, GDD/Architecture/Specs docs.
  - **Phase 1A (`ca63326`)**: 12 FPS deterministic C# combat FSM, Straight Sword + Greatsword dual-weapon loadouts, decoupled off-hand Wooden Shield (blocks with shield if equipped, weapon-blocks if unequipped), Ruin Sentinel AI, `RigStudioPool`, `Sandbox_Combat.scene`, and codified 3D→2D art pipeline skill (`.agents/skills/pixelsoul-3d-art-pipeline/SKILL.md`).
  - **Phase 1B (`9694d78`)**: Weight-decoupled jump (`0%/50%/100%` load identical `9.2` launch / `1.672u` peak), one-way platforms + `S+W/K` drop-through, stairs portal (`IInteractable`), enemy anti-cheese AI (`RangedThrow` + `RetreatToAnchor` + `IsBossFlatArenaOnly`), `Sandbox_Vertical.scene`.
  - **Phase 1C-1 (`f48bb24`)**: Run sub-pixel jitter fix (`PixelQuadController` `1/64` snap + `PixelCameraFollow2D`), smooth `CrossFadeInFixedTime`, `SwapWeaponState` (`Sheath → Draw`), reworked Heavy Attacks, split `AirAttackState` (1/jump) vs `PlungeAttackState`, Crouch + `CrouchWalk` stealth.
  - **Phase 1C-2A / 1C-2B (`e5d900a`, `ba8c650`)**: Real `Stand To Roll.fbx` / `Drinking.fbx` / `Crouch Walk Forward.fbx`, `CombatImpactVfx.cs`, integer-pixel camera kick, 21 original mono PCM SFX cues in `Assets/_Project/Audio/SFX/` + `CombatAudioPresenter.cs`, removed hard fall landing stagger.
  - **Phase 1C-3 (`3864220`)**: Dual-weapon frame tuning (Straight L1/L2 `2/2/4` 8f, Straight Heavy `6/3/6` 15f, Greatsword L1 `5/3/7` 15f HA `[3,8)`), `F4` sandbox roll-tier preview, synced combat specs.
  - **Phase 1C-4 (`ffb4f5a`)**:
    - **Stealth Backstab**: Crouch opener preserves stealth during windup (`IsStealthWindup`); first strike from behind against `Idle` enemy triggers `1.75×` dmg / `1.60×` poise + `>=0.12s` hitstop (`crouchBackDetectRange = 0.95u`).
    - **Extended Stagger & Execution**: Ruin Sentinel `maxPoise = 42`, `PoiseBreak = 2.20s` (`1.25×` vuln), `Parried = 2.40s` (`1.50×` vuln) — both open `[E] EXECUTE` (`E` prioritizes execution over stairs). `ExecuteState` (`14` frames / `1.17s`, invulnerable, Frame 5 delivers `2.6×` weapon base dmg + `0.14s` dual hitstop, wall/edge-safe alignment).
    - **Knockdown protection** lasts through the full 1.90 s fall and 2.20 s rise. The hurtbox and collider stay disabled until gameplay returns to Idle or F1 resets the sandbox.

### Phase 1C-4B animation revision (accepted, 205/205 EditMode tests passed)

- Keep the 14-tick execution, tick 5 damage, 0.14 s local hitstop and existing protection windows. The presentation layer samples the contact pose before freezing. No animation events control gameplay.
- `ActorVisualBridge` maps an enemy parry to the existing recoil clip. Poise break uses the forward bend. Locking a target preserves either pose. The repeated break event must not restart the reaction.
- Straight sword uses `Stabbing.fbx` frames 10–79. Greatsword uses the second swing of `great sword slash (4).fbx` within frames 10–54. Keep the calibrated blade angles and crop offsets together. Both controllers retain 25 states.
- The fall blends into `Stunned.fbx` at 24%. The rise blends over 0.36 s into `Getting Up.fbx` frames 0–57, then returns to armed idle during the final 0.42 s. Visual recovery does not restore vulnerability early.
- In Sandbox_Combat, try E immediately and near the end of both stagger windows. Check both weapon contacts, lethal and nonlethal branches, shield visibility, ground contact, and the transition back to active combat.

---

### Phase 1C-5A dungeon sample (accepted, 15c91b7)

- Open `Assets/_Project/Scenes/Sandbox_Dungeon.scene` directly. It reuses the vertical sandbox gameplay with the first sentinel at x = 3.875, beyond the opening frame. The camera uses a 960x540 integer window with a 2.25 u vertical offset. The debug HUD remains screen-relative.
- Test E at the teal stair sigil, jumping onto both wooden platforms, S + jump to drop through, and the open drops at either end of the upper gallery.
- `PixelSoul/Phase 1C/Rebuild Dungeon Art and Sandbox` regenerates art and the sample from Sandbox_Vertical. Rebuilding replaces manual dungeon scene edits. The bake reads the Pixel Crawler Free Pack by Anokolisa (`Environment/Tilesets/Dungeon_Tiles.png`, banner and iron details) and the project palette. The source directory is specified in `DungeonArtImporter.cs`. Playing the generated scene needs no external files.
- Opaque source texels use the 39 palette entries. Runtime URP lighting blends the cold ambient and local additive lights. `DungeonHearth` animates fire and particles at 12 Hz independently of combat.

### Phase 1C-6A1 dungeon enemies (accepted)

- The dungeon now uses two adult-proportioned humanoids. Preserve the original scene object names for compatibility. The first sentinel slot uses `enemy.hollow_guard` (96 HP, 36 poise, 8/2/9 slash, retreats against elevated targets). The second uses `enemy.keep_archer` at x = 9.5 (68 HP, 22 poise). Leave the other sandboxes unchanged.
- At 12 Hz the archer draws for 11 frames, locks the target, releases at frame 17 and recovers for 9 frames. An interrupted draw cancels the shot. The archer backs up during cooldown, bounded by its home position. The arrow uses the shared projectile physics and a directional sprite. The bowstring follows the sampled hands on the rig.
- Rebuild only when changing sources. Run Blender in background from the repo root with `--factory-startup --python-exit-code 1 --python .agents/skills/pixelsoul-3d-art-pipeline/scripts/build_dungeon_enemies.py`, then use `PixelSoul/Phase 1C/Configure guard and archer assets`. This reuses the base humanoid and reads the Peasant and Ranger sets, Wooden bow and Pro Longbow Pack. The separate dungeon rebuild menu replaces scene edits.
- 212 EditMode tests passed. Play Mode checks covered both humanoid controllers, the draw/release frame sequence, damage (13 HP), roll immunity and flinch interruption. Recheck encounter difficulty during player review.

### Phase 1C-6A2 upper gallery (accepted)

- In `Sandbox_Dungeon`, use E at the west stairs, then walk right. `Enemy_AshDuelist` starts at (2.5, 5), facing left. The adult 65-bone Ranger wears a bone mask and torn mantle, with the existing straight sword and nine shared humanoid clips.
- `enemy.ash_duelist` has 82 HP, 26 poise and 2.35 m engagement range. Only configs with `chainAttackPatterns` enabled play their steps consecutively. The opener (6/2/3 at 12 Hz) lunges at 6 m/s, followed by a locked-facing cut (4/2/8). A roll through can evade both. Flinch, parry or poise break ends the chain. A dead target or a floor change prevents the follow-up.
- 218/218 EditMode tests passed. Play Mode verified both hits (13 + 17), rolling through without damage, and all nine controller states after test execution.
- For source changes append `-- --duelist-only` to the Blender command above, then run `PixelSoul/Phase 1C/Configure ash duelist assets`. The sandbox builder binds the duelist and HUD reset list. No rebuild is needed for play.

### Phase 1C-6B1 heavy armour preview (accepted)

- In Play Mode in `Sandbox_Dungeon`, choose `PixelSoul/Phase 1C/Preview armour in running dungeon`. Two temporary visual rigs appear near spawn. Exit Play Mode to remove them. No encounter, hurtboxes or AI are bound yet.
- IronWarden uses the straight sword with IronKite and the base controller. CinderKnight uses CinderBlade and the greatsword override. The procedural plate, helms and mantles use the shared 65-bone male manifest. The capes are skinned, without cloth simulation. No external animation packs or knight meshes were imported.
- Regenerate with the 6A1 Blender command substituting `build_armored_enemies.py` and use `PixelSoul/Phase 1C/Configure armoured enemy art` in Edit Mode. Verified 218 EditMode tests and 308 live RT samples across both rigs.

### Phase 1C-6B2 Iron Warden (accepted)

- In `Sandbox_Dungeon` go upstairs at the west portal, defeat the duelist and head east. The warden starts at (8, 5), faces left and notices standing players within 4.5 m. The armour preview menu is unnecessary for combat.
- 160 HP, 65 poise. Front hits during ShieldAdvance / ShieldGuard deal 15% HP damage and full poise damage. Guard break allows execution. Crossing behind a raised shield gives seven ticks before the pivot. After eight guard ticks the warden chooses bash within 1.15 m (never twice in a row), otherwise alternating slash and cleave. Bash can be blocked or rolled but cannot be parried. Attack and recovery leave the guard open.
- Rebuild with `PixelSoul/Phase 1C/Configure Iron Warden combat`. The shield walk and bash are baked from the existing guard stance and walk cycle. The dungeon builder includes the actor and HUD reset list. No scene rebuild required for play.
- 226/226 EditMode tests passed. Scripted Play Mode checks covered 10/19/32 damage, shield hits, rolling through bash, rear damage, execution and recovery. All 12 warden states passed 156 RT samples.

### Phase 1C-6B3.1 Cinder Knight moveset revision (accepted)

- Open `Assets/_Project/Scenes/Sandbox_CinderKnight.scene` and press Play. F1 resets both actors. The room has one floor, two walls, a fixed camera and no stairs or one-way platforms. The source dungeon remains separate.
- Replaces the fixed rotation from 668b2bc. 420 HP, 100 poise. Walk in from beyond 5.8 units. Rush (10/4/12, 32 damage) starts moving at frame 5. Thrust (14/3/14, 38) starts moving at frame 11. Inside 2.2 units the first choice is sweep, reverse cut and delayed overhead (8/3/3, 5/3/4, 12/3/18 for 18+20+36). The chain locks facing. Only the overhead cannot be parried. After a rush the knight walks into thrust range (3.65 units) before attacking again. No second phase yet.
- The dedicated AOC_CinderKnight uses GS_Idle and GS_Walk plus local Mixamo sources. CinderRush comes from Great Sword Pack/great sword slide attack, CinderCombo from great sword slash (2), and CinderThrust from Stabbing. Rig3DPixelPresenter.Slam.cs samples the three takes using the 12 fps FSM and solves the two-handed thrust and overhead contact in the rig. The motor owns displacement.
- Use PixelSoul/Phase 1C/Configure Cinder Knight combat to refresh the clips, override controller and data in place. Build Cinder Knight arena replaces the test scene from the dungeon template. The old Sweep and Cleave assets are unreferenced by the new kit.
- Final Tuanjie synchronous EditMode run passed 238/238 after a Play Mode switch interrupted the asynchronous runner. Scripted Play Mode verified all five damage windows, left wall collision and 116 attack frames without RT clipping.
- Player review should cover rush readability, thrust reach, rolling behind the full chain, and the punish window after the overhead.

### Phase 1C-6B4 Cinder Knight soul fire (accepted)

- First phase accepted in 678c391. Use Sandbox_CinderKnight and press F1 to reset. Below 210/420 HP, the next free decision starts a single sword plant. The 33-frame cast takes 10% health damage, ignores knockback, poise loss, flinch and parry, and still allows lethal damage. Frames 18 and 19 share one 30-damage window within 2.5 units on either side. Soul fire stays on the blade and armour for the encounter. No recurring burst or floor flames.
- In phase two, rush checks position once at frame 16. Within 2.6 units it branches to a 5-frame front cut or a 6-frame turning cut for 22 damage. Beyond reach it recovers normally. Thrust links at frame 19 into a 5-frame rising cut for 24 damage. The step advances about 1.2 units if space permits. Both phases end the three-cut chain early if the player moves behind, beyond 2.25 units or above 1.45 units at either link.
- The second-phase overhead sends out one 16-damage low wave during recovery (frames 16 through 29). Jump or roll. Stagger, death and reset clear it. The original CinderCast.fbx uses Great Sword Pack/great sword casting.fbx. Configure Cinder Knight combat regenerates the linked attack assets and override controller.
- All 251 EditMode tests passed. No clipping in 199 sampled rig frames. Scripted Play Mode measured 10 health damage from a 100 damage hit during awakening, full poise after 200 poise damage, 30 damage at 1.5 units on either side, zero at 3 units and 1.152 units of rising cut travel with clearance.
- Audio is temporary. Land and Break cues mark planting and ignition. The generated roar could not be saved locally and has not been integrated. Revisit the roar and audio balance in the polish pass.

### Phase 1C-6B5 combat polish & balance rework (accepted)

- Baseline af33f40. Reworked weapon poise and enemy poise/HP pools so **no frontal single hit triggers an instant poise-break execution** (only Parry opens a 1-action execution):
  - **Straight Sword** (`BasePoise = 14`, Execute `2.6× = 57.2`): L1/L2/L3 poise `14 / 14.7 / 18.2`, Heavy `36.3 dmg / 23.1 poise`, Plunge `39.6 dmg / 24.5 poise`.
  - **Greatsword** (`BasePoise = 28`, Execute `2.1× = 88.2`): L1/L2 poise `28 / 33.6`, Heavy `75.6 dmg / 49 poise`, Plunge `81.9 dmg / 51.8 poise`. Heavy flinch threshold lowered `30 → 22` so Straight Heavy and all Greatsword hits reliably trigger 3-frame flinch.
  - **Enemy Roster**: Keep Archer `68 HP / 50 Poise`, Hollow Guard `105 HP / 55 Poise`, Ash Duelist `95 HP / 55 Poise`, Ruin Sentinel `125 HP / 65 Poise`, Iron Warden `170 HP / 90 Poise` with frontal `shieldPoiseMultiplier = 0.65` (3 Greatsword Heavies frontal guard-break vs 2 from behind), Cinder Knight `480 HP / 145 Poise` (`2.8s` delay / `18/s` regen; awakening at `<240 HP`).
- A direct unguarded hit grants two combat frames of protection against other identified sources, excluding hitstop. Same-source combos and blocking still resolve. A repeated poise break during an existing poise break still deals damage without renewing the stun or execution timer.
- Both roll exit and sliding off an enemy check capsule clearance at walls. F1 clears animation hitstop, flash, fire and sound, restores shield visibility and resets combat state. Existing sound assets are layered and pitched for the duelist, warden and knight. The dedicated roar is still missing.
- **258 / 258 EditMode tests passed**, 0 Console errors / 0 warnings.
- **Immediate next batch**: **Phase 1C-6C (Game HUD)** — see below.

### Phase 1C-6C dark medieval pixel HUD (accepted)

- Baseline `b32faf6` (no combat balance values modified). Kept pure IMGUI architecture with zero new package dependencies, anchored strictly to `Camera.main.pixelRect` (`960×540` virtual canvas, clean integer/aspect-locked scaling at 960×540, 1080p, 4K).
- Handcrafted 8 Waldgeist 39-color `Point / Uncompressed / No MipMaps` pixel-art HUD assets under `Assets/_Project/Art/UI/` + `Assets/_Project/Data/Config/GameHudAssets.asset` via `PixelSoul/Phase 1C/Generate Game HUD Art and Bind Scenes` (straight sword, greatsword, wooden round shield, full/empty flask, riveted iron-gold slot frame, antique gold & soul-fire diamond crests). Bound across all 4 sandbox scenes (`Sandbox_Combat`, `Sandbox_Vertical`, `Sandbox_Dungeon`, `Sandbox_CinderKnight`) and scene builders.
- Formal HUD (`Scripts/UI/GameHud/`):
  - Top-left: ornate diamond crest + crimson HP bar with smooth `#AF9E94` damage ghost trail + soul-flame teal SP bar (flashes `#612638` + `精力耗尽` when exhausted) + slim antique-gold Poise bar + `潜行` micro-badge when crouching.
  - Bottom-left: 3 riveted iron-gold slots for active Weapon (`Q`/`Y`), off-hand Shield (dimmed with `收` when stowed under Greatsword), and Heal Flask (`R`/`X` + count).
  - World-space enemy bars: hidden when Idle at full HP/Poise or Dead; compact iron bars for normal enemies, wider antique-gold bars for elites (`AshDuelist`, `IronWarden`) with `破绽` break callout and vertical anti-overlap stacking.
  - Bottom-center Boss bar (`灰烬骑士`): wide ornate bar with smooth damage trail, poise bar, Phase 2 soul-fire teal trim & crests when awakened, and no move-name spoilers in formal HUD.
  - Contextual `[E]` / `[↑]` prompts (`处决`, `上下楼梯`), brief top-center combat banners (`弹反成功` / `潜行背刺` / `破韧崩解` / `致命处决`), and smooth Death (`已 阵 亡`) / Victory (`灰 烬 熄 灭` / `战 斗 胜 利`) curtains with `按 F1 重新挑战`.
  - **F5** toggles the debug telemetry overlay (default OFF); **F1–F4** remain active at all times.
- **264 / 264 EditMode tests passed** (including pixel-by-pixel Waldgeist 39-color verification across all 8 HUD PNGs), 0 Console errors / 0 warnings, live Play Mode screenshots verified in `Sandbox_Dungeon` and `Sandbox_CinderKnight`.

### Phase 1C-6D playable demo level `Demo_RuinKeep.scene` (accepted)

- Baseline `8963b01`. Built the complete 3–5 minute playable vertical-slice level at `Assets/_Project/Scenes/Demo_RuinKeep.scene` via `PixelSoul/Phase 1C/Build Demo Ruin Keep`, reusing all Waldgeist 39-color dungeon art, 5 verified enemy archetypes, and the formal pixel HUD.
- **Route & Encounters**:
  - **Entry (`x = -12 .. 4`)**: Lit Entry Soul-Fire Bonfire (`x = -9.5`, `[E] 于魂火休整`) → back-turned Hollow Guard #1 (`x = 1.5`, safe outside 7.5u aggro from spawn; crouch-stealth backstab or duel).
  - **Courtyard & One-Way Bridges (`x = 4 .. 28`)**: West Stairs (`x = 8.8`) + two low one-way wooden bridges (`x = 12.8 / 20.2`, `y = 1.35`, jumpable at 0%/50%/100% bag load) + Hollow Guard #2 (`x = 14.5`) + Keep Archer (`x = 22.0`).
  - **Upper Gallery (`y = 5.0, x = 8 .. 28`)**: Ash Duelist (`x = 15.5`) + Iron Warden (`x = 23.0`) guarding the East Shortcut Upper Stairs (`x = 26.5`, unlocks `Stair_East_Lower` on use; lower side displays `[E] 捷径从上层锁住` until opened).
  - **Pre-Boss Chamber (`x = 28 .. 37.5`)**: Unlit Pre-Boss Bonfire (`x = 31.5`, `[E] 点亮魂火` sets checkpoint respawn + refills HP/SP/3 flasks) + Soul-Fire Boss Fog Gate (`x = 36.2`, `[E] 穿过雾门`).
  - **Ash Hall Boss Arena (`x = 38 .. 54`, strictly flat)**: Traversing the Fog Gate seals the gate, locks `PixelCameraFollow2D` cleanly to `(46.0, 1.75)` via `DemoCameraZoneBridge`, wakes dormant Cinder Knight (`x = 50.0`), and reveals the bottom Boss bar. Death (`F1`) respawns at the latest lit bonfire while preserving shortcuts and resetting the boss/fog gate cleanly; defeating Cinder Knight lifts the fog gate and shows `灰 烬 熄 灭` (`F1` restarts the full run).
- **268 / 268 EditMode tests passed** (`DemoLevelTests.cs` covers checkpoint/respawn/shortcut/fog-gate session state, one-way stair unlocking, device-aware prompts, and pixel-by-pixel Waldgeist 39-color compliance of `BonfireBase`, `BonfireSoulFlame`, and `BossFogGate`), 0 Console errors / 0 warnings.
- Next planned batch after acceptance is **Phase 1C-6E: Final Polish, Main Menu & Windows Build** (see below).

### Phase 1C-6E final polish, menus, ambience & Windows build (accepted)

- Baseline `a32719b`. Completed the playable 2D Soulslike Demo package:
  - **Original Synthesized Audio** (`DemoAudioGenerator.cs`): generated 16-bit PCM mono `Assets/_Project/Audio/SFX/BossRoar.wav` (wired into `CombatAudioPresenter.bossRoarClip` for Cinder Knight Phase 2 awakening in both `Demo_RuinKeep` and `Sandbox_CinderKnight`) and seamless 8s loop `Assets/_Project/Audio/Ambience/DungeonAmbience.wav` + `DungeonAmbiencePlayer.cs` (subtle pitch/volume shift in Boss Hall & dimmed when paused).
  - **Title Screen, Pause Menu & Controls Sheet** (`DemoMenuStateModel.cs`, `DemoMenuOverlay.cs`, Waldgeist 39-color palette anchored to `Camera.main.pixelRect`): live moonlit ruin backdrop on startup (`开始探索` / `操作说明` / `退出游戏`), hides combat HUD on Title, and supports `Esc` / Gamepad Start Pause Menu (`继续游戏` / `魂火重生` / `操作说明` / `返回标题` / `退出游戏`) with Mouse, Keyboard, and Gamepad navigation.
  - **Windows x64 Standalone Demo Build** (`DemoBuildTool.cs`): configured `EditorBuildSettings` with `Demo_RuinKeep.scene` as Scene 0 (`PixelSoul Demo`, `1280×720` resizable windowed) and verified a clean build at `Builds/Windows/PixelSoulDemo.exe` (`Result=Succeeded`, `0` errors, `137.1 MB`, gitignored under `Builds/`).
- **271 / 271 EditMode tests passed** (`DemoPolishTests.cs` verifies menu FSM, audio clip assets, and Build Settings Scene 0), 0 Console errors.
- **Immediate Next Step (per user)**: **Map / Level Editing & Polish pass on `Demo_RuinKeep.scene`** (room pacing, spatial silhouettes, prop/environmental storytelling, encounter placement & player signposting — note `DemoRuinKeepSceneBuilder.cs` currently regenerates `Demo_RuinKeep.scene` procedurally, so confirm with the user how to keep scene edits safe before modifying). After Demo polish is signed off, move to **Phase 2 (Fog / Extraction / Bag Risk)**.

## 2. Playable Scenes & Controls (Scheme A)

- **Playable Demo Level (Vertical Slice)**: `Assets/_Project/Scenes/Demo_RuinKeep.scene`
- **Flat Combat Sandbox**: `Assets/_Project/Scenes/Sandbox_Combat.scene`
- **Vertical & Stealth Sandbox**: `Assets/_Project/Scenes/Sandbox_Vertical.scene`
- **Playable Dungeon Slice**: `Assets/_Project/Scenes/Sandbox_Dungeon.scene` (Hollow Guard, Keep Archer, Ash Duelist, Iron Warden, Waldgeist tilemaps & 2D lighting)
- **Boss Arena Sandbox**: `Assets/_Project/Scenes/Sandbox_CinderKnight.scene` (2-phase Cinder Knight on strictly flat arena)

| Action | Keyboard / Mouse | Gamepad |
| :--- | :--- | :--- |
| Move | `A` / `D` | Left Stick / D-Pad |
| Crouch / Sneak | Hold `S` (grounded) | Down |
| Jump | `W` or `K` | `A` (South) |
| Drop Through One-Way Platform | `S + W` or `S + K` | Down + `A` |
| Light Attack / Air Slash (1/jump) | `LMB` | `RB` |
| Heavy Attack / Air Plunge | `Shift + LMB` | `RT` |
| Guard / 2-Frame Parry | `RMB` | `LB` |
| Roll (Weight-tiered i-frames) | `Space` | `B` (East) |
| Swap Weapon (`Sheath → Draw`) | `Q` | `Y` (North) |
| Execute (priority) / Interact & Stairs | `E` | D-Pad Up |
| Heal Flask | `R` | `X` (West) |
| Debug Keys | `F1` Reset · `F2` Cycle Bag Weight · `F3` Toggle Off-Hand Shield · `F4` Preview Roll Tier (`Light`/`Medium`/`Heavy`/`Auto`, `F1`/`F2` clears) | — |

---

## 3. Must-Read References (Do Not Duplicate, Read On Demand)

- **Global Hard Rules**: `AGENTS.md` (read first!).
- **Specs & Architecture**:
  - `docs/roadmap.md` — Phase plan & acceptance gates.
  - `docs/architecture/overview.md` & `docs/architecture/subsystems.md` — Layered `asmdef` & subsystem contracts.
  - `docs/specs/phase1a_combat.md` & `docs/specs/phase1c_combat_design.md` — Current dual-weapon/enemy frame tables, backstab/execution spec, and Demo acceptance guide.
  - `docs/specs/pixel_pipeline.md` & `docs/specs/palette_waldgeist.md` — Visual grid & 39-color HEX table.
  - `.agents/skills/pixelsoul-3d-art-pipeline/SKILL.md` — End-to-end Blender → Waldgeist quantization → Mixamo Humanoid → Unity import & verification workflow.

### Non-Negotiable Red Lines
1. **Pixel Grid**: `960×540` virtual resolution, `PPU = 64`, off-screen `RT = 256×256` (`R8G8B8A8_UNORM`, `Point`, `Compression = None`, no MipMaps/AA), `RigOrthoSize = 2.0f`, `Quad = (±4, 4, 1)` (flip `Quad.scale.x` only — never rotate the 3D rig).
2. **Palette Discipline**: All shaders, lighting, VFX, tilemaps, and UI strictly use the 39 colors in `docs/specs/palette_waldgeist.md` (1px outline/fog `#0B1016`, blade/highlight `#E3DDD1`, antique gold `#A6884A`, soul-flame teal `#3B6D62`).
3. **Architecture**: Strict unidirectional `asmdef`: `Core → Data → Gameplay → (Presentation | UI) → App`. `Gameplay` must never reference 3D rigs, `RenderTexture`, shaders, `AudioSource`, or UI.
4. **Determinism & Hitstop**: Combat frames driven by 12 FPS C# FSM (never FBX `AnimationEvent` or `Animator` transitions). Use entity-local hitstop, never `Time.timeScale = 0`.
5. **Data & Verticality**: `*DataSO` assets are read-only at runtime. Boss rooms stay strictly flat. Jump height is permanently decoupled from bag weight.

---

## 4. Windows / Tuanjie 1.11.2 Engineering Gotchas

- **C# 9.0 Language Ceiling**: Tuanjie `1.11.2` / Unity `2022.3` compiles with C# 9.0. Do **not** use file-scoped namespaces, `global using`, primary constructors, `required`, or C# 10+ syntax.
- **Component Size**: Keep new/edited scripts modular (`<= 350` lines per file).
- **UI Assembly**: `PixelSoul.UI` currently renders via IMGUI (`OnGUI`) and does **not** reference `UnityEngine.UI` (`uGUI`). Verify `PixelSoul.UI.asmdef` before adding UI dependencies.
- **No Offline `mono.exe` / PowerShell Reflection**: Running `mono.exe`, NUnit CLI, or PowerShell `[Reflection.Assembly]::LoadFrom(...UnityEngine...)` in Windows sandboxes crashes with `0xC0000142`. Always run EditMode tests and check compiler diagnostics via Tuanjie Editor (or Unity MCP `run_tests` / `read_console`).
- **Tuanjie `AnimatorController` Cache Pitfall**: When adding/modifying states in `AC_Hero_StraightSword.controller` via editor scripts, always call `EditorUtility.SetDirty(sm)` + `AssetDatabase.SaveAssets()`, and verify `sm.states.Length` in Tuanjie RAM *after* script domain reload so stale in-memory state machines never silently fall back to `Idle`.
- **Git & Meta Hygiene**: Never break existing `.meta` GUIDs. When adding/moving assets under `Assets/`, ensure Tuanjie refreshes `.meta` files before committing. Update `PixelSoul.Tests.EditMode` whenever changing gameplay logic.

---

## 5. Available Raw Art Assets (`D:\UnityProjects\美术素材`, Read-Only)

> **Never modify or delete source files under `D:\UnityProjects\美术素材`.** Copy/export processed outputs into `Assets/_Project/Art/`.

- **Mixamo Animation Packs** (all 25 player & humanoid combat states already wired):
  - `Animation/Pro Sword and Shield Pack/`, `Animation/Great Sword Pack/`, plus `Stand To Roll.fbx`, `Drinking.fbx`, `Crouch Walk Forward.fbx`, `Stabbing.fbx`, `Stunned.fbx`, `Getting Up.fbx`.
  - Managed via `.agents/skills/pixelsoul-3d-art-pipeline/examples/male_knight_manifest.json` (`25` states / `48` clips verified).
- **3D Character & Equipment Packs** (ready for Phase 1C-6 new enemies/mini-boss via `pixelsoul-3d-art-pipeline`):
  - `Universal Base Characters[Standard]/`
  - `Modular Character Outfits - Fantasy[Standard]/` (Knight / Ranger / Peasant outfits)
  - `Weapons/`
- **Environment & 2D Pixel Packs** (`D:\UnityProjects\美术素材\新建文件夹\` — **primary input for Phase 1C-5**):
  - `Pixel Crawler - Free Pack` (2D dungeon tiles, walls, wooden bridges, torches, props, icons — **must be batch-quantized to Waldgeist 39 colors** with `Point`, `Compression = None`, no MipMaps, aligned to `PPU = 64` or clean integer pixel scale before use)
  - `KayKit_Dungeon_Pack_1.1_FREE`, `kenney_graveyard-kit_5.0`, `kenney_modular-dungeon-kit_1.0`
  - `Tiny Swords (Free Pack)`, `Tiny RPG Character Asset Pack 01 v2.0`

---

## 6. Next Batches for Phase 1C (Playable 2D Soulslike Demo)

The user's goal is to **finish dungeon art/lighting and build a genuinely fun 3–5 minute playable 2D Soulslike demo** *before* moving to Phase 2 (Fog/Extraction/Bag Risk) and Phase 3 (Black Market Shop).

- **Track 1 (`1C-1` through `1C-4`) — DONE (`ffb4f5a`)**: Combat feel, VFX, 21 SFX cues, dual-weapon frame tuning, stealth backstab, extended stagger/parry windows, execution with full knockdown/get-up & knockdown protection.
- **Immediate Next Batch — Track 2 (`1C-5`: Dungeon Environment Art, Waldgeist Tilemap & 2D Lighting)**:
  1. Inspect `D:\UnityProjects\美术素材\新建文件夹\Pixel Crawler - Free Pack` (and confirm with user before creating/modifying files).
  2. Write a reproducible palette-quantization step (Python/Pillow or Editor tool) converting selected dungeon floor/wall/platform/prop sprites strictly to the **Waldgeist 39-color palette** (`Assets/Art/Palettes/waldgeist.hex`), imported with `Point`, `Compression = None`, `MipMaps = Off`, integer-aligned to the `960×540` / `PPU = 64` virtual pixel grid (e.g., 16px source tiles at `PPU = 16` or crisp nearest-neighbor `2×`/`4×` into `PPU = 64` — confirm tile scale against character height ~`1.5u`–`1.8u` so characters never look tiny or giant!).
  3. Build a **one-screen vertical dungeon slice** first (upgrading `Sandbox_Vertical.scene` or a dedicated art test slice) with:
     - Background low-contrast stone/arch silhouettes (`#0B1016` / deep slate tones, never competing with character `#E3DDD1` highlights or blade arcs).
     - Midground crisp stone floor, walls, clearly readable one-way wooden bridge edges, and stair portals.
     - URP 2D lighting: cool dark ambient + warm antique-gold `#A6884A` wall torches and soul-flame teal `#3B6D62` accents, verifying in Play Mode that enemy telegraphs, weapon flashes, and one-way ledges stay 100% readable in dark areas.
     - Pixel-grid verification: zero tile seams, zero sub-pixel shimmer during camera follow, `0` Console errors, and full `PixelSoul.Tests.EditMode` pass.
- **Following Batch — Track 3 (`1C-6`: Enemy Variety, Flat-Arena Mini-Boss & `Demo_RuinKeep.scene`)**:
  1. Build 1–2 additional enemy archetypes via `pixelsoul-3d-art-pipeline` (e.g., Heavy Knight mini-boss on a strictly flat arena reusing fast/slow slashes + telegraphed slam with a 15-frame heal punish window; optional Crossbow/Ranger skirmisher).
  2. Compose `Assets/_Project/Scenes/Demo_RuinKeep.scene` (3–5 min vertical-slice route per `docs/specs/phase1c_combat_design.md` §10: entry checkpoint → back-turned sentinel stealth/duel → courtyard + wooden one-way bridge air/plunge encounter → stairs shortcut → flat-ground mini-boss room → victory/reset).
  3. Replace/upgrade the raw debug overlay with a clean Waldgeist-styled diegetic/pixel HUD (HP, SP, Flasks, Active Weapon/Shield, Boss Bar) while keeping the debug telemetry toggleable (`F1`–`F4`).
