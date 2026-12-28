# PixelSoul — Agent Working Rules

> **项目**：2D 横版类魂 × 单机 PvE 搜打撤 × 黑市柜台轻经营（Tuanjie `1.11.2` / Unity `2022.3.62t19` / URP `14.2.0-t1`）。
> 本文件仅保留全局硬约束与文档路由；详细设计见 `docs/`，按需读取，勿重复抄写规则。

## 1. 文档路由（按任务按需读取）

| 任务领域 | 必读文档（唯一事实源） |
| :--- | :--- |
| 玩法规则、MVP 边界与演进阶段 | `docs/gdd/core_design.md` |
| 分阶段研发路线图与验收门槛 | `docs/roadmap.md` |
| 总体架构、asmdef 分层、目录与场景流 | `docs/architecture/overview.md` |
| 战斗/表现/迷雾搜打撤/黑市/存档设计 | `docs/architecture/subsystems.md` |
| ScriptableObject 与核心接口契约 | `docs/architecture/data_schemas.md` |
| 当前开发交接与避坑 | `docs/handoff.md` |
| 连续地图路线与验收（`Demo_RuinKeep`） | `docs/specs/phase1c_keep.md` |
| 战斗键位、双武器帧表与敌人数值 | `docs/specs/combat_spec.md` |
| 3D→2D 像素管线与 URP 双渲染器 | `docs/specs/pixel_pipeline.md` |
| 调色板用法、导入参数与 39 色 HEX | `docs/specs/palette_waldgeist.md` |

## 2. 视觉与像素硬约束

- **全局网格**：虚拟分辨率 `960×540`，`PPU = 64`（1080p 精确 2× / 4K 精确 4× 整数缩放），所有像素贴图/RT 强制 `Point`、`Compression = None`、关闭 `MipMaps` 与抗锯齿。
- **离屏 3D→2D**：RT 固定 `256×256`（`R8G8B8A8_UNORM`），`RigCamera` 正交 `Size = 2.0` 且使用 `URP_3D_RigRenderer`（仅渲染 `PixelRig` 层），主相机剔除 `PixelRig`。
- **2D 投影与转身**：投影 `Quad` 缩放固定 `(±4, 4, 1)`；转身只翻转 `Quad.scale.x` 与逻辑朝向，**严禁旋转离屏 3D 模型**。
- **色板纪律**：Shader / 灯光 / 描边 / UI 仅从 `docs/specs/palette_waldgeist.md` 取色（1px 外描边与迷雾 `#0B1016`，刀光与高光 `#E3DDD1`，古金 `#A6884A`，魂火青 `#3B6D62`）。

## 3. 架构与代码红线

- **单向分层（asmdef 强制）**：`Core → Data → Gameplay → (Presentation | UI) → App`。严禁反向引用；`Gameplay` **禁止**引用 3D Rig、RenderTexture、Shader、AudioSource 或 UI 组件。
- **逻辑与表现分离**：战斗前摇/判定/后摇/无敌帧/精力消耗由 `Gameplay` 的 12 FPS 确定性帧数据与显式 C# 状态机驱动；**严禁依赖 3D FBX `AnimationEvent` 或 `Animator` 状态机驱动战斗逻辑**。
- **顿帧实现**：使用实体级局部顿帧（冻结运动、状态计时与 `PixelAnimatorStepper`），**禁止**用 `Time.timeScale = 0` 做常规受击顿帧，避免打断输入缓冲（`0.15s`）。
- **数据不可变性**：`*DataSO`（ScriptableObject）只作只读配置，**严禁在运行时直接修改 SO 字段**；可变局内/局外状态必须存放在纯 C# 运行时对象中，禁止残留静态可变状态污染 Editor Play Mode。
- **双层状态隔离**：永久层（`PermanentProfileData`）与局内风险层（`ActiveRunState`）严格分离；阵亡只清空风险层，仅成功撤离时原子提交至永久层。
- **垂直与防逃课硬约束**：采用低矮单向平台/落坑 + 楼梯切层，但 **Boss 房保持纯平地**；近战怪不做跳台寻路，Y 轴高度差超阈值时切换远程投掷或撤回守点；**主角跳跃高度与背包负重严格解耦**（满包只影响翻滚，绝不降低跳高）。
- **事件通信分工**：跨场景/跨系统广播用 `EventChannelSO`；单实体高频联动（如战斗→表现/音效）用直接 C# `event Action`。禁止新增全局 `Singleton` 漫游或运行时 `FindObjectOfType`。
- **ID 稳定性**：所有会被存档引用的配置 SO（武器、遗物、敌人、行情）必须带不可变字符串 `Id`（如 `weapon.straight_sword`），禁止用数组下标或 Unity InstanceID 持久化。

## 4. 工程卫生与协作规范

- **先确认再动手**：进入新开发阶段、修改代码/场景/包依赖或工程配置前，必须先汇报方案与改动清单并获用户明确同意；未经确认只做只读排查、规划与讨论。
- **目录归属**：游戏自有脚本、数据、场景、预制体、Shader 统一归入 `Assets/_Project/`；命名空间统一 `PixelSoul.<Assembly>`。
- **组件粒度**：优先组合小职责组件（单文件建议 `≤350` 行），禁止堆砌 God `PlayerController`。
- **查重与文件大小守卫**：写新函数或业务规则前先搜项目内是否已有现成实现，避免规则多处重复；若提交被 `.git/hooks/pre-commit` 体积钩子拒绝，按报错拆分文件后再提交。
- **增量演进**：黑市/营地按 GDD 三阶段增量累加，保持底层 `PricingEngine` 与 `MarketService` 稳定，不推倒重写。
- **验证要求**：修改纯逻辑规则（负重翻滚、精力、撤离结算、黑市定价、存档）须补充或更新 `PixelSoul.Tests.EditMode` 单测并确保编译零报错。
- **验收提交**：每项任务或阶段在编译、单测及用户验收通过后，必须执行一次清晰的 Git 提交（包含对应 `.meta` 文件，确保工作区干净）。
