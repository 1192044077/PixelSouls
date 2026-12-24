# PixelSoul 3D→2D Art Pipeline — Verified Technical Gotchas

Distilled from live production trials on Quaternius Modular Characters + Mixamo Animation Packs + Weapon `.blend` props in **Blender 5.3.1** and **Tuanjie `1.11.2` (Unity `2022.3.62t19` / URP `14.2.0-t1`)**.

---

## 1. Blender 5.x & Quaternius Modular Character Gotchas

1. **Blender 5.x Layered Actions (`act.fcurves` Removed)**:
   - Accessing `action.fcurves` raises `AttributeError` in Blender 5.x.
   - Always sample bone kinematics by iterating frames with `scene.frame_set(f)` and reading `arm.matrix_world @ pose_bone.matrix` (or `.head`).
2. **Outfit Re-Parenting Orientation (`180°` Backwards Trap)**:
   - Quaternius `Universal Base Characters` and `Modular Character Outfits` both import with `Armature.rotation_euler.z = pi` and `mesh.matrix_parent_inverse = Identity`.
   - When re-parenting outfit meshes onto the base armature, **always** set `mesh.matrix_parent_inverse = Matrix.Identity(4)`, zero `location` and `rotation_euler`, set `scale = (1, 1, 1)`, and repoint the `ARMATURE` modifier to the base armature. Using `base_arm.matrix_world.inverted()` rotates armor `180°` backwards.
3. **Unscaled Shape Keys Corrupt Rescaled Outfits**:
   - Quaternius modular outfits carry body-shape `shape_keys`. Uniformly transforming mesh data (`mesh.transform(...)`) to normalize hero height to `1.60m` without clearing or scaling shape keys causes severe collar/glove distortion in Unity. Clear shape keys (`obj.shape_key_clear()`) before scaling fixed-proportion rigs.
4. **Covered Base-Skin Trimming**:
   - Never hardcode female world-Z cutoffs on male or differently proportioned rigs.
   - Protect vertex groups belonging to `neck_01` (+ `Head` subtree) and `hand_l` / `hand_r` (+ finger subtrees, weight threshold `> 0.23`), or test multi-pose BVH occlusion, then delete covered body faces and isolated vertices so bare skin never pokes through armor during slashes or rolls.
5. **Rigid Headgear Export Convention (`HeadSocket`)**:
   - Quaternius hero world forward in Blender is `+Y`. When exporting a rigid helmet/hood centered on `head_world = base_arm.matrix_world @ base_arm.data.bones['Head'].head_local` with `axis_forward='-Z', axis_up='Y', bake_space_transform=True`, transform relative vertex offsets as `(-rel.x, -rel.y, rel.z)` so the headgear faces Unity `+Z` cleanly under `HeadSocket`.
6. **Gothic-Pale Skin Quantization Subset**:
   - Full 39-color quantization maps warm light skin tones onto Waldgeist mustard/ochre (`#A6884A` / `#906C30`).
   - Restrict base skin quantization to 1-based Waldgeist indices `[4, 5, 6, 8, 9, 14, 15, 21, 22, 23, 24, 30]` with `desaturate = 0.30` and `darken = 0.95` to get clean gothic alabaster/ash tones (`#BDBBAE`, `#AF9E94`, `#907C75`).

---

## 2. Mixamo Humanoid & Unity Root Motion Gotchas

1. **Character Runs Out of `RigCamera` and Vanishes (`lockRootPositionXZ`)**:
   - Non-in-place Mixamo clips contain `~2.4m–3.6m` horizontal `Hips` travel.
   - If `ModelImporterClipAnimation.lockRootPositionXZ = true` (`Bake Into Pose` ON) while `Animator.applyRootMotion = false`, Unity bakes that `3m` travel directly into visual `Hips` motion and the character walks out of the `4m × 4m` (`OrthoSize = 2.0`) `RigCamera` frustum!
   - **Mandatory Fix**: Set `lockRootPositionXZ = false` and `keepOriginalPositionXZ = false` (while keeping `lockRootRotation = true` and `lockRootHeightY = true`) + `Animator.applyRootMotion = false`. Unity extracts XZ translation into root motion and discards it, pinning the character cleanly at `(0, 0)`.
