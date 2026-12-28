# PixelSoul 3D→2D 像素管线与 URP 双渲染器规格

> 全局色板 39 色与功能分区见 [palette_waldgeist.md](palette_waldgeist.md)；3D 建模量化与 Mixamo 实操流程见 [.agents/skills/pixelsoul-3d-art-pipeline/SKILL.md](../../.agents/skills/pixelsoul-3d-art-pipeline/SKILL.md)。

## 1. 像素网格与投影参数（硬约束）

| 参数项 | 强制设定值 | 说明 |
| :--- | :--- | :--- |
| **虚拟分辨率** | `960 × 540` | `Pixel Perfect Camera` 锁整数网格（1080p = 2×、4K = 4×） |
| **全局 PPU** | `64` | 1 Unity 单位 = 64 像素；地砖 `32×32` 或 `64×64` |
| **主角 3D 身高** | 约 `1.6` 单位 | 投影后约 `102px` |
| **离屏 RenderTexture** | `256 × 256` | `R8G8B8A8_UNORM`、Depth ≥16bit、`Point`、`AA = None` |
| **RigCamera 正交 Size** | `2.0` | $\text{Size} = 256 / (2 \times 64) = 2.0$ |
| **2D 投影 Quad 缩放** | `(±4, 4, 1)` | 等于 `Ortho Size × 2`；转身只翻 `Quad.scale.x`，严禁旋转 3D 模型 |
| **像素导入规范** | `Point / Compression=None / No MipMaps` | 由 `PixelAssetPostprocessor` 自动锁定；Aseprite 资产用 `Indexed` 模式 |

## 2. URP 双渲染器与图层隔离

- `Universal 2D` 默认 `Renderer2D` 会忽略 3D 方向光，必须使用双渲染器：
  - `Assets/Settings/UniversalRP.asset` → `Renderer List`：`0` 号槽为 `Renderer2D`（Default），`1` 号槽为 `URP_3D_RigRenderer`（`Universal Renderer Data`）。
- 自定义图层 **`PixelRig`**：
  - 主 2D 相机 `Culling Mask` **取消勾选 `PixelRig`**。
  - 离屏 `RigCamera`（挂在 `RigStudioPool` 槽位内，X 轴按固定间距隔离防穿帮）：`Orthographic Size = 2.0`、`Renderer = URP_3D_RigRenderer`、`Background = (0,0,0,0)`、`Culling Mask = 仅 PixelRig`、`Allow MSAA = Off`。
  - 离屏 3D 方向光仅照射 `PixelRig`；3D 角色与武器禁用平滑 PBR（改用 `Unlit` 或硬边阶梯着色），贴图统一色板 UV 映射到 `Assets/Art/Palettes/waldgeist.png`。

## 3. 运行时驱动约定（真实实现在 `Scripts/Presentation/PixelRig/`）

- **12 FPS 抽帧与局部顿帧**：`PixelAnimatorStepper` 关闭 `Animator` 与 `RigCamera` 自动更新，按 12 FPS 步进并响应局部 `HitstopClock`；切招瞬间调用 `ForceRefresh()` 消除视觉延迟。
- **武器与独立副手**：右手 `WeaponSocket_R`、左手 `ShieldSocket_L`（与单手武器解耦，双手武器仅隐藏副手盾），由 `WeaponVisualEquiper` 挂载、递归设置 `PixelRig` 层并切 `AnimatorOverrideController`。
- **轮廓与刀光**：投影 `Quad` 材质带 1px `#0B1016` 外描边与 `#E3DDD1` 受击闪白参数；刀光严禁使用 3D `TrailRenderer`，统一由 2D `SlashVfxPresenter` 驱动。
