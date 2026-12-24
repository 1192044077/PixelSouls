# 2D 横版类魂（搜打撤）技术与资产管线准备规格书

> **文档用途**：供开发 Agent / 开发者在项目初始化阶段严格执行，完成 Unity 2D (URP) 工程配置、离屏 3D 骨骼转 2D 像素管线搭建，以及外部资产（Blender / Mixamo / Aseprite）的导入与对齐规范。

---

## 1. 项目与视觉规格基准（全局硬约束）

* **画面风格**：《渎神》路线（低饱和暗黑复古风化石材、铁锈棕、干血红、暗古金、近纯黑剪影前景与迷雾）。
* **像素密度**：高清晰暗黑像素密度（`960×540 / PPU = 64`，支持 1080p 精确 2× 与 4K 精确 4× 整数缩放，兼顾细腻铠甲/面部剪影与硬核像素颗粒感）。
* **核心渲染架构**：逻辑层为纯 2D 物理（`Collider2D` / `Rigidbody2D`），角色表现层采用**离屏 3D 摄影棚（Off-screen Photo Booth）+ RenderTexture 实时降采样投影**。

| 参数项 | 强制设定值 | 说明与约束 |
| :--- | :--- | :--- |
| **虚拟分辨率** | `960 × 540` | 挂载 `Pixel Perfect Camera` 锁定全局像素网格（1080p = 2×、4K = 4×） |
| **全局 PPU** | `64` | 1 Unity 单位 = 64 像素 |
| **2D 地砖尺寸** | `32 × 32` 或 `64 × 64` | 屏幕宽度约 15 块 64px 大砖 |
| **主角 3D 身高** | 约 `1.6` 单位（米） | 渲染后约 `102` 像素高 |
| **离屏 RenderTexture** | `256 × 256` | 预留双手大剑、长枪大范围挥砍空间，防止剑尖裁切 |
| **离屏正交相机 Size** | `2.0` | 公式：$\text{Size} = \frac{\text{RT 高度}}{2 \times \text{PPU}} = \frac{256}{2 \times 64} = 2.0$ |
| **2D 投影 Quad 缩放** | `(4, 4, 1)` | 严格等于 `Ortho Size × 2`，保证 3D 1 米 = 2D 1 单位 |

### 调色板与后期无痛换色规范
* **已锁定基准色板（Lospec）**：**`Waldgeist`（39 色）**，全能覆盖冷暗遗迹与暖暗黑市。详见 [`docs/specs/palette_waldgeist.md`](palette_waldgeist.md)（含全部 39 色精确 HEX/RGB 与功能分区）。
* **三种格式分工（已入库至 `Assets/Art/Palettes/`）**：
  * `waldgeist.png`（`1248×32`，每色块 `32×32`）：供 **Blender 与 Unity** 作为 3D 色板贴图，Unity 导入设为 `Filter Mode: Point`、`Compression: None`、取消勾选 `Generate Mip Maps`。
  * `waldgeist.gpl`（GIMP Palette）：供 **Aseprite** 绘制 2D 像素素材（`Load Palette` 或放入 Aseprite `palettes` 文件夹）。
  * `waldgeist.hex`（纯文本十六进制色号）：供 **Agent 与 Unity 编写代码 / Shader / 2D 灯光 / UI** 直接抄精准色号，严禁凭感觉随意取色。
* **功能色域分配**：
  * **环境与墙体（70%）**：低明度低饱和暗灰/石褐/近纯黑（前景实体墙面做成暗色剪影砖块）。
  * **主角与敌人（20%）**：中饱和 + 清晰轮廓，主角保留高辨识度视觉锚点色（如暗红披风）。
  * **预警与战利品（10%）**：最高明度纯色（骨白/亮红仅给弹反与危险预警，古金/魂火青仅给高价遗物与撤离篝火）。
* **无痛换色约束**：
  * Aseprite 所有 2D 素材必须使用 **`Indexed`（索引颜色模式）** 并固定槽位顺序。
  * Blender 所有 3D 模型使用**色板 UV 映射法（Palette Mapping）**，共用同一张 `waldgeist.png`。

---

## 2. 四项前期资产准备工作（Blender + Mixamo + Aseprite）

