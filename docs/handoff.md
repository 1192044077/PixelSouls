# PixelSoul — External Agent Handoff Brief (Phase 1C)

> **Purpose**: Fast, high-signal onboarding document for GPT / Codex sessions taking over **Phase 1C (Playable 2D Soulslike Demo Polish)**.
> **Rule #1 (`AGENTS.md` §4)**: Before modifying any code, assets, scenes, or packages, **present a concrete plan + file list and wait for explicit user approval**.

---

## 1. Current Verified Baseline

- **Engine**: Tuanjie `1.11.2` (Unity `2022.3.62t19`) + URP `14.2.0-t1` (`Universal 2D`).
- **Reference baseline**: `710fcb0` on `master` added this handoff after gameplay commit `f48bb24`. Check the current HEAD before starting a batch.
- **Recorded baseline**: **`167 / 167` EditMode tests PASSED**, **0 Console Errors / 0 Warnings**. Record fresh results for each implementation batch.
- **Completed Milestones**:
  - **M0**: Full layered `asmdef` architecture (`Core → Data → Gameplay → Presentation | UI → App`), `AGENTS.md`, GDD/Architecture/Specs docs.
  - **Phase 1A**: 12 FPS deterministic C# combat FSM, Straight Sword + Greatsword dual-weapon loadouts, decoupled off-hand Wooden Shield (blocks with shield if equipped, weapon-blocks if unequipped), Ruin Sentinel AI, `RigStudioPool`, `Sandbox_Combat.scene`, and codified 3D→2D art pipeline skill (`.agents/skills/pixelsoul-3d-art-pipeline/SKILL.md`).
  - **Phase 1B**: Weight-decoupled jump (`0%/50%/100%` load identical `9.2` launch / `1.672u` peak), one-way platforms + `S+W/K` drop-through, stairs portal (`IInteractable`), enemy anti-cheese AI (`RangedThrow` + `RetreatToAnchor` + `IsBossFlatArenaOnly`), `Sandbox_Vertical.scene`.
  - **Phase 1C-1 (`f48bb24`)**:
    - Fixed run blur / sub-pixel jitter (`RigidbodyInterpolation2D.Interpolate` + `PixelQuadController` `[DefaultExecutionOrder(55)]` snapping `VisualQuad` to `1/64` pixel grid + `PixelCameraFollow2D` `[DefaultExecutionOrder(60)]`).
    - Smooth animation crossfade (`CrossFadeInFixedTime`), single-swing `Attack_Light_02`, `SwapWeaponState` (`Sheath → swap → Draw`).
    - Reworked Heavy Attacks (Straight Sword stepping lunge-slash, Greatsword overhead spin cleave).
    - Split airborne combat: `AirAttackState` (1 midair slash per jump on Light) vs `PlungeAttackState` (Dark-Souls overhead dive on Heavy).
    - Crouch + `CrouchWalk` (Unity Muscle-Space 1D `BlendTree` in `AC_Hero_StraightSword` + `AOC_Hero_Greatsword`) + reduced unalerted enemy detection (`3.6u` front / `1.6u` back vs `7.5u` normal).

---

## 2. Playable Scenes & Controls (Scheme A)

- **Flat Combat Sandbox**: `Assets/_Project/Scenes/Sandbox_Combat.scene`
- **Vertical & Stealth Sandbox**: `Assets/_Project/Scenes/Sandbox_Vertical.scene` (Ruin Sentinel spawns facing away from player to test crouch-stealth approach + elevated platforms + stairs).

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
| Interact / Stairs | `E` | D-Pad Up |
| Heal Flask | `R` | `X` (West) |
| Debug Keys | `F1` Reset · `F2` Cycle Bag Weight · `F3` Toggle Off-Hand Shield · `F4` Preview roll tier (Light / Medium / Heavy / Auto, F1 or F2 clears) | — |

---

## 3. Must-Read References (Do Not Duplicate, Read On Demand)

- **Global Hard Rules**: `AGENTS.md` (read first!).
- **Specs & Architecture**:
  - `docs/roadmap.md` — Phase plan & acceptance gates.
  - `docs/architecture/overview.md` & `docs/architecture/subsystems.md` — Layered `asmdef` & subsystem contracts.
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
- **Git & Meta Hygiene**: Never break existing `.meta` GUIDs. When adding/moving assets under `Assets/`, ensure Tuanjie refreshes `.meta` files before committing. Update `PixelSoul.Tests.EditMode` whenever changing gameplay logic.

---

