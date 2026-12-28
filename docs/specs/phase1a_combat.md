# Phase 1A · 纯平地类魂战斗白盒规格书（`Sandbox_Combat`）

> **定位**：Phase 1A 唯一事实源，锁定键位映射、12 FPS 确定性招式帧表、精力/韧性/格挡弹反规则、三批次代码契约，以及供并行推进的首批 Blender / Mixamo / Aseprite 资产接入清单。
> **关联文档**：[`docs/roadmap.md`](../roadmap.md) · [`docs/architecture/subsystems.md`](../architecture/subsystems.md) · [`docs/specs/pixel_pipeline.md`](pixel_pipeline.md)

---

## 1. 范围锁定与硬红线

* **场景目标**：`Assets/_Project/Scenes/Sandbox_Combat.scene`（纯平地封闭竞技场 + 1~2 只基础近战小怪 + 极简 Waldgeist 调试 HUD）。
* **严格排除**：不接跳跃/单向矮平台/下落攻击（Phase 1B）、不接迷雾/搜刮背包/撤离篝火（Phase 2）、不接营地/黑市（Phase 3）。
* **架构红线**：
  1. 单向依赖 `Core → Data → Gameplay → (Presentation | UI) → App`；`Gameplay` 严禁引用 3D Rig、RenderTexture、Shader、AudioSource 或 UI。
  2. 战斗前摇/判定/后摇/霸体/无敌帧完全由 **12 FPS 确定性帧数据 + 显式 C# FSM** 驱动，严禁依赖 3D FBX `AnimationEvent` 或 `Animator` FSM。
  3. 受击顿帧仅冻结攻击者与受击者的局部 `HitstopClock`、运动与 `PixelAnimatorStepper`，严禁改 `Time.timeScale`。
  4. 所有 `*SO` 运行时严格只读；纯逻辑规则均需具备无渲染可运行的 `PixelSoul.Tests.EditMode` 单测；单脚本建议 `≤350` 行。

---

## 2. 输入映射与防冲突约束（魂系键鼠优先 + 手柄）

| 动作 | 键鼠默认键位 | 手柄（Xbox / 通用） | 输入缓冲（`0.15s`） | 说明 |
| :--- | :--- | :--- | :---: | :--- |
| 左右移动 | `A / D` | 左摇杆 / D-Pad 左右 | 否（持续轴） | 水平死区 `0.2`，纯平地不响应垂直输入 |
| 轻攻击 | `鼠标左键` | `RB / R1` | 是 | **按住 `Shift` 时左键严禁触发轻击** |
| 重攻击 | `Shift + 鼠标左键` | `RT / R2` | 是 | 左右 Shift 均可触发修饰键 |
| 格挡 / 弹反 | `鼠标右键`（按住） | `LB / L1` | 是（起手弹反） | 按下首帧尝试进 `GuardParry`，持续按住维持格挡 |
| 翻滚 | `Space` | `B / Circle` | 是 | 进入 `PlayerRolling` 层穿身 |
| 喝药 | `R` | `X / Square` | 是 | 默认 3 瓶，普通硬直或破韧打断 |
| 切换主/副武器 | `Q` | `Y / Triangle` | 是 | 仅在 `Locomotion` 或攻击后摇取消窗生效（释放 D-Pad 左右专注移动） |
| 白盒重置（仅调试） | `F1` | — | — | 重置玩家/小怪位置、HP、血瓶、精力 |
| 模拟包重（仅调试） | `F2` | — | — | 循环切换模拟额外包重 `0 / 10 / 20`，手测轻/中/胖滚 |
| 切换副手盾（仅调试） | `F3` | — | — | 独立装卸副手木圆盾（未装盾时用主武器格挡） |
| 预览翻滚档（仅调试） | `F4` | — | — | 沙盒循环预览轻/中/重/自动翻滚与回精倍率（不改真实负重，`F1`/`F2` 清除） |

### 修饰键互斥硬规则（`SoulslikeInputResolver`）
* 当 `ShiftHeld == true` 且同帧检测到鼠标左键边沿按下时，解析器必须输出 `HeavyAttackPressed = true`、`LightAttackPressed = false`，彻底消除 New Input System `OneModifier` 双发隐患。
* 手柄 `RT` 模拟量触发采用迟滞阈值（按下 `≥0.5` 触发单次边沿，回落 `<0.25` 复位），避免半按抖动连发。

---

## 3. 核心战斗数值与 12 FPS 确定性帧表

