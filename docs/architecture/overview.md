# PixelSoul 总体架构设计（Architecture Overview）

> **设计目标**：为可长期迭代的 2D 横版类魂搜打撤单机项目建立**低耦合、编译快、可单测、对独立开发者与 AI Agent 同样友好**的工程地基。

---

## 1. 架构选型与成熟实践依据

本项目采用独立游戏与 Unity 官方实践长期验证过的 **「分层程序集（asmdef）+ 混合 ScriptableObject 数据/事件驱动 + 逻辑/表现彻底解耦 + Persistent Boot 叠加场景」** 架构方案。

### 1.1 所采纳的成熟业界模式
1. **Unity 官方 Open Project（*Chop Chop*）& Ryan Hipple（Unite Austin）混合 SO 架构**
   * 配置资产全部用不可变 `ScriptableObject`（武器模组、遗物、敌人、行情、顾客），新增内容无需改 C# 代码。
   * 跨场景/跨系统解耦用 `EventChannelSO`；单个角色内部高频事件用轻量 C# `event Action`，避免 SO 资产泛滥。
2. **现代动作独立游戏（*Dead Cells* / *Hollow Knight* / *Celeste*）战斗逻辑分离范式**
   * 显式 C# 有限状态机（FSM）+ 确定性帧数据（按 12 FPS 标定）+ 独立 `InputBuffer` + 2D 自定义运动控制器。
   * 表现层（离屏 3D `Animator` + `RenderTexture` + 2D Aseprite 刀光）作为纯观察者响应逻辑事件，互不污染。
3. **Assembly Definition（`.asmdef`）编译期依赖护栏**
   * 由 C# 编译器强制阻断“战斗层反向调用 UI / 渲染层”的腐化趋势，同时大幅缩短长期迭代时的脚本热编译时间。
4. **Persistent `Boot` + Additive Scenes 场景流**
   * 营地（黑市/强化）与多层废墟（下本/下潜）共享单一生命周期可控的持久底座，天然支持任意场景直接按 Play 调试。

### 1.2 刻意不采用的方案（防过度工程）
* **不采用 ECS / DOTS**：本项目同屏实体规模小（单房间 1~6 个敌人），且重度依赖 2D Physics、URP 2D Light、Aseprite 与 3D Humanoid Animator，ECS 会带来极高开发与调试成本却无收益。
* **不采用重型 DI 框架（Zenject / VContainer）**：中小团队与 AI 协作中，显式构造函数注入 + `GameSession` / SO Channel 比隐式容器反射更直观、报错更清晰、零魔法成本。
* **不采用 `Animator` 状态机驱动玩法逻辑**：`Animator` 仅作视觉木偶，杜绝“改动画连带改坏无敌帧/判定框”的历史通病。

---

## 2. 程序集分层与单向依赖规范

所有游戏代码通过 `.asmdef` 划分为 **6 个运行时层 + 1 个编辑器层 + 2 个测试层**，依赖方向严格自上而下，**禁止任何环状或反向引用**：

```mermaid
flowchart TD
    App["PixelSoul.App (启动 / 场景流 / 存档 / GameSession)"]
    UI["PixelSoul.UI (HUD / 背包 / 营地 / 黑市柜台)"]
    Pres["PixelSoul.Presentation (离屏3D→2D / 抽帧 / 刀光 / 相机 / 音效)"]
    Game["PixelSoul.Gameplay (2D物理 / 类魂战斗FSM / AI / 迷雾搜打撤 / 黑市引擎)"]
    Data["PixelSoul.Data (不可变 ScriptableObject 配置与事件通道)"]
    Core["PixelSoul.Core (纯C#状态机 / 数值公式 / 通用接口 / 存档契约)"]

    App --> UI
    App --> Pres
    App --> Game
    App --> Data
    App --> Core

    UI --> Game
    UI --> Data
    UI --> Core

    Pres --> Game
    Pres --> Data
    Pres --> Core

    Game --> Data
    Game --> Core

    Data --> Core
```

### 各层职责边界与红线

