# PixelSoul 五大核心子系统架构设计

> 本文档细化 `overview.md` 中的核心业务模块，重点解决：**类魂手感、离屏 3D→2D 扩展性、迷雾搜打撤闭环、黑市三阶段零重构演进、以及双层状态与存档安全**。

---

## 1. 类魂 2D 战斗引擎（`PixelSoul.Gameplay.Combat`）

### 1.1 实体节点隔离结构
逻辑实体与视觉表现严格分开，严禁把碰撞体挂在会水平翻转的视觉 `Quad` 下：

```text
PlayerRoot  (Rigidbody2D, CapsuleCollider2D, ActorMotor2D, PlayerCombatController, StaminaComponent, HealthComponent)
├── CombatAnchors   (仅通过 FacingDir = +1/-1 镜像本地 X 坐标)
│   ├── HitboxPivot (2D 攻击判定盒，由帧数据开关)
│   └── Hurtbox     (2D 受击盒，翻滚无敌帧期间关闭)
├── VisualRoot
│   └── PixelQuad   (Scale = (±4, 4, 1)，承载 RT_PlayerPixel，不带 Collider)
└── VfxAnchors
    └── SlashVfx    (2D Aseprite 像素刀光 Sprite，按 FacingDir 翻转)
```

### 1.2 显式战斗状态机（FSM）与动作承诺
```mermaid
stateDiagram-v2
    [*] --> Locomotion
    Locomotion --> Attack : 攻击输入且精力>0
    Locomotion --> Roll : 翻滚输入且精力>0
    Locomotion --> GuardParry : 按住格挡
    Locomotion --> Heal : 喝药且有余量
    Locomotion --> Interact : 开门 / 拾取 / 篝火

    Attack --> Attack : 连段取消窗 + 缓冲攻击
    Attack --> Roll : 后摇取消窗 + 缓冲翻滚
    Attack --> Locomotion : 动作完成

    Roll --> Locomotion : 翻滚收尾完成
    GuardParry --> Locomotion : 松开格挡
    GuardParry --> Stagger : 精力归零破防
    Heal --> Locomotion : 喝药动作完成
    Interact --> Locomotion : 交互完成或主动打断

    Locomotion --> Stagger : 受击且破韧
    Attack --> Stagger : 霸体外受击破韧
    Heal --> Stagger : 受击打断
    Stagger --> Locomotion : 硬直结束

    Locomotion --> Dead : HP <= 0
    Stagger --> Dead : HP <= 0
```

### 1.3 四大类魂核心机制的确定性实现
1. **12 FPS 确定性帧数据驱动（替代 `AnimationEvent`）**：
   * 每段攻击在 `AttackStepSO` 中以 **12 FPS 整数帧**配置：`WindupFrames`（前摇）、`ActiveFrames`（判定生效，半开区间 `[ActiveStartFrame, ActiveEndFrameExclusive)`）、`RecoveryFrames`（后摇）、`ComboCancelFromFrame`、`RollCancelFromFrame`、`HitstopDuration`、`ForwardLungeSpeed`（Phase 1A 统一固定前冲速度）、`StaminaCost`。
   * `AttackState` 按 `FixedUpdate` 累加攻击时钟（扣除局部 Hitstop 冻结时间），严格触发阶段切换并向表现层发事件，同时按进度同步 3D 动作与 2D 刀光。
2. **输入缓冲（`InputBuffer`，默认 `0.15s`）**：
   * `Update()` 捕获玩家按键并写入带时间戳的 `BufferedCommand`（Attack / Roll / Parry / Heal / QuickDrop）。
   * 状态机在到达允许取消帧或返回 `Locomotion` 时立即消费最近一条未过期指令；按下瞬间绝不吞键。
