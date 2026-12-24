# PixelSoul 核心数据契约与接口清单（Data Schemas）

> 本文档定义 `PixelSoul.Core` 与 `PixelSoul.Data` 的核心数据结构与接口骨架，作为后续所有模块开发的统一语言，防止字段命名漂移与跨层耦合。

---

## 1. 核心 ScriptableObject 配置蓝本（`PixelSoul.Data`）

> **硬规则**：所有 SO 仅在编辑器中配置，运行时严格只读；凡会被存档或网络/日志引用的资产均具备不可变唯一字符串 `Id`（推荐格式 `<domain>.<slug>`，如 `weapon.straight_sword`）。

### 1.1 武器与招式帧数据（`WeaponDataSO` / `AttackStepSO`）
```csharp
// PixelSoul.Data
public sealed class WeaponDataSO : ScriptableObject
{
    public string Id;                                // 如 "weapon.straight_sword" / "weapon.greatsword"
    public string DisplayName;
    public WeaponArchetype Archetype;                // StraightSword, Greatsword, ...
    public float BaseDamage;
    public float PoiseDamage;                        // 削韧值
    public float EquipWeight;                        // 武器重量（主/副双槽均计入总负重）

    // 招式连段（12 FPS 确定性帧数据）
    public AttackStepSO[] LightComboSteps;
    public AttackStepSO HeavyAttackStep;

    // 表现层绑定（Gameplay 层不解析，仅透传给 Presentation）
    public GameObject Weapon3DPrefab;
    public AnimatorOverrideController RigOverrideController;
}

public sealed class AttackStepSO : ScriptableObject
{
    public string AnimationStateName;                // 对应 3D Animator 状态名
    public int WindupFrames;                         // 前摇帧数（12 FPS 基准）
    public int ActiveFrames;                         // 攻击判定生效帧数
    public int RecoveryFrames;                       // 后摇帧数
    public int ComboCancelFromFrame;                 // 从第几帧允许响应下一段连击缓冲
    public int RollCancelFromFrame;                  // 从第几帧允许响应翻滚取消缓冲

    public float DamageMultiplier;                   // 相对武器 BaseDamage 的倍率
    public float StaminaCost;
    public float HitstopDuration;                    // 命中局部顿帧时长（秒）
    public Vector2 HitboxOffset;                     // 2D 判定盒相对角色偏移（按面向镜像）
    public Vector2 HitboxSize;
    public float ForwardLungeSpeed;                  // 挥砍前冲位移脉冲
    public string SlashVfxId;                        // 对应 2D Aseprite 刀光资源 ID
}
```

### 1.2 负重与翻滚三档配置（`LoadTierConfigSO`）
```csharp
public enum LoadTier { Light = 0, Medium = 1, Heavy = 2 }

[Serializable]
public struct RollTierSpec
{
    public LoadTier Tier;
    public float MaxLoadRatio;                       // 如 Light <= 0.35, Medium <= 0.70, Heavy > 0.70
    public int TotalFrames;                          // 12 FPS 总帧数
    public int IFrameStartFrame;                     // 无敌帧起止
    public int IFrameEndFrame;
    public float RollSpeed;                          // 2D 翻滚水平速度
    public float StaminaCost;
    public float StaminaRegenMultiplier;             // 如 Light 1.0, Medium 0.9, Heavy 0.65
}
```

### 1.3 战利品 / 古代遗物（`RelicItemSO`）
```csharp
[Flags]
public enum RelicTag
{
    None = 0,
    Sacred = 1 << 0,      // 圣骸（教团偏好）
    Ore = 1 << 1,         // 深渊矿石（铁匠偏好）
    Antique = 1 << 2,     // 贵族古董
    Occult = 1 << 3       // 秘术脏货
}

public sealed class RelicItemSO : ScriptableObject
{
    public string Id;                                // 如 "relic.gilded_chalice"
    public string DisplayName;
    public Sprite PixelIcon;                         // Aseprite 导入的 2D 图标（PPU=32）
    public RelicTag Tags;
    public float Weight;                             // 直接影响轻/中/胖滚
    public int BaseValue;                            // 基准卖价
    public bool CanSpawnCursed;                      // 是否可能附带未鉴定/诅咒状态
    public int CleanseCost;                          // 清洗诅咒费用
    public CombatCharmEffectSO OptionalCharmEffect;  // 非空时支持“留着自用”vs“卖掉”二选一
}
```

### 1.4 敌人配置（`EnemyConfigSO`）
```csharp
public sealed class EnemyConfigSO : ScriptableObject
{
    public string Id;                                // 如 "enemy.ruin_sentinel"
    public string DisplayName;
    public EnemyVisualKind VisualKind;               // Rig3D 或 Sprite2D
    public float MaxHealth;
    public float MaxPoise;
    public float MoveSpeed;
    public float DetectRange;
    public float AttackRange;
    public AttackStepSO[] AttackPatterns;            // 复用统一 12 FPS 攻击帧数据！
    public int SoulReward;
    public LootTableSO DropTable;
}
```

