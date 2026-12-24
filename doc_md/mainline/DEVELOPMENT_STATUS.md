# OMS 当前开发状态

> 2026-12-24 核对开发客户端的上游接续、运行库和隔离启动。发行和真人验收沿各自的证据日期。
> 本页只保留全局状态与风险。执行顺序见[当前计划](DEVELOPMENT_PLAN.md)，专项事实从[子线路由](../subline/README.md)进入，历史见[CHANGELOG](CHANGELOG.md)。

## 当前阶段

OMS 处于 Phase 1.x 后段。osu!mania 首次默认 SimpleTou，BMS/PMS 首次默认 oms iidx style，两套均可按键数选择。oms iidx style 负责必要部件保底。外观、下载及 BGA 作者能力见 [P1-A](../subline/P1-A/DEVELOPMENT_STATUS.md)。真实设备、长期体验、Skin V1 与正式发行待签收。性能与听感见 [P1-J](../subline/P1-J/DEVELOPMENT_STATUS.md)。

## 产品与仓库基线

[Windows 候选 20261211_2](../subline/P1-F/CHANGELOG.md#iidx-转盘-windows-候选)包含[五个选歌模式](../other/OMS_PLAY_MODES_20261201.md)和两款内置皮肤，并支持独立 IIDX 皮肤的盘贴正反转与回放。12 月 15 日的皮肤改名只在开发版生效。公开下载仍为 [20260626](https://github.com/ZDaMexy/oms/releases/tag/delta)。

判定与性能见[10 月 19 日实测](../other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md)，设备、长皿与校准见[输入审查](../other/INPUT_SIGNAL_REVIEW_20261021.md)。

两款独立 Omni 去线版可直接导入上述候选，按键数选择后重新进歌。客户端自绘血条的改动晚于该包。各宿主版本见 [P1-A](../subline/P1-A/DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)。

首次设置可按模式找谱或接入已有谱库。BMS 和 PMS 使用 Ginger Rush 或 616，osu!mania 使用 Sayobot。筛选和阅读位置按模式与来源保存。登录固定 OMSIR 后，新局保存即尝试上传。断网或服务退回的成绩可从个人菜单按谱查看，见 [P3-IR](../subline/P3-IR/DEVELOPMENT_STATUS.md)。

- 客户端仅支持 Windows，离线优先，旧 osu! API 端点保持空值。公共难度表和镜像接入见 [BMS](../subline/P1-A/TECHNICAL_CONSTRAINTS.md#第三方-bms-浏览下载) 和 [mania](../subline/P1-A/TECHNICAL_CONSTRAINTS.md#sayobot-mania-浏览下载)。
- BMS 直读 `chartbms/`，mania 直读 `chartmania/`。支持便携 `data/` 与自定义数据根。
- 协作分支为 `master`。`SV1-0` 已完成。保留迁移归档和 4 个无法确认归属的孤立文件，扫描器不可认领或清理。见[恢复审计](../other/SKIN_SYSTEM_RECOVERY_20260710.md)及[实机报告](../other/SKIN_SYSTEM_SV1_0_INVENTORY_20260713.md)。

## 工作区与开发环境

VS Code 非调试启动曾进入 Autoplay。完整谱库、旧待交与 IR 账号仍待核实。工具链与旧路径查[迁移](CHANGELOG.md#2026-10-09)及[外置目录归并](CHANGELOG.md#2026-10-27oms外置开发目录归并)。

历史开发副本的保全与退役取[10 月 31 日记录](CHANGELOG.md#2026-10-31hdd本体开发与副本退役)。开展素材测查前先核对[来源现状](../other/STANDARD_MODEL_SKIN_20261105.md#本地来源现状)，仅备份实际涉及的原件。

重跑旧展开包或取景宿主时，按[构建去重](CHANGELOG.md#2026-11-08工作区重复构建与候选资产清理)、[D 盘资料精简](CHANGELOG.md#2026-11-16d盘生成资料再精简)和[旧宿主回执](CHANGELOG.md#2026-11-22客户端存储清理与文档记忆复核)恢复同字节依赖，缺失的 `obj` 由对应工程重建。外置烘焙清单引用的来源沿原路径。

VS Code 的 Debug 从 `osu.Desktop/bin/Debug/net10.0` 启动，`data/storage.ini` 指向的 `net8.0/data` 仍在使用。Windows 上不指定运行时标识时，[构建步骤](../../Directory.Build.targets)只复制 Windows 原生依赖。

旧版隔离验收先按[12 月 15 日的恢复步骤](CHANGELOG.md#如何复跑旧版)核对路径和摘要。12 月 12 日的[展开目录与旧宿主](CHANGELOG.md#2026-12-12-本机清理与文档复核)、[工具和运行库副本](CHANGELOG.md#2026-12-12-追加清理与隔离重建)各有清单。

## 当前执行门与全局风险

| 顺序 | 当前事实与下一道门 | 归属 |
| --- | --- | --- |
| 1 | BGA 作者窗口、共享播放会话与完整手册已具软件和桌面证据；oms iidx style 新画面取专项记录。真实素材、窗口/DPI、设备与长时体验待验 | [P1-A](../subline/P1-A/DEVELOPMENT_STATUS.md)、[P1-L](../subline/P1-L/DEVELOPMENT_STATUS.md) |
| 2 | 缺少的必要部件已由内置包补齐；旧OmsSkin只保留历史/人工对照，物理删除仍待实机门 | [P1-A](../subline/P1-A/DEVELOPMENT_STATUS.md) |
| 3 | 输入时间、轴模式与校准软件已接通；真实窗口、跨设备手感与实体HID待签收 | [P1-B](../subline/P1-B/DEVELOPMENT_STATUS.md)、[P1-D](../subline/P1-D/DEVELOPMENT_STATUS.md) |
| 4 | [长条回放](../subline/P1-E/DEVELOPMENT_STATUS.md#最近一次验证)曾超时，原因待查。真实谱面、音频、BGA、多窗与大库仍待验 | [性能验证](../other/GAMEPLAY_PERFORMANCE_20260930.md) |
| 5 | V-001～V-005及当前完整候选人工签收，承接公共下载与离线启动组合；2026-07-14恢复和旧 ZIP 验收不能代替新增能力的最终包验证 | [集中清单](../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md)、[P1-F](../subline/P1-F/DEVELOPMENT_STATUS.md)、[P1-G](../subline/P1-G/DEVELOPMENT_STATUS.md) |

谱库恢复、稀疏谱面键型确认、无改动扫描和便携日志导出见 [P1-H](../subline/P1-H/DEVELOPMENT_STATUS.md)。待核真实大库响应、现场资源不足原因和 Explorer 选中文件。长伴奏暂停、转谱长条发声与单轨上限筛选见 [P1-I](../subline/P1-I/DEVELOPMENT_STATUS.md) 和 [P1-J](../subline/P1-J/DEVELOPMENT_STATUS.md)。覆盖安装须保持原便携模式。

旧 C7 安装 / 跨版本及保存根保全证据见 [P1-F](../subline/P1-F/DEVELOPMENT_STATUS.md)；首次误入保存根事故没有事前快照，不能追溯宣称无损，也不代签当前发行。

皮肤撤权、外部只读和失败回退取 [P1-A 合同](../subline/P1-A/TECHNICAL_CONSTRAINTS.md)。异常归档只可定点取证。

## 最近一次验证

12 月 24 日开发版已接续 [2026.1223.1-lazer](../other/UPSTREAM.md#十二月目标采用范围)，框架与资源均为 `2026.1222.0`。Windows 开发版构建、便携与自定义位置的隔离启动、编辑和回放对照见[升级记录](CHANGELOG.md#2026-12-24-十二月稳定版接续)。最终 BMS 全量 3,434 项通过、19 项跳过，mania 全量 1,042 项通过、2 项跳过，Core 定向 1,196 项通过。随后在本地模拟房间复查了[连接、观战结算与房间操作](CHANGELOG.md#2026-12-24-联机预留回归)，多人入口仍关闭。这批变化尚未进入发行包。

12 月 15 日 Windows 开发版修正了[输入测量](../subline/P1-B/CHANGELOG.md#2026-12-15-输入稳态测量)、[视频库加载](../subline/P1-L/CHANGELOG.md#2026-12-15-修复视频库加载中止)和[曲库重开后的难度表写回](../subline/P1-H/CHANGELOG.md#重开曲库与文件占用)。12 月 11 日的发行候选仍含旧视频库。

开发版还修复了[进歌时打开通知](../subline/P1-A/CHANGELOG.md#2026-12-15-进歌时打开通知)卡住、[移走原谱后进歌与恢复](../subline/P1-H/CHANGELOG.md#已登记的谱面变动后进歌与恢复)、[查看旧成绩与回放](../subline/P1-H/CHANGELOG.md#原谱缺失时打开成绩和回放)、[同编号换谱后的音符分布](../subline/P1-I/CHANGELOG.md#2026-12-15-同编号谱面替换后的音符分布)与[转谱覆盖原谱计数](../subline/P1-K/CHANGELOG.md#2026-12-15-原谱转谱与重复读谱)。

[12 月 15 日 BMS 全量](CHANGELOG.md#2026-12-15-工作区存储与验收资料)曾出现 CN 提前松键后倒带超时。当日定向复跑通过。12 月 24 日整套与单独执行的 13 项长条回放都通过，原因仍待查。

12 月 15 日 DirectInput 模拟轴轮询 6,000 次，按下和释放各 6,000 次，测得 0 字节。[皮肤改名验证](../subline/P1-A/CHANGELOG.md#oms-iidx-style)覆盖升级、选择和导出。

12 月 15 日两套全量测试的 21 项跳过中，4 项已从[独立桌面入口](../subline/P1-A/CHANGELOG.md#2026-12-15-取景工具与临时存储)另验。15 项要求核准的真实资料备份，其中 6 项还要 C6 候选。另 2 项需要指定的 Omni 包和几何参照或 Xecus 谱面。

[12 月 12 日](CHANGELOG.md#2026-12-12-客户端操作与开销)已核玩法切换、难度表重试和[本人查榜](../../../oms-server/oms_client_bridge_md/doc_md/other/oms-history-board-snapshot-20261212.md)。[双盘回放](../subline/P1-A/CHANGELOG.md#iidx-转盘的游玩与回放)已有软件对照，实体手台、反转惯性和延迟待现场核实。

Ginger Rush 的 BMS 7K、PMS 9K 和 Sayobot 的[原生 mania](../subline/P1-A/CHANGELOG.md#2026-12-10-首次向导到-sayobot-原难度结算)均已从空库下载原难度并整曲结算。Ginger 大包、Sayobot 两种包型及 616 当次请求失败见[12 月 10 日候选](../subline/P1-F/CHANGELOG.md#2026-12-10-windows-候选与六月升级回退)。原谱与结算见[P1-K](../subline/P1-K/CHANGELOG.md#标准-pms-原谱)。

BGA 作者窗口、共享会话和手册见[作者验证](../other/BGA_SKIN_AUTHORING_20260930.md)，原生与转谱见[性能记录](../other/GAMEPLAY_PERFORMANCE_20260930.md)。

正常窗口和两端同范围查榜仍待验。用户已暂缓 OMSIR 原账号与手动游玩验收，公开页面和匿名查榜可独立核对，见 [P3-IR](../subline/P3-IR/DEVELOPMENT_STATUS.md)。

## 文档治理验证

[12 月 24 日](CHANGELOG.md#2026-12-24-清理隔离构建与复核旧版恢复)已清除上次遗留的隔离构建。原位压缩的资料仍按原路径读取。重跑旧验收见[工作区与开发环境](#工作区与开发环境)、[12 月 7 日回执](CHANGELOG.md#2026-12-07-追加清理与候选包定位)和[11 月 25 日旧框架记录](CHANGELOG.md#2026-11-25-开发缓存清理与文档记忆复核)。

开发存储遵守[磁盘约束](../../AGENTS.md#开发磁盘约束)。Codex 全局目录未迁移，边界见[改动验收矩阵](DEVELOPMENT_PLAN.md#改动验收矩阵)。