| 程序集 | 命名空间 | 职责范围 | 明确禁止 |
| :--- | :--- | :--- | :--- |
| **`PixelSoul.Core`** | `PixelSoul.Core` | 泛型 `StateMachine<T>`、输入缓冲数据结构、负重翻滚/伤害/定价纯数学计算、通用接口（`IDamageable` / `IInteractable` / `ISaveMigration`）、`EventChannelSO` 基类、确定性随机 | 引用具体玩法、场景、3D 渲染或 UI |
| **`PixelSoul.Data`** | `PixelSoul.Data` | 所有不可变配置 SO（`WeaponDataSO`、`RelicItemSO`、`EnemyConfigSO`、`MarketTrendSO`、`CustomerArchetypeSO`、`GameDatabaseSO`）及具体事件通道 | 在运行时被写入/修改可变状态 |
| **`PixelSoul.Gameplay`** | `PixelSoul.Gameplay` | 2D `Rigidbody2D` 角色马达、类魂战斗状态机、Hitbox/Hurtbox、精力/韧性、敌人 AI、房间迷雾与听声波纹、负重背包与撤离篝火、黑市定价与议价状态机 | 引用 `Camera`、`RenderTexture`、`Animator`（3D Rig）、`Shader`、`AudioSource` 或 `UnityEngine.UI` / `TMP` |
| **`PixelSoul.Presentation`** | `PixelSoul.Presentation` | `RigStudioPool`、`PixelAnimatorStepper`、`WeaponVisualEquiper`、2D Aseprite 刀光播放、受击闪白与描边参数驱动、Pixel-Perfect 相机跟随与震屏、2D 光照/迷雾视觉、音频播放 | 修改血量/精力/背包等任何玩法状态 |
| **`PixelSoul.UI`** | `PixelSoul.UI` | 血精条、负重档位指示、6~8 格遗物栏与应急丢弃操作、撤离进度条、营地强化、黑市三阶段界面 | 在按钮回调里直接改底层数据（必须调用 `Gameplay`/`App` 服务命令） |
| **`PixelSoul.App`** | `PixelSoul.App` | `GameBootstrapper`、`SceneFlowController`、`GameSession`（组合永久层与局内层）、`SaveManager`、任意场景开发自启动钩子 | 承载具体战斗或房间玩法逻辑 |
| **`PixelSoul.Editor`** | `PixelSoul.Editor` | `AssetPostprocessor`（自动锁定 PPU=64/Point/NoCompression）、SO ID 唯一性检查、帧数据/判定框 Scene Gizmo、快捷菜单 | 编入运行时包体 |
| **`PixelSoul.Tests.*`** | `PixelSoul.Tests` | `EditMode` 纯逻辑毫秒级回归测试 + `PlayMode` 场景流冒烟测试 | — |

---

## 3. 工程目录结构规范

为便于长期迭代并与未来可能引入的第三方插件（如 DOTween、InputSystem 示例、URP 资产）隔离，所有项目自有内容统一收敛至 **`Assets/_Project/`**：

```text
PixelSoul/
├── AGENTS.md                        # AI Agent 精简硬约束与文档路由
├── docs/
│   ├── README.md                    # 文档总览索引
│   ├── gdd/
│   │   └── core_design.md           # 核心玩法设计文档
│   ├── specs/
│   │   ├── pixel_pipeline.md        # 3D→2D 像素管线与资产准备规格
│   │   └── palette_waldgeist.md     # Waldgeist 39 色规范与 HEX 索引
│   └── architecture/
│       ├── overview.md              # 本文档：总体架构与分层
│       ├── subsystems.md            # 五大核心子系统详细设计
│       └── data_schemas.md          # SO 数据模型与核心接口契约
└── Assets/
    ├── Settings/                    # URP 管线资产（Renderer2D, URP_3D_RigRenderer, UniversalRP）
    ├── Art/Palettes/                # 基准调色板（M0 阶段可保留原位或连同 .meta 迁入 _Project/Art/Palettes）
    └── _Project/
        ├── Art/
        │   ├── 2D/                  # .aseprite 源文件（地砖、刀光、图标、UI、迷雾）
        │   ├── 3D/                  # Blender 低模、Mixamo 动作、武器 FBX
        │   └── Materials/           # 3D 色板材质、2D 1px 描边材质、受击闪白材质
        ├── Audio/                   # 挥砍/弹反/重击/迷雾脚步/篝火/黑市音效
        ├── Data/                    # ScriptableObject 实例
        │   ├── Weapons/
        │   ├── Relics/
        │   ├── Enemies/
        │   ├── Market/
        │   ├── Config/              # LoadTierConfigSO, CombatGlobalsSO, GameDatabaseSO
        │   └── Events/              # 全局 EventChannelSO 资产
        ├── Prefabs/
        │   ├── Actors/              # PlayerRoot, Enemies, RigStudioSlot
        │   ├── World/               # Room Prefabs, Doors, Bonfire, LootContainers
        │   ├── VFX/                 # 2D 像素刀光、声波波纹、受击火花
        │   └── UI/
        ├── RenderTextures/          # RT_PlayerPixel 及 Rig 池化模板配置
        ├── Scenes/
        │   ├── Boot.scene           # 持久底座场景（唯一构建入口 0 号场景）
        │   ├── Camp.scene           # 营地整备 + 武器强化 + 黑市柜台
        │   ├── Ruin_01.scene        # MVP 3 层 8~10 房间废墟剖面
        │   └── Sandbox_Combat.scene # 纯战斗手感白盒测试场
        ├── Scripts/
        │   ├── Core/                # PixelSoul.Core.asmdef
        │   ├── Data/                # PixelSoul.Data.asmdef
        │   ├── Gameplay/            # PixelSoul.Gameplay.asmdef
        │   ├── Presentation/        # PixelSoul.Presentation.asmdef
        │   ├── UI/                  # PixelSoul.UI.asmdef
        │   ├── App/                 # PixelSoul.App.asmdef
        │   └── Editor/              # PixelSoul.Editor.asmdef
        ├── Shaders/                 # PixelOutline2D, SteppedToon3D, RoomFogMask
        └── Tests/
            ├── EditMode/            # PixelSoul.Tests.EditMode.asmdef
            └── PlayMode/            # PixelSoul.Tests.PlayMode.asmdef
```