### 准备一：全局 PPU 与调色板资产锁定（已完成入库）
* **任务**：下载选定的 Lospec 调色板 `waldgeist.png` / `waldgeist.gpl` / `waldgeist.hex`，放入 Unity `Assets/Art/Palettes/` 目录。
* **验收标准**：项目内所有 2D/3D 资产均引用同一套基准色板；全局 `PPU = 64` 写入导入预设（Preset）；`waldgeist.png` 在 Unity 中关闭压缩与 MipMap 并设为 `Point`。

### 准备二：空手低模素体与 Mixamo 标准绑骨
* **任务**：
  1. 在 Blender 中准备主角 3D 低模（T-Pose 或 A-Pose，面数 `1,000 ~ 3,000` 三角面，**手里必须为空**，不合并武器网格）。
  2. 导出 `.fbx` 上传至 Mixamo 自动绑骨，下载带皮肤基础模型（`With Skin`）。
  3. 在 Mixamo 下载测试动作（待机、跑动、翻滚、直剑/大剑攻击），勾选 **`In Place`（原地播放）**，导出格式选 `FBX for Unity` + `Without Skin`。
* **验收标准**：模型导入 Unity 后，Rig 设为 `Humanoid`，点击 `Configure` 确认所有核心人体骨骼均为绿色映射，预览动作无穿模扭曲。

### 准备三：3D 武器握柄原点与朝向批处理规范
* **任务**：在 Blender 编辑模式下调整所有测试武器（如直剑、双手大剑）：
  1. 将物体原点（Origin）精准对齐至**角色手掌紧握的剑柄中心**。
  2. 统一所有武器朝向：**剑尖指向 `+Y` 轴，剑刃面朝 `+X` 轴**。
  3. 执行 `Ctrl + A → All Transforms` 应用全部位移、旋转与缩放。
* **验收标准**：在 Blender 中选中任意武器，变换面板显示 `Location = (0,0,0)`、`Rotation = (0,0,0)`、`Scale = (1,1,1)`，且原点位于握把中心。

### 准备四：Aseprite 最小 2D 资产与 Unity 导入配置
* **任务**：
  1. 确认 Unity Package Manager 已安装官方包 **`2D Aseprite Importer`**（当前工程已包含 `com.unity.2d.aseprite@1.1.9`）。
  2. 在 Aseprite 加载 `waldgeist.gpl`，绘制最小验证素材：1 套基础废墟剪影地砖（`32×32` 或 `64×64`）、1 组 3~5 帧骨白高对比度像素刀光弧线、若干战利品测试图标。
  3. 直接将 `.aseprite` 源文件导入 Unity，强制设置 `Pixels Per Unit = 64`、`Filter Mode = Point (no filter)`、`Compression = None`。
* **验收标准**：2D 素材在场景中边缘锐利无灰边模糊，刀光动画可直接生成 `AnimationClip` 并在 2D 逻辑层叠加。

---

## 3. Unity 2D (URP) 工程初始化与双渲染器配置

> **核心避坑**：`Universal 2D` 模板默认仅启用 `Renderer 2D`，会忽略 3D 方向光导致离屏 3D 角色发黑。必须配置双渲染器。

### 步骤 1：创建项目与图层隔离
1. 使用 Unity Hub 的 **`Universal 2D`**（或 `2D (URP)`）模板新建项目（已完成）。
2. 打开 `Edit → Project Settings → Tags and Layers`，新增自定义图层 **`PixelRig`**。
3. 选中场景中的 2D 主相机（`Main Camera`），在其 `Culling Mask` 中**取消勾选 `PixelRig`**。

### 步骤 2：配置 URP 双渲染器
1. 在 `Assets/Settings/` 下右键 `Create → Rendering → URP Universal Renderer`，命名为 **`URP_3D_RigRenderer`**（确认为 `Universal Renderer Data`）。
2. 选中当前生效的 `UniversalRenderPipelineAsset`（当前路径：`Assets/Settings/UniversalRP.asset`）。
3. 展开 `General → Renderer List`：
   * `0 号槽位`：保持默认的 `Renderer2D`（设为 Default）。
   * `1 号槽位`：点击 `+` 号，拖入 **`URP_3D_RigRenderer`**。