3. **穿身翻滚与负重联动（`LoadTierCalculator`）**：
   * 实时计算 **`TotalLoadWeight = EquippedWeaponsWeight + BagRelicsWeight`** 与 `LoadRatio = TotalLoadWeight / MaxCarryCapacity`，映射到三档 `LoadTier`（`Light` / `Medium` / `Heavy`）。装备主/副双武器均计入重量，迫使玩家在“战斗全面性”与“搜刮空间”间取舍。
   * 翻滚启动时从 `LoadTierConfigSO` 读取对应档位的 `IFrameStart/End`、`TotalFrames`、`RollSpeed`、`StaminaCost`、`StaminaRegenMultiplier`。
   * **防卡关硬约束（跳跃与负重严格解耦）**：负重仅作用于翻滚档位与精力恢复，**严禁衰减主角的跳跃初速度与最大跳跃高度**，避免满包时跳不上矮平台导致地形软锁。
   * **穿身防逼墙角**：进入 `RollState` 瞬间将角色与敌人的物理层碰撞屏蔽（`Physics2D.IgnoreLayerCollision` 或 `CapsuleCollider2D` 切至 `PlayerRolling` 层），翻滚结束且脱离重叠后恢复，同时关闭 `Hurtbox` 直到无敌帧结束。
4. **局部顿帧（Actor-Scoped Hitstop）**：
   * 命中瞬间仅向**攻击者 + 受击者**注入 `HitstopTimer`（如直剑 `0.05s`、大剑重击 `0.11s`），冻结双方的状态机计时、2D 位移与 `PixelAnimatorStepper`；**不修改 `Time.timeScale`**，确保玩家在顿帧期间按下的下一键完整进入 `InputBuffer`。

### 1.4 垂直空间、下落攻击与防逃课设计（Phase 1B 接入）
在 Phase 1A 纯平地战斗手感定型后，Phase 1B 扩展以下模块：
* **低矮单向平台与落坑**：`ActorMotor2D` 增加定高跳跃、单向平台（`PlatformEffector2D`）上穿与下蹲穿落、普通落地不扣血、不耗精且无落地硬直，以及空中承诺式的**下落攻击（`PlungeAttackState`）**；多层废墟跨楼层使用**楼梯/门切层交互**。
* **Boss 房纯平地约束**：所有 Boss / 守关精英房强制设计为纯平地，杜绝高低差地形逃课。
* **近战怪防逃课分支（不做复杂跳台寻路）**：敌人 AI 实时监测 `|player.y - enemy.y| > verticalCheeseThreshold`；超阈值且持续超过宽限时间时，近战怪直接切换为**远程投掷（石块/飞斧/秽物）逼迫玩家走位**，或**撤回守点并脱离仇恨回位**，彻底封死站台无伤白嫖。

---

## 2. 离屏 3D→2D 像素表现层与扩展池（`PixelSoul.Presentation`）

### 2.1 `IActorVisual` 统一表现抽象（完全单向事件驱动）
`Gameplay` 不持有表现层引用，仅触发实体级 C# 事件（如 `OnFacingChanged`、`OnActionStarted`、`OnHitstopStarted`、`OnDamaged`、`OnWeaponEquipped`），保证纯逻辑可在无渲染环境下直接单测。`Presentation` 通过 `ActorVisualBridge` 订阅这些事件并分发给 `IActorVisual` 实现：
* **`Rig3DPixelPresenter`**：用于主角与需要换装/复杂动作的人形精英（驱动 `PixelAnimatorStepper` + `WeaponVisualEquiper`，支持主手武器 `WeaponSocket_R` 与独立副手盾 `ShieldSocket_L` 解耦装卸）。
* **`Sprite2DPixelPresenter`**：用于纯 Aseprite 绘制的异形小怪、机关，以及需要清晰面部表情与立绘的营地/黑市 NPC（与 3D→2D 主角共用 `PPU=64` 与 Waldgeist 色板）。

### 2.2 离屏摄影棚多槽位池（`RigStudioPool`）
解决从“仅主角 1 个 `RigStudio`（M0）”平滑扩展到“主角 + 多人形敌人同屏（M2+）”的架构演进问题：
* 在远离关卡区域（如 `y = -500`）按固定间隔（如 X 轴每 `10` 单位一个槽位）管理 `RigSlot` 对象池，避免相邻模型互相穿帮入镜。
* 每个活跃 3D 角色租用 1 个 `RigSlot`（含专属 `256×256` `RenderTexture`，8 个同屏槽位总显存仅约 `2 MB`）。
* **交错抽帧渲染（Staggered 12 FPS）**：非主角槽位按帧索引错峰触发 `RigCamera.Render()`，保证每帧最多只做 1~2 次离屏小分辨率渲染，CPU/GPU 开销极低。
* **即时切招响应**：主角状态机在进入 `Attack / Roll / Hurt / Equip` 首帧立即调用 `PixelAnimatorStepper.ForceRefresh()`，彻底消除 12 FPS 抽帧带来的视觉延迟。

