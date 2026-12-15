# P1-G 当前状态：Phase 1.x 人工验收汇总

> 2026-12-12 核对候选与下载验收范围。实体输入、听感和原账号由用户暂缓。
> [全局状态与待人工项](../../mainline/DEVELOPMENT_STATUS.md) · [执行清单](DEVELOPMENT_PLAN.md) · [人工反馈如何归线、哪些结果可签收](TECHNICAL_CONSTRAINTS.md)

## 当前阶段

P1-G 仍处于分项收集与最终汇总待闭合阶段。它不实现功能，只记录无法由 headless tests 证明的设备、真实谱、视觉、交互和发行结果，并把缺陷重新归回 owning 子线。

oms iidx style 和 SimpleTou 的人工验收均从[集中清单](../../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md#c7-集中体验)进入，按实际 build、玩法、键数和设备逐项记录。9 月对星轨的否定、对 oms iidx style 当时局部调整的接受保留为当时反馈。星轨已退役。

9 月 30 日[性能验证](../../other/GAMEPLAY_PERFORMANCE_20260930.md)与[作者能力验证](../../other/BGA_SKIN_AUTHORING_20260930.md)分别证明热路径改善、共享播放会话及作者窗口投影；桌面合成图像通过不等于真实歌曲、全部设备/DPI 或最终发行组合已验收。

## 已有分项证据

- 2026-07-14 无外部皮肤、`.osk`、partial fallback、BMS 5K/7K/9K/14K、14K 双皿与 mania/BMS 资源隔离已通过。
- [12 月 11 日候选](../P1-F/CHANGELOG.md#iidx-转盘-windows-候选)已验证从上一候选升级及左右盘回放。过线前后的[血条取景](../P1-A/CHANGELOG.md#游玩血条移除-clear-竖线)使用单独导入的皮肤。实体转盘手感与长时体验待现场验证。
- [12 月 10 日候选](../P1-F/CHANGELOG.md#2026-12-10-windows-候选与六月升级回退)已经完成隔离安装、便携及自定义根的六月升级回退。隔离 Windows 游戏窗口从 Ginger Rush 下载完整原包，BMS 7K 与 PMS 9K 两张原难度均完整自动演奏至结算，见[真实歌曲记录](../P1-K/CHANGELOG.md#标准-pms-原谱)。Sayobot 原生 mania 也从首跑向导进入并在同一难度获得 SS，见[窗口记录](../P1-A/CHANGELOG.md#2026-12-10-首次向导到-sayobot-原难度结算)。11 月的 Xecus BGA 和 mania 长条取[当时记录](../P1-F/CHANGELOG.md#2026-11-26-windows-候选及六月升级)。
- P1-J 普通密度主要音频故障已有历史用户实机结论；最终跨谱音频清单仍未汇总闭门。

这些分项结论不等于 Phase 1.x 人工 release checklist 已完成。独立 IR 的真实游玩、断网重启与账号归属验收沿 [P3-IR](../P3-IR/DEVELOPMENT_PLAN.md)，不由本矩阵代签。

## 当前待汇总矩阵

| 面 | 当前待人工项 | owning 子线 |
| --- | --- | --- |
| 客户端品牌 / 启动 | 共用徽章、启动字标、窗口标题 / 图标、用户主题 / DPI 与 Windows 图标缓存；正常工作区及后续候选分别验，软件 / 隔离绘制不代签 | [P1-A 品牌计划](../P1-A/DEVELOPMENT_PLAN.md#客户端品牌正常窗口验收)、P1-F |
| 皮肤 | oms iidx style 与 SimpleTou 分别观察两玩法的键数、单双舞台、窄宽屏与设备体验，另留第三方兼容观察。星轨已退役。原 `V-001`～`V-004` 仍 0/4，`V-005` 未签收 | P1-A |
| 输入/控制器 | analog scratch、跨设备 edge/hold、deadzone/sensitivity、真实 HID | P1-B/P1-D |
| gameplay/长条/音频 | LN/CN/HCN、手动转谱长条、长 BGM 暂停保位与 seek/retry 清旧声、dense keysound、empty-strike；两模式自动键音开关听感见 [P1-J](../P1-J/DEVELOPMENT_PLAN.md#0-用户指定自动键音2026-09-29) | P1-C/P1-E/P1-J |
| Song Select/导入 | 单轨筛选手感与窄窗口、大库分组/搜索、当前页难度表刷新；真实大库交互与不同现场的缺失/解除恢复 | P1-H/P1-I |
| 公共下载 | 对照[首次下载及整曲实测](../P1-A/DEVELOPMENT_STATUS.md#最近一次验证)，补慢网、常用窗口、关页后通知及重试。616 服务可用时复验原 MD5，网页选定难度交给桌面另验 | P1-A / P3-IR |
| Gimmick/BGA | 实谱叠层/ARGB、图序列、POOR、seek、老视频与长时解码；作者窗口在不同尺寸/DPI 下的 Fit/Fill/Stretch、零窗与信息区，代表 Gimmick 谱及默认 14K 布局 | P1-L/P1-A |
| 发行 | 无 SDK 的独立 Windows 环境、非便携独立账户与公开前最终确认 | P1-F/P1-A |

## 当前边界

- 自动测试通过不能替代真实设备、视觉、听感和大库交互。
- P1-G 不修缺陷、不补功能，也不让未闭合项以“人工可接受”绕过 owning gate。
- 每项必须记录版本/发行物、设备或谱面、步骤、期望、实际、证据和归线；没有可复现上下文的口头结论不升级为 release 证据。
- 用户总体否定仍是有效的产品修订依据；缺少具体环境时单独登记并归线，不用证据不足将其还原为“未知”，也不代判其它矩阵格或通过签收。
- 已通过项只有受影响功能变化时才重测，不重复消费用户时间。

## 下一检查点

1. 当前仅完成已授权收尾；后续有新的 oms iidx style 改动或验收安排时，按[集中视觉清单](../../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md)记录受影响结果及原 V-001～V-005，不重开星轨。保留[确定性短键素材说明](../../other/SKIN_BMS_NOTE_ANIMATION_MANUAL_GATE.md)的原输入与步骤，不扩大成 beatmap-local public authoring 证明，不恢复逐组件串行开工门。
2. 按 [当前计划](DEVELOPMENT_PLAN.md) 逐项吸收 P1-A/B/D/E/H/I/J/L/F 的可验收切片，不等待所有代码线同时结束才建账。
3. 所有 release gate 就绪后执行一次候选发行物总清单；阻塞项归线修复后只重测受影响矩阵格。

## 文档治理验证

品牌旧验收入口的调整见[当时记录](CHANGELOG.md#2026-10-13客户端品牌人工门同步)。当前候选的适用范围见[P1-F](../P1-F/DEVELOPMENT_STATUS.md#最近一次验证)。