* **验收标准**：`Renderer List` 同时存在 2D 与 3D 两个渲染器且控制台无报错；2D 场景可正常使用 `Light 2D`。

---

## 4. 离屏 3D 转 2D 像素管线搭建

### 步骤 1：创建低分辨率 RenderTexture
在 `Assets/RenderTextures/` 下创建 `RenderTexture`，命名为 **`RT_PlayerPixel`**，严格按以下参数配置：
* **Size**：`256 × 256`
* **Anti-Aliasing**：`None`（严禁开启抗锯齿）
* **Filter Mode**：`Point (no filter)`
* **Depth Buffer**：`At least 16 bits depth`
* **Color Format**：`R8G8B8A8_UNORM`（带 Alpha 透明通道）

### 步骤 2：搭建离屏摄影棚（`RigStudio`）
1. 在场景远离关卡处（如 `(0, -500, 0)`）新建空物体 `RigStudio`，放入 3D 骨骼主角模型，将其及所有子节点的 Layer 设为 **`PixelRig`**，角色侧面朝向 `+X`。
2. 在 `RigStudio` 下新建相机 **`RigCamera`**，摆在角色正前方（相对坐标如 `(0, 1.0, -5)`，看向角色中心）：
   * **Projection**：`Orthographic`
   * **Size**：`2.0`
   * **Renderer**：切换为 **`URP_3D_RigRenderer`**（关键步骤）
   * **Background Type**：`Solid Color`，颜色设为 `(0, 0, 0, 0)`（Alpha 必须为 0）
   * **Culling Mask**：仅勾选 `PixelRig`
   * **Target Texture**：拖入 `RT_PlayerPixel`
   * **Allow MSAA**：取消勾选
3. 在 `RigStudio` 内放置一盏专属 3D `Directional Light`，将其 `Culling Mask` 设为仅照射 `PixelRig` 层。

### 步骤 3：挂载 2D 逻辑主角投影面片
1. 在纯 2D 逻辑主角节点下新建 `Quad`，**移除其 `MeshCollider`**。
2. 创建材质（Shader 选 `Universal Render Pipeline/Unlit`，Surface Type 选 `Transparent`，勾选 `Alpha Clipping`），Base Map 拖入 `RT_PlayerPixel`。
3. 将 `Quad` 的 `Scale` 设为 **`(4, 4, 1)`**。
4. **左右转身规范**：主角朝左时，直接将 `Quad` 的 `Scale.x` 改为 `-4`，**禁止旋转离屏 3D 角色本身**。

### 步骤 4：像素质感提纯约定（后续 Shader 阶段）
* 3D 角色与武器材质禁用平滑 PBR，改用 `Unlit` 或 2~3 阶硬边卡通着色（Stepped Toon），防止光照冲散调色板。
* `Quad` 显示材质后续叠加 1 像素外描边（采样上下左右 4 邻域 Alpha，描边推荐色 `#0B1016`）。
* 挥砍刀光禁止在 3D 层使用 `TrailRenderer`，统一在 2D 逻辑层同步播放 Aseprite 像素刀光 Sprite（主色 `#E3DDD1`）。

---

## 5. 核心驱动脚本实现（Agent 代码落地）

### 5.1 抽帧控制器与顿帧驱动（`PixelAnimatorStepper.cs`）
关闭 `Animator` 与 `RigCamera` 的每帧自动更新，按 `12 FPS` 同步步进，消除 60 帧皮影戏感，同时原生支持受击顿帧（Hitstop）与零延迟切招刷新。

