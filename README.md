<div align="center">

# PIXELSOUL

**2D 横版类魂动作 × 单机 PvE 迷雾搜打撤 × 黑市柜台轻经营**

[![Engine](https://img.shields.io/badge/Engine-Tuanjie%201.11.2%20%2F%20Unity%202022.3.62t19-141F25?style=flat-square&logo=unity&logoColor=E3DDD1)](docs/architecture/overview.md)
[![Render](https://img.shields.io/badge/URP-14.2.0--t1%20Dual%20Renderer-3B6D62?style=flat-square)](docs/specs/pixel_pipeline.md)
[![Resolution](https://img.shields.io/badge/Pixel%20Grid-960%C3%97540%20%7C%20PPU%3D64%20%7C%2012FPS-A6884A?style=flat-square)](docs/specs/pixel_pipeline.md)
[![Palette](https://img.shields.io/badge/Palette-Waldgeist%2039%20Colors-83473D?style=flat-square)](docs/specs/palette_waldgeist.md)
[![Phase](https://img.shields.io/badge/Phase-1C--7A%20Playable%20Keep%20Demo-4E7499?style=flat-square)](docs/roadmap.md)
[![Tests](https://img.shields.io/badge/EditMode%20Tests-280%2F280%20Passing-5F7B53?style=flat-square)](docs/handoff.md)

</div>

![PixelSoul 灰烬要塞实机画面](docs/images/showcase_courtyard_hud.png)

> **PixelSoul** 是一款融合**硬核横版类魂立回**、**多层建筑迷雾搜打撤**与**固定视角黑市议价经营**的单机 2D 像素动作游戏。
> 项目采用自研 **URP 双渲染器离屏 3D→2D 实时像素化管线** 与 **12 FPS 确定性帧数据驱动战斗引擎**，在暗黑中世纪 *Waldgeist* 39 色视觉体系下实现多武器换装、独立副手盾与重型类魂动作的工业化生产。

---

## 核心玩法愿景

围绕 **“高压搏命（下本） + 解压数钱（卖货）”** 的 5 分钟单局循环展开：

1. **横版 2D 类魂战斗（已落地核心并持续打磨）**：动作承诺、精力博弈、`0.15s` 输入缓冲、穿身翻滚解墙角、起手 2 帧精准弹反、潜行背刺、破韧处决与实体级局部顿帧（不碰 `Time.timeScale`）；主/副双武器随时切换（直剑 / 双手大剑）并支持解耦的独立副手盾。
2. **房间级迷雾搜打撤（Phase 2）**：多层剖面推门揭雾 + 听声波纹；`6~8` 格遗物背包与双武器共挂钩**轻 / 中 / 胖滚**（且与跳高严格解耦，防满包软锁），支持危机时刻**应急丢弃**瞬切轻滚；永久层与风险层隔离，篝火 `15s` 守点撤离或残血**贪婪下潜**博双倍收益。
3. **黑市柜台轻经营（Phase 3）**：固定视角地下黑市窗口，结合每日行情风声与定向悬赏规划下本路线，对不同性格顾客报价议价，在“留作护符自用”与“清洗诅咒后高价售出”间抉择。

---

## 当前开发进度（Phase 1C-7A）

已完成 **M0 → Phase 1A → Phase 1B → Phase 1C（至 1C-7A-R1.2）** 全部核心系统与可玩要塞关卡：

| 阶段 | 状态 | 核心交付 |
| :--- | :---: | :--- |
| **M0 · 工程与 3D→2D 底座** | ✅ 完成 | 9 `.asmdef` 单向分层、`960×540 / PPU=64` 像素网格、URP 双渲染器、`256×256` 离屏渲染池、`PixelAssetPostprocessor` 自动导入守卫 |
| **Phase 1A · 平地类魂战斗** | ✅ 完成 | 12 FPS 帧数据与显式 C# FSM、`0.15s` 输入缓冲、精力/透支/韧性、直剑 + 双手大剑 + 独立副手圆盾、三档负重翻滚、精准弹反、局部顿帧 |
| **Phase 1B · 立体与防逃课** | ✅ 完成 | 与负重解耦的定高跳跃、单向木桥/铁格栅、空中轻击与下落劈斩、近战怪高台防逃课分支、Boss 房纯平地红线 |
| **Phase 1C-1~4 · 战斗精修** | ✅ 完成 | 蹲行背刺（`1.75×` 伤）、破韧/弹反 `[E]` 处决与倒地起身保护、受击退缩（`Flinch`）、群战免连打保护、2D 像素刀光与反馈 |
| **Phase 1C-5~6 · 敌人与 Demo** | ✅ 完成 | 6 种敌人 + 双阶段 Boss **灰烬骑士**、暗黑中世纪 *Waldgeist* HUD / Boss 血条 / `F5` 调试层、标题与暂停菜单、地牢环境音与 Boss 咆哮、Windows x64 6E 打包基线 |
| **Phase 1C-7A · 四层灰烬要塞** | ✅ 主体完成 | `Demo_RuinKeep` 四层连续地形、4 常设铁链 + 2 顶部释放捷径链、单向铁闸、无缝星夜/明月/远山松林与 `4u (256px)` 四层哥特背景、`1/64u` 整数像素微视差、全分辨率 `Multiply` 柔和点光 |

> **质量基线**：`PixelSoul.Tests.EditMode` 回归测试 **`280 / 280` 全绿**（覆盖战斗状态机、帧表、三档负重与跳高解耦、AI、会话隔离及全量 `Keep_*.png` 39 色/无缝结构校验），Console `0` Error / `0` Warning。

---

## 实机画面与关卡展示

### 1. 四层连续立体关卡：`Demo_RuinKeep`（灰烬要塞）

地图由程序化场景生成器（`DemoRuinKeepSceneBuilder*.cs`）统一构建，贯穿 **钟楼（`+10`） / 城墙（`+5`） / 庭院与礼堂（`0`） / 牢狱与兵器库（`-5`）** 四层剖面，以 4 条常设锻铁链、2 条单向捷径链与单向铁闸形成类魂立体回环（详见 [`docs/specs/phase1c_keep.md`](docs/specs/phase1c_keep.md)）：

![灰烬要塞四层剖面全景](docs/images/level_keep_4tier_overview.png)

### 2. 纯平地 Boss 战：灰烬骑士（Cinder Knight）

所有 Boss 房锁死为**纯平地无台阶**。灰烬骑士（`480 HP / 145 韧性`）在 `<50% HP` 时触发 33 帧魂火觉醒（`90%` 减伤），二阶段突刺/冲锋具位置感知派生，重劈后摇释放贴地魂火低波，需精准跳跃或穿身翻滚反击：

![灰烬骑士 Boss 战实机画面](docs/images/combat_boss_cinder_knight.png)

---

## 核心特色：3D → 2D 实时像素化工作流

针对多武器切换、独立副手盾与模块化装备带来的手绘像素帧数爆炸问题，PixelSoul 搭建了一套 **Headless Blender 自动化加工 → Unity URP 双渲染器离屏实时像素化** 的完整 3D→2D 生产工作流：

![PixelSoul 3D转2D实时像素化三阶段对比](docs/images/pipeline_3d_to_2d.png)

### 1. 硬性像素网格与双渲染器规格

| 参数项 | 强制设定 | 工程意义 |
| :--- | :--- | :--- |
| **虚拟分辨率 & PPU** | `960 × 540` · `PPU = 64` | 1080p 精确 `2×`、4K 精确 `4×` 整数缩放；角色 3D 身高 `1.60m` 投影约 `102px` |
| **离屏 RenderTexture** | `256 × 256`（`R8G8B8A8_UNorm`） | 强制 `Point`、`Compression=None`、`AA=1`、关闭 MipMap；单角色显存仅约 `256 KB` |
| **RigCamera & Quad** | `Ortho Size = 2.0` · `Quad = (±4, 4, 1)` | 满足 $\text{Size}=256/(2\times 64)=2.0$，像素 1:1 对齐；转身**只翻 `Quad.scale.x`**，严禁旋转 3D 模型 |
| **URP 双渲染器隔离** | `0: Renderer2D` / `1: URP_3D_RigRenderer` | 解决 `Renderer2D` 忽略 3D 方向光问题；主相机剔除 `PixelRig` 层，`RigCamera` 仅渲染 `PixelRig` |

### 2. 端到端自动化工作流

```mermaid
flowchart LR
    subgraph Offline["离线生产（Manifest 驱动 · Headless Blender 5.x）"]
        Src["3D 角色 / 装备 / Mixamo 动作"]
        QA["运动学质检<br/>Hips ΔY / 站姿高度 / 挥砍弧长"]
        Build["build_pixel_art_assets.py<br/>重绑骨架 · 裁皮防穿透 · 39色量化"]
        Src --> QA --> Build
    end

    subgraph Studio["离屏摄影棚（RigStudioPool · y = -500）"]
        Rig["3D Humanoid + 解耦挂点<br/>WeaponSocket_R / ShieldSocket_L / HeadSocket"]
        Toon["SteppedToonPalette3D.shader<br/>三阶硬阴影 + waldgeist.png UV"]
        Step["PixelAnimatorStepper<br/>12 FPS 抽帧 · 局部顿帧 · 零延迟切招"]
        RT["256×256 Point RT"]
        Rig --> Toon --> Step --> RT
    end

    subgraph World2D["2D 主世界（Renderer2D · 960×540）"]
        Quad["PixelQuadOutline.shader<br/>4邻域 1px #0B1016 外描边 + #E3DDD1 闪白"]
        VFX["2D Aseprite 像素刀光 + 2D Multiply 光照"]
        RT --> Quad --> VFX
    end

    Build -->|"Unity MCP 自动导入 & 校验"| Rig
```

### 3. 四大实战工程要点

1. **Manifest 驱动的 Blender 自动化与运动学质检**（[SKILL.md](.agents/skills/pixelsoul-3d-art-pipeline/SKILL.md)）：无头 Blender 自动完成 Quaternius 盔甲重绑、`shape_keys` 清理、身高归一化（`1.60m`）、基于权重组与 BVH 遮挡的防穿透裸肤裁剪，以及刚体挂点轴向校准；逐帧采样世界骨骼矩阵验证 Mixamo `Hips ΔY` 前进方向与站姿 `hipsZ` 连续性，自动过滤跳劈、下蹲斩与编号反转的倒跑动作。
2. **多槽位离屏池与 12 FPS 抽帧**（`RigStudioPool.cs` / `PixelAnimatorStepper.cs`）：所有人形实体在 `y = -500` 按 X 轴间隔 `10u` 租用独立 `RigSlot` 与共享 3D 方向光；关闭 `Animator` 和 `RigCamera` 自动更新，由 `PixelAnimatorStepper` 按 **12 FPS** 手动步进渲染，消除 60 FPS 皮影戏感，切招时调用 `ForceRefresh()` 零延迟刷新，受击时直接冻结局部时钟实现实体级顿帧。
3. **硬边着色 + 1px 外描边 + 2D 刀光**：3D 端由 [`SteppedToonPalette3D.shader`](Assets/_Project/Shaders/SteppedToonPalette3D.shader) 输出三阶硬阴影；2D 端由 [`PixelQuadOutline.shader`](Assets/_Project/Shaders/PixelQuadOutline.shader) 采样 4 邻域 Alpha 绘制精确 **1px `#0B1016` 外描边**与 `#E3DDD1` 受击闪白；刀光禁用 3D 拖尾，统一由 2D `SlashVfxPresenter` 随判定帧同步播放。
4. **核心避坑与自动化 RT 门禁**（[`pipeline_gotchas.md`](.agents/skills/pixelsoul-3d-art-pipeline/references/pipeline_gotchas.md)）：
   - 运行时强制开启 `SkinnedMeshRenderer.forceMatrixRecalculationPerRender = true` 与 `updateWhenOffscreen = true`，根治同帧多次 `ForceRefresh()` 引起的刚体武器/头盔 1 帧脱节。
   - 导入 Mixamo 剪辑强制 `lockRootPositionXZ = false` + `keepOriginalPositionXZ = false` 且 `applyRootMotion = false`，防止角色走出 `4m×4m` 离屏视锥。
   - Play Mode 自动步进关键招式并回读 `256×256` RT（双武器 98 帧全覆盖），验证 0 挂点脱离与 0 边缘裁切。

### 4. Waldgeist 39 色统一色板

3D 贴图量化、2D 地牢砖块、Shader 光照与 HUD 严格锁定 **Waldgeist 39 色**（[`Assets/Art/Palettes/`](Assets/Art/Palettes/)），按 **70% 低饱和环境迷雾 / 20% 角色与冷钢 / 10% 高明度焦点与魂火** 分区控色（并针对肤色配置防偏黄的哥特苍白子集）：

![Waldgeist 39色主调色板](docs/images/palette_waldgeist.png)

---

## 战斗键位速览（键鼠 / 手柄）

逻辑层以 `12 FPS` 为基准，完整双武器招式帧表与 6 种敌人数值见 [`docs/specs/combat_spec.md`](docs/specs/combat_spec.md)。

<details>
<summary><b>点击展开：操作键位（Scheme A · 0.15s 输入缓冲）</b></summary>

| 动作 | 键鼠 | 手柄 | 说明 |
| :--- | :--- | :--- | :--- |
| 移动 / 蹲行潜行 | `A / D` · 按住 `S` | 左摇杆 · 下 | 蹲行背后偷袭触发 `1.75×` 伤背刺 |
| 跳跃 / 下穿平台 | `W` 或 `K` / `S + W(K)` | `A` / 下 + `A` | 跳高固定 `~1.67u`，与负重严格解耦 |
| 轻击 / 空中轻击 | `LMB` | `RB` | 每跳限 1 次空中斩击 |
| 重击 / 下落攻击 | `Shift + LMB` | `RT` | 空中触发承诺式重下落劈斩 |
| 格挡 / 精准弹反 | `RMB`（按住） | `LB` | 起手 `[0,2)` 帧 0 伤弹反并开 `2.4s` 处决窗 |
| 穿身翻滚 / 脱链 | `Space` | `B` | 穿身解墙角；按总负重分 `Light / Medium / Heavy` |
| 切武器 / 交互处决 / 喝药 | `Q` / `E` / `R` | `Y` / D-Pad 上 / `X` | 处决优先于交互；默认 3 瓶 × 45 HP |
| 调试键 | `F1 ~ F5` | — | 重置 / 切包重 / 切盾 / 滚档预览 / 调试层 |

</details>

---

## 工程架构与分层规范

全部自有代码归入 `Assets/_Project/`，由 **9 个 `.asmdef`** 在编译期强制单向依赖，确保逻辑层零渲染/UI 引用：

```mermaid
flowchart TD
    App["PixelSoul.App (启动 / GameSession / 存档)"]
    UI["PixelSoul.UI (960×540 HUD / 菜单 / 黑市)"]
    Pres["PixelSoul.Presentation (RigStudioPool / 抽帧 / 刀光 / 视差)"]
    Game["PixelSoul.Gameplay (2D物理 / 12FPS战斗FSM / AI / 关卡)"]
    Data["PixelSoul.Data (不可变 SO 配置与事件通道)"]
    Core["PixelSoul.Core (纯C#状态机 / 负重公式 / 通用契约)"]

    App --> UI & Pres & Game & Data & Core
    UI --> Game & Data & Core
    Pres --> Game & Data & Core
    Game --> Data & Core
    Data --> Core
```

- **逻辑/表现彻底解耦**：`Gameplay` 严禁引用 3D `Animator`、`RenderTexture`、`Shader`、`AudioSource` 或 UI；判定完全由 12 FPS 确定性帧数据驱动，不依赖 FBX `AnimationEvent`。
- **数据不可变与双层状态隔离**：`*DataSO` 严格只读并带稳定字符串 `Id`；`PermanentProfileData` 与 `ActiveRunState` 分离，根治阵亡爆装 Bug。

---

## 未来开发计划（Roadmap）

```mermaid
flowchart LR
    M0["✅ M0<br/>工程 & 3D→2D管线"]
    P1A["✅ Phase 1A<br/>平地类魂战斗"]
    P1B["✅ Phase 1B<br/>立体 & 防逃课"]
    P1C["🚧 Phase 1C-7A<br/>四层灰烬要塞 Demo"]
    P2["📋 Phase 2<br/>迷雾搜打撤闭环"]
    P3["📋 Phase 3<br/>营地 & 黑市经营"]

    M0 --> P1A --> P1B --> P1C --> P2 --> P3
```

### 近期收尾（Phase 1C 验收与新包发布）
- [ ] 完成 `Demo_RuinKeep` R1.1 / R1.2 实机通关验收（攀爬手脚贴合、翻顶站稳拔剑、断桥可读性与冷启动首帧复核）。
- [ ] 补齐暂缓交互物件：宝箱、独立拉杆机关与环境陷阱。
- [ ] 打包发布最新四层连续要塞 Windows x64 Demo（更新当前 `6E` 包体）。

### 中期目标（Phase 2 · 迷雾搜打撤与负重翻滚闭环）
- [ ] **模块化房间迷雾（`RoomController`）**：3 层 `8~10` 房间剖面废墟，`#0B1016` 迷雾遮蔽、推门揭雾与迷雾听声波纹（`SoundPing`）。
- [ ] **遗物背包与负重联动（`ExtractionBag`）**：`6~8` 格遗物槽位联动三档翻滚与回精倍率，实装战斗中**应急丢弃**重物瞬切轻滚及可选 1 格魂匣保险箱。
- [ ] **撤离守点与贪婪下潜**：`15s` 篝火撤离读条与追击波次；关底二选一（撤离带货 vs 不补血瓶下潜双倍价值）。
- [ ] **原子化版本存档（`SaveManager`）**：`tmp → bak → replace` 防坏档 JSON 存档与 `ISaveMigration` 升版链。

### 远期目标（Phase 3 · 营地与黑市轻经营三阶段零重构演进）
底层统一复用纯 C# `PricingEngine` 与 `MarketService`，按三阶段增量叠加：
- [ ] **Phase 3.1（营地闭环）**：上线 `Boot ↔ Camp ↔ Ruin` 叠加场景流，提供一键按基准价卖货、武器强化与血瓶补给。
- [ ] **Phase 3.2（行情与悬赏）**：启用 `MarketDayGenerator`，每日刷新 `2~3` 条黑市风声与 `1` 条定向悬赏单，支持遗物“自用护符 vs 卖出”抉择。
- [ ] **Phase 3.3（黑市柜台）**：升级固定视角 `BlackMarketCounterView`，上线 `3~5` 种性格顾客与情绪反馈议价循环（`HaggleSession`）、诅咒清洗服务与阵营声望解锁。

---

## 本地运行与文档索引

- **引擎环境**：团结引擎 `1.11.2`（Unity `2022.3.62t19`）+ URP `14.2.0-t1` + `com.unity.inputsystem`（3D→2D 资产重建可选 Blender `5.x`）。
- **试玩方式**：在团结编辑器打开 [`Assets/_Project/Scenes/Demo_RuinKeep.scene`](Assets/_Project/Scenes/Demo_RuinKeep.scene) 直接 Play；单测通过 `Test Runner → EditMode → Run All` 运行（`280 / 280`）。

| 文档 | 内容说明 |
| :--- | :--- |
| [`docs/gdd/core_design.md`](docs/gdd/core_design.md) | 核心玩法设计文档（GDD） |
| [`docs/roadmap.md`](docs/roadmap.md) | M0 → Phase 1/2/3 分阶段研发路线图 |
| [`docs/specs/pixel_pipeline.md`](docs/specs/pixel_pipeline.md) | `960×540 / PPU=64`、URP 双渲染器与离屏 3D→2D 规格 |
| [`docs/specs/palette_waldgeist.md`](docs/specs/palette_waldgeist.md) | Waldgeist 39 色 HEX/RGB 与 70/20/10 控色原则 |
| [`docs/specs/combat_spec.md`](docs/specs/combat_spec.md) | 战斗键位、双武器 12 FPS 帧表、翻滚/弹反/处决与敌人数值 |
| [`docs/specs/phase1c_keep.md`](docs/specs/phase1c_keep.md) | `Demo_RuinKeep` 四层连续路线、攀爬机制与验收项 |
| [`docs/architecture/overview.md`](docs/architecture/overview.md) | 总体架构、`asmdef` 分层与场景流 |
| [`docs/architecture/subsystems.md`](docs/architecture/subsystems.md) | 五大核心子系统详细设计 |
| [`docs/architecture/data_schemas.md`](docs/architecture/data_schemas.md) | ScriptableObject 与跨层接口契约 |
| [`docs/handoff.md`](docs/handoff.md) | 当前开发交接与 Windows / Tuanjie 工程避坑 |