### 2.3 2D 像素质感与刀光协同
* 3D 模型统一使用 `waldgeist.png` 色板贴图 + 硬边 `Unlit` 或 2~3 阶 `SteppedToon3D` 材质。
* 2D 投影 `Quad` 使用自定义 `URP/PixelQuadOutline` Shader：采样 4 邻域 Alpha 绘制 1 像素 `#0B1016` 外描边，并暴露 `_HitFlashAmount`（受击瞬间叠加 `#E3DDD1` 骨白闪光）。
* 挥砍刀光完全由 `SlashVfxPresenter` 监听 `AttackState` 的 `Active` 阶段，在 2D 逻辑层同步播放 Aseprite 像素弧线动画。

---

## 3. 废墟迷雾搜打撤系统（`PixelSoul.Gameplay.Extraction` & `World`）

### 3.1 模块化剖面房间（`RoomController`）
参照《这是我的战争》多层剖面结构，3 层 8~10 房间由彼此独立的 `RoomController` 拼装：
* **房间状态**：`Hidden`（未探索，覆盖 `#0B1016` 剪影迷雾）→ `Revealed`（推门/进入后揭开）→ `Visited`（离开后保持弱暗化半可见或再度遮蔽，参数可配）。
* **门与上下层连接**：通过统一的 `RoomPortal / DoorInteractable` 组件处理水平门、单向反锁近路门与层间通道，开锁/推门瞬间解锁目标房间的 `RoomController` 并唤醒室内 AI。
* **迷雾内听声提示（`SoundPingEmitter`）**：处于 `Hidden` 房间内的巡逻怪按节拍发射 `SoundPingEvent(worldPos, intensity)`；表现层在迷雾图层上方绘制极克制的像素扩散波纹（`#879EA3` / `#E3DDD1`）并播放闷响低吼，还原“推门撞鬼”压迫感。

### 3.2 遗物背包与应急丢弃（`ExtractionBag`）
* 固定 `6~8` 格槽位（`RelicInstance[]`），每格存放 1 件遗物（无俄罗斯方块网格开销），总重量即时汇总并触发 `OnBagWeightChanged(totalWeight, loadTier)`。
* **应急丢弃（Quick Drop）**：战斗中按快捷键或点击槽位，立刻将指定（或最重）遗物实例化为地面的 `WorldLootPickup`，重算重量并当帧切回轻/中滚，支持脱险后回头捡回。
* **可选魂匣保险箱（`SafeBoxSlot`）**：预留 1 格免疫死亡掉落的槽位接口（默认容量可配为 `0` 或 `1`），方便后期验证平衡。

### 3.3 篝火撤离守点与贪婪下潜
* **撤离守点控制器（`ExtractionBonfire`）**：
  * 交互点燃进入 `Channeling`（默认 `15s`），触发局部警戒波，吸引相邻已连通房间的巡逻怪或按表刷新 1~2 波追击怪；玩家离开篝火安全圈过久则进度暂停/衰减。
  * 读条完成 → 调用 `GameSession.CompleteExtraction()` 提交战利品并返回 `Camp`。
* **贪婪下潜二选一**：
  * 清完当前层后，在关底篝火弹出抉择：
    * **撤离**：按当前层倍率带货结算回营地。
    * **下潜**：**不回复血瓶**，将 `ActiveRunState.CurrentDepth + 1`、`ValueMultiplier *= 2f`，载入/切入下一更深楼层并激活守关精英/Boss。

---

## 4. 黑市轻经营三阶段无痛演进架构（`PixelSoul.Gameplay.Market`）

核心设计原则：**底层定价、行情与交易服务从 Phase 1 就按最终形态建模，Phase 1 → 2 → 3 只做数据启用与 UI 升级，零业务逻辑推倒重写。**

