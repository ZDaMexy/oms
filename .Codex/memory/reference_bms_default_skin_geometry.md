---
name: reference_bms_default_skin_geometry
description: BMS 默认几何旋钮、归一化地雷与 HUD/gauge 视觉合同
metadata:
  node_type: memory
  type: reference
---

# BMS 默认几何召回

权威当前态：[P1-A STATUS](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md)；皮肤约束：[P1-A CONSTRAINTS](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md)。本文件只记反直觉旋钮。

## 车道与音符

- 物理 lane 宽 = `RelativeWidth / TotalRelativeWidth × PlayfieldWidth`。同比缩放所有 relative width 会被归一化抵消。
- production总物理宽由唯一`BmsGameplayLayoutSolver`读取`BmsGameplayLayoutConfiguration`后结合safe bounds、aspect/DPI求解；scratch:key比例来自该配置的`ScratchLaneRelativeWidth/NormalLaneRelativeWidth`。`BmsPlayfieldLayoutProfile`只是同一solver产出的兼容view，不能另调`CreateDefault()`形成第二几何authority。
- `BmsRulesetSetting.PlayfieldWidth` 不覆盖 strict profile；不要把已删除的 scale/offset config 接回来。
- 不把 solver 缺省值当内置成品值：scratch:key `1.5:1`、playfield height `0.92` 是未声明配置的兼容默认；oms iidx style 5/7/14K 的白/黑/皿轨为参考图测得约 `54:42:92`，皿旁无额外间隔，不是官方像素规格。`BlackLaneWidth` 只读选定包 accepted declaration，缺失/非法回到该次已解析 normal width；9K 不按黑白键分宽。最终像素尺寸服从唯一 solver；`LongNoteBodyWidth` 独立要求 finite 且 `0 < width <= 1`，缺失/非法按 typed 原因回到默认。测量与边界见[轨宽记录](../../doc_md/other/SKIN_SIMPLE_LANE_PROPORTIONS_20260913.md)。
- playfield 顶边贴屏，`HitTargetVerticalOffset=0`。改变高度只改像素路程，不改 GN/TimeRange；不要重加整体向下 offset。
- 外侧音符变窄或边缘变暗，先比较同一帧的实白区与已求解的轨道宽，再检查 `stage.foreground` 的遮挡。14K 的 1P 第 7 键、2P 第 1 键都贴着各自舞台的外缘。oms iidx style 将边框合进 `playfield.baseplate` 后恢复完整音符，证据见[边框回放](../../doc_md/subline/P1-A/CHANGELOG.md#2026-12-05-静线读谱区边框)。

## LN 视觉

- managed source-bound body 与程序化默认 body 共用同一个真实保持状态宿主：Idle/Holding 保留 active material 色彩、alpha `0.8`，Broken 灰暗、alpha `0.32`，约 `80ms` tint/fade。仅 HCN regrab 可从 Broken 回 Holding，CN/LN 不可；异步 material 在状态改变后到达时必须立即继承当前状态。
- 旧程序化 tail 的 `Alpha=0` 只是迁移期视觉对照；当前缺件由内置保底包的公开完整素材补齐，不代表全局透明尾部。tail judgement 与皮肤 lookup 仍存在。

## HUD 合同

- groove gauge 使用同一 snapshot 的独立 Gauge surface，与 playfield 对齐；存在独立键区时位于键区下方，不能把“判定线下方”当作贴紧判定线的固定坐标。HUD 装配仍由 `IBmsHudLayoutDisplay.SetComponents(wrappedHud,gauge,combo)` 接入，作者控制其表现。
- combo 的当前作者布局在 playfield 内与判定文字相邻；不要把早期几何中心位置当作必须恢复的固定坐标。
- `BmsGaugeBar : HealthDisplay` 会被 `HUDOverlay.ShowHealthBar=false` 淡出；BMS gauge 必须在自身订阅中重申可见。测试必须使用真实 HUDOverlay，裸 DI 容器复现不了。
- upstream 默认 combo 是 `LegacyDefaultComboCounter`，不是 `ComboCounter`。从 wrapped HUD 配置树移除时要同时匹配它与 leaderboard；用户要求“移除”，不要用 `Alpha=0` 假隐藏。

## 皮肤读取

- 有贴图时贴图主导，不再叠程序化 colour；无贴图才走 ini colour/palette。
- `BmsGameplayLayoutProvider.TryPrepareExact()`在background owner lease内读取配置、调用唯一solver并准备material/scene；`BmsPlayfield`只消费同一publication的`BmsGameplayLayoutSnapshot`，不重建profile或重读aggregate geometry。
- `LongNoteBody`素材帧与resolved width和其余geometry/material/scene共同绑定exact publication；selected坏body不能与下层裸同名纹理/裸宽度拼件。完整layout已由C3闭合，C4/C5在其上扩展material与scene/event，不能把早期body纵切的局限当作当前状态。
- 代码证据：`BmsGameplayLayoutSolver.Solve()`、`BmsGameplayLayoutProvider.TryPrepareExact()`、`BmsPlayfield.initialiseLayoutGraph()`；实际renderer矩阵源码见[revision用例](../../osu.Game.Rulesets.Bms.Tests/Skinning/BmsGameplayLayoutCurrentRevisionProductTest.cs)和[全键数用例](../../osu.Game.Rulesets.Bms.Tests/Skinning/BmsAllKeymodeSceneProductionMatrixProductTest.cs)。两文件都属于partial类`BmsManagedFolderSelectionProductTest`，文件名不是可用的NUnit fixture过滤器。2026-09-09历史核对与测试范围见[项目审查记录](../../doc_md/other/PROJECT_PROGRESS_AUDIT_20260909.md)，不能据此声称后来素材与轨宽改动也已验证。
- 相关测试：lane layout、skin geometry、LN state、gauge placement/visibility、HUD strip。旧精确数字和演进过程查 P1-A CHANGELOG。