```csharp
using UnityEngine;

public class PixelAnimatorStepper : MonoBehaviour
{
    [SerializeField] private Animator rigAnimator;
    [SerializeField] private Camera rigCamera;
    [SerializeField] private float targetFps = 12f;

    private float _timer;
    private float _hitstopTimer;

    private void Awake()
    {
        rigAnimator.enabled = false;
        rigCamera.enabled = false;
        StepOnce(0f);
    }

    private void Update()
    {
        if (_hitstopTimer > 0f)
        {
            _hitstopTimer -= Time.deltaTime;
            return;
        }

        float stepInterval = 1f / Mathf.Max(1f, targetFps);
        _timer += Time.deltaTime;

        if (_timer >= stepInterval)
        {
            _timer -= stepInterval;
            StepOnce(stepInterval);
        }
    }

    /// <summary>
    /// 攻击/翻滚状态切换瞬间主动调用，消除等待下一次抽帧导致的视觉输入延迟。
    /// </summary>
    public void ForceRefresh(float deltaTime = 0f)
    {
        _timer = 0f;
        StepOnce(deltaTime);
    }

    public void TriggerHitstop(float duration) => _hitstopTimer = duration;

    private void StepOnce(float dt)
    {
        rigAnimator.Update(dt);
        rigCamera.Render();
    }
}
```

### 5.2 武器挂点换装与模组切换（`WeaponVisualEquiper.cs`）
在 3D 角色右手骨骼（如 `hand_r`）下建空节点 `WeaponSocket_R`，左手骨骼（`hand_l`）下建独立副手空节点 `ShieldSocket_L`（与单手武器严格解耦；双手武器仅临时收起隐藏副手盾）。切换武器时自动挂载模型、递归修正 `PixelRig` 图层、替换 `AnimatorOverrideController` 并立刻重拍一帧。

```csharp
using UnityEngine;

public class WeaponVisualEquiper : MonoBehaviour
{
    [SerializeField] private Transform weaponSocket;
    [SerializeField] private Animator rigAnimator;
    [SerializeField] private PixelAnimatorStepper stepper;
    [SerializeField] private string rigLayerName = "PixelRig";

    private GameObject _currentWeaponObj;

    public void Equip(GameObject weaponPrefab, AnimatorOverrideController overrideController)
    {
        if (_currentWeaponObj != null)
            Destroy(_currentWeaponObj);

        if (weaponPrefab != null)
        {
            _currentWeaponObj = Instantiate(weaponPrefab, weaponSocket);
            _currentWeaponObj.transform.localPosition = Vector3.zero;
            _currentWeaponObj.transform.localRotation = Quaternion.identity;
            SetLayerRecursively(_currentWeaponObj, LayerMask.NameToLayer(rigLayerName));
        }

        if (overrideController != null)
            rigAnimator.runtimeAnimatorController = overrideController;

        stepper.ForceRefresh(0f);
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
```

---

## 6. Agent 执行验收清单

Agent 完成工程搭建与脚本挂载后，需逐项确认以下结果：
1. **双渲染器生效**：离屏 `PixelRig` 层的 3D 测试体受 3D 方向光影响呈现清晰明暗；2D 主场景 `Light 2D` 正常工作，主相机看不到离屏 3D 模型。
2. **像素无抖动对齐**：运行后 2D 画面中的 `Quad` 角色背景完全透明、边缘硬朗无灰边；左右移动和翻转（`Scale.x = -4`）时像素块稳定不闪烁。
3. **抽帧与响应正常**：角色待机/移动呈干脆的 12 FPS 逐帧跳变；调用 `ForceRefresh()` 时画面无迟滞；Profiler 中 `RigCamera.Render` 仅按抽帧频率触发。
4. **换装闭环验证**：调用 `WeaponVisualEquiper.Equip()` 切换直剑与大剑 Prefab 及对应 `AnimatorOverrideController`，并独立调用 `EquipOffhand()` / `ClearOffhand()` 装卸副手木盾，2D 画面瞬间完成换装与动作模组切换，大剑挥砍最远端不被 `256×256` 画幅裁切。

---

## 附录：Waldgeist 39 色快速索引

> 完整 RGB、功能色域与场景推荐配置请查看 [`docs/specs/palette_waldgeist.md`](palette_waldgeist.md)。

```text
#A6884A  #906C30  #825337  #83473D  #66352E  #562923  #612638  #46332C
#323230  #3E4055  #382D35  #323B42  #1F2D36  #141F25  #0B1016  #245273
#4E7499  #5E7E8B  #798A92  #879EA3  #E3DDD1  #BDBBAE  #AF9E94  #907C75
#A29F7E  #969372  #78735D  #696353  #4F493B  #212528  #595C55  #4B4E4F
#57562A  #675F30  #727234  #73804B  #5F7B53  #3B6D62  #32534A
```