> 基准帧率：`PixelConstants.CombatTargetFps = 12f`（1 帧 = `0.08333s`）。所有区间均采用左闭右开 `[Start, EndExclusive)`。

### 3.1 玩家基础属性（`CombatActorConfigSO`）
| 参数 | 默认值 | 说明 |
| :--- | :---: | :--- |
| `MaxHealth` | `100` | 归零立即切入 `DeadState` |
| `MaxStamina` | `100` | 攻击、翻滚、格挡共用 |
| `StaminaRegenPerSecond` | `32` | 实际回复 = 基础值 × `LoadTier` 倍率 × 格挡姿态系数（`0.25`） |
| `StaminaRegenDelay` | `0.60s` | 正常消耗后的回复延迟 |
| `ExhaustedRegenDelay` | `1.00s` | 精力透支至 `≤0` 时的惩罚延迟 |
| `MaxStaminaDebt` | `-25` | 允许最后一点精力出招进入负精透支，回到 `>0` 前禁攻禁滚 |
| `MaxPoise` | `30` | 受击扣除，归零触发 `StaggerState`；`3.0s` 未受击后按 `15/s` 恢复 |
| `MoveSpeed` | `4.2 u/s` | 平地常规移速（格挡移动 `×0.45`，喝药移动 `×0.25`） |
| `MaxCarryWeight` | `40` | Phase 1A 白盒默认上限：单直剑 `6`(15%轻滚)、直剑+大剑 `22`(55%中滚)、+F2包重 `>28`(>70%胖滚) |
| `MaxFlasks` / `FlaskHealAmount` | `3` / `45` | Phase 1C 喝药共 15 帧（帧 9 生效回血） |

### 3.2 武器与招式帧表（`WeaponDataSO` / `AttackStepSO`）

#### A. 直剑（`weapon.straight_sword`：`BaseDmg = 22`，`PoiseDmg = 14`，`EquipWeight = 6`，格挡减伤 `85%`，处决倍率 `2.6×`）
| 招式 | 动画状态名 | 前摇 W | 判定 A | 后摇 R | 总帧（秒） | 连段窗 ≥ | 滚窗 ≥ | 霸体 `[S,E)` | 伤害倍率 | 削韧倍率 | 耗精 | 顿帧 | 前冲 | 击退 | Hitbox 偏移 / 尺寸 |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| 轻 1 | `Attack_Light_01` | 2 | 2 | 4 | 8 (`0.67s`) | 4 | 5 | 无 | `1.00` | `1.00` | 16 | `0.045s` | `3.2` | `2.4` | `(0.85, 0.80)` / `(1.25, 0.90)` |
| 轻 2 | `Attack_Light_02` | 2 | 2 | 4 | 8 (`0.67s`) | 4 | 5 | 无 | `1.05` | `1.05` | 16 | `0.045s` | `3.5` | `2.6` | `(0.90, 0.80)` / `(1.30, 0.90)` |
| 轻 3 | `Attack_Light_03` | 4 | 2 | 6 | 12 (`1.00s`) | — | 8 | 无 | `1.25` | `1.30` | 20 | `0.065s` | `4.2` | `3.8` | `(1.00, 0.80)` / `(1.45, 0.95)` |
| 重击 | `Attack_Heavy` | 6 | 3 | 6 | 15 (`1.25s`) | — | 10 | 无 | `1.65` | `1.65` | 30 | `0.085s` | `4.8` | `5.0` | `(1.05, 0.80)` / `(1.55, 1.05)` |

#### B. 双手大剑（`weapon.greatsword`：`BaseDmg = 42`，`PoiseDmg = 28`，`EquipWeight = 16`，格挡减伤 `90%`，处决倍率 `2.1×`）
| 招式 | 动画状态名 | 前摇 W | 判定 A | 后摇 R | 总帧（秒） | 连段窗 ≥ | 滚窗 ≥ | 霸体 `[S,E)` | 伤害倍率 | 削韧倍率 | 耗精 | 顿帧 | 前冲 | 击退 | Hitbox 偏移 / 尺寸 |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| 轻 1 | `Attack_Light_01` | 5 | 3 | 7 | 15 (`1.25s`) | 9 | 11 | `[3, 8)` | `1.00` | `1.00` | 28 | `0.095s` | `3.0` | `4.8` | `(1.15, 0.85)` / `(1.85, 1.15)` |
| 轻 2 | `Attack_Light_02` | 7 | 3 | 8 | 18 (`1.50s`) | — | 13 | `[5, 10)` | `1.20` | `1.20` | 32 | `0.110s` | `3.6` | `5.5` | `(1.20, 0.85)` / `(1.95, 1.20)` |
| 重击 | `Attack_Heavy` | 9 | 3 | 10 | 22 (`1.83s`) | — | 16 | `[5, 12)` | `1.80` | `1.75` | 42 | `0.130s` | `4.5` | `7.2` | `(1.25, 0.90)` / `(2.10, 1.35)` |

