# PixelSoul 项目文档索引

> **项目定位**：2D 横版类魂动作 × 单机 PvE 搜打撤 × 固定柜台黑市轻经营（暗黑复古像素风格）
> **当前引擎环境**：Tuanjie `1.11.2`（Unity `2022.3.62t19`）· URP `14.2.0-t1`（Universal 2D 模板）

---

## 文档目录

| 文档 | 路径 | 定位与内容 |
| :--- | :--- | :--- |
| **Agent 工作约束** | [`AGENTS.md`](../AGENTS.md) | 全局硬约束、分层红线与按需文档路由（保持极简，常驻上下文开销低） |
| **分阶段研发路线图** | [`docs/roadmap.md`](roadmap.md) | M0 → Phase 1A（平地战斗）→ Phase 1B（矮平台/落坑/防逃课）→ Phase 1C（可玩 Demo）→ Phase 2（搜打撤）→ Phase 3（黑市三阶段） |
| **Phase 1C 战斗优化与 Demo 验收手册** | [`docs/specs/phase1c_combat_design.md`](specs/phase1c_combat_design.md) | 双武器实装帧表、动作与命中反馈、场景路线、分批实施与试玩记录 |
| **核心玩法设计文档（GDD）** | [`docs/gdd/core_design.md`](gdd/core_design.md) | 体验循环、类魂战斗四支柱、迷雾搜打撤与负重翻滚、黑市柜台轻经营、MVP 范围与三阶段演进 |
| **总体架构设计** | [`docs/architecture/overview.md`](architecture/overview.md) | 架构选型依据、asmdef 分层依赖、`_Project` 目录规范、事件通信、场景流与测试护栏 |
| **五大子系统设计** | [`docs/architecture/subsystems.md`](architecture/subsystems.md) | 类魂 2D 战斗引擎、离屏 3D→2D 对象池、迷雾搜打撤、黑市三阶段零重构架构、双层状态与存档 |
| **核心数据契约** | [`docs/architecture/data_schemas.md`](architecture/data_schemas.md) | ScriptableObject 配置蓝本、运行时状态模型、跨层接口与全局事件通道清单 |
| **Phase 1A 战斗与美术接入规格** | [`docs/specs/phase1a_combat.md`](specs/phase1a_combat.md) | 纯平地类魂键位、12 FPS 招式与翻滚帧表、精力/韧性/弹反规则、三批次契约与首批 Blender/Mixamo/Aseprite 资产清单 |
| **技术与资产管线规格书** | [`docs/specs/pixel_pipeline.md`](specs/pixel_pipeline.md) | `960×540` / `PPU=64` 全局硬约束、Blender/Mixamo/Aseprite 资产准备、URP 双渲染器、离屏 3D 转 2D 像素管线与核心驱动脚本 |
| **Waldgeist 调色板规范** | [`docs/specs/palette_waldgeist.md`](specs/palette_waldgeist.md) | 基准色板三种格式（`.png` / `.gpl` / `.hex`）的用途与导入规范、39 色精确色号表及 70/20/10 功能色域分配 |

---

## 关联资产目录

- **基准调色板源文件**：`Assets/Art/Palettes/`
  - `waldgeist.png`（`1248×32`，每色块 `32×32` 无损，供 Blender / Unity 3D 色板 UV 映射）
  - `waldgeist.gpl`（GIMP Palette 标准格式，供 Aseprite 2D 像素绘制）
  - `waldgeist.hex`（39 色纯文本十六进制色号，供 Agent / Shader / UI 直接读取）

---

## 当前工程包状态核对

- 已安装：`com.unity.render-pipelines.universal`（`14.2.0-t1`）、`com.unity.2d.pixel-perfect`（`5.1.0`）、`com.unity.2d.aseprite`（`1.1.9`）
- M0 引入：`com.unity.inputsystem`（手柄 + 键鼠双端与 `0.15s` 输入缓冲）
- 待按需评估：`com.unity.cinemachine`（如后期需要复杂轨道镜头；MVP 可先用轻量自定义像素对齐跟随镜头）
