# PixelSoul — 当前交接（Phase 1C-7A-R1.1 / R1.2）

> 全局红线与文档路由见根目录 [AGENTS.md](../AGENTS.md)（不在此重复）。历史里程碑（M0 → 6E）见 `git log`。

## 1. 当前工作区状态

- **Git 基线**：分支 `master`，`HEAD = 06e9048`（Phase 1C-6E）。**R1 与 R1.1 / R1.2 全部在本地未提交**，等待试玩验收后统一提交（含配套 `.meta`）。
- **暂留未跟踪旧素材**：`Ladder`、`ClimbRope`、`Coil`、`Hatch`、`RopeHold` 已解除引用但按用户要求暂留，请勿误绑。
- **本轮范围外**：宝箱、独立拉杆、陷阱、重新打包 Windows Demo（现有 `Builds/Windows/PixelSoulDemo.exe` 仍为 6E）。请在团结编辑器直接打开 `Assets/_Project/Scenes/Demo_RuinKeep.scene` 试玩；路线、坐标与验收项见 [docs/specs/phase1c_keep.md](specs/phase1c_keep.md)。

## 2. 本轮已完成变更（待试玩验收）

- **R1.1（攀爬 / 铁链 / 地形）**：保留 4 条常设链 + 2 条顶部放下捷径链，移除普通绳、滑降与 `RopeHold` 状态；铁链靠右侧石沿，格栅与路面齐平；`ClimbTop` 抬升后迈步站稳再恢复武器；去除 `CellThreshold`、`VaultThreshold`、`WestSpur` 凸起，补平原普通绳口。
- **R1.2（四层哥特背景与 2D 光影重构）**：以 `DungeonArtImporter.KeepSky.cs` / `.Keep.cs` / `.KeepUpper.cs`、`DemoRuinKeepSceneBuilder.Background.cs` 与 `PixelParallaxLayer.cs`（`[DefaultExecutionOrder(70)]` + `1/64u` 整数像素微视差）彻底重构 `Demo_RuinKeep` 背景与光影：单一连续无缝星夜/唯一明月/周期远山松林 + `4u (256px)` 整数柱网四层要塞；移除 9 盏无光源幽灵点光、全点光切换为 `Multiply` 柔和衰减 + `Renderer2D` 全分辨率光照（`m_LightRenderTextureScale = 1`），并重构聚簇暗苔与地砖苔藓消除闪烁。
- **Console 渲染报错排查**：`Deck` 开启 `Chunk` 时会在 `GameView` 首次剔除报 `GetTransformInfoExpectUpToDate`；改为 `Individual` 后连续两次生成、重开、重绘与进出 Play 均未复现（整机冷启动首次重绘待实测复核）。
- **验证基线**：EditMode **`280 / 280`**（含新增全量 `Keep_*.png` 39 色与无缝结构单测），Console `0` 错误 / `0` 警告；重载后 `27` 状态 / `27` 覆盖无空片段；双武器采样 98 帧 RT 无边缘裁切；分段物理模拟已覆盖双向落地、脱离、受击、三档负重同跳高、捷径/铁闸/雾门/魂火与整局复原（未做实体手柄连续通关）。
- **验收重点**：攀爬手脚接触、翻顶站稳后拔武器、断桥可读性、上下层移动镜头，以及冷启动首次 `GameView` 重绘。

## 3. Windows / Tuanjie 1.11.2 工程避坑

- **C# 9.0 上限**：禁用 file-scoped namespace、`global using`、primary constructor、`required` 等 C# 10+ 语法。
- **UI 程序集**：`PixelSoul.UI` 当前基于 IMGUI（`OnGUI`），锚定到 `Camera.main.pixelRect`（`960×540`），未引用 `UnityEngine.UI`。
- **禁止离线跑 `mono.exe` / PowerShell 反射加载 Unity DLL**：Windows 沙箱下会以 `0xC0000142` 崩溃；编译检查与单测一律走团结编辑器或 Unity MCP（`run_tests` / `read_console`）。
- **`AnimatorController` 内存缓存坑**：用脚本改 `AC_Hero_StraightSword.controller` 后务必 `EditorUtility.SetDirty(sm)` + `AssetDatabase.SaveAssets()`，并在域重载后核对 `sm.states.Length`。
- **生成器同步**：`PixelSoul/Phase 1C/Build Demo Ruin Keep` 会重写 `Demo_RuinKeep.scene`，调整地图布局必须同步 `DemoRuinKeepSceneBuilder*.cs`。
- **原始美术素材只读**：`D:\UnityProjects\美术素材` 严禁直接修改或删除，处理后的产出统一写入 `Assets/_Project/Art/`。