## 5. Available Raw Art Assets (`D:\UnityProjects\美术素材`, Read-Only)

> **Never modify or delete source files under `D:\UnityProjects\美术素材`.** Copy/export processed outputs into `Assets/_Project/Art/`.

- **Mixamo Animation Packs**:
  - `Pro Sword and Shield Pack/` & `Great Sword Pack/` (already wired via `.agents/skills/pixelsoul-3d-art-pipeline/examples/male_knight_manifest.json`).
  - Sources now live under `Animation/`. Both loadouts use `Stand To Roll.fbx`, `Drinking.fbx`, and `Crouch Walk Forward.fbx`. Roll and Heal retain their historical asset paths for GUID stability. See the [motion and execution notes](specs/phase1c_combat_design.md).
- **3D Character & Equipment Packs** (for new enemies, bosses, NPCs via `pixelsoul-3d-art-pipeline`):
  - `Universal Base Characters[Standard]/`
  - `Modular Character Outfits - Fantasy[Standard]/` (Knight / Ranger / Peasant outfits)
  - `Weapons/`
- **Environment & 2D Pixel Packs** (`D:\UnityProjects\美术素材\新建文件夹\`):
  - `Pixel Crawler - Free Pack` (2D dungeon tiles, props, icons — quantize to Waldgeist 39 colors before use)
  - `KayKit_Dungeon_Pack_1.1_FREE`, `kenney_graveyard-kit_5.0`, `kenney_modular-dungeon-kit_1.0`
  - `Tiny Swords (Free Pack)`, `Tiny RPG Character Asset Pack 01 v2.0`

---

## 6. Recommended Next Tracks for Phase 1C (Playable 2D Soulslike Demo)

The user's current goal is to **polish animation, art assets, and game feel to build a genuinely fun playable 2D Soulslike demo** *before* moving to Phase 2 (Fog/Extraction/Bag Risk) and Phase 3 (Black Market Shop).

Use the [Phase 1C combat and Demo acceptance guide](specs/phase1c_combat_design.md) for baseline frame data, playtest cases and proposed batches. Track 1 spans 1C-2 through 1C-4, Track 2 maps to 1C-5, and Track 3 maps to 1C-6. Finish the sound-on and muted comparisons in both sandboxes before changing weapon balance. Confirm the file list and tests with the user before each implementation batch.

1. **Track 1 — Combat Feel & Juice (Highest ROI)**:
   - Pixel-crisp hit sparks, guard/parry flashes, weapon swing trails (Waldgeist palette `#E3DDD1` / `#A6884A` / `#3B6D62`), and pixel-snapped micro screen shake in `Presentation` (driven purely by existing C# combat events).
   - Stealth backstab / unaware critical damage bonus (building directly on Phase 1C-1 crouch stealth).
   - 1C-2B adds 21 original mono PCM cues in `Assets/_Project/Audio/SFX/`. Both scene builders bind `CombatSfx.asset` to each actor. Change per-actor volume on `CombatAudioPresenter` or mute the Game view for comparison. Swing audio follows the active frame, defender reactions follow one resolved damage result, and recovery audio requires consuming a flask. Footsteps follow distance travelled. F1 clears active sounds and effects.
   - Check straight sword vs greatsword wind, parry vs guard break, interrupted healing, silent invulnerable rolls and recovery after a finishing hit. Keep balance changes for 1C-3.
   - Playtest the three roll speeds, overlap exit, 15-frame Heal and the dedicated crouch walk cycle.
2. **Track 2 — Dungeon Environment Art & Lighting**:
   - Batch-quantize `Pixel Crawler - Free Pack` tiles & props to the Waldgeist 39-color palette (`Point`, `Uncompressed`, `PPU=64` or clean integer-scaled grid).
   - Replace untextured greybox quads with layered dungeon floor/walls, one-way wooden bridges, torches (`#A6884A` / `#3B6D62` 2D lights), and parallax silhouettes.
3. **Track 3 — Enemy Roster & Playable Demo Level (`Demo_RuinKeep.scene`)**:
   - Build 1–2 additional enemy archetypes using `pixelsoul-3d-art-pipeline` (e.g., Ranger/Crossbow skirmisher, Heavy Knight mini-boss on a flat arena).
   - Compose a 3–5 minute vertical-slice level combining stealth approach, vertical shortcut (one-way platforms + stairs), bonfire/reset checkpoint, and flat-ground boss fight, plus a clean diegetic/pixel HUD replacing the raw debug overlay.