### 1.5 黑市行情、悬赏与顾客（`MarketTrendSO` / `CustomerArchetypeSO`）
```csharp
public sealed class MarketTrendSO : ScriptableObject
{
    public string Id;
    public string RumorHeadline;                     // 如“教团高价急收圣骸，溢价 50%”
    public RelicTag TargetTag;
    public float PriceMultiplier;                    // 如 1.5f
    public string TargetFactionId;
}

public sealed class CustomerArchetypeSO : ScriptableObject
{
    public string Id;                                // 如 "customer.zealot", "customer.gambler"
    public string DisplayName;
    public RelicTag PreferredTags;
    public bool AcceptsCursedItems;                  // 赌徒可低价直接收脏货
    public float InitialOfferRatio;                  // 初始心理出价比例
    public float MaxWillingRatio;                    // 心理上限比例
    public int MaxPatience;                          // 最多可议价回合数
    public string FactionId;                         // 交易成功增加的阵营声望
}
```

### 1.6 全局内容索引（`GameDatabaseSO`）
集中维护所有可持久化配置表（`Weapons`、`Relics`、`Enemies`、`MarketTrends`、`Customers`），提供 `O(1)` 的 `TryGetById(string id)` 查询，并在 `PixelSoul.Editor` 中附带一键校验菜单（检查空 ID、重复 ID、断链引用）。

---

## 2. 运行时核心状态模型（纯 C#，可序列化与单测）

### 2.1 遗物运行时实例（`RelicInstance`）
```csharp
[Serializable]
public sealed class RelicInstance
{
    public string InstanceGuid;                      // 单个物品实例唯一标识
    public string ItemId;                            // 指向 RelicItemSO.Id
    public bool IsCursed;                            // 未清洗诅咒状态
    public float AcquiredDepthMultiplier;            // 携带时的楼层价值倍率（下潜翻倍）
}
```

### 2.2 永久档案 vs 局内风险态
```csharp
[Serializable]
public sealed class PermanentProfileData
{
    public int SchemaVersion = 1;
    public int Gold;
    public int PurifiedSouls;
    public int DayIndex = 1;
    public string PrimaryWeaponId = "weapon.straight_sword";
    public string SecondaryWeaponId = string.Empty;  // 副武器槽（可为空，两槽重量均计入总负重）
    public List<WeaponUpgradeRecord> Weapons;
    public List<string> UnlockedTalentIds;
    public List<RelicInstance> CampStash;
    public List<FactionStanding> Factions;
    public MarketDaySnapshot ActiveMarketDay;
}

public sealed class ActiveRunState
{
    public int CurrentDepth = 1;
    public float ValueMultiplier = 1f;
    public int RemainingFlasks;
    public int MaxFlasks;
    public int UnpurifiedSouls;
    public int BagCapacitySlots = 6;                 // MVP: 6~8 格
    public float MaxCarryWeight = 100f;
    public List<RelicInstance> BagItems = new();
    public RelicInstance SafeBoxItem;                // 可选 1 格魂匣
    public HashSet<string> RevealedRoomIds = new();
}
```

---

## 3. 跨层核心接口（按所属程序集严格划分）

### 3.1 `PixelSoul.Core` 公共契约
```csharp
// 战斗受击统一契约（主角、小怪、精英、可破坏门共用）
public interface IDamageable
{
    bool CanReceiveDamage { get; }
    DamageResult ApplyDamage(in DamagePayload payload);
}

// 场景交互统一契约（推门、拾取遗物、激活撤离篝火、下潜入口、黑市柜台）
public interface IInteractable
{
    string PromptKey { get; }
    bool CanInteract(in InteractionContext ctx);
    void Interact(in InteractionContext ctx);
}

// 存档迁移契约（支持长期版本升级）
public interface ISaveMigration
{
    int FromVersion { get; }
    int ToVersion { get; }
    string MigrateJson(string rawJson);
}
```

### 3.2 `PixelSoul.Presentation` 表现层抽象（仅由表现层持有并订阅 `Gameplay` 事件）
```csharp
// 屏蔽 3D 离屏 Rig 与 2D Aseprite 精灵差异；Gameplay 层不引用此接口
public interface IActorVisual
{
    void SetFacing(int facingSign);                  // +1 右 / -1 左
    void PlayAction(string stateName, bool forceImmediateRefresh);
    void TriggerHitstop(float duration);
    void TriggerHitFlash(float duration);
    void EquipWeaponVisual(WeaponDataSO weapon);
}
```

---

## 4. 全局事件通道清单（`Assets/_Project/Data/Events/`）

| 事件资产名 | 类型 | 触发时机 | 典型监听方 |
| :--- | :--- | :--- | :--- |
| `Evt_RunStarted` | `VoidEventChannelSO` | 从营地进入废墟 | HUD、BGM、废墟初始化器 |
| `Evt_BagWeightChanged` | `LoadStateEventChannelSO` | 拾取/应急丢弃遗物 | HUD 负重表、玩家翻滚档位、音效 |
| `Evt_RoomRevealed` | `StringEventChannelSO` | 推开门揭开房间迷雾 | 迷雾渲染器、小地图/剖面提示、AI 唤醒 |
| `Evt_SoundPingEmitted` | `SoundPingEventChannelSO` | 迷雾内怪物移动/低吼 | 迷雾声波 VFX、空间音效 |
| `Evt_ExtractionProgress` | `FloatEventChannelSO` | 撤离篝火守点读条更新 | HUD 读条、篝火粒子与音效 |
| `Evt_RunEnded` | `RunResultEventChannelSO` | 撤离成功或阵亡 | `GameSession` 结算、`SceneFlowController` |
| `Evt_MarketDayAdvanced` | `VoidEventChannelSO` | 新的一天刷新黑市风声 | 行情板 UI、顾客队列生成器 |