2. **Reversed Forward/Backward Filename Numbering Across Packs**:
   - In `Pro Sword and Shield Pack`, `sword and shield run.fbx` is forward (`-2.90m`) and `run (2).fbx` is backward (`+2.34m`).
   - In `Great Sword Pack`, `great sword run.fbx` is **backward** (`+1.93m`) and `great sword run (2).fbx` is **forward** (`-2.62m`)!
   - Always validate forward travel via `Hips` ΔY in Blender rather than trusting Mixamo filenames.
3. **Hidden Jump-Slashes, Crouch-Slashes, Pommel Pushes & Swapped Block Clips**:
   - `sword and shield attack.fbx` leaps `1.41m` into the air (unsuitable for grounded heavy slash).
   - `sword and shield slash (5).fbx` is a **crouching slash** (`hipsZ = 0.449m` vs standing Idle `0.881m`), causing an abrupt squat snap! Always enforce `|startHipsZ - idleHipsZ| <= 0.12m` and `|endHipsZ - idleHipsZ| <= 0.12m` on grounded attacks and runs (and `hipsZ >= 0.65m` on braced guard holds); use standing overhead heavy chop `sword and shield attack (4).fbx` (`hipsZ = 0.881m → 0.883m`).
   - `great sword attack.fbx` is a short `2.04m`-arc pommel shove (unsuitable for heavy blade cleave; use full-blade `great sword slash (4).fbx` or `slash (3).fbx`).
   - `great sword blocking.fbx` is a 16-frame raise onset (`Parry`), whereas `great sword blocking (2).fbx` is the 30-frame sustained horizontal blade guard (`Guard`).
4. **Keep `Animator` on the FBX Root (`Model`)**:
   - Moving `Animator` onto an outer wrapper GameObject invalidates Humanoid Avatar bone paths (`Armature/...` vs `Model/Armature/...`). Keep `Animator` on `Model` (`localRotation = (0, 90, 0)` to face `+X`), with `cullingMode = AlwaysAnimate`.

---

## 3. Unity URP Off-Screen Rendering & Asset Pipeline Gotchas

1. **1-Frame Rigid Socket Detachment (`forceMatrixRecalculationPerRender`)**:
   - `PixelAnimatorStepper` disables automatic `Animator` and `Camera` updates and steps via `rigAnimator.Update(dt); rigCamera.Render();`.
   - Unity's `SkinnedMeshRenderer` caches GPU bone matrices **once per main-loop frame** by default (`forceMatrixRecalculationPerRender == false`). If `ForceRefresh()` renders twice in the same Unity frame (e.g., `Equip()` followed immediately by `PlayAction()`), rigid child sockets (`HeadSocket`, `WeaponSocket_R`, `ShieldSocket_L`) jump to the new pose while all `SkinnedMeshRenderer` meshes render with stale previous-call matrices!
   - **Critical Note**: `forceMatrixRecalculationPerRender` is **NOT serialized** into `.prefab` YAML. It **must** be enabled at runtime inside `PixelAnimatorStepper` (`Awake` / `Configure`) alongside `updateWhenOffscreen = true`.
2. **In-Place `RenderTexture` Resizing Without Warnings or GUID Loss**:
   - Never recreate `RT_PlayerPixel.renderTexture` from scratch. Check if `width`, `height`, `antiAliasing`, `useMipMap`, or `autoGenerateMips` actually differ from target constants; only then call `if (rt.IsCreated()) rt.Release();` before mutating properties (mutating `useMipMap` on an already-created RT logs `Setting mipmap mode of already created render texture is not supported!`).
3. **2D Tiled Sprite `FullRect` Warning**:
   - Any sprite under `Assets/_Project/Art/2D/` used with `SpriteDrawMode.Tiled` logs a Console warning unless `PixelAssetPostprocessor` sets `TextureImporterSettings.spriteMeshType = SpriteMeshType.FullRect`.