### 3.3 翻滚三档（`LoadTierConfigSO`，严格与后续跳跃解耦）
| 档位 | 负重占比上限 | 总帧（12 FPS） | 无敌帧 `[S, E)` | 翻滚速度 | 耗精 | 精力回复倍率 | 穿身安全规则 |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `Light` | `≤ 0.35` | 7 (`0.58s`) | `[0, 5)` | `8.2` | `20` | `1.00×` | 进 `Roll` 切 `PlayerRolling` 层无视敌人碰撞 |
| `Medium` | `≤ 0.70` | 9 (`0.75s`) | `[1, 5)` | `6.6` | `24` | `0.90×` | 无敌帧结束立刻恢复 `Hurtbox` |
| `Heavy` | `> 0.70` | 12 (`1.00s`) | `[2, 5)` | `4.6` | `32` | `0.65×` | 翻滚结束若仍与敌人重叠，推离/延迟恢复物理碰撞防卡死 |

### 3.4 格挡与起手精准弹反（`GuardParryState`）
* **精准弹反窗**：按下格挡起手前 **2 帧（`[0, 2)` @ 12 FPS ≈ `0.167s`）**。
  * 正面接到 `CanBeParried == true` 的攻击 → **0 伤、0 耗精**、双方注入 **`0.12s` 重顿帧**、触发 `#E3DDD1` 骨白闪光、通知攻击者切入 **`ParriedStagger`（`1.40s` 大硬直 + 期间受击 `1.5×` 易伤）**。
* **防狂点冷却**：离开 `GuardParryState`（松键或切换状态）时启动 **`0.25s` 弹反冷却**；冷却内再按右键可立即进入普通格挡，但**不开启**前 2 帧精准弹反窗。
* **普通正面格挡**：按当前武器格挡减伤率削减血量伤害（剩余 `10%~15%` 削血），扣除 `incomingPoiseDamage × 0.85` 点精力；若格挡后精力 `≤ 0` 则立刻触发 **破防硬直（`GuardBreakStagger`，`1.10s`）**。
* **背面受击**：攻击来自角色背后时绕过格挡与弹反，全额结算伤害与削韧。

### 3.5 基础近战小怪（`enemy.ruin_sentinel`）
* **基底属性**：`HP = 125`、`Poise = 65`（1C-6B5 数值返修：禁止任何武器单发正面击破满韧敌人）、`MoveSpeed = 2.4 u/s`、`DetectRange = 7.5`、`AttackRange = 1.65`、`PreferredSpacing = 1.35`、`StaggerDuration = 2.20s`（破韧 `1.25×` 易伤）、`ParriedStaggerDuration = 2.40s`（弹反 `1.50×` 易伤）、潜行背刺首击 `1.75×` 伤害 / `1.60×` 削韧、处决倍率直剑 `2.60×` / 大剑 `2.10×`（14 帧 / 第 5 帧提交，存活目标播完整 `1.90s` 倒地 + `2.20s` 起身并享倒地保护）。
* **招式表（复用 `AttackStepSO`）**：
  * 快砍（`Enemy_Slash_Fast`）：`W5 / A2 / R6`（13帧），伤害 `18`，削韧 `20`，顿帧 `0.06s`，前冲 `2.6`，可弹反。
  * 慢刀重劈（`Enemy_Cleave_Slow`）：`W9 / A3 / R8`（20帧），伤害 `34`，削韧 `38`，顿帧 `0.10s`，前冲 `3.4`，可弹反（清晰抬手预警，专供练习抓快慢刀弹反与穿身滚）。

---

## 4. 三批次模块与契约划分（`AGENTS.md` 单向分层）

