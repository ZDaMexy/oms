# P1-G 当前计划：Phase 1.x 人工验收汇总

> 2026-12-12 核对现行候选和现场接续。
> 全局 gate 见 [../../mainline/DEVELOPMENT_PLAN.md](../../mainline/DEVELOPMENT_PLAN.md)，当前分项见 [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md)，历史结论见 [CHANGELOG.md](CHANGELOG.md)。

## 子线目标

建立一份可追溯的 Phase 1.x 人工 release checklist，统一承接皮肤、客户端品牌、真实输入、长条/音频、Song Select、公共下载、Gimmick/BGA 和发行物中无法由自动测试证明的结果。

P1-G 只汇总，不实现：发现问题必须回到 owning 子线，修复后只重测受影响矩阵格。

## 记录格式

每项至少包含：

1. build/commit 或候选发行物标识。
2. Windows/显示/音频/控制器环境；不记录用户敏感绝对路径。
3. 谱面、皮肤或数据根的可复用脱敏标识。
4. 操作步骤、预期、实际和截图/日志/用户确认。
5. 结论：通过、阻塞、非阻塞偏差或无法判断，以及 owning 子线。

总体体验反馈缺少完整环境时，单独保留用户实际结论和证据缺口并归回所属子线；不得据此代填具体键数、设备或其它矩阵格。已明确否定的作品需要修订，不能仅因缺少分项资料继续称其只待例行签字。

## 执行顺序

### 1. 皮肤

- 保留已通过的静态恢复矩阵，不无理由重跑。
- 按 [P1-A 计划](../P1-A/DEVELOPMENT_PLAN.md)分别观察两套内置皮肤和普通第三方作品。SimpleTou 以原作素材为对照，核对 OMS 适配后的键数、皿轨、长条和双舞台。星轨已退役。
- 后续按[集中视觉清单](../../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md)确认已导入 `.osk` 普通短键与 LN head/body/tail 的 V-001～V-004、原 Momentum 的 V-005，以及 oms iidx style、SimpleTou 与第三方包的受影响项目；旧 C7 双包记录仅为历史证据。原 V-001～V-004 仍 0/4、V-005 未签收，有限整体反馈不代填具体矩阵。现有 legacy beatmap direct visual compatibility 不等于新增 beatmap-local public authoring。
- 后续 P1-A 玩家可见变化更新受影响矩阵格，不复用前一组件结论；待签收不作为逐组件串行开工门，只有视觉决定设计或自动证据无法裁决时才暂停取反馈。

### 2. 输入与控制器

- keyboard/Raw/XInput/MouseAxis/DirectInput 主链 smoke。
- analog scratch、跨设备 first-press/final-release、方向换向和 hold survival。
- deadzone/sensitivity/live diagnostics 与真实 IIDX/BMS HID 控制器。

### 3. gameplay、长条与音频

- 按 [P1-E 实谱清单](../P1-E/DEVELOPMENT_PLAN.md#真实谱面长条验收)核对 LN/CN/HCN 松键、尾判、重按、Gauge、同局回放与长皿输入。
- dense fully-keysounded、layered/long BGM、rapid empty-strike、pause/seek/retry。
- 原生 BMS 与转谱-mania 对照：长伴奏中途暂停静音、继续从原位置播放，反复暂停与变速试听；手动转谱长条头发声一次、尾部不额外发声。seek/retry 清除旧声部，不补播目标以前已开始的长样本。
- 自动键音按 [P1-J 待试听清单](../P1-J/DEVELOPMENT_PLAN.md#0-用户指定自动键音2026-09-29)分别验收两模式的开关听感，记录版本、谱面及音频设备；现有软件对照不代签真实听感。
- 9 月 30 日热路径优化已有修改前后测量及回退/复用回归；按 [P1-J](../P1-J/DEVELOPMENT_PLAN.md)收集真实谱与设备结果，不把微基准改善写成整局帧率或 50k 极端谱已签收。

### 4. Song Select 与桌面导入

- 大库分组、筛选、搜索、展示层级、返回导航与无结果条件。
- shared visual/ruleset 切换不串线。
- P1-I 单轨上限段已实现；验收拖拽手感、零宽编辑、数值提交、窄窗口和三项全开时的无解提示。自动控件证明不代替人工体验。
- 桌面拖放导入、首次启动/重扫后的可见结果和基本 UI smoke。
- 公共 BMS/mania 下载按 [P1-A 剩余计划](../P1-A/DEVELOPMENT_PLAN.md#下载维护与回归)记录。Ginger BMS/PMS 与 Sayobot 原生 mania 已从首次点击走到完整结算，另有 Ginger 大包及 Sayobot 混合包实网入库。后续记录慢网、常用窗口及真实听感，616 源服务恢复后再查。

### 5. Gimmick 与 BGA

- 代表图序列、POOR、seek、老视频转码和重进缓存。
- DEAD SOUL 等代表 Gimmick 谱的 freeze/snap/Auto/Off。
- 5K/7K/9K/14K 当前布局：每局唯一 BGA 播放会话、显示重建保留内容与作者窗口投影已通过[软件及桌面合成像素验证](../../other/BGA_SKIN_AUTHORING_20260930.md)，不再列为待开发。继续按真实谱核对叠层/ARGB/老视频保真、长时解码，以及不同尺寸/DPI 的 Fit/Fill/Stretch 和零窗信息区；固定 4:3 合成画布的 Fill 不承诺消除素材内部黑边。

### 6. 候选发行物

- 对照[当前 Windows 候选](../P1-F/DEVELOPMENT_STATUS.md#最近一次验证)，按[品牌正常窗口计划](../P1-A/DEVELOPMENT_PLAN.md#客户端品牌正常窗口验收)核对启动、主菜单与选歌徽章、用户主题、DPI 及 Windows 图标缓存。界面差异归 P1-A，包与覆盖问题归 P1-F。
- fresh extract 冷启动、portable `data/`、custom root 与覆盖更新。
- 保留 `portable.ini`、`storage.ini` 和用户内容；公开说明与真实能力一致。
- 当前完整候选复核公共下载、后台任务、失败/取消和入库选歌组合；本次启动尚未首次进入对应浏览分区时不发起该来源请求，关页后已开始的后台下载继续，不扩张旧上游在线链或旧 osu! API endpoint。[既有实网回放](../P1-A/DEVELOPMENT_STATUS.md#最近一次验证)按来源复用，记录剩余交互体验。独立 IR 真人门只沿 [P3-IR](../P3-IR/DEVELOPMENT_PLAN.md)。缺陷归 P1-A，候选保存/升级问题归 P1-F/P1-H。
- 本项由 P1-F 提供候选包与步骤，P1-G 记录最终人工结果。

## 关闭规则

- 单项只有自动 gate 与人工证据均满足 owning 子线要求时才关闭。
- 阻塞缺陷归线后，P1-G 记录链接和待重测格，不在本线维护修复计划。
- 所有 release 必需格通过或有经产品确认的非阻塞归因后，才向 mainline 回写一句总结果。
- 不把未实现功能、Phase 2/3 能力或“顺便体验”加入 Phase 1.x 必过矩阵。