---

## 4. 通信与状态管理原则

### 4.1 两种事件机制的清晰分工
* **SO Event Channel（`ScriptableObject` 事件通道）**：仅用于**跨场景或低频全局广播**。例如：`OnRunStarted`、`OnExtractionSucceeded`、`OnPlayerDied`、`OnBagWeightChanged`、`OnRoomRevealed`、`OnMarketDayAdvanced`。
* **直接 C# 事件（`event Action<...>`）**：用于**同一实体（或紧密父子组件）内的高频协作**。例如：`PlayerCombat.OnAttackPhaseChanged` → `PlayerRigPresenter`、`HealthComponent.OnDamaged` → `HitFlashPresenter`、`ActorMotor2D.OnFacingChanged` → `VisualQuadFlipper`。
* **命令调用（向上发事件，向下调方法）**：UI 与 Input 向 `Gameplay` / `App` 发起显式命令（如 `bag.TryDropItem(slotIndex)`、`market.SubmitOffer(price)`），`Gameplay` 校验规则并变更状态后，通过事件回推给 UI 与 Presentation。

### 4.2 防止 Editor Play Mode 状态污染的硬规则
1. **`*DataSO` 严禁存运行时可变字段**：所有配置 SO 字段仅 `[SerializeField]` 公开只读属性（`public float Cost => cost;`）。
2. **禁止可变的 `static` 游戏状态**：如确需静态缓存，必须配合 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` 重置，以兼容 Unity Fast Domain Reload（开发秒进 Play）。
3. **资源引用防泄漏**：所有在 `OnEnable` 订阅的事件必须在 `OnDisable` 成对退订；池化 RT 与临时对象由宿主生命周期统一 `Release()`。

---

## 5. 场景流与开发期极速调试架构

```mermaid
flowchart LR
    Boot["Boot.scene (常驻)"]
    Camp["Camp.scene (叠加: 营地/黑市)"]
    Ruin["Ruin_01.scene (叠加: 废墟下本)"]
    NextFloor["Ruin_01_Floor2+ (贪婪下潜 / 同场景切层)"]

    Boot -->|"启动加载"| Camp
    Camp -->|"开始下本: Init ActiveRunState"| Ruin
    Ruin -->|"撤离成功: Commit 战利品"| Camp
    Ruin -->|"阵亡: Wipe 风险层"| Camp
    Ruin -->|"贪婪下潜: 倍率翻倍 + 不补血瓶"| NextFloor
    NextFloor -->|"撤离或阵亡"| Camp
```

### 开发期“任意场景一键 Play”支持
在 `PixelSoul.App` 中提供轻量 `DevBootstrapLoader`：
* 当开发者直接在 `Sandbox_Combat.scene` 或 `Ruin_01.scene` 点击 Unity Play 时，若检测到 `Boot` 未加载，自动以 Additive 方式加载 `Boot` 并注入一份默认测试档（`DebugProfileSO`：自带直剑 + 大剑 + 测试血瓶）。
* 保证**测试战斗手感或调单个房间时无需每次从标题/营地绕路**，将单次迭代反馈压到 2 秒以内。

---

## 6. 长期迭代的工程护栏

1. **自动化导入守护（`PixelAssetPostprocessor`）**：
   * 对 `Assets/_Project/Art/2D/`、`Assets/_Project/Art/Textures/` 与 `Assets/Art/Palettes/` 下的贴图/Aseprite 资产自动校验或强制设置 `PPU = 64`、`FilterMode.Point`、`TextureCompression.Uncompressed`、`mipmapEnabled = false`，从源头杜绝像素发虚。
2. **输入系统统一（已确认引入 `com.unity.inputsystem`）**：
   * 抽象 `IPlayerInputSource`，基于 Unity New Input System 统一支持键盘鼠标与主流手柄（类魂动作刚需），并提供测试用 `FakeInputSource` 方便自动化重放连招与 `0.15s` 输入缓冲测试。
3. **测试金字塔（高性价比回归网）**：
   * **EditMode 单测优先**：所有纯计算规则（负重三档阈值、精力消耗/恢复、12 FPS 帧阶段推进、撤离提交与死亡清空、黑市定价与议价心理线、存档 JSON 序列化与版本迁移）全部写 EditMode 单测，秒级运行。
   * **PlayMode 冒烟测试**：每个大里程碑收尾补 1~2 条端到端冒烟用例（启动→进废墟→撤离→卖货无报错）。
4. **资产与 Prefab 协作规范**：
   * 所有 Prefab 使用 Unity Variant 继承体系（如 `Enemy_Base` → `Enemy_HollowSoldier` / `Enemy_EliteKnight`）。
   * 实体节点遵循严格层级隔离（物理逻辑在 Root，视觉 Quad 与 2D 刀光挂子节点），确保换模型、调缩放永远不破坏 2D 碰撞盒。
