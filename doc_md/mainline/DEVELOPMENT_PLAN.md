# OMS 当前开发规划

> 2026-12-24 更新开发版的上游目标与下次发行复验范围。
> 本页维护全局顺序、跨线依赖和改动验收；当前事实见[STATUS](DEVELOPMENT_STATUS.md)，专项动作从[子线路由](../subline/README.md)进入，历史见[CHANGELOG](CHANGELOG.md)。

## 当前目标

当前界面、五个选歌模式与双内置皮肤已进入[当前 Windows 候选](../subline/P1-F/CHANGELOG.md#iidx-转盘-windows-候选)。现场启动、非便携旧库、实体输入与正式发行沿 [P1-F](../subline/P1-F/DEVELOPMENT_PLAN.md#当前剩余验收) 接续。开发版已接续[十二月稳定版](../other/UPSTREAM.md#十二月目标采用范围)。下次出包须用新依赖复验实体输入、重试键音、旧库回放、两种数据根和覆盖更新，保留 12 月 11 日候选的原验收范围。

12 月 15 日[重编视频四库](../subline/P1-L/CHANGELOG.md#2026-12-15-修复视频库加载中止)修复偶发加载中止。当前 Windows 候选仍用旧四库和改名前的皮肤。下次按 [P1-F](../subline/P1-F/DEVELOPMENT_PLAN.md#当前剩余验收)复核四库、实际播放，以及内置皮肤 `oms iidx style` 和 SimpleTou 的显示与安装。

Autoplay跳转、统计及Omni血条/默认FC的既有修复与保留人工门取[P1-A状态](../subline/P1-A/DEVELOPMENT_STATUS.md)，不把原窗口待验列为恢复Omni自动开发的队列。其它设备、长条/键音/BGA和长期门仍沿下方P1-B/P1-E/P1-J/P1-L与P1-G。[既有游玩审查](../other/GAMEPLAY_REVIEW_20261019.md)只作输入，正常窗口、隔离宿主与发行证据分开。

独立 Standard 与 Lightning 的版本及宿主见 [P1-A](../subline/P1-A/DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)。按具体反馈或新来源维护各自交付包。Lightning 的 OMS 自动推进仍暂停。来源缺口见[作品计划](../subline/P1-A/DEVELOPMENT_PLAN.md#iidx-历代皮肤作品)，SongSelect 和 Results 沿用 OMS 界面。

正常窗口先按[原生页面计划](../subline/P3-IR/CLIENT_NATIVE_SERVICES_PLAN.md)核对五模式的来源恢复、加载中关闭和阅读体验。可独立复核匿名查榜及官网选中难度交给桌面的路径。用户暂缓实体输入、听感和 OMSIR 原账号，恢复时按 [P3-IR](../subline/P3-IR/DEVELOPMENT_PLAN.md#真实环境验收与剩余门)验证保存后新局、断网补交和两端同谱同条件。先导 P 与完整 C 的先后顺序沿[跨端计划](../../../oms-server/dev_bridge_md/doc_md/subline/oms-player-site/dev-plan.md)。

按 [P1-A 品牌正常窗口验收](../subline/P1-A/DEVELOPMENT_PLAN.md#客户端品牌正常窗口验收)观察共用徽章、启动字标、窗口标题 / 图标和用户主题 / DPI；软件与隔离截图作为输入，结果由 P1-G 汇总，后续实际候选由 P1-F 承接。

下载已交付能力及修复作为后续输入，结果只在[P1-A状态](../subline/P1-A/DEVELOPMENT_STATUS.md)维护；改动归档、浏览或完成状态时的回归与具名旧检查维护见[P1-A计划](../subline/P1-A/DEVELOPMENT_PLAN.md#下载维护与回归)，不恢复旧入口或放宽输入失败语义。

Ginger Rush、616 / Alvorna 的[体验验收](../subline/P1-A/DEVELOPMENT_PLAN.md#第三方-bms-剩余体验验收)沿现有范围进行。独立在线试听、整表下载与续传继续暂缓。

Ginger Rush 与 Sayobot 的实网下载、首次入库和整曲自动演奏见 [P1-A 验证](../subline/P1-A/DEVELOPMENT_STATUS.md#最近一次验证)。按来源补验慢网络、后台完成、重试与大包。616 的上次失败沿当日记录复现，独立 IR 由 P3-IR 维护。

以已有软件与桌面证据为输入，后续补齐 BGA/作者作品的设备、真实素材与长时验收，归 [P1-A](../subline/P1-A/DEVELOPMENT_PLAN.md) / [P1-L](../subline/P1-L/DEVELOPMENT_PLAN.md)。谱库、声音与单轨筛选的隔离根、大库、听感与交互验收归 [P1-H](../subline/P1-H/DEVELOPMENT_PLAN.md)、[P1-J](../subline/P1-J/DEVELOPMENT_PLAN.md)、[P1-I](../subline/P1-I/DEVELOPMENT_PLAN.md)。已交付实现与验证只在 STATUS/CHANGELOG 维护，不重复开发或据此关闭人工门。

交付Windows-only、离线优先OMS。Phase 1.x完成必须同时满足：

1. BMS/mania主流程与本地数据升级不阻断用户。
2. Skin V1 oms iidx style、SimpleTou 及第三方包、公开三态作者能力及canonical fallback通过P1-A全部门，程序化主题视觉退出产品链；用户包缺件/损坏仍可玩。
3. 输入、LN/CN/HCN、键音/BGA经真实设备与谱面验收。
4. portable、自定义根及覆盖更新保全用户内容。
5. Release及约定focused/full测试达到有效基线，已知失败逐项归因。

## 强制执行顺序

保留恢复与数据安全 `SV1-0`、Skin C1～C7 的工程结果。设置页、按玩法选择皮肤、固定目录刷新和原组件编辑器已交付。现行两套内置及星轨退役范围见 [P1-A 状态](../subline/P1-A/DEVELOPMENT_STATUS.md)。七个 campaign 的预算、共同执行规则和人工退出条件只在 [P1-A 计划](../subline/P1-A/DEVELOPMENT_PLAN.md#七个持久campaign预算与剩余退出门)维护。

### R3：`SV1-2` G1 存储与 revision 冻结输入

保持C1～C6的既有行为和安全门，完整合同见[P1-A技术约束](../subline/P1-A/TECHNICAL_CONSTRAINTS.md)。不另建layout、event、material或publication authority，不整包恢复异常期代码。

### R4：完成 Skin V1 sandbox 与 canonical 发行闭环

当前按[两套作品的验收范围](../subline/P1-A/DEVELOPMENT_PLAN.md#当前执行门与冻结输入)核对各玩法、键数和工作副本。oms iidx style 旧版的 Global 背景、转盘和固定血槽设计留在[9 月机台记录](../other/SKIN_SIMPLE_CABINET_20260912.md)，供历史对照。

1. **C6已闭合**：可选脚本、真实作者入口/consumer与隔离能力、最终整包reload/G1自动门见[P1-A结果](../subline/P1-A/DEVELOPMENT_STATUS.md)。
2. **C7 作品迭代**。按两套内置皮肤分别验证，覆盖各玩法首次默认与 oms iidx style 最终保底。当前作品、画面和待验项见 [P1-A 状态](../subline/P1-A/DEVELOPMENT_STATUS.md)。
3. 修改验证后按[集中清单](../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md)签收 V-001～V-005 并分别观察 oms iidx style 与 SimpleTou；自动结果不得代签实际画面与设备体验。未签收不得称Skin V1/release完成。

具体source、权限、预算、回退与journal迁移条件均以[P1-A C6/C7退出门](../subline/P1-A/DEVELOPMENT_PLAN.md)为准。P1-L继续拥有BGA内容/timeline/seek；不扩大beatmap-local作者面或移植LR2/beatoraja runtime。

### R5：Phase 1 玩法与硬件收尾

2026-09-29 用户指定的原生 BMS 与 BMS→mania 独立自动键音设置已完成软件交付；剩余听感/设备门统一见 [P1-J](../subline/P1-J/DEVELOPMENT_PLAN.md)，由 P1-G 汇总，不推进新 gameplay Mod 或其它冻结功能。

2026-09-29 用户指定的「自动调整偏移」互斥 style 已完成软件交付：保留 lazer 的上一局校准，增加 BMS beatoraja 显示时机调整；剩余真实设备、实谱收敛和回放体验验收由 [P1-C](../subline/P1-C/DEVELOPMENT_PLAN.md#2026-09-29-用户指定自动调整偏移-style-互斥)维护，不恢复常驻反馈卡或推进其它冻结功能。

TOTAL 的作者声明、家族缺省与新旧成绩版本合同由 [P1-C](../subline/P1-C/DEVELOPMENT_PLAN.md) / [P1-K](../subline/P1-K/DEVELOPMENT_PLAN.md) 共同守门；后续变化必须同时验证演奏、回放和结算，不改变既有 Gauge Mod 选择与人工验收边界。

| 子线 | 下一动作与依赖 |
| --- | --- |
| P1-J/P1-K | 保持C3 lane/keymode/shared-store authority，验收手动转谱长条、暂停续播与自动键音听感；极端dense治理须有现场证据 |
| P1-B/P1-D | 以[输入专项](../other/INPUT_SIGNAL_REVIEW_20261021.md)为软件输入，验真实窗口/实体设备的轴校准、连皿/长皿、热插拔及同型号设备；只向皮肤提供只读状态 |
| P1-C/P1-E | 保持判定parity；验收LN/CN/HCN、长BGM、密集键音和各keymode组合，不恢复已删除常驻反馈卡 |
| P1-I | 单轨上限段已实现；完成真实拖拽手感、窄窗口及大库体验验收 |
| P1-L/P1-G | 验收游戏持有的BGA会话与作者窗口在真实素材、窗口/DPI和长时下的表现；反向滚动缺口保留，汇总皮肤/输入/长条/选歌/BGA人工release清单 |
| P1-H | 缺失恢复、历史保全、当前页难度表刷新及扫描优化已有软件证据；补隔离数据根 / 真实大库与导出通知定位，按每根日志分析现场读取错误；谱面scanner经验不授予皮肤mutation authority |

### R6：公开发行门

P1-F结合P1-G统一复核：

- 当前客户端品牌、启动字标、窗口标题与应用图标；正常窗口及后续实际候选按 [P1-A 品牌计划](../subline/P1-A/DEVELOPMENT_PLAN.md#客户端品牌正常窗口验收)验收，旧候选不覆盖新增美术。
- P1-A全部Skin V1门、oms iidx style、SimpleTou 与第三方包、公开选择面、canonical完整性/原子恢复及无程序化主题fallback。
- `portable.ini → data/`、bootstrap storage中的`storage.ini`与自定义根；保持已验证的完整包、覆盖工具与保存位置合同，补独立账户非便携及设备/长时发行体验。
- Release build/publish、BMS full、mania/core relevant及各子线要求的测试；失败逐项稳定归因。
- 发布说明区分code-provider/ini/scene/script能力，不宣称未通过门的G1、脚本、格式兼容或在线能力。
- 剩余发行组合按 [P1-F](../subline/P1-F/DEVELOPMENT_PLAN.md)承接公共下载、后台任务、失败/取消、入库选歌与离线启动；实网成功和大包/听感门从 [P1-A](../subline/P1-A/DEVELOPMENT_PLAN.md)进入，由 [P1-G](../subline/P1-G/DEVELOPMENT_PLAN.md)汇总，不以同包自动启动或开发软件结果代签。独立 IR 真人门归 P3-IR，不新增到 Phase 1.x 必过矩阵。

## 冻结项

- P1-M播放器在R3～R6/release门前不抢占工作；除产品明确改序外保持后置。
- 已提前实现的Phase 2能力不代表Phase 1完成；1P/2P flip、dan、BSS/MSS等继续冻结。已授权的Omni Start/Floating/甩盘专项取[P1-A合同](../subline/P1-A/TECHNICAL_CONSTRAINTS.md#既有产品面硬约束未被-skin-v1-取代)，不据局部交互与读数签收完整原机FHS等价。
- 2026-10-03 用户授权的 [P3-IR](../subline/P3-IR/DEVELOPMENT_PLAN.md) 独立按需服务已进入主动连接 / 公网试运行；2026-10-05 后续批准来源的官网谱面获取沿外部玩家网站专项推进。旧 osu! API、聊天与自动更新仍冻结。既有客户端公共下载沿 P1-A。
- 多人联机当前隐藏并关闭，保留[多人房间与观战实现](../other/UPSTREAM.md#联机预留)。以后可以按需开放，服务来源和时间尚未决定。
- 依照[上游维护指南](../other/UPSTREAM.md)从原始基线到目标版本复查保留功能、历史数据和 OMS 差异。

## 改动验收矩阵

按实际改动选择下表对应行，合并重叠覆盖。调试阶段先跑能暴露问题的用例。最终同一构建、配置和输入下，完整测试报告若已显示这些用例实际执行，无需再过滤重跑。不同宿主、配置、真实数据或人工观察各有用途，按所属子线合同补齐。日常 Release 编译不生成发行包。

| 改动面 | 最低自动验证 | 额外人工验证 |
| --- | --- | --- |
| 局部界面文案、独立视图或定向测试，未改变底层规则或跨模块行为 | 受影响工程编译及对应行为测试。改文案核对显示与占位参数，改测试确认实际执行 | 影响显示时查对应页面和布局 |
| BMS parser/gameplay | BMS full，核对受影响用例的执行与结果 | 命中特殊谱时逐谱验收 |
| 仅 BMS ruleset 内皮肤组件且不改 shared/mania/fallback authority | BMS skin focused + BMS relevant/full + Release | 对应 keymode、选择/回落与新增视觉实机 |
| shared skin、mania compatibility、scene/event 或 fallback authority | core skin focused + mania/BMS relevant + 所属子线要求的 full + Release | 受影响 keymode/style/选择/fallback；oms iidx style 与 canonical 恢复按 C7 合同复验 |
| 输入 | `oms.Input`/bridge focused + BMS relevant | 真实控制器 edge/hold/轴 |
| 存储/Realm | importer/scanner focused + Release | 备份数据根上的升级/重扫/恢复 |
| 音频/BGA | 对应 player/store/cache focused + BMS full | pause/seek、长样本、逐谱视听 |
| 获授权的发行打包 | Release build/publish 及 [R6 发行门](#r6公开发行门) | 冷启动、portable/custom root、覆盖更新 |
| 仅文档/协作规则 | 文档检查 + diff 检查；审阅状态、合同与引用一致性 | 不复用或刷新产品/实机验证日期 |
| 开发检查脚本 | 对应 runtime 的真实正反 fixture + 文档/diff 检查 | 涉及产品打包/启动时追加对应发行门 |

按[开发磁盘约束](../../AGENTS.md#开发磁盘约束)在新 shell 加载存储。工程变更或产物缺失先重编，`--no-build` 和并发条件见[验证协调](../../AGENTS.md#并行与验证协调)。失败按测试身份和具体错误归因。

复跑历史宿主时查[工作区还原记录](DEVELOPMENT_STATUS.md#工作区与开发环境)，用同字节保留件或 ZIP 成员映射还原。已关闭清单不重做，外置烘焙清单引用的本地来源继续保留。原游戏重测先查[来源现状](../other/STANDARD_MODEL_SKIN_20261105.md#本地来源现状)，退役本体须重新取得。Codex 全局迁移仍须等其它任务结束并核对聊天、数据库、工作副本与重启恢复。