### Batch 1 · 战斗契约、属性组件与输入基底（`medium`）
* **`PixelSoul.Core.Combat`**
  * `IDamageable.cs`：`DamageOutcome`（`None / Hit / Guarded / GuardBroken / Parried / Invulnerable / Dead`）、`DamagePayload`、`DamageResult`、`IDamageable`（含可选 `OnParriedByDefender` 回调或结果字段供攻击者触发大硬直）。
  * `HitstopClock.cs`：纯 C# 局部顿帧时钟（`Trigger(float duration)` 取较大值不覆盖更长顿帧；`Step(float dt)` 返回扣除冻结后可供逻辑推进的 `effectiveDt`）。
  * `InputBuffer.cs`：新增 `InputCommandType.SwapWeapon = 9`。
* **`PixelSoul.Data.Combat`**
  * `AttackStepSO.cs`：向后兼容新增 `poiseDamageMultiplier`（默认 `1`）、`hyperArmorStartFrame` / `hyperArmorEndFrameExclusive`（默认 `0/0` 无霸体）、`knockbackImpulse`（默认 `2.5`）、`canBeParried`（默认 `true`），附 `IsHyperArmorFrame(int)`。
  * `CombatActorConfigSO.cs`：玩家/人形通用血、精、韧、移速、负重上限、血瓶与弹反冷却配置（带 `OnValidate`）。
  * `EnemyConfigSO.cs`：`Id`、`DisplayName`、`MaxHealth`、`MaxPoise`、`MoveSpeed`、`DetectRange`、`AttackRange`、`AttackPatterns`（`AttackStepSO[]`）、`StaggerDuration`、`ParriedStaggerDuration`、`ParriedDamageMultiplier`。
  * `SlashVfxDataSO.cs`：`VfxId`、`Frames`（`Sprite[]`，供 Aseprite 帧序列拖入）、`Fps`（默认 `12`）、`LocalOffset`、`TintHex`（默认 `#E3DDD1`）、无素材时程序回退参数（`FallbackRadius / FallbackArcDegrees`）。
* **`PixelSoul.Gameplay`**
  * `Input/IPlayerInputSource.cs`：扩展 `PlayerInputSnapshot` 增加 `SwapWeaponPressed`；新增纯 C# `SoulslikeInputResolver`（实现 `Shift + LeftClick` 互斥与手柄 RT 迟滞边沿）。
  * `Input/UnityInputSource.cs`：基于 `UnityEngine.InputSystem` 轮询键鼠与手柄（无设备时不抛异常），支持 `DebugResetPressed (F1)` 与 `DebugCycleLoadPressed (F2)`。
  * `Input/FakeInputSource.cs`：供 EditMode 单测逐帧回放输入快照。
  * `Combat/HealthComponent.cs`、`StaminaComponent.cs`、`PoiseComponent.cs`：纯 C# 核心逻辑类（`HealthModel` / `StaminaModel` / `PoiseModel`）+ 轻量 `MonoBehaviour` 壳，确保 EditMode 单测无需场景即可 100% 覆测边界条件。
  * `Movement/ActorMotor2D.cs`：纯平地水平移动、面向（`+1 / -1`）、攻击前冲脉冲、击退阻尼衰减、局部 `HitstopClock` 冻结（冻结期间暂存并恢复速度，绝不碰 `Time.timeScale`）。

### Batch 2 · 核心战斗 FSM、双武器切槽与攻防判定（`high`）
* `Combat/CombatEvents.cs`：单实体高频事件契约（供 `Presentation` 单向订阅）。
* `Combat/PlayerEquipment.cs`：主/副双武器管理（`PrimaryWeapon`、`SecondaryWeapon`、`ActiveSlot`、`TotalEquippedWeight` 固定计入双槽重量）。
* `Combat/CombatHitbox2D.cs` & `Combat/CombatHurtbox2D.cs`：单次攻击命中去重集合（同招不重复扣同一目标）、按面向镜像偏移、无敌帧关闭受击。
* `Combat/PlayerCombatController.cs` + `Combat/States/`（7 个独立状态类，单文件 `≤350` 行）：`Locomotion` / `Attack` / `Roll` / `GuardParry` / `Heal` / `Stagger` / `Dead`。

