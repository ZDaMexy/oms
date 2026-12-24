# P1-E 开发计划：gameplay 与长条真实谱面验校

> 2026-12-24 已对照整套与单独回放，实谱结果待记录。
> 主线总规划见 [../../mainline/DEVELOPMENT_PLAN.md](../../mainline/DEVELOPMENT_PLAN.md)。

## 子线目标

- 用真实谱面收口 LN / CN / HCN、长条边界与 gameplay 边角语义。
- 为现有判定与长条语义提供真实谱面验证基线；训练反馈的停止边界仍按 [P1-C 计划](../P1-C/DEVELOPMENT_PLAN.md#3-未来反馈需求必须另立专题)执行。

## 当前执行顺序

1. 若[回放倒带超时](DEVELOPMENT_STATUS.md#最近一次验证)再现，先保留当轮的曲目、玩法与回放帧时钟，在同一构建中比较整套执行与单独执行，确认第二次越过长条尾时是否到达目标时刻，再比判定、统计与 Gauge。
2. 用户恢复[手动游玩验收](../P3-IR/DEVELOPMENT_STATUS.md)后，按下表用真实谱面手动演奏，记录实况和同局回放。按 [P1-G 记录格式](../P1-G/DEVELOPMENT_PLAN.md#记录格式)保留环境和结论，分项结果归本线，由 P1-G 汇总。

## 真实谱面长条验收

在 BMS 选一张长条足够长、可以看清中途松键与尾判的谱。固定谱面、判定与 Gauge，关闭自动演奏和对应轨道的辅助。先不选长条 Mod 测 [LN](../../../osu.Game.Rulesets.Bms/Scoring/BmsScoreProcessor.cs)，再分别选 [Charge Note](../../../osu.Game.Rulesets.Bms/Mods/BmsModChargeNote.cs) 和 [Hell Charge Note](../../../osu.Game.Rulesets.Bms/Mods/BmsModHellChargeNote.cs)。每次记录模式、轨道和长条位置。

| 操作 | 观察结果 |
| --- | --- |
| 三种模式分别按中头部，保持到尾部准时松开 | LN 的尾部不另计判定。CN 和 HCN 的尾判参与计分。只有 HCN 的长条中段持续影响 Gauge |
| 命中头部，在尾判窗口前明显松开，再在中段按回 | LN 结束，CN 尾判 Miss，两者都不能接回。HCN 可重新持有，中段 Gauge 随松开与接回改变，尾部仍需准时松开 |
| HCN 故意漏头，中段再按住、松开、接回 | 头判保持 Miss。对照条身显示和 Gauge，不能只看颜色断定已恢复 |
| 从成绩打开刚才的手动回放，越过尾部后退到中段，再向前播放 | 先看是否实际到达目标。到达后对照原按键、头尾判定、统计与 Gauge。提前松开的 CN 不能在倒带后复活 |
| 用模拟皿保持长皿，叠加同轨键盘按键，先后停止两个来源，交换顺序再试 | 任一来源仍持有时不能提前断条。最后一个来源释放后按相应模式结算 |

判定与输入约定见[长条合同](TECHNICAL_CONSTRAINTS.md)。[皮肤视觉](../P1-G/DEVELOPMENT_PLAN.md#1-皮肤)和[转谱音频](../P1-G/DEVELOPMENT_PLAN.md#3-gameplay长条与音频)分别按 P1-G 记录。
