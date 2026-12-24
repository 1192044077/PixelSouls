---
name: pixelsoul-3d-art-pipeline
description: >-
  Builds, quantizes, imports, calibrates, and verifies 3D-to-2D off-screen pixel-art
  humanoid characters, modular armor/headgear, weapons, decoupled off-hand shields,
  and Mixamo Humanoid animation sets for PixelSoul (960x540, PPU=64, RT=256x256,
  Waldgeist 39-color palette). Use whenever adding, replacing, recoloring, or tuning
  3D character rigs, weapons, shields, headgear, or Mixamo combat animations.
---

# PixelSoul 3D→2D Pixel Art Pipeline

Standard manifest-driven workflow for turning external 3D character/outfit/weapon sources (`D:\UnityProjects\美术素材`, strictly read-only) into verified Unity URP off-screen `256×256` (`PPU = 64`) pixel-art prefabs and Humanoid controllers.

Before running or modifying any pipeline step, read [pipeline_gotchas.md](./references/pipeline_gotchas.md) for mandatory Blender 5.x, Mixamo root-displacement, Quaternius armature, and Unity GPU skinning rules.

## Hard Invariants

1. **Global Grid**: `960×540` virtual resolution, `PPU = 64`, `RT = 256×256` (`Point`, `Uncompressed`, no MipMaps, no AA), `RigOrthoSize = 2.0`, `Quad = (±4, 4, 1)`. Flip `Quad.scale.x` only—never rotate the 3D rig.
2. **Palette Discipline**: Quantize all character textures and map all rigid weapon/shield/headgear UVs exclusively to `Assets/Art/Palettes/waldgeist.png` / `waldgeist.hex` (39 colors).
3. **Decoupled Equipment Sockets**:
   - `WeaponSocket_R` under `hand_r`: main-hand 1H/2H weapon only.
   - `ShieldSocket_L` under `hand_l`: independent optional off-hand shield (never bound to 1H weapon prefabs; suppressed via `WeaponVisualEquiper.SetOffhandSuppressed(true)` when wielding 2H weapons).
   - `HeadSocket` under `Head`: rigid modular helmet/hood centered on `Head` bone pivot.
4. **GUID & Reference Safety**: Never call `AssetDatabase.DeleteAsset` on `AnimatorController` / `AnimatorOverrideController` and never recreate existing `.prefab` or `.renderTexture` files from scratch. Always update controllers in-place and edit prefabs via `PrefabUtility.LoadPrefabContents`.
5. **Pre-Action Confirmation (`AGENTS.md` §4)**: Always inspect raw candidate FBX/Blend assets read-only first, report the manifest/clip selections and file change list to the user, and wait for explicit approval before generating or importing assets.

---

## Standard 4-Step Procedure

### Step 1: Inspect Source Assets & Define Manifest (Read-Only First)
1. Start from [male_knight_manifest.json](./examples/male_knight_manifest.json) and create or update a character/equipment JSON manifest.
2. For new Mixamo animations, measure candidate clips in headless Blender before mapping:
   - **Run clips**: verify forward `Hips` displacement (`ΔY < -0.05m` in Mixamo `-Y` forward space); reject backward runs.
   - **Grounded attacks**: verify `hipsJump` and `bothFeetLift` stay below `maxJumpM` (reject unintentional jump-slashes), verify standing posture continuity `|startHipsZ - idleHipsZ| <= 0.12m` and `|endHipsZ - idleHipsZ| <= 0.12m` (reject crouch attacks like `slash (5)`), and verify `handArc >= 3.0m` (reject short pommel pushes).
   - **Guard / Parry**: distinguish sustained hold clips (`Guard` / `Guard_Shield`) from short onset clips (`Parry` / `Parry_Shield`) using mid-frame wrist elevation and start-to-end pose delta.

### Step 2: Run Headless Blender Asset Builder & QA
Run [build_pixel_art_assets.py](./scripts/build_pixel_art_assets.py) in an isolated background Blender 5.x process (never inside an open interactive Blender session):

```powershell
& 'D:/Steam/steamapps/common/Blender/blender.exe' --background --python-exit-code 1 --python .agents/skills/pixelsoul-3d-art-pipeline/scripts/build_pixel_art_assets.py -- --manifest .agents/skills/pixelsoul-3d-art-pipeline/examples/male_knight_manifest.json
```

Verify exit code `0`, zero BVH pose intersections, all clip QA checks passing, and non-empty exported `.fbx` / `.png` outputs.

### Step 3: Import, Build Prefabs & Wire Controllers via Unity MCP
Do **not** ask the user to click Unity menus manually. Use `unityMCP` directly:
1. Call `refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)`.
2. Call `execute_menu_item(menu_path="PixelSoul/Art Pipeline/1. Configure Imported Art & Build Hero Prefabs")` (or invoke `PixelArtPipelineTool.ConfigureFromManifest(manifestPath)` via `execute_code`).
3. If testing in `ArtPipeline_HeroVerify.scene`, save any dirty scenes first, then call `execute_menu_item(menu_path="PixelSoul/Art Pipeline/2. Rebuild Real Hero Verify Scene (Silent)")`.

### Step 4: Mandatory Automated Acceptance via Unity MCP
Before reporting completion:
1. **Console Gate**: `read_console(types=["error", "warning"])` must return **0 Errors and 0 Warnings**.
2. **Asset & Idempotency Gate**: Re-run Step 3 once and verify via `execute_code`:
   - `Animator.avatar != null && Animator.avatar.isValid && Animator.isHuman`
   - Every state in `AC_Hero_StraightSword.controller` and every override in `AOC_Hero_Greatsword.overrideController` has a non-null `AnimationClip`.
   - `RT_PlayerPixel` is `256×256`, `FilterMode.Point`, `antiAliasing == 1`, `useMipMap == false`.
   - Zero null `sharedMaterials` on all `SkinnedMeshRenderer` and prop `MeshRenderer` components, and zero duplicate socket/headgear children.
3. **Live URP RenderTexture Gate**: Enter Play Mode via `manage_editor(action="play")`, step key states (`Idle`, `Guard_Shield`, unshielded `Guard`, `Attack_Heavy`, 2H `Idle`/`Attack_Heavy`) via `PixelAnimatorStepper.ForceRefresh`, read back `RT_PlayerPixel` to confirm zero 1-frame socket detachment and zero `256×256` border clipping, then exit Play Mode (`manage_editor(action="stop")`).
4. **Regression Test Gate**: Run `run_tests(mode="EditMode")` + `get_test_job` and confirm 100% pass.