### Batch 3 · 基础近战小怪、3D→2D 表现桥接与白盒场景（`medium`）
* `Gameplay/Enemy/`：`EnemyCombatController` + 平地 AI 状态（待机/追击/快慢刀攻击/后摇/硬直/被弹反易伤/死亡）。
* `Presentation/`：`RigStudioPool`（主角 + 小怪独立 `256×256` 离屏槽位、X 轴间距 `10u` 防穿帮、错峰 12 FPS 抽帧）、`Rig3DPixelPresenter`、`ActorVisualBridge`、`SlashVfxPresenter`（有 `SlashVfxDataSO.Frames` 播 Aseprite 真帧，无素材自动生成 Waldgeist 像素弧线）。
* `UI/DebugHud/CombatDebugHud.cs`：纯 Waldgeist 色板极简调试条（HP/精力/韧性/负重档位/主副武器/状态+帧号/弹反提示）。
* `Editor/Setup/`：`Phase1ACombatDataGenerator.cs`（生成直剑/大剑/招式/翻滚/小怪 SO 资产）与 `SandboxCombatSceneBuilder.cs`（一键搭建 `Sandbox_Combat.scene`，优先挂载已放入约定目录的真美术资产，缺省回退白盒占位）。

---

## 5. 并行美术首批资产清单（供你同步在 Blender / Mixamo / Aseprite 制作）

> 严格对齐 [`docs/specs/pixel_pipeline.md`](pixel_pipeline.md) 与 [`docs/specs/palette_waldgeist.md`](palette_waldgeist.md)。**不阻塞 Batch 1~2 代码推进**，你在 Batch 3 汇合前把下面最小素材放进对应目录即可直接上屏：

| 资产 | 存放路径 | 硬性制作规范 |
| :--- | :--- | :--- |
| **1. 主角低模素体 FBX** | `Assets/_Project/Art/Models/Player/Hero_Base.fbx` | • 面数 `1,000~3,000` 三角面，**空手**，身高约 **`1.6m`**，正面/侧面按 Mixamo 标准导出<br>• 全部 UV 缩点映射至 [`Assets/Art/Palettes/waldgeist.png`](../../Assets/Art/Palettes/waldgeist.png)（推荐暗红披风 `#83473D`/`#66352E` 作 20% 视觉锚点）<br>• 上传 Mixamo 自动绑骨，下载 `FBX for Unity`（`With Skin`），Unity Rig 设为 `Humanoid`<br>• 右手骨骼（`mixamorig:RightHand`）下预留空挂点 **`WeaponSocket_R`**（可在 Unity Prefab 内建） |
| **2. 主角 Mixamo 原地动作 FBX** | `Assets/_Project/Art/Models/Player/Animations/` | • 全部勾选 **`In Place`（原地）** + `Without Skin` 导出<br>• 首批最小 7 个动作即可跑通全套状态：`Idle`、`Run`、`Attack_Light_01`（直剑横斩）、`Attack_Heavy`（大剑重劈）、`Roll`、`Guard`、`Stagger`（其余如 2/3 段、喝药、死亡可先复用或后补） |
| **3. 武器与独立副手盾 FBX** | `Assets/_Project/Art/Models/Weapons/Weapon_StraightSword.fbx`<br>`Assets/_Project/Art/Models/Weapons/Weapon_Greatsword.fbx`<br>`Assets/_Project/Art/Models/Weapons/Weapon_WoodenShield.fbx` | • 编辑模式下将原点（Origin）对齐至**手掌紧握的握把中心**（盾牌对齐背面中心握把/护臂贴合点）<br>• 剑类朝向统一：**剑尖朝 `+Y`，剑刃面朝 `+X`**；盾牌挂在独立左手 `ShieldSocket_L`，与单手武器解耦<br>• 执行 `Ctrl+A → All Transforms`（Transform 归零、缩放 `(1,1,1)`），UV 贴 `waldgeist.png` |
| **4. Aseprite 刀光与地砖** | `Assets/_Project/Art/Sprites/Vfx/Vfx_Slash_Straight.aseprite`<br>`Assets/_Project/Art/Sprites/Vfx/Vfx_Slash_Greatsword.aseprite`<br>`Assets/_Project/Art/Sprites/Tiles/Tile_RuinFloor.aseprite` | • 颜色模式设为 **`Indexed`** 并加载 [`Assets/Art/Palettes/waldgeist.gpl`](../../Assets/Art/Palettes/waldgeist.gpl)<br>• 刀光画布推荐 `128×96`（直剑）/ `192×128`（大剑），**3~4 帧**，主弧光 `#E3DDD1`、拖尾 `#879EA3` 或古金 `#A6884A`，Pivot 设在挥砍中心<br>• 地砖 `64×64`（或 `32×32` 半砖），用 `#4F493B` / `#78735D` / `#0B1016` 低饱和石材色<br>• 放入后由 `PixelAssetPostprocessor` 自动锁 `PPU=64 / Point / Compression=None` |