```mermaid
flowchart LR
    Bag["带出的遗物仓库 (Stash)"] --> Pricing["PricingEngine (纯C#可测)"]
    Day["MarketDayState (每日行情 + 悬赏)"] --> Pricing
    Cust["CustomerArchetypeSO (顾客性格)"] --> Haggle["HaggleSession (议价状态机)"]
    Pricing --> Haggle
    Cleanse["CurseCleansingService (清洗诅咒)"] --> Bag
    Haggle -->|"成交"| Profile["PermanentProfileData (金币 + 阵营声望)"]
```

| 演进阶段（对齐 GDD §5.2） | 底层启用模块 | UI 视图层 | 需重写旧代码？ |
| :--- | :--- | :--- | :---: |
| **Phase 1（白盒闭环）** | `PricingEngine`（行情倍率固定 `1.0`、默认基础收购价）+ `MarketService.QuickSellAll()` + 武器强化/买血瓶 | `SimpleCampPanel`（一键卖出 + 强化按钮） | 基准版 |
| **Phase 2（行情联动）** | 启用 `MarketDayGenerator`（按日生成 2~3 条品类溢价行情 + 1 条定向悬赏单） | 在营地面板新增 `MarketBoardView`（风声与悬赏单） | **0 重写** |
| **Phase 3（黑市柜台）** | 启用 `HaggleSession`（顾客队列、心理价位区间、耐心值、情绪反馈）、`CurseCleansingService`、`FactionReputation` | 替换一键卖出面板为固定视角 `BlackMarketCounterView` | **0 重写** |

---

## 5. 双层状态隔离与版本化存档（`PixelSoul.App`）

### 5.1 永久层 vs 局内风险层（从数据结构根治爆装 Bug）
`GameSession` 严格持有两个独立对象：
* **`PermanentProfileData`（永久层，写入存档）**：
  * `Gold`、`PurifiedSouls`、`DayIndex`
  * `UnlockedWeapons`（武器 ID → 强化等级）
  * `PrimaryWeaponId` / `SecondaryWeaponId`（主/副双武器槽，副槽可空；两把武器重量均计入总负重）
  * `UnlockedTalents`（局外天赋 ID 集合）
  * `CampStash`（已成功带回但尚未卖出的遗物列表，支持“留着自用当护符”或“等好行情再卖”）
  * `FactionReputations`（各阵营声望）
  * `CurrentMarketDay`（当日行情与悬赏进度）
* **`ActiveRunState`（风险层，仅存在于下本期间）**：
  * `RunId`、`CurrentDepth`、`ValueMultiplier`、`RemainingFlasks`
  * `ExtractionBag`（本局搜刮的 6~8 格遗物，附带重量与诅咒标记）
  * `SafeBoxItem`（可选 1 格魂匣）
  * `UnpurifiedSouls`（本局未提纯魂）
  * `RevealedRoomIds`

### 5.2 结算事务规则
* **撤离成功**：`CompleteExtraction()` 对风险层遗物执行深拷贝与 `InstanceGuid` 去重校验后，整批原子提交 `ExtractionBag`、`SafeBoxItem` 与 `UnpurifiedSouls` 至 `PermanentProfileData`，推进 `DayIndex += 1`，清空 `ActiveRunState`，立即触发原子存档。
* **局内阵亡（永久层变更白名单）**：`FailRun()` **彻底丢弃 `ActiveRunState` 风险遗物与未提纯魂**；对 `PermanentProfileData` 仅允许两项白名单写入——① 将 `SafeBoxItem`（若有，深拷贝）转入 `CampStash`；② 推进 `DayIndex += 1`（刷新营地当日黑市，使玩家阵亡回营后仍可用仓库既有存货开门营业）。永久武器、强化等级、金币、已有存货、天赋与声望纹丝不动。

### 5.3 原子写入与版本迁移（`SaveManager`）
* 格式：UTF-8 JSON（`Application.persistentDataPath/saves/slot_0.json`），带顶层 `schemaVersion`（初始为 `1`）。
* 写入流程：序列化写入 `slot_0.json.tmp` → 校验非空 → 备份旧档到 `slot_0.json.bak` → 原子替换正式档，防止断电/崩溃坏档。
* 长期迭代兼容：加载时通过 `ISaveMigration[]` 链按 `schemaVersion` 顺序升版（如 `v1 → v2` 补默认新字段），老存档可无缝升级。
