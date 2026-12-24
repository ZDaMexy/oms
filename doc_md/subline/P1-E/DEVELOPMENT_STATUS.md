# P1-E 开发进度：gameplay 与长条真实谱面验校

> 2026-12-24 复核长条回放结果，真实谱与设备待验。
> 全局状态见 [../../mainline/DEVELOPMENT_STATUS.md](../../mainline/DEVELOPMENT_STATUS.md)，当前执行顺序见 [DEVELOPMENT_PLAN.md](DEVELOPMENT_PLAN.md)。

## 当前阶段

- 当前仓库已具备 LN / CN / HCN 运行时路径：`BmsGaugeProcessor` 的 `TotalHittableObjects` / `BaseRate` 已尊重 long-note 结构，`CN` / `HCN` 的 scored tail 会进入 gauge 分母，`HCN` body tick 仍保持 gauge-only。
- TOTAL 缺省预算使用辅助前、按运行时长条模式计数的物量；实际回血分母使用辅助后保留CountsForScore的判定点，全自动不删计分。结果一致性归[P1-C合同](../P1-C/TECHNICAL_CONSTRAINTS.md#results-与验证边界)，HCN持续速率未调整，真实谱人工门未关闭。
- 长条语义已冻结：LN 中途松开即终结；CN 有计分尾判但中途松开后不可接回；HCN 有持续 gauge body 与计分尾判，并且是唯一允许重按恢复的模式。实现地雷见 [TECHNICAL_CONSTRAINTS.md](TECHNICAL_CONSTRAINTS.md)，更正过程见 [CHANGELOG](CHANGELOG.md) 2026-06-21。
- 2026-09-30 已优化长条 tick 推进及模式读取，撤销结果和池化复用会重置推进位置；未删除嵌套判定对象或改变血量结果。性能与回退软件证据归 [P1-J](../P1-J/DEVELOPMENT_STATUS.md)，不将该实现重新列为待开发，也不据此关闭真实谱长条验校。
- 完成后回退到body会按既有entry、真实replay按键与自动辅助恢复holding，倒退输入不创建新判定；LN/CN终结后仍不可重抓。HCN漏头后实际接住的body可恢复gauge，head仍Miss，松开继续扣血；不改变窗口、计分尾或TOTAL。
- long-note release-window 已切到 judge-mode-aware 模型，真实谱面长条边界与人工验校仍未收口。展示验收归 [P1-A](../P1-A/DEVELOPMENT_STATUS.md#当前风险与未完成项)和 [P1-C](../P1-C/DEVELOPMENT_STATUS.md#当前反馈产品面)，不从旧“HUD 补强”字样推导新的训练反馈开发任务。
- 普通mania的同批down/up已按Result真实持有状态松键，立即记录body断条并保留重抓后的原尾判上限，不再因显示状态滞后错给Perfect。相邻note/hold的note lock识别计分后代，force-miss仍保留Ignore父对象完成body/tail的生命周期。
- 模拟轴的普通皿脉冲与长皿持续状态独立，停止期限和最终设备引用决定松开；释放回调排除当前释放位，普通键盘松开仍有效。运动状态与原16轨一同录制／回放，LN／CN／HCN模式、计分、窗口及TOTAL保持。实际软件结果集中见 [输入审查](../../other/INPUT_SIGNAL_REVIEW_20261021.md#验证证据)。
- 已结束录制不因回退重新追加帧；运动到期停表会被实际消费，时钟投影的舍入不再误清持有或反复耗尽追赶预算。

## 进度矩阵

| 事项 | 状态 | 备注 |
| --- | --- | --- |
| [真实谱面长条清单](DEVELOPMENT_PLAN.md#真实谱面长条验收) | 已整理 | 尚未执行实谱对照 |
| 长条边界验校 | 进行中 | 核心运行时已接通，但仍缺真实谱面人工验校 |
| 实谱结果记录与人工汇总 | 未开始 | 依赖验校完成；本线记录、P1-G 汇总，影响全局门时摘要回主线 |

## 最近一次验证

2026-12-24，[十二月开发版](../../mainline/CHANGELOG.md#2026-12-24-十二月稳定版接续)的 BMS Release 全量与同一构建单独执行中，13 项长条回放均通过，含 CN 提前松键倒带。本轮未复现超时，保留下一次复现的时钟对照。

2026-12-15，[长条回放](../../../osu.Game.Rulesets.Bms.Tests/TestSceneBmsHoldReplayRewind.cs)在 BMS Release 全量中出现一次 CN 提前松键后倒带超时。第二次前进没有到达尾部，尚未执行结果对比。[同一构建定向复跑](../../mainline/CHANGELOG.md#2026-12-15-工作区存储与验收资料)和[隔离重编 Debug 的 13 项长条回放](../../mainline/CHANGELOG.md#2026-12-15-夜间清理与旧版恢复)均通过。原因仍待定位，下次复现先对照曲目、玩法和回放帧时钟。

2026-10-21，真实长皿、来源交接、停止期限、回退与录制的修前／修后和完整回归结果集中见 [输入审查](../../other/INPUT_SIGNAL_REVIEW_20261021.md#验证证据)。没有直接写内部 holding 或放宽时差断言；软件结果不替代真实谱与实体设备签收。

此前 mania 同批松键、相邻锁定、LN／CN／HCN 回退及 TOTAL 预算的验证保留原日期，见 [CHANGELOG](CHANGELOG.md)。

## 文档治理验证

2026-10-08：清除旧训练反馈与泛化 HUD 补强的待办歧义，按本线验校、P1-G 汇总及 P1-A/P1-C 展示合同归线；真实 checklist 和人工门保持。此前 10 月 1 日长条优化证据复核保留原日期，见 [CHANGELOG](CHANGELOG.md)。仅文档与记忆检查，结果取 [主线治理日志](../../mainline/CHANGELOG.md#项目进度与文档记忆健康复核)，未重跑产品或实机。
