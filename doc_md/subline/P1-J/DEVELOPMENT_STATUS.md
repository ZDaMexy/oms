# P1-J 当前状态：BMS gameplay 性能与音频时序

> 2026-12-14 核对[末键之后的伴奏](CHANGELOG.md#2026-12-14-末键之后的伴奏)。前台长尾与设备听感待验。
> 全局状态见 [../../mainline/DEVELOPMENT_STATUS.md](../../mainline/DEVELOPMENT_STATUS.md)。

## 当前阶段

Xecus 全曲 Autoplay 复现了低内存 GC 长帧，也测到了独立的皮肤文字分配热点。字号轨道已跳过重复赋值，同谱固定区间的 Update 线程分配由 30.82 MB 降到 9.25 MB。每次发声的通道绑定仍有分配，是否改变音频后端取决于音频密集谱的实测占比。正常 OMS 前台帧时间和真实音频设备听感仍待验，详见 [12 月 10 日对照](CHANGELOG.md#2026-12-10-xecus-字号轨道与演奏分配)。

10月19日用户四首Autoplay直通演奏未再崩溃，但仍有严重长帧；原用户三次GC没有Reason。连续跳转软件修复见[P1-A的10月22日记录](../P1-A/CHANGELOG.md#2026-10-22autoplay跳转与omni反馈修复)，正常窗口仍待复验。10月隔离实谱的低物理内存阻塞、素材驻留和组件复用，以及单改GC候选的回退依据见[压力下证据](../../other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md#内存压力下的驻留与音符复用修复)。

后续深审已去除实测的DirectInput、通用轮询、轴切换、稳定replay状态及未变化血条的逐帧分配；HID运行中发现与资源退休不再同步执行于Update，BGA图片在既有加载树准备。真实判定/结果修复、组件前后值和同包Xecus帧时间取[集中记录](../../other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md)。零分配只覆盖已测组件稳态，wall interval不等同CPU/GPU工作时间，不作所有机器零卡顿保证。

2026-09-30 针对修改前已测出的重复开销完成第二轮优化：原生按键复用有序候选，长条只推进未处理 tick；音频维护不再每帧创建临时集合；转谱伴奏/皿采用现有对象池，头音不重复准备普通样本，空击查询复用索引。BGA 多窗共享及后续每局播放会话与皮肤显示分离归 [P1-L](../P1-L/DEVELOPMENT_STATUS.md)。前后测量、回归及尚未签收的真机边界集中见 [2026-09-30 性能验证](../../other/GAMEPLAY_PERFORMANCE_20260930.md)。

普通密度 BMS 与转谱-mania 的主要键音故障、帧抖动和开局 gen2 冻结已有修复基线。末端 lane timeline 与 shared-store production proof 已随 P1-A C3/P1-K 闭合。默认手动转谱 LN head 已接入 shared store，长 one-shot 暂停保位续播已有实际位置及 Player 自动证据；2026-09-29 完整回归未新增失败，Release 与结果见 [既有基线](../../other/EXPERIENCE_CLOSURE_20260929.md)。50k 极端 dense 谱 profile 仍按当前真机复现触发，真实谱音频清单仍待人工验收。

2026-10-19游玩审查补齐原生post-mod lane中invisible-only资源的开局预热；转谱Note/Hold提前和空击反馈按父对象原WAV slot进入同一store，普通mania保留原路径。StopAllPlayback后同一Update可立即复用通道。BGA资源/seek状态归[P1-L](../P1-L/DEVELOPMENT_STATUS.md)，动画与编辑器寿命归[P1-A](../P1-A/DEVELOPMENT_STATUS.md)；本线不扩成渲染或输入authority。

用户指定的原生 BMS / BMS→mania 自动键音已实现：两个独立默认关闭设置，每局固定，声音按谱面时刻播放，真实操作与成绩仍由原判定链处理。当前执行与退出门见 [PLAN](DEVELOPMENT_PLAN.md#0-用户指定自动键音2026-09-29)，稳定边界见 [自动键音合同](TECHNICAL_CONSTRAINTS.md#自动键音合同2026-09-29)。

## 当前有效合同

- `BmsPlayfield.KeysoundStore` 是 BGM/note/LN/lane replay 的 shared pool owner。
- gameplay keysound same-frame 播放；lane/ordered-hit 热路径已移除首批无谓物化和重复扫描。
- channel 选择为 idle-first，饱和时增长到上限 256；原生默认基线 32，转谱 store floor 128。
- 同一 `KeysoundId` 走 per-WAV cut；不同槽即使同文件也不合并。
- LN tail 不发声；默认手动键音时自然 miss 不发声，key-down 的 hit/pressed-poor 按既有合同发声；开启自动键音后仅声音改由谱面时刻触发。
- pause 将既有 one-shot 通道频率乘数置零、保留播放位置，resume 恢复原速率；seek/retry 仍停止并清除旧声部，不重建跨越目标时刻的过去长 BGM。
- full autoplay 走对象级 autoplay + direct-time replay 分流；普通 replay 保留 framed 边界推进。
- 玩家模式已预热 keysound。同槽重新触发时，无论旧声部仍在播放还是已空闲，只要仍持有同一样本即可沿用其 sample drawable。其它槽已借走的声部回到常规分配。
- `LaneKeysoundTimelines` 已使用完整 lane count；末端 lane、post-mod 对象/armed timeline/skin `LaneId` 与 shared-store 请求已有 production 回归，不再等待 converter 修复。

## BMS→mania 音频当前态

- BGM/scratch/tap note 走复用的 `BmsKeysoundStore`。
- BGM/scratch sample-only 对象的 `Samples` 为空，避免 mania 按键反馈再次触发；实际键音走 `KeysoundSample`。显示对象按播放窗口由现有池管理，不再整谱常驻；池化生命周期不得把伴奏发布为皮肤 Note 事件。
- tap note 已池化并具备 per-WAV cut；暂停停 BGM、长 BGM 被 32 通道偷断、bgm1 按 key1 重播均已修复并有历史实机证明。
- gameplay 主 Track 对 BMS 静音但保留时钟 authority；选歌试听只接受 `#PREVIEW`，存量由 backfill 回写。
- 转谱 LN 仍使用普通 mania `HoldNote` 与嵌套 head 池化；自动模式按原 head WAV slot 经 store 发声，手动模式的 pooled head 现在从父对象读取同一 sample/slot 并进入 store。`NodeSamples` 数据保留，普通 mania 原行为不变；Player 真按键已证明头音一次、原 slot 与尾静音。

## 进度

| 切片 | 状态 |
| --- | --- |
| J1 keysound timing hardening | 完成 |
| J2 lane/ordered-hit hot path | 第二轮已优化有序候选、空击查询与长条推进；后续由实测驱动 |
| J3 sample allocation | 第二轮消除稳定音频维护分配和转谱重复样本准备；底层多样本合同保持 |
| J4 live channel safety | 完成；用户设置项已移除，内部 resize 合同保留 |
| J5 focused/dense validation | 自动化具备，人工清单待闭合 |
| J6 转谱音频 | tap/BGM/scratch、手动与自动 LN、长样本暂停保位均有自动证据；保留真实听感门 |

## 最近一次验证

- 2026-12-12 在三组合成谱上对照 BMS Autoplay 的回放时间、输入掩码及动作顺序，见[逐帧校验与分配量](../../mainline/CHANGELOG.md#2026-12-12-客户端操作与开销)。耗时仅含回放生成与载入。

- 2026-12-10：整曲前后均为 EX 5428、最大连击 2714，BGA 时间线 2878 项且运行故障为 0。字号轨道从变化到稳定的分配回归及同宿主区间结果见 [Xecus 对照记录](CHANGELOG.md#2026-12-10-xecus-字号轨道与演奏分配)。

- 2026-10-19驻留/池化修复：真实Player确认catalog重复编码字节从399.05MiB降至0，全部素材保留。Core更广范围1217通过、3跳过；BMS完整2804通过、28旧失败、18跳过，失败身份/消息/业务栈无新增或变化；mania完整960通过、2跳过。20秒后台运行退出0、scene fault为0，系统物理负载88%，不与此前96%或重CPU采样直接作帧率因果比较。原始GC定因与本次实现证据分别见[集中记录](../../other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md#内存压力下的驻留与音符复用修复)，正常空闲内存/前台长尾门保留。

- 2026-10-19后续深审：真实组件分配前后、闭锁驱动发现、原生COM轮询、真实输入/回放判定与完整回归取[性能与判定记录](../../other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md#验证证据)。同宿主固定前台区间未证明帧时间改善；生产高性能会话的Xecus整曲完成，但全程后台，前台帧时间/GC门仍未通过，不以请求帧率代替实际Draw节奏。
- 2026-10-19：实际Player的invisible预热、converted/plain Note/Hold提前/空击、自动键音及通道复用有修前失败和修后证明；完整BMS/mania、native全曲及探针边界集中见[游玩审查](../../other/GAMEPLAY_REVIEW_20261019.md#验证证据)。不把store请求或分配数等同设备听感与整局帧率。
- 2026-09-30：原生、转谱和 BGA 的修改前后测量及本轮最终 gate 以 [集中记录](../../other/GAMEPLAY_PERFORMANCE_20260930.md)为准。微基准不代表整局帧率，自动声音/视频证据不代签真实谱听感与演出保真。
- 同日后续 BGA 作者窗口与显示生命周期修改另有[作者能力验证](../../other/BGA_SKIN_AUTHORING_20260930.md)；最终完整回归保留逐项对照的既有失败，没有新增失败。单窗增加共享画布成本，未宣称单窗帧率提升，不用较早四窗性能场景代替这次架构后的验证。

- 2026-09-29 暂停保位/手动 LN：实际 WAV/native channel position 三项及 Player 真按键证明通过；完整回归无新增失败，Release 与格式 verify 通过，软件门完成。具名旧失败仍保留，完整回归不宣称全绿；结果、命令与工件集中见 [验证记录](../../other/EXPERIENCE_CLOSURE_20260929.md)。
- 2026-09-29：自动键音 Player 证明无输入仍播放但正常 Miss/零分，固定输入开关对照判定、时差、准确率、成绩、连击与血量一致；两个设置互不影响，普通 mania 保持原音效。
- 同日较早自动键音交付结果保留在 [自动键音验证记录](CHANGELOG.md#bms-与-bmsmania-自动键音)；本轮没有新增真实设备听感签收。

## 当前风险与下一步

1. lane timeline：converter 与 production shared-store 自动证据已闭合，继续保留每轨空击/不可见 keysound 的真实谱 smoke；闭门依据见 [P1-K CHANGELOG](../P1-K/CHANGELOG.md#2026-08-30)。
2. 手动转谱 LN：按真实谱复核长条头、同槽截音与静音尾，软件 Player 路由证明不能代签听感。
3. 50k dense：只有真机重现时才用 `BmsGameplayStallDiagnostics` 区分 gen2、晋升风暴或 render/present；不把普通密度旧问题重新打开。
4. 人工清单：dense fully-keysounded、layered/long BGM、rapid empty-strike、pause/seek，结果回交 P1-G。
5. 长样本暂停保位已利用现有 BASS 通道能力实现；仍需真实设备试听。任意 seek 不补播过去已开始的长样本，不能将 pause/resume 能力扩大成 seek 音乐重建。

## 文档治理验证

2026-10-25：将连续跳转的过期“当前故障”改为具名软件修复及正常窗口待验，10月19日性能/音频证据仍保留原范围。仅文档同步，未重跑产品测试或新增听感签收；本轮与历史治理见[CHANGELOG](CHANGELOG.md)，统一检查取[主线记录](../../mainline/CHANGELOG.md#2026-10-25全工作区复核与遗漏状态回写)。
