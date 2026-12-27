# Standard Model Skin Omni Until 26：独立作品记录

Standard Model Skin Omni Until 26 在 OMS 与 beatoraja 各有 19 个主题。当前成品以[两宿主状态](../subline/P1-A/DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)为准。OMS 的单人结算按[逐代来源](../subline/P1-A/IIDX_SKIN_MAINTENANCE.md#结算来源与缺口)核对。两宿主的 22 款盘贴与游玩血条另见[转盘验证](../subline/P1-A/CHANGELOG.md#iidx-转盘的游玩与回放)和[移除 CLEAR 竖线](../subline/P1-A/CHANGELOG.md#游玩血条移除-clear-竖线)。下文的 OMS `v26111000` 和 beatoraja `v26111500` 是 20 tricoro 当时的[客户端交付](#20-来源-oms-交付)和[另一宿主记录](BEATORAJA_IIDX_SKINS_20261107.md#20-来源-standard-增量)。复跑工具见 [IidxSkinAssets](../../tools/IidxSkinAssets/README.md)。

六个22框体来源完整保留，其中五个可生成，裸`gmframe0`仅归档研究。原版20、22 CUSTOM TRICORO分别使用自身来源；原版21、22 CUSTOM SPADA和26 ARC SCORE SPADA也各自独立。两个宿主分别验收，旧成品与Lightning保持原身份。

## 2026-11-09 20 原版来源接入

用户提供20 tricoro并授权装到D盘、继续利用本代来源。主包曾单次解包到`D:/OMS-Development/sources/TRICORO-20261109/Beatmania iidx 20 tricoro`，2772文件、约34.02GiB全部通过归档CRC复核；没有建立完整HDD副本。本体后来已按[来源现状](#本地来源现状)退役。独立提取、研究、作者与候选使用`D:/OMS-Development/sources/OMS-Standard-Model-20-20261109/`。Omnimix歌曲与修改DLL、解锁DLL和ffdshow均未叠加或安装；附加包只定向保全另一份提供者标为`orig`的程序及启动批处理，程序身份另行记录。

1612个IFS均完成元数据读取，选定110包、2149个UV sprite进入20专属素材库。六个本代核心包独立保全；104个CUSTOM中101个原包与既有来源相同，beam00的33个实际源帧像素相同，notes00仅为已有默认素材子集，turn00则保留本代25×25蓝色内盘。`notes_cn00.ifs`与`lnote00.ifs`又分别与保留的22原包完全相同，包含CN纹理与六支AFP/BSI电影及GEO，因此沿`c22`身份复用。研究接入独立`source20-gmframe0`，与`source22-gmframe9`的22 CUSTOM TRICORO分开；19主题作者已生成并保全旧18，各宿主资格分别登记。

原版测查使用附加包提供的2013-08-30程序变体，经核对该程序自身指令后仅启用普通Time Freeze与音量修复；主包的2012程序及两份未补丁原件均保留。游客R3已取得P1宽框、PACEMAKER AAA窄框、P2演奏与Start、DP Graph OFF四视频窗及ON左二视频窗/右Graph和中央Start读数，并取得四首STANDARD曲目的自然FAILED Results。选曲倒计时无输入20秒后仍为45，捕获时间戳相差20034ms。R2曾在原2012程序中发生ACCESS_VIOLATION，其退出不记为正常API关闭。所有过程使用spice2x API，没有使用computer use或真实卡账号。R3最后请求官方API `control.exit`，等待回执时收到Win10054；随后独立确认PID及两API监听均退出，没有强制结束。当前证据不代表实体机、原机刷新率或全布局矩阵验收。

原版DP取景揭示早期19作者只输出两视频窗的遗漏，已据20自身四孔修正为Graph OFF四窗、ON两窗。早期R3候选虽通过正式作者检查及13场Player，原图审查仍发现Graph总值漏四位全亮前导零；修复后R6正式打包又发现NEXT的65项数值声明超过64上限。这些失败候选和矩阵均保留为被替代证据，不作交付资格。

最终`author-r7`已补本代ID15的亮零、源调用链的蓝紫/黄色rank线，并仅复用两份相同固定时钟解决组合预算，Graph与引擎预算不变。旧18的6077文件无缺失、6054字节同一，其余为受限新增路由，216个旧BGA上下文语义保全。按manifest/scene/INI三路径去重的4233组预算均不超过64；早期4231报告只按scene计数，少两个仅INI不同的BGA组，保留为历史。OMS正式资格取下述交付；beatoraja结果取[独立宿主记录](BEATORAJA_IIDX_SKINS_20261107.md#20-来源-standard-增量)。

20自己的Graph没有后代`customize`挂点，Graph Area固定原面板。beatoraja导出已补精确blank别名资格，19主题实际投影保留176款共用菜单并在20选项提示固定面板；该投影不代替整包验收。OMS共用菜单的此限制写在交付说明中。Start/Cover字体单格12×20为宿主适配，原GDI自然字距未签；进度采用本代66×72源图、原位置/路径和additive，时相仍须按宿主边界验收。OMS数值读取谱面BPM范围的引擎要求自`b40ee0ce`起；beatoraja官方0.8.9把MIN/MAX存为整数，小数变化落在同一整数内时不能据其API恢复精确范围。

20本体与下载源已于11月16日退役，保留范围取[本地来源现状](#本地来源现状)。原部署、研究和两宿主证据仍取本仓忽略目录`artifacts/standard-model-20-20261109/`及对应D盘专用父目录；退役回执另存E盘。未进入新的来源阶段，作品隔离边界保持。

### 20 来源 OMS 交付

2026-11-10已交付`Standard Model Skin Omni Until 26.v26111000.osk`，120,379,097字节。最终`author-r7-compact-r1`的5763成员全部与归档长度、摘要一致，正式CLI通过4233组代表组合，普通SkinArchiveReader读取及CRC通过；配置23,983,655字节，低于32MiB上限。须重编并重启包含`b40ee0ce`或更新代码的OMS，才能使用本版新增的谱面BPM范围数值表达式；本轮没有部署客户端安装包。

同一最终OSK完成33场实际隔离Player，覆盖19主题、新20的P1/P2、宽SP、Graph ON/OFF双打、Start三模式、两侧5K、mania8/16、百万分与COMBO1040、PB208到224、自然Hazard失败及CN/HCN松开复抓。326张PNG完整性与47张原图抽样审查通过，未确认待修复的渲染缺陷；抽样不等于逐帧人工检查。Graph总值四位亮零、主分数六位暗高零、原rank线蓝紫到黄色及源通告已实际观察；DP四窗还用原图四区裁片与像素确认内容，保留宿主JUDGE面板遮挡左下窗一角的边界。

版本目录`deliverables/skins/Standard Model Skin Omni Until 26.v26111000/`包含同一OSK、说明、验证、校验及六张已审看原图预览，共10文件。实际矩阵取`artifacts/standard-model-20-20261109/oms-player-r1/runs/matrix-r2/matrix-result.json`，原图审查与交付证据在同任务`delivery-r1/`，正式包门在`author-build-r4/author-pack-r1.json`。字体字距、进度时相、长数字缩放、HCN与Graph附加信息沿上方宿主适配边界；不据合成谱和软件输入签收实体设备、原机全等价、整曲视频或长期性能。beatoraja已另完成[独立交付](BEATORAJA_IIDX_SKINS_20261107.md#20-来源-standard-增量)，不借本节OMS结果签收。

### 20 来源双宿主闭环

2026-11-15，20来源在当前普通演奏皮肤范围内已完成素材分类、作者接入、两宿主同包验收和版本化交付。beatoraja的fresh native-r4、实际16场、原图抽样、玩家保全与ZIP资格取[宿主记录](BEATORAJA_IIDX_SKINS_20261107.md#20-来源-standard-增量)；OMS保持11月10日成品及原验收日期。原版20与22 CUSTOM TRICORO独立，既有主题、旧版和Lightning保留。本体及下载源现状取[本地来源](#本地来源现状)；源外状态、未确认调用与整盘素材穷尽不在本次完成结论内，更早代须有新的可靠来源。

### 2026-11-15 再次暂停与续接

本节保留当时暂停与恢复的历史，后续执行已由[双宿主闭环](#20-来源双宿主闭环)完成；旧检查点不再作为当前待执行队列。

用户恢复后，已核11月10日的冻结证据、238份工具源码与OMS交付校验一致，原669项工具回归及OMS实跑保留原日期和范围，没有重复烘焙或提升验收。fresh native-r3只完成P1的19条主题导出记录，随后按用户要求尽快暂停；已核命令行并仅停止自有构建进程，未启动官方Java/95布局CPU、同包游玩、安装或ZIP。r1失败、r2和r3 partial均保留，不能绑定或安装。播放器、既有皮肤及选择未写入，Lightning未改。

本次暂停的冻结检查点为本机`artifacts/standard-model-20-20261109/pause-r2/checkpoint.json`；原生细项取同任务`bake-execution-r1/PAUSED-20261115.json`与`.txt`，实际矩阵准备取`artifacts/beatoraja-capture/standard20-r1/resume-20261115-r1/PAUSED-20261115.json`。私有交付工具当时已改指r3并通过31项合成门，但r3未验收，该绑定不可执行。用户随后明确恢复，已核检查点与冻结源码未变，fresh native-r4从新目录继续；恢复实核保存在同任务`resume-20261115-r2/resume.json`。原生CPU、旧18保全、实际矩阵、安装和ZIP后续均另获完整证据，正式版本使用实际交付日，未沿用草稿日期。

暂停当时的只读空间核查没有执行清理：F盘约余3.39GiB，两套动画复用目录的PNG已为硬链接，逻辑大小不能视为可释放量；旧取景入口当时仍限F。恢复后已另行完成私有D盘输出准备及生成JSON的原位无损压缩，实际结果取[恢复与压缩记录](../subline/P1-A/CHANGELOG.md#2026-11-15tricoro恢复与生成记录原位压缩)。已通过的OMS、R7、1753项源动画及51/155项资格只在输入变化、失败或新风险时补验，不因暂停重做。

### 2026-11-10 暂停与续接

按用户要求尽快收束并暂停。OMS v26111000已经正式交付，33场、326PNG与47原图结果保持；R7作者、完整源动画及已通过工具检查均保留。beatoraja native-r2在5p2阶段安全停止，只有86条导出完成记录，未执行官方95布局CPU、实际新包游玩、安装或ZIP交付。失败r1与partial r2均保留，不能直接安装或补签；实际播放器、旧皮肤和当前选择未改。

当时的冻结检查点为本机`artifacts/standard-model-20-20261109/pause-r1/checkpoint.json`，原生编排细项另取同任务`bake-execution-r1/PAUSED-20261110.json`及`.txt`；矩阵准备为`artifacts/beatoraja-capture/standard20-r1/preparation-r2/PAUSED-HANDOFF.json`。本节保留历史；11月15日的再次暂停与恢复取[新检查点记录](#2026-11-15-再次暂停与续接)，当前结果取[双宿主闭环](#20-来源双宿主闭环)。OMS现有版本不改名或覆盖。

## 2026-11-08 暂停与续接

本节保留两次历史暂停：11月8日停止于候选准备，11月9日停止于OMS已交付、beatoraja同包运行通过但审图未闭合。检查点分别为本机`artifacts/standard-model-21-20261108/pause-r1/checkpoint.json`与`pause-r2/checkpoint.json`，不再代表当前待办。用户随后恢复，已沿最终author-r4与既有18/15场结果完成余下审查、安全安装和交付；该21增量结果分别取[OMS](#21-来源-oms-交付)与[beatoraja](BEATORAJA_IIDX_SKINS_20261107.md#21-来源-standard-增量交付)。

作者、提取库和运行原件保留；原21本体与下载源的退役取[本地来源现状](#本地来源现状)。暂停前基线只作历史，实际安装另取当时玩家文件。旧author-r3四窗缺项、早期不完整/失败矩阵保留为被替代证据，不计入最终通过。Lightning独立边界不变。

## 身份与来源

作品命名为 **Standard Model Skin Omni Until 26**，默认 Rootage。它与 **Lightning Model Skin Omni Until 33** 的素材库、作者目录、配置、名称和 OSK 分开；后者只更正现行名称，历史 Lighting 成品不改名、不覆盖，原停止推进边界保留。新作品不读取旧作者包，也不以 27～33 图像补齐缺口。

已交付 v02 提供 **25 CANNON BALLERS 与 26 Rootage** 的框体主题，来源均为当时的 26 HDD；共用软件表现以 26 为依据，不代表另外取得并复刻了 25 的软件。另有八款 **26 ARC SCORE 的旧作复刻主题**：3rd style、8th style、HAPPY SKY、GOLD、EMPRESS、SIRIUS、Lincle、SPADA。它们对应 `gmframe03/08/12/14/16/17/19/21`，与 `gmframe25/26` 合计十款，但不能合称“实际覆盖 3～26 代”或“十代原版框体”。26 的演奏主题索引只映射 Rootage 加八款 ARC SCORE；`gmframe25` 是该 HDD 保留并被本作品采用的旧主题资源，不是已确认的 26 原生可选框体。2026-11-07版本新增 24 HDD 中的 23 copula 保留美术与 24 SINOBUZ，该版十二款应表述为“23 保留、24、25 保留、26，加八款 ARC SCORE 复刻”，仍不是 3～26 的完整原版覆盖。

2026-11-05 用户指出代数口径错误后，重新核对 [Rootage 官方 ARC SCORE 活动](https://p.eagate.573.jp/game/2dx/26/event/arc_score/index.html)、[当年 3rd style 主题获取记录](https://purotora.com/log/20190601.html)与本地源包，撤回此前把最小资源编号 03 当作实际原版覆盖起点的结论。编号确实指向旧作主题，但这些是 Rootage 内的活动复刻，不能证明已取得相应旧版 HDD 或保全了该版完整框体及软件表现。当时“24 及更早等待下一份 HDD”的状态已由后续 24、22、21、20 来源接入更新；尚未取得的更早软件及主题仍须按实际来源确认，不把复刻主题或保留美术当成已取得该版原程序。该次口径更正仅改变来源说明；后续 v02 另行制作和验收，已交付 v00/v01 的包字节与原测试身份保留。

原图按 XML/UV 解包，AFP/GEO 按真实父子变换、相机、遮罩和循环指令解析；不描摹、重画或从截图替代原始部件。v01 原构建选取 283 个小型 IFS，合计约 197.53 MiB；当时 `1/common.ifs` 被 ifstools 的名称文本解码拒绝，复跑选择文件保留其余 282 个包、4373 张 UV 图。该失败是历史事实，不能再写成整包纹理损坏或无法提取：查漏已按原名称字节恢复全部 266 张图，后续制作链通过显式 `--preserve-raw-texture-names` 形成新的 283 包、4639 张 UV 图完整选中库，保留原名称字节、XML 与实际 entry 对照。旧库、作者收据和成品不覆盖；恢复完整选中库不代表整份 HDD 每张图都被作品使用。

私有来源、PNG 摘要、展开指令及游戏截图分别保存在本机 `E:\OMS-Development\sources\OMS-Standard-Model-Until26-20261105` 与 `E:\OMS-Development\evidence\standard-model-20261105`。源码仓只维护提取算法、公开合同、无原图的测试和来源名称；原图及其私有摘要清单不入 Git。成品仍按 [IIDX 素材作品约束](../subline/P1-A/TECHNICAL_CONSTRAINTS.md#iidx-素材作品约束)独立私下使用，不内置或公开分发。

## 本地来源现状

2026-12-27 复核五套保留来源目录，未找到独立的 `*result*.ifs` 原件。新增的 OMS 单人结算从退役前无卡访客的留图中取用空栏和字形，范围见[逐代记录](../subline/P1-A/IIDX_SKIN_MAINTENANCE.md#结算来源与缺口)。这部分仍待用独立原件复核。

各代当时生成的 `source-inventory.json` 有原路径和字节数。请从单代提取库查表，合并库会沿用 26 的索引。下表按名字列出下一次优先核对的 39 项。另有 89 项包括活动、段位等候选，尚无普通单曲调用依据。恢复时保留相对目录，核对实际内容和原机画面。

| 当代 HDD | 当时的图形目录 | 优先核对 | 其它同名线索 |
| --- | --- | --- | --- |
| 20 tricoro | `data/graphic` | 基础与评级 5 项 | 12 |
| 21 SPADA | `data/graphic` | 基础与评级 5 项 | 20 |
| 22 PENDUAL | `data/graphic` | 基础与评级 11 项，含 `_00` 和 `_01` 两组，各自的时段需查证 | 22 |
| 24 SINOBUZ | `data/graphic` 及 `0/` | 两组基础与评级，另有 `0/result_failed.ifs`，共 9 项 | 11 |
| 26 Rootage | `contents/data/graphic/0/` 及 `1/` | 两组基础与评级，另有 `0/result_k.ifs`，共 9 项 | 24 |

基础和评级候选指 `result.ifs`、`result_a.ifs`、`result_aa.ifs`、`result_aaa.ifs` 及清单实际列出的后缀版本。相同文件名或长度不能代替内容核对。23 和 25 另需对应 HDD 的游玩与结算调校。

2026-11-06 用户告知已删除 D 盘的 26 HDD，当次实查 `D:\LDJ-2019090200` 不存在；该路径只作为历史来源，不再作为可运行或可重新扫描的本地输入。上述 E 盘来源目录及其 `family1-r1` 提取库、作者源，证据目录，以及 `deliverables/skins/Standard Model Skin Omni Until 26.v26110502` 的 OSK 和配套文件仍在原位置。本次只核目录及文件存在性，没有重跑完整性、构建或游戏验收。

2026-11-07 交付完成后，用户要求退役 SINOBUZ 安装与下载源。自动工具删除被审批拒绝，仅返回 `blocked by policy`，未发生部分删除；随后用户自行在 PowerShell 删除 `D:/OMS-Development/sources/LDJ-2017082800` 与 `E:/Files IN E/⭐24 SINOBUZ`。清理前两处文件逻辑体积合计约 89 GiB，包含本体运行环境与 13 个 RAR 分卷。事后只读复核确认两目录均不存在，24 提取库、组成库所在的来源父目录及长期证据目录仍在，已交付 `.v26110700` 的 OSK 摘要与交付记录一致。清单、审批拒绝及用户执行后的核对回执保存在 `E:/OMS-Development/evidence/standard-model-24-20261107/sinobuz-retirement-20261107.json`；未重跑提取库完整性、构建或游戏验收。

2026-11-08两宿主交付后，按用户要求退役22本体`D:/OMS-Development/sources/PENDUAL-20261108/Beatmania iidx 22 pendual`与下载目录`E:/Files IN E/⭐22 PENDUAL`；实际两目标均已删除，约91.74GiB逻辑内容。删除前逐份核对四个提取库的52份原始素材副本，并额外保全14个未知130字节文件、当前DLL、字体与小型研究输入，共37文件、31.18MiB。裸`gmframe0`原包已在pilot库保留；225份原版参照、截图、配置及修改前备份仍位于部署父目录的`reference-r1/r2/r3`，删除后摘要不变。保全新增文件位于来源父目录的`retirement-retained-r1`；清单与执行回执取本机`artifacts/standard-model-22-20261108/retirement-r1/`。提取库、作者源、成品、已装皮肤和玩家数据不在删除目标内。

2026-11-09两宿主21增量交付后，按用户要求退役21本体`D:/OMS-Development/sources/SPADA-20261108/Beatmania iidx 21 spada`与下载目录`E:/Files IN E/⭐21 SPADA`，两目标均已删除，约80.23GiB逻辑内容。删除前后核对155份已提取原包副本，并新增保全程序、配置、九份字体、小容器及tutorial原包等46文件、约49.30MiB，位于21来源专用父目录的`retirement-retained-r1`。部署父目录的`reference-r1/r2`共302份参照、配置和备份，以及12份当前双宿主交付文件，删除后摘要一致；素材库、作者、已装皮肤和玩家数据保持。精确目标、保全与执行/复核回执取本机`artifacts/standard-model-21-20261108/retirement-r1/`。

2026-11-16，在20双宿主交付后按用户本地清理要求，删除20游戏子目录`D:/OMS-Development/sources/TRICORO-20261109/Beatmania iidx 20 tricoro`及下载目录`E:/Files IN E/⭐20 tricoro`，共2803文件、约74.30GiB逻辑量。先复核110份已提取原IFS，另保全程序/运行库、全部字体、配置、小型研究输入及tutorial等50文件、约47.21MiB，放在20专用来源目录的`retirement-retained-r1`。部署父目录没有删除，300份原版参照、配置和两套原DLL备份保持；当前两宿主14份交付文件删除前后SHA一致，播放器未作删除目标。当前组成库/作者/原生包的有界引用检查只发现字体来源溯源路径，它有独立保留字体且摘要相同；冻结来源身份不改写。目标、保全和实际执行/后验取本机`E:/OMS-Development/evidence/workspace-cleanup-20261116/root-audit/`，独立原审查在同父目录`tricoro-audit/`。未保留的其它HDD内容不据此宣称已穷尽。

20/21/22/24/26 后续工作可使用已保留的提取素材、作者源和证据；如需重新进入这些原游戏或读取未保留的原始文件，须重新取得相应 HDD。下方各代安装、游客测查与 Time Freeze 均为本体退役前的历史证据；保留参照配置不表示当前仍可启动原游戏。已有来源缺口和 Lightning 独立边界保持，删除本体不改写旧验证，也不宣称素材穷尽。

## 2026-11-08 21 原版来源接入

用户提供21 SPADA并授权装到D盘、继续利用本代来源。本体单次部署到 `D:/OMS-Development/sources/SPADA-20261108/Beatmania iidx 21 spada`，归档解包与独立逐文件CRC核对通过，没有建立完整HDD副本。所附Omnimix另行盘点，包含独立程序与歌曲/编号图形增量，没有覆盖主包或作为原版演奏素材依据。这里的“原版”用于区分所供21主包与这些附加内容，不保证供应者未改动过主包。

对全部1869个IFS完成目录、纹理和电影元数据盘点，选取六个core包及149个CUSTOM包形成独立提取库。来源比较按原包、UV图片、解码RGBA、AFP/BSI和GEO分别进行：155包中151包与保留的22/24/26某一原包严格相同；149个CUSTOM全部在这一集合内，因此只保留21来源关系，不重复新增菜单选项。`common/gameparts/graph/title`四包不同，其中624项UV图在保留库中未找到同尺寸、同RGBA的匹配；这说明本次选中子集的差异，不是整盘唯一美术总数，也不把同名但不同动画当作同一资源。

原21唯一框体使用 `source21-gmframe0`，图形路径为 `source21/gmframe0`；`basic_frame/common/gameparts/graph/title`分别保留在`s21/`。主程序有自己的框体加载入口、共用数字字体和HUD调用，不能沿用22裸包缺闭包的结论将21排除。反过来，21框体与22保留裸包即使原包相同，也不能用21的`s21`素材把22裸包补成可用主题。

| 来源 | 本作品身份 | 独立边界 |
| --- | --- | --- |
| 21主包 `gmframe0` | `source21-gmframe0` | 21原程序及其自身共用资源 |
| 22主包 `gmframe0` | `source22-gmframe0` | 仅归档研究，仍无完整可生成闭包 |
| 22 CUSTOM `gmframe10` | `source22-gmframe10` | 22程序中的SPADA CUSTOM，不是21原程序 |
| 26 ARC SCORE `gmframe21` | `iidx21` | Rootage内的SPADA活动复刻，数字21不改作新来源键 |

制作输入由旧17个可用主题增加到18个，档案由18份增加到19份；新增的是一个独立21主题，不是连续代数覆盖。23仍为24 HDD保留的copula美术，25仍为26 HDD保留的CANNON BALLERS美术，未取得它们各自的原执行程序。新库追加六个core包，保留旧组成清单及研究的完整来源闭包；149份CUSTOM的重复证明留在来源收据，既有CN、Lane、FC等选项身份不改写为新的21选项。

普通演奏组件按21自身素材处理：原数字取`s21/gameparts`，SCORE/MAXCOMBO底板和MIN/BPM/MAX标签取自身框体，窄SP采用本代已核的±35px目标位置；宽SP、DP使用各自电影。源程序在BPM极值相等时隐藏范围读数，作者仍沿既有宿主恒显范围与标签的明确适配。21所供DF平成Gothic W7与保留22/24字体逐字节一致，且本代font2注册已独立确认；这不使宿主数字字格、Preset分页或完整Start算法自动等价。当前绿数沿自己的原钩子，未加入后代端点范围；未发现专用Normal预览窗与首排cue原图，作者不从26借图补齐。原Ready、Gauge、失败、通知及BGA程序保持源帧、几何和资源，宿主生命周期、目标政策与尚未确认的原调用时序分别记为适配。

原机游客参照已取得P1/P2宽、窄SP的演奏、Graph开关、Start及开场画面，以及DP的Graph开关、Start和两侧分屏BGA；主代理直接审看13张原图，范围绑定`reference-r2/native-visual-review-r1.json`。Start样本可见原十一档倍率列表和当前绿数，不能据此签完整读谱算法。Hard自然漏音后的Stage Failed也已实际取到，证据为`reference-r2/captures/p2-wide-hard-032.jpg`中的齿轮关门、白字与粉色线条；此前只到Results的序列不作为失败动画证据。普通Play Style与Song Select倒计时分别取得实际Time Freeze窗口，Guest入口计时未冻结。游戏通过API正常退出，相关监听已释放；本体随后退役，取[本地来源现状](#本地来源现状)。没有取得变速BPM演奏画面，不声明60Hz、全曲、持续性能或实体设备校准。OMS成品的独立同包验收见下节，beatoraja的独立结果取[宿主交付](BEATORAJA_IIDX_SKINS_20261107.md#21-来源-standard-增量交付)。

保留两个明确缺口：`effect/playm_ef_rev3`由原程序按名称动态重绑，`common`与`gameparts`有不同原图，最终资源owner尚未确认；研究保留两候选，命名占位不按尺寸或截图猜选静态图。`txt_tutorial`需要单独的原教程包；退役时已保留其原始tutorial.ifs，但普通演奏选中库未解析它，也不宣称教程已接入。Stage/Premium Free/Qpro等没有对应宿主状态的部件继续按实际合同界定，原资产可解析不等于原软件机能完整复刻。

本轮提取、合成研究、组件及新作者输入位于 `D:/OMS-Development/sources/OMS-Standard-Model-21-20261108/`；私有来源比较、原程序静态证据和输入资格回执位于本机 `artifacts/standard-model-21-20261108/{source-audit,native-static}/`，原机参照留在部署父目录的`reference-r2`。流水线参数见[工具入口](../../tools/IidxSkinAssets/README.md#独立-standard-时期作品)。原22/24/26作者、正式成品和Lightning未覆盖；来源资格与下述OMS成品验收分别记证。

### 21 来源 OMS 交付

2026-11-09已交付 `Standard Model Skin Omni Until 26.v26110900.osk`，118,856,945字节。冻结`author-r4-compact-r1`的5496文件与全部归档成员逐字节一致，普通SkinArchiveReader读取和CRC通过；正式作者CLI通过4170组代表组合，不代表全部配置排列。成品包含18套主题、31项公开设置，配置22,549,372字节，低于32MiB归档配置总限。仍须使用包含`67e8ca24`或更新代码并已重启的OMS；本轮21皮肤与取景工具修订没有增加普通玩家的引擎版本要求，未生成客户端安装包。

同一最终OSK完成18场隔离Player场景：21的P1/P2与DP、宽SP、Graph开关、两侧5KEYS、mania8与16、三种读谱模式及调整、真实PB、自然失败、CN松开与HCN恢复，以及同包26 ARC SCORE SPADA、22 CUSTOM SPADA、Rootage读谱和SINOBUZ回归。176张PNG完整性通过，39张不同原图直接审看，未确认尚待修复的视觉缺陷；完整性不等于逐帧目视。PB沿正常保存与查询从208到224，mania16实际显示1040四位Combo，未注入分数或历史成绩。

原21 DP的Graph ON保留左侧两个BGA窗口，OFF的左右四窗均已在实际Player显示测试内容；窗口内fit与下沿HUD裁切仍是OMS适配，旧17主题双窗口合同不变。21的Start和挡板只显示当前绿数，不借26专用Normal预览图、端点范围或首排提示。恒定BPM时MIN/BPM/MAX数值及标签仍按OMS常显；原21会隐藏两端范围。原Graph通知入场与末段扩张可超出自身画布，保留源电影裁切，不把入场短帧当成稳态缺字。完整原调速算法、数字追赶与逐物件反馈未全部复刻；HCN由宿主真实状态驱动已有CN外观，不声称取得原21专用HCN美术。

历史`matrix-r1`的四窗缺项与`matrix-r2`长谱触发的取景记录上限失败均保留，不计为最终通过。后者只修取景工具：按真实物件及嵌套判定节点计算有界计分观察容量，保留逐条观察与超限拒绝，皮肤包和生产引擎未改；新取景运行时下重新完成全部18场，未复用旧成功场景代签。

最终证据取本机`artifacts/standard-model-21-20261108/author-build-r3/author-pack-r1.json`、`oms-player-r1/runs/matrix-r3/matrix-result.json`与`delivery-r5/oms-visual-review.json`。总工作区`deliverables/skins/Standard Model Skin Omni Until 26.v26110900/`含同一OSK、README、VALIDATION、SHA256及四张已审看原图预览，共八文件。软件输入、合成谱及这些画面不代签实体设备、完整真实歌曲/视频BGA、长时性能或原软件全等价；beatoraja的15场验证、安装与ZIP另取[宿主记录](BEATORAJA_IIDX_SKINS_20261107.md)，不能沿用本节结论。

## 2026-11-08 22 来源接入

本阶段曾使用用户下载的 `E:/Files IN E/⭐22 PENDUAL`，按授权直接部署到 D 盘、继续制作 Standard；交付后本体与下载源已按[来源现状](#本地来源现状)退役。主包共 25 个 7z 分卷，一次解包到 `D:/OMS-Development/sources/PENDUAL-20261108`；实际本体为其下 `Beatmania iidx 22 pendual`，4460 个文件的归档 CRC、文件集合与长度核对通过。没有创建完整 HDD 副本，没有叠加所附 Omnimix，也没有执行所附 launcher、driver 或 enabler。运行采用另备必要原件的独立游客配置；这些部署事实不等于来源是未经修改的官方原盘，也不证明整份 HDD 已全部利用。

本轮读取 2280 个 IFS 的目录与电影/纹理元数据，其中 2266 个可读、14 个未识别；这是元数据范围，不是全部像素、动画状态与软件分支的穷尽验收。六个可读框体包分别保留身份，其中五个用于新作者主题生成；它们既不是六代原版软件，也不是六个不同的原生常规菜单主题。

| 22 来源包 | 新作者身份与名称 | 已核原程序关系 |
| --- | --- | --- |
| `gmframe0_00.ifs` | `source22-gmframe0-00`，PENDUAL PRESENT | DEFAULT 在有效时代 1 的来源 |
| `gmframe0_01.ifs` | `source22-gmframe0-01`，PENDUAL FUTURE | DEFAULT 在有效时代 2 的来源 |
| `gmframe8.ifs` | `source22-gmframe8`，22 CUSTOM LINCLE | FRAME 索引 8 的独立来源，标签为 LINCLE（19） |
| `gmframe9.ifs` | `source22-gmframe9`，22 CUSTOM TRICORO | FRAME 索引 9 的独立来源，标签为 TRICORO（20） |
| `gmframe10.ifs` | `source22-gmframe10`，22 CUSTOM SPADA | FRAME 索引 10 的独立来源，标签为 SPADA（21） |
| `gmframe0.ifs` | `source22-gmframe0`，SPADA 保留美术，仅归档研究 | 裸包未出现在所供 DLL 的 52 项资源表与常规框体加载表，且缺少完整演奏资源闭包；不列为可生成主题或第六条原生常规选择路线 |

原 FRAME 描述有 11 项，索引 1～7 的饮料合作标签在这份程序里均指向 `gmframe0_00`，不能算七套不同美术。因此可确认的是 PRESENT/FUTURE 加三款 CUSTOM，共五条不同的原生美术加载路线；这是静态调用证据，不等于五条路线均已实机逐项验收。三款 CUSTOM 取自这份 22 HDD，不证明取得 19/20/21 原执行程序；它们、裸 SPADA 保留包与既有 26 ARC SCORE 的 Lincle/SPADA 分别存放，不能因同名或编号复用旧 `iidx19/iidx21` 身份。

14 个未识别文件为 `gmframe1..7.ifs` 与 `lane072..078.ifs`，均为相同的 130 字节内容，尚未恢复可用容器或图像。原程序的框体索引 1～7 直接使用 `gmframe0_00`，Lane 索引 72～78 直接使用 `lane000`；实际选中资源加载失败时另有回到 DEFAULT / `lane000` 的分支。这些映射解释了正常加载路线，不能据此声称未知文件已解码、损坏或包含 14 款可用新美术。

共用资源仍按实际调用分开：`basic_frame_00/_01` 随 PRESENT/FUTURE 变化，`gameparts` 与 `graph` 固定；`common_k` 是地区分支，不是 FUTURE。CUSTOM 8/9/10 不改变全局时代，共用外框与选曲资源仍沿当前时代。普通窄 SP 的 `center_frame_sp` 原生目标位移为 P1 +35px / P2 −35px，并由 30 帧过渡计数插值；宽 SP、DP 采用各自电影。这份22调用方不能代签21原软件；后来取得的21主包按上节独立取证。

首次 `author-r1` 构建暴露出裸 `gmframe0` 只有 42 张图，缺少完整 SCORE、BPM、Hi-Speed、Gauge 与 `music_point` 资源闭包，构建未通过。当前将它排除于可生成主题，不借其它包图像补成可玩框体；库、原研究和已导出材料继续保全。22阶段的完整来源研究为旧十二项加新六项，共十八项；生成清单则为旧十二项加新五项，共十七项。身份解析、来源映射与可生成资格分开，不能因排除主题而静默删去这份档案，也不能把保全材料当成已完成作品。

新增部件也保留来源边界：

- **八款 Lane 图**：`027/040/058/068/086/087/088/089` 的原图均为 288×482，与既有 167 款逐像素比较没有同图；新身份为 `l22-*`，不是覆盖旧编号。原程序对应八条记录的 P2/Hidden 翻转标志均为 0，实际裁切按原遮罩处理，不能把 482px 裁切当作缩放指令。
- **CN 与长条光效**：`notes_cn00` 的 15 张图与旧库对应图相同，但 `lnote00` 的六支电影及画布须保留 22 来源。白键、蓝键、Scratch 各有 27 帧 base 与 25 帧 push；原调用方让 base 在真实 CN 状态进入/退出时单次播放，push 仅在 active 状态循环，不能因 AFP 内有 loop 标签把两者都做成持续循环。没有由此取得新的 22 HCN/break 美术；把 CN 图用于宿主 HCN 必须明示为适配。
- **不重复计数**：比较的 170 个 CUSTOM 包中，153 个与既有原包字节相同；`fcombo00` 与保留的 24 来源相同，本轮未发现新的独立 FC 来源。原图相同不代表不同 AFP/GEO 或调用时序可以互换；新增八款 Lane 与两份长条来源按独立路径进入组成库。

新的有界制作库选取 24 包、1760 张 sprite，追加到保留的 24/26 组成库；原清单、来源闭包和旧作者保持原身份。另行提取的四个辅助包仅供研究，不计作新增可玩框体。新作者的源图、几何、动画和实际宿主数据接入已分别通过 OMS 与 beatoraja 的同包验收；旧版 `.v26110700`、旧验收截图和 Lightning 均保持原结论，不随新增来源刷新。

原版参照已取得游客 P1 PRESENT 宽布局、FUTURE 的 P2 与 DP 演奏及各自 Start 画面；另在 STEP UP 三局中分别取到 LINCLE、tricoro、SPADA CUSTOM 的 P1 宽布局演奏。后三项通过限定当前游客进程的四字节 frame 状态切换取得，不是原生 CUSTOM 菜单解锁验收；PRESENT/FUTURE 切换同样保留原值、写入与恢复回执。普通倒计时补丁在修改前保留原件；两次实际取景相隔 **310.106 秒**，显示均为 20，随后仍能导航、演奏并进入 Results。该证据只覆盖普通场景 Time Freeze，Premium Free 会话计时未改、未签冻结。Monitor Check 实测为 **66.5207fps**，没有调整系统显示设置；这些取景不能作为 60Hz 时序或实体机一致性证据。这些图片均已按实际画面审看，但不构成每个主题全部侧位与 Graph 的原版矩阵。phase 已严格恢复原 raw 0，三个实际 CUSTOM 切换也已逐次恢复 frame 0；此前一次尚未进入演奏的 frame 8 写入被游戏自行清零，恢复工具拒绝覆盖已变化状态，未强写。最后普通窗口关闭成功，游戏进程及两个 API 监听均已退出；临时音量会话随进程结束，不冒称退出后又恢复过音量值。

补充的第三次原版游客会话取得 PRESENT 普通 SP Graph-on 与 STEP UP DP Graph-on：普通 SP 的原 SCORE/MAXCOMBO 底板位于上方；DP Graph 开启时，右侧 MAXCOMBO 标签在原版画面也有裁切，未为消除这处原版交叠移动标签。该会话 Monitor Check 为66.5857fps，仍不作为60Hz证据；游戏已正常关闭，API监听已释放。退出前音量恢复检测到会话音量被外部改变，拒绝覆盖，未冒称恢复成功。一次附加审看记录写入被自动审批拒绝，未给出具体理由；随后另存的说明未纳入验收，原始截图保留。

逐项审查五个来源的全部命名部件后，修复了两处真实遗漏：普通窄 SP 的自身 `sco_waku_1p/2p` 成绩底板，以及所有布局的 `bpm_waku/pm_bpm2` MIN/BPM/MAX 标签。各自原图、完整UV和实际最终矩形均保留，先画底板再显示真实数字；其余静态部件未再确认缺图。范围读数和标签沿既有宿主行为恒显，与22原版在min==max时隐藏不同；DP标签也未复原原父容器入场运动。私有动态重绘的BPM条、Stage/Premium Free/Qpro/教程等没有对应宿主状态的分支不静态补画，不宣称原软件机能完整。85个实际HUD上下文对照中，旧12主题60个上下文逐字段不变；最终243项Standard制作测试通过。

完整作者 `author-r5` 已生成17主题，原始库和研究仍保留18份来源；`author-r5-compact-r1` 为5300文件，保持全部源图及逐字段逆向验证。31项公开设置中，按旧作品统计口径有642款美术选择；目录另含GraphTarget/BGA两个功能模块。Tricoro SP没有原歌曲游标，故不借其它框体补画；PENDUAL没有Assist Easy专用图，宿主该Gauge使用本源普通图及真实阈值，并明示适配。22的Start与cover只显示当前绿数；cover两档原左锚独立处理，beatoraja按实际作者坐标分支转换。新作者及这些适配的OMS同包证据见下节，beatoraja独立证据见[宿主记录](BEATORAJA_IIDX_SKINS_20261107.md#22-来源-standard-增量交付)。

新增完整配置为21,408,979字节，超过旧OMS ZIP导入的16MiB总限；现有格式不能简单合并互斥位置的y配置，未引入复杂场景重写。本轮只将归档全部INI/JSON展开量上限调整到32MiB，单条目、512MiB总包、压缩比、内容结构、选中资源与单场景预算保持。新包须使用这一修改后的OMS；目录可加载不等于旧版OMS可导入。新隔离Desktop Release构建、42项归档reader测试（真实32MiB读取与多1字节在payload前拒绝）、16项canonical回归通过；这些检查不替代新OSK/Player验收，也不发布新的客户端安装包。

本轮私有来源与生成物位于 `D:/OMS-Development/sources/OMS-Standard-Model-22-20261108`；来源审计、原程序静态调用及组成记录位于本机 `artifacts/standard-model-22-20261108/{source-audit,native-static}`，实际原版取景和回执位于部署父目录的 `reference-r2`、`reference-r3`。公共文档只记录来源、适配与验收边界，不收原美术、私有摘要或运行会话资料；没有使用真实卡/账号或 computer use。新作者已完成下述有界验收与交付，不宣称 19～26 连续原版覆盖、整盘素材穷尽或原机软件机能全部复刻。

### 22 来源 OMS 交付

本节保留2026-11-08的22来源版本历史；当前OMS版本取[20来源交付](#20-来源-oms-交付)，不沿用本节数字签收新包。

2026-11-08已交付 `Standard Model Skin Omni Until 26.v26110800.osk`，114,268,052字节。冻结`author-r5-compact-r1`的5300文件全部与包内成员长度、摘要一致，普通SkinArchiveReader读取和CRC通过；正式作者CLI通过4113组代表组合，不代表全部配置排列。完整配置21,408,979字节，**必须重编并重启包含`67e8ca24`或更新代码的OMS后导入**；仅导入新OSK不能补齐32MiB归档配置门。本阶段未生成客户端安装包。

同一最终OSK完成24场实际Player：五款新主题各P1/P2/DP、八款新Lane/Lift/Graph图、LINCLE与tricoro的0.5亮度、Floating、真实PB由208到224、5K两侧、mania8/16（四位Combo1040）、22 CN及宿主HCN、自然Hazard失败，以及旧26/23回归。260张PNG完整性通过，直接审看49张不同原图，未确认尚待修复的视觉缺陷；完整性不等于逐帧目视。合成谱、软件输入和隔离Player不代签物理控制器、完整真实歌曲/视频BGA、长期性能或原机全等价。

保留原素材自身的限制：`l22-087/089`浅色Lift图与白读数对比偏低，没有加描边或移动原锚点；DP Graph的MAXCOMBO标签裁切已有原版参照。恒显BPM范围及DP入场运动差异沿上节，不把源图齐全说成原软件机能齐全。

实际矩阵为`artifacts/standard-model-22-20261108/oms-player-r2/runs/matrix-r3/matrix-result.json`，独立目视回执为同任务`delivery-r1/oms-visual-review.json`；最终目录在总工作区`deliverables/skins/Standard Model Skin Omni Until 26.v26110800/`，包含OSK、说明、校验、验证及12张实际预览，共16文件。旧版本、原始来源和Lightning不覆盖，beatoraja安装与ZIP另取其[增量交付](BEATORAJA_IIDX_SKINS_20261107.md#22-来源-standard-增量交付)。

## 2026-11-07 24 来源接入

本阶段曾将用户提供的 `E:/Files IN E/⭐24 SINOBUZ` 共 13 个 RAR 安装到 `D:/OMS-Development/sources/LDJ-2017082800`，得到 4901 个文件；直接使用这一本体，没有另建完整 HDD 副本。交付后本体与 RAR 已退役，当前可用性取[本地来源现状](#本地来源现状)。目录名不是程序版本证据：所供 `bm2dx.dll` 为 x86，PE 日期为 2016-11-03，`ea3` 的 softID 为 `2016083100`。供应者已修改该程序，不能称作“2017 最终版”或“官方未改原版”。

已对 1713 个 IFS 尝试完整目录与电影/纹理元数据读取，1712 个可读；唯一失败是原始仅 11 字节的 `pattern.ifs`。这是全目录的元数据检查，不是全部像素、动画、调用分支或原机表现的穷尽验收。24 选中库为 218 包、3574 张 sprite；其中 206 个 CUSTOM 包的 1719 张 sprite 与保留的 26 来源像素相同，205 包的非像素内容也相同。例外 `fcombo00` 的旧 AFP/GEO 单独保留，原图虽相同，动画不能当作同一个来源丢弃；本轮形成 19 个 FC 选择。

新组成库包含 296 包、6513 张 sprite，以保留的 26 库为基底，只追加以下 13 个明确别名。别名用于区分来源，原 IFS、AFP/GEO 与 PNG 字节不改，不把重名资源覆盖到旧库。

| 24 原来源 | 组成库身份 | 使用边界 |
| --- | --- | --- |
| `graphic/gmframe0.ifs` | `gmframe23` | 24 HDD 保留的 copula 美术；未取得 23 原执行程序 |
| `graphic/gmframe24.ifs` | `gmframe24` | 本轮 SINOBUZ 框体来源 |
| `graphic/` 与 `graphic/0/` 下的 `basic_frame/common/gameparts/graph/title` | 分别为 `s23/` 与 `s24/`，共十包 | 逐包保留来源；不能把两族当成分辨率副本或按编号推定全部原始年代 |
| `graphic/fcombo00.ifs` | `source24/fcombo00` | 保留旧动画与几何，独立于原 26 FC 选择 |

24 原程序的静态加载分析确认唯一常规演奏框体为 `gmframe24`，共用演奏资源取 `0/common`、`0/gameparts`、`0/graph`，`fcombo00`～`15` 独立加载。23 保留主题由其实际源电影及美术形成 OMS 作者适配；不能用这份 24 程序代签 23 原生布局、默认组合或软件时序。

- **专用预览艺术按来源处理**：本轮 23/24 可用源电影没有 26 的 Normal 小窗预览及首排 cue 美术，作者分支不输出对应图片、专用预览矩形或首排父声明；不借 26 图片补称旧版能力。未声明专用矩形时仍按原生资格使用 OMS 轨道内预览回退。实测 24 的 Normal 为 1.00、1.50、2.00、2.25、2.50、2.75、3.00、3.25、3.50、3.75、4.00 共 11 个固定倍率；作者使用对应窗口美术，分两页显示 OMS 的 1～20 预设编号，并读取实际 OMS 倍率。这是 OMS 读谱状态适配，不复制 24 的倍率表或输入算法，也不代签未取得的 23 软件。
- **Graph 使用自身原图**：copula 面板已包含 MAX 与底线，不重复叠图；SINOBUZ 则使用其 `gr_score_graph_max` / `gr_score_graph_line`。两族保留 162×28 的 PACEMAKER、分数原锚点和 `gr_score_tag_2` 红底；等级线保留各自 270×15 / 272×18 图。24 调用方的等级线幅度是 450px，端点为 527→77，不能与 448px 柱图高度混用。23 采用这份已核 24 调用方作为保留美术的 OMS 适配，不称原 23 软件已验。现有 OMS 目标策略、固定 UV 裁柱及等级线显隐仍单独记为适配，不冒称复刻全部原软件行为。
- **字体与轨道**：24 所供 TTC 与已保留的 26 字体来源逐字节相同；字体文件来源与排字依据分开记录。字号和字格沿现有 OMS 作者适配，不据此声称已确认 24 的 font ID。24 的 lane PNG 高 484px，原生裁切高 482px；OMS 当前保留既有 484px 布局及承载层偏移，没有压缩或改写原图，不签原机像素等价。
- **窄 SP 中央框位置**：24 的普通 NORMAL 游玩、开启 Graph 时，P1/P2 实测为源电影平移 +35/−35px；多处中央文字与独立侧框基准分别核对，排除了整张取景偏移。作者的中央框、JUDGE 与 Classic BGA 外框共用该来源值；23 保留美术沿用 24 调用方作为明确适配，既有 26 来源主题保持原配置。宽 SP 与 DP 保留自身源电影。

应用户要求，先核对该份 24 程序的实际指令，再只修改一个字节跳过普通场景倒计时递减，并保留原件备份；不是套用另一版本的补丁位置。间隔约 27.490 秒的两次取景中，菜单倒计时仍为 20，随后能正常跳转、演奏及进入 Results。Time Freeze 已有这一实际运行验证，范围仅是常规场景倒计时，独立的 Premium Free 会话计时未改，也未签冻结该计时。

原版 R5 已完成 P1、P2 宽 SP 与 DP 演奏，DP 包含 Graph 与按住 Start 的实际画面；R6/R7 另补 P1/P2 普通 NORMAL 窄 SP、Graph 与 Start。误选 BEGINNER 的图片明确排除于后两局的 NORMAL 证据。它们补充本轮源窗口、布局和操作参照，不替代新皮肤的 OMS 同包验收，也不代签实体设备或完整原机等价。全过程不使用 computer use、真实账户资料或 Lightning 素材；成品验收另见下方本轮记录。

本轮私有来源父目录为 `E:/OMS-Development/sources/OMS-Standard-Model-24-20261107`，长期证据父目录为 `E:/OMS-Development/evidence/standard-model-24-20261107`。源库、组成关系、原程序分析与失败记录保留独立身份；原美术和私有摘要不入 Git。已知的未识别容器、未确认触发与缺少 OMS 实际状态的资源仍分别登记；新增 24 不构成更早各代、完整 HDD、实体设备或 Lightning 的验收。

## 素材查漏与未采用范围

本节记录 2026-11-05 对 26 HDD 的查漏及保留边界；24 HDD 的读取范围见上方本轮章节。

2026-11-05 用户追问素材是否漏找后，本轮从 HDD 文件、包内目录、原程序加载链和成品来源四处重新核对，不以已有十款列表证明没有第十一款。`contents/data` 共 6003 个文件、3289 个 IFS；旧清单的 2157 项覆盖 `graphic`，并不是全 HDD 清单。另补查 `_archive/optional-omnimix/rc9/data/graphic` 的全部 101 个 IFS：100 个歌曲编号/图片包及 `0/mdato`，后者的 373 张图均是带歌曲编号的素材，没有 AFP。未把歌曲音频、视频和 Qpro 部件计作新框体。

`graphic` 全部 2157 包都已尝试读取目录及电影/纹理元数据，其中 2156 包的目录可读，唯一无法识别的是下述 `cm_system`；`1/common` 的名称异常另以无损恢复闭合。全量索引得到 4692 个不同电影名、16029 个电影与包的对应关系。十个 `gmframe` 的 46 个电影名在其它包没有匹配，四个歌曲包中含 frame/graph 等词的电影也已单列核对，不能仅凭文件名筛掉再声称查全。这是目录/元数据级检查，不是逐图、逐动画和逐运行分支穷尽验收。

原程序的 65 项资源注册表、九项主题索引和实际演奏调用闭合到 `gmframe26/08/14/17/19/16/21/03/12`，失败回落到 Rootage；没有 `gmframe25` 索引。已追到的共用路径使用 `/0/`，不能把 `0`、`1` 目录凭数字解释为可切换的 HD/SD 两套。两族 `basic_frame` 都有 1280×720 电影，内容与动画不同；它们的菜单/页面外框不能直接算作新增演奏框体。`1/title` 原图明确印有 IIDX 25 CANNON BALLERS，`0/title` 则为 IIDX26 Rootage，证明 HDD 确有 25 主题残留，但不能因此把 `1` 目录每张共用图的最早来源都定为 25。

`1/common` 的唯一异常名称按原始字节计算 MD5 后准确命中原 entry；266 张图全部解码，未猜名、替换字符或重封 HDD。异常名的像素与 `0/common` 的 `txt_arena_ready` 相同，原名仍按未知文本保留；这不表示整个包重复。两族同名 234 张图中有 58 张像素不同，`1/common` 共 88 张不能用 `0/common` 的相同像素代替。恢复源包含 266 张完整 imgrect PNG 与 266 张 UV PNG、原名称字节和映射，约 8.76 MiB，没有新复制 IFS。

**查漏确认的另一套演奏美术**：原库中的 `1/gameparts` 含另一套 180 帧 `miss`，有 `x_font`、`x_noise_bg`、laser、noise 与 ENGINE BLOW-OUT 原图；此外两族的部分 Stage、effect、读谱文字和 Graph 图像不同。`1/gameparts` 同名图中 46 张不同，另有 21 张独有；`1/graph` 有 32 张同名图不同。v01 只采用 `0` 族是历史缺口；本轮按实际电影和消费者重新接入的范围见下节，未把所有差异一并宣布完成。`5key_auto` 在两族像素相同，不能重复计作新样式。

`graphic/cm_system.ifs` 是 470592 字节的未识别容器：标准 IFS 头不成立，已查原 DLL 没有同名字面引用；本轮另做十五项格式/压缩探测，未获得可读内容。程序存在 cryptfs/Camellia 也不足以证明它与本文件有关或提供了可用密钥。此项仍未识别，不能断言无关或损坏。因此可说“尚未找到额外完整演奏框体”，不能宣称“整份 HDD 每一项素材均已排尽”。

首次查漏的完整私有证据在 `completion/source-reaudit-20261105/{inventory,native,common,integration}`，含可复跑只读脚本、来源对照及恢复收据。282 个原选中包重新核对与旧库一致，1830 个不同原图来源/摘要对无差异；v01 与其冻结候选仍同字节。该次只读查漏没有启动原版或 OMS、重打包或新增游玩验收；本次后续实施与实际 Player 证据独立记录，未使用 computer use、完整 HDD 副本或 Lightning 素材。

## 查漏后的接入与适配

v02 查漏后的来源库、研究与作者源独立保存在 `sources/OMS-Standard-Model-Until26-20261105/family1-r1`，该版证据位于 `evidence/standard-model-20261105/completion/family1-completion`。25 框体使用保留的 `1` 族 Graph、失败与 BGA 外框，26 与八款复刻使用 `0` 族。这是本作品的明确作者配方；26 原主题选择器没有25入口，不能称已验证25原软件会这样组合。

- **失败演出**：两族各自导出完整180帧，25选择实际 ENGINE BLOW-OUT 源电影，沿真实 `gameplay.fail` 和已有三秒独立视觉退场；没有把失败噪声改作常驻装饰。
- **Graph**：采用1族实际面板、分数数字和原 PB 标签；两族完全相同的软件小字体共用。MYBEST、TARGET、AAA、AA、A 与背景 UPDATE 使用完整150帧源电影和实际源图，保留首500ms透明阶段、尾段及 UPDATE 在通知后方的层序。读取真实分数穿越：PB/目标严格超过正门槛，等级达到门槛；同次跃过多档只显示最高档。没有PB时中柱沿现有配方跟随当前分，PB标签、差分及通知隐藏，不假造历史成绩。Graph通知可单独关闭，不延长 Results 等待。金属 `achieve_pass` 仍缺已确认的启用分支，不凭资源名字加入。
- **旧式 BGA 外框**：十框体的60份中心电影中，40份SP/宽布局各420帧的原钩子变换恒定，20份DP没有该钩子；25宽2P的负X镜像按来源保留。原26 Camera OFF时按曲目年代与特例决定旧式外框，OMS没有对应元数据，因此新增默认关闭的 `Classic BGA Frame` 手选项。开启后使用完整原图与四角投影，在原透明开口内合成并按原图中央完全透明孔调整视频窗口；DP保持原双窗口，不伪造外框或摄像头。这是明确的OMS画面适配，不冒称复刻Camera/歌曲年代资格。
- **入场关闭时的框体**：70份中心/侧边电影覆盖50个作者上下文，逐项证明静态画面与原运动电影中的指定帧在几何、UV、全部祖先状态、遮罩、颜色和层序上相同后，共用同一程序。入场时钟仍取真实呈现时间，静态分支只采样该原帧。未提高32程序、12字体、64数值或16MiB配置等既有预算。

v02 共用演奏图的187项真实差异已按实际消费者分类，不能都算成187个待补功能。READY/Start九份电影及44项依赖在该26 HDD两族的像素、几何和时序一致；Normal预览与首排提示明确以26来源适配，不向本轮23/24分支移植。原Stage的11种状态映射到9种标签，EQ表有26项音频DSP引用；另一个不同的`playm_ef_on`不在该表，不能冒称同一调用已覆盖。摄像头、服务、账户和菜单资源没有相应OMS状态，不能拿现有Mod状态假接；相关未采用来源保留记录。尚未取得的更早软件与这些已知但不适用/未识别项分别维护。

## 当前完成范围

以下记录 26 来源的普通演奏能力，主要在 v01 阶段实现并由 v02 保留；23/24的来源差异见[24来源章节](#2026-11-07-24-来源接入)，22与21分别见[22来源](#2026-11-08-22-来源接入)、[21来源](#2026-11-08-21-原版来源接入)，不能把此表逐项当作旧版原程序能力已验。来源审计和各版同包验证分别记录，不把旧版的长条、读谱或压力谱矩阵冒称全部在后续版本重跑。

| 26 普通演奏部件 | 当前实现与来源 | 明确的 OMS 适配 |
| --- | --- | --- |
| Start 调速窗口、当前绿数与范围 | `standard_reading.py` 使用 `0/gameparts` 的 Normal/Floating 原窗、原滑块锚点，以及 26 的 DF 平成 Gothic W7 字体；绿数范围取实际最大端到最小端 | 原 Normal 只有十行；OMS 20 档分两页显示真实档位，Classic 明确另标。保持 OMS 速度公式，不冒充原 26 数学；窗口使用原稳态画面 |
| Sudden / Hidden / Lift 边缘读数 | `standard_cover_readout.py` 沿原固定软件锚点显示白字、当前绿数和范围，保留原字号、补零与居中；实际 Start、各自 active 和已应用 Lift 控制显隐、位置 | 原白字是原像素换算的 0～999；这里显示 OMS 实际 0～1000，满值可四位。原 482px 裁切保留，Lift 反向滚动另作实际几何映射；不受 Start 面板偏好开关影响 |
| Normal 速度预览与首排提示 | 唯一原生预览投影到原小窗；原 BPM 条的 38×27 图、30px 支点和强度变化读取同一预览的实际 phase。首排原图沿 active Sudden 顶边，完整图在 482px 处裁切 | 预览采用 OMS 两音符与同一暂停/激活时钟，未复刻原十六音符、每四音符线和十六帧开合。首排采用实际全局第一排与原生 200ms 退场，未冒充原课程难度资格和脉冲时钟 |
| GET READY、普通失败演出 | 三份原 90 帧 READY 由准备时钟驱动；`standard_failure.py` 导出两族 `miss` 的各180帧，按主题配方绑定真实 `gameplay.fail` | 失败后使用独立 3000ms 视觉退场，曲时和计分停止，再交回原生失败界面；保留完整素材不代表原程序全部 180 帧都可见 |
| 实时 JUDGE、FAST/SLOW、判定位置 | `standard_feedback.py` 使用各框体真实 JUDGE 钩子与原字体；原 A/B/C/OFF 位置、normal/up100/up200/up300/off 与实际 Lift 共用。BMS PR 汇总真实 miss 与空 POOR | mania 六档统计单独映射；不以缺一项统计为由冒充原 PR，也不移动 CN 固定判定线 |
| Graph 目标与差分 | `standard_graph.py` / `standard_graph_targets.py` 使用原 Graph 艺术与原目标调用证据，增加 AAA/AA/A/CUSTOM/NEXT/NEXT+ 和差分，读取实际得分、理论满分、已有 PB | BMS 目标计算和原图组合属于 OMS 计分映射；没有实际对手或 ghost 数据时不补造数据。v00 的固定 MAXIMUM 红柱只属下文历史 |
| Gauge A/B/C、增加提示、轨道亮度 | 原调用方证实 A 全显、B 保留百分比与暗底、C 暗底及有资格的原横线；原 `gauge_up` 取每款框体的三个源电影。轨底按原层序拆分，六级 RGB 亮度只作用 `lane_1p/2p` | 增加提示读取实际 Gauge 正增；达到实际 Clear 条件则循环，初始已 Clear 而无增长历史时取真实挂载起点。B/C 不禁用该光效；没有捏造初始增长，也不改变血量规则 |
| EXP 七档、HCN 显示、长条持续效果、ASCR 显示 | `standard_components.py` 按 26 自身的七档范围与 HCN 外观选项组织；CN/HCN 光效改由真实长条对象在判定线驱动。ASCR OFF 只隐藏实际辅助 Scratch 对象的普通音符及长条头/体/尾 | 不更改自动辅助资格、输入或计分；HCN 采用 CN 外观不改变 HCN 状态。全部 18 款 FC 的共用原宿主层序已确认；v01 修正初版 Graph 遮挡，当时以 DP、压力谱和重资源组合实绘确认 FC17 与 FC13 |

v02 的部件和研究出口来自 26：`standard_presentation_options.py` 导出有原层序的轨底片段，`standard_gauge_effect.py` 导出三十份原 Gauge 电影，`standard_failure.py` 导出普通失败片段。当前工具已扩展为显式区分新组成库的来源，23/24 分支不能继承仅由 26 程序确认的调用地址或软件结论。公开脚本不含原美术或私有摘要。字体使用原 TTC 字形，在 Windows 内存 GDI 中生成固定字格；这不等于原游戏 GPU 字库采样逐像素相同。

判定位置按原完整 PNG 的顶边 `342-offset-lift`，不能当作中心。原数字使用 37px advance，55px 原图的尾部光晕相互重叠；不裁图来凑间距。BAD/POOR 按原资格仅显示标签；其它档位保留完整实际 COMBO，超过轨道时才按完整字形外伸等比收拢，并整体居中；原程序五槽上限及宿主 1～3px 取整偏移不冒称完全等价。实时 JUDGE 的 `FA:%4d/SL:%4d` 原单行固定字格本来伸出底板，按原坐标保留；这与误把整块 JUDGE 挂入底部信息槽造成的裁切不同。

26 官方显示区域组合为 SUDDEN+、HIDDEN+、SUD+&HID+、LIFT、LIFT&SUD+，没有 Hidden+Lift。取景分别验证 LIFT&SUD+ 与 SUD+&HID+；OMS 额外允许的 Hidden+Lift 同开会让相近底边的读数相叠，不移动读数去冒充实际边界，也不将该组合记为原26能力。组合来源取[26 官方选项说明](https://p.eagate.573.jp/game/2dx/26/howto/play/option.html)。

来源审计将条目分为已有、26 确有而 v00 未接、仅有资源或外部数据边界、26 不适用；每项分别记录当前实现路径与适配。普通失败、Gauge、ASCR、读谱预览及挡板读数的实际调用方已经核明，不能再笼统记为“资源存在，待查”。原 HD Start 参照与相关只读调用分析属于 v01 阶段证据；attract 的 HCN/Gauge 教学画面不签实际长条交互。v02 的实际 Player 证据独立取得，身份见下文。

资源清单不是整款原游戏重做清单。Qpro 账户装扮、e-amusement 对手/ghost 和摄像头在 26 确实存在，但没有对应的 OMS 实际数据；当前作品不伪造角色、对手或视频流。`5key_auto` 是 HDD 中保留的图，十框体钩子、软件字面引用与[26 Assist 清单](https://p.eagate.573.jp/game/2dx/26/howto/play/option.html)未提供可用的 26 普通演奏调用证据，不能把真实 BMS 5K 称作该辅助模式。Beginner 教学属于[STEP UP 模式流程](https://p.eagate.573.jp/game/2dx/26/howto/mode/game_mode.html)。独立 LIFT CUSTOM、光柱长度、音符厚度由[31 官方新功能页](https://p.eagate.573.jp/game/2dx/31/howto/new/05.html)明确列为新增，不能用后代功能倒推 26 缺项；v00 的独立 LIFT 艺术选择因此是 OMS 作者扩展。

当前私有证据集中在 `completion/source-coverage-audit.json` 和对应的 `native-*.json`，其分类以 v00/r12 为历史基线，后续实现另记。来源审计与最终包验收分别保留：前者确认实际调用与适配，后者确认同一成品的预算、画面、状态和交付，未将源分析冒充游戏截图。

## 本轮验证与交付

本节保留2026-11-07的24来源版本历史；当前OMS成品取[20来源交付](#20-来源-oms-交付)，不沿用本节数字签收新包。

最终 `candidate-r8.osk` 已原样交付为 `.v26110700`，约 101MiB；4343 个归档成员与冻结作者源逐字节一致，2329 张 PNG、CRC、独立 Standard 身份与无页面扩展检查通过。配置保持在既有 16MiB 内，选中资源与其它运行预算未提高。作者 CLI 正式检查并打包通过 3770 个代表组合，不展开全部排列；现为 13 模块、31 项设置、11 类 612 款美术和 278 张独立小预览。

同一包、同一生产运行时完成 22 个场景、23 次实际游玩：新增 23/24 各自的 P1/P2、宽 SP 与 DP，三个早期来源读谱场景、两个真实失败场景、SINOBUZ PB 两局、mania8/16，以及 25/26/ARC SCORE 回归。共 21 次自然 Results 和两次原生失败界面；202 张实际 framebuffer PNG 完整性通过，33 张逐图审看。PB 由第一局正常保存 208，再由第二局查询并实际达到 224，没有注入历史成绩、分数或事件。

四个读谱场景含新增三种模式及 26 Normal 回归，使用普通 SoloPlayer 的真实 OMS 输入 API，完整计分与自然 Results 均通过，输入计划与投递误差保持既有 50ms 界线。23/24 验证原生轨道内预览，26 另验专用预览与首排提示仍在；未因旧美术缺项放宽其它来源断言。其余场景使用实际 ReplayPlayer 或失败 Player，不签真人、实体设备或原版全等价。

186 项 Standard 制作工具测试通过；Desktop、作者 CLI 与取景宿主 Release 构建通过。本轮只修改素材制作和取景工具，没有改生产客户端的玩法、皮肤预算或计分。压缩只处理类型化身份与引用、完全相同的配置文件别名，逆向核对保留全部其它场景字段、原图与 INI 字节、录制几何和时序；没有为通过检查降低来源质量。

失败与重试分开保留：早期 r6 读谱注册空引用已修；其后一次 Floating 投递超时发生在正式打包同时运行期间，未放宽阈值或计为通过。r8 首次工具中断未纳入验收；最终矩阵一次 mania8 用了低于合法范围的亮度 0.4，改为合法最小值 0.5 后同包、同运行时通过。正式通过项只取 `player/r8-final-r2` 的 16 项成功场景及 `player/r8-final-r3` 的六项；r6、失败场景和中断日志均未混入成功计数。

交付目录为 `deliverables/skins/Standard Model Skin Omni Until 26.v26110700`，含同一 OSK、13 张已审看原生图、README、VALIDATION 与 SHA256 共 17 文件；旧版不覆盖。精确身份、运行时、输入误差及逐图清单保存在本轮证据父目录的 `final-native-acceptance.json` 与 `delivery-r8-receipt.json`。当时的 `Start-SINOBUZ.cmd` 已配置独立本地游客运行环境并核对启动/退出日志，原配置和 NVRAM 保持；该启动入口现已随本体退役，Time Freeze 验证记录与原 DLL 备份仍保留。

本轮十个已替代的作者输出目录已逐文件核对后退役，约0.8GiB重复展开文件移除；独有内容压缩保存，其余按摘要引用当前作者源，完整恢复清单与执行回执位于证据父目录的`retired-intermediates`。原图/组成库、作者源、最终包、全部截图/失败日志与原程序备份保留；随后本体与用户下载包按[来源现状](#本地来源现状)退役，旧清理草案只作历史，不重复执行。

## v02 验证与交付：历史

以下只描述 `.v26110502` / `family1-completion/candidate-r3` 的当时验收；“本轮”“本版”均指该历史版本，不包含 2026-11-07 新增的 24 来源。

正式 `.v26110502` 使用 `family1-completion/candidate-r3.osk` 原样交付，98,648,436 字节，4186 个成员与冻结作者源逐字节一致；1920 张 PNG、归档 CRC 和独立 Standard 身份检查通过。配置文本合计16,451,981字节，低于既有16MiB；未提高程序、字体、数值或其它预算。作者 CLI 通过3651个不同代表组合，不展开全部排列。原11类609款美术与275张小预览保留，加Graph目标、BGA外框共13模块，连同普通选项共31项公开设置。

最终包与冻结 `runtime-r3` 完成31场景、34局原生 Player：30次自然进入普通 Results，另有四个真实失败场景，三次自然进入 FailOverlay、一次实际 Esc 提前结束演出。矩阵包含25/26的P1/P2/DP、Graph和BGA开关、两项静态框体、八款ARC SCORE、三种mania布局、六种Graph目标，以及Judgement/JUDGE关闭的失败场景。234张原生PNG全部检查完整性，38张逐图审看；不是逐234张视觉签收。

三个PB场景均先用普通Player演奏并保存较低成绩，再正常重开第二局，由生产查询加载该成绩并自然超过：P1/P2为208→224，DP为416→448。第一局只省略实际短音符输入，未写入假PB、分数、事件或判定。Graph另按24个场景的3248条真实ScoreChanged边沿核对22863条源帧观测，MYBEST/TARGET与A/AA/AAA通知、共享UPDATE及禁用分支通过；两项静态框体跨四个时点保持各自指定源帧。一次看图预览误显黑色BGA已由原PNG像素与原分辨率复看排除，未据此修改包。

公共 `score.crossing` 的41项专项及738项皮肤回归通过，前者包含于后者；Python制作工具147项通过，最后软件字体共用修订另有15项通过。末段BMS皮肤相关回归1226通过/15跳过、mania皮肤相关97通过/1跳过：前者跳过需要真实数据根备份的专项，后者跳过需要Desktop取景的一个参数分支，均不计为通过。作者CLI、Desktop Release及最终取景宿主构建成功，取景宿主0警告/错误；五条既有ImageSharp依赖告警保留。v01的全量BMS/mania、读谱/长条/ASCR/压力谱结果保持下方历史身份，未冒称本轮全部重跑。

前两次作者候选分别因程序及字体预算被正式工具拒绝，修正后才形成r3；首次PB预检的输入省略不足，未超过已保存PB，属失败证据，调整合成输入后以同一最终包取得上述新矩阵。失败候选、日志和 `player-smoke-r1` 保留且不计入通过；验收没有通过放宽预算、注入PB或沿用旧包图像来绕过失败。

已验OSK与九张本版已审看原生实景、README、VALIDATION、SHA256共13文件，保存在本机 `deliverables/skins/Standard Model Skin Omni Until 26.v26110502`；旧v00/v01不覆盖。独立来源和作者目录位于 `sources/OMS-Standard-Model-Until26-20261105/family1-r1`。本轮完整回执为 `completion/family1-completion/{final-native-acceptance,graph-native-audit-final,visual-review-final,delivery-r3-receipt}.json`；制作/验证脚本、日志与TRX另保存在同目录 `validation-tools/`、`gates/`，不能只依赖仓内临时产物。

使用前须从包含本轮 `score.crossing` 公共能力的当前OMS源码重建、重启，再导入新包；仅导入OSK不会升级客户端。本轮没有再次启动原版游戏，没有computer use、完整HDD副本、真实账户/卡片数据或Lightning素材；未制作额外Windows发行包。实体设备、前台性能、正常工作区长期体验和完整原机等价未代签。已确认的本轮接入与交付完成，未识别容器、未确认触发和缺少OMS状态的资源仍按上文分别保留，不宣称整份HDD穷尽。

## v01 验证与交付：历史

以下只描述 `.v26110501` / r27 的当时验收，不作为 v02 的同包证据；“本轮”“本版”均指该历史版本。

正式 `.v26110501` 使用 r27 同一 OSK，4194 个成员与冻结作者源逐字节一致，2162 张 PNG、归档 CRC 与独立 Standard 身份检查通过。原素材和动画的几何、时序、数值保留；配置文本压缩后为 15,985,442 字节，低于既有 16MiB 限制，未放宽预算。作者 CLI 检查通过 3521 个不同代表组合，覆盖各选项及条件分支，不是全部排列。11 类 609 款美术、275 张预览不变，连同 Graph 目标共 12 模块、29 项公开设置。

同包实际完成 51 局：29 组框体、键数、侧别和宽布局，另有四位 COMBO、四组 CN/HCN/mania 长条状态、两组 ASCR、三种读谱、三种失败、六种 Graph 目标和三种重资源组合。48 局自然进入普通 Results；三个失败场景由真实漏判触发，曲时和计分停止，独立动画结束后进入普通 FailOverlay，其中一局经真实 Esc 提前结束尾声。长条专项故意包含漏判，不冒称 Full Combo；压力谱实际得到 1,000,000 分、1040 COMBO。

326 张原生实绘 PNG 检查完整性，其中 108 张逐图审看。Normal 预览另核对两条原生音符实际纹理和窗口内位置，读谱调整沿普通 SoloPlayer 输入；失败片已在判定前景完整覆盖最后的 POOR。Judgement OFF 改为独立祖先门，实际命中不再把它重新显示。修前图片、失败回执和 r25/r26 预检保持历史身份，不作为本版通过证据。r27 首次矩阵的一局在 Player 就绪前超时，保留失败日志后以完全相同的包及运行时重跑通过，没有将该失败计为成功。

18 款 FC 共用原调用方：FC 的绘制优先级 156 后于 Graph 的 112/129，无额外轨宽裁切或专属缩放。本版已修正初版的 Graph 遮挡，FC17 字形和 FC13 圆环保留原越轨几何，并在 Graph 前方绘制；没有缩图或裁图来隐藏外伸。FA/SL 原固定行伸出底板仍属来源几何边界。下方 v00 的遮挡记录仅描述旧包，不是本版限制。

ASCR 两局专项使用没有读谱版本元数据的 legacy replay 输入，按已有合同不提供实际 Hi-Speed，因此图内隐藏倍率；只用它们签收实际辅助 Scratch 的显隐与输入/计分不变。当前版 Normal 的真实倍率另由 Graph 场景和普通 SoloPlayer 调速场景确认，不能把旧回放的字段不可用描述成 ASCR 或本皮肤不支持倍率。

本轮 BMS 全量回归 3338 通过/19 跳过，mania 相关 262 通过/2 跳过，core 皮肤与时钟 1707 通过/3 跳过；末段 Esc 与 Preview 修正另有 30 项失败、5 项全画布前景及 168 项读谱/预览/准备阶段回归，并完成当前源码 Release 重建，身份与范围留在私有 `production-test-gates.json`。106 项 Python 制作工具测试通过；五条既有 ImageSharp 索引告警保留，不将宽测发生于末段修正之前写成全部重新跑过。最终原生 Player 使用包含末段修正的冻结运行时。

本轮原版依据包括 HD Start 参照、普通失败/调速/Gauge 等实际调用方、CN/HCN 状态与 FC 宿主层序分析。原版游戏与本机游客服务已停止，17 个受保护文件恢复一致；未使用 computer use、真实卡片或完整 HDD 副本。attract 教学不代签实际交互；合成输入、回放和源码分析也不代签实体手感、正常工作区长期体验或整款原机完全等价。

已验 OSK 原样复制为 `.v26110501.osk`，连同 11 张本版已审看实景、README、VALIDATION 与 SHA256 共 15 个文件，收存于本机 `deliverables/skins/Standard Model Skin Omni Until 26.v26110501`。详细回执为私有 `completion/player/final-r27-acceptance.json`、四份最终视觉报告及 `completion/delivery-r27-receipt.json`。本版需要包含新增公共能力的当前 OMS 源码构建；旧窗口先重新构建、重启，再导入。`.v26110500` 保留不覆盖。本节只签收该成品的已实现范围，未采用的 HDD 美术和未识别来源以上节查漏为准；更早缺失 HDD 仍属下一阶段。Lightning、静线及原产品/设备/发行门不因此提升。

## v00 已交付范围：历史

本节只描述 `.v26110500` / r12，当前成品取[20来源双宿主闭环](#20-来源双宿主闭环)。历史数量、图像和限制保持原身份，不因新增实现而改写成新版本的验收结果。

Game Frame 10 款与配套部件共 11 类、609 款选择，275 张小预览。配套范围为 notes 12、charge-notes 1、judgement 14、explosion 20、key-beam 11、lane-cover 167、lift-art 167、turntable 21、graph-area 168、full-combo 18。LIFT 仅对已有原生能力的 BMS 开放；不为 mania 伪造 Lift。

单侧提供 1P / 2P，双侧使用 DP；作者布局覆盖 BMS 5/7/14K 与 mania 5/6/7/8/14/16K。5K 等少轨配置保留原生留空位，不能把每一款都称为原机键数。选曲与 Results 保留 OMS 原界面。

框体保留同一 1280×720 来源画布，入场与持续段按各自原指令拆分；26 的两类入场分别在 120 / 180 帧进入循环，不能套一个统一时长。普通键的原键帽由框体提供，按下光使用同 HDD 的真实素材及各代原投影，保留 21 的微小角度与 25 右侧镜像。它们读取真实输入，准备期间隐藏。组件序号 00 是作者起始选择，未冒充各代原 CUSTOM 默认值。

单人 Graph 开启时使用原 `center_frame_sp`，关闭时分别使用 `center_frame_wide_1p/2p`，宽布局的 SCORE/MAXCOMBO 也取各自真实锚点。Graph 1P 中心右移 36px 与[官方 SP 图](https://p.eagate.573.jp/game/2dx/26/howto/epass/score_graph.html)对齐；2P 左移 36px 是明确的镜像适配。DP 按原 `qpro_bg` 锚点拆出左侧上下开口；下窗同步显示同一 BGA，不伪造 Qpro。公共 BGA 布局保留底部 8% HUD，所以下窗底部裁至 662px；原完整开口和裁切后窗口分别记入私有收据。Graph 关闭时保留 DP 双左窗口属于 OMS 映射。

分数、最高 COMBO、BPM、Hi-Speed、Gauge、进度和 Graph 读取 OMS 实际状态。Graph 面板、数字和柱图使用 `0/graph` 原 23 张 PNG；蓝柱是当前分数，绿柱是已存在的个人最佳，红柱明确标为 MAXIMUM，不虚构对手或 Pacemaker。缺少数据时隐藏对应柱和数字，个人最佳为空则显示 NO DATA；AAA/AA/A 只绑定 BMS 的实际门槛。七位 OMS 分数在原六位 160px 区域内缩小字号；100% 按原独立百位位置合成，避免越过原框边界。Gauge 的 Clear 门槛、Clear 状态和 HAZARD 标识属于明确的 OMS 适配，不能改变玩法规则。

以下内容仍属于作者适配或未签收范围：BGA 开口内的 fit/下沿裁切、DP Graph 右侧复用、Graph 三柱位置及 MAXIMUM 对照、判定行在原生槽中的定位与超宽等比缩放、PG 三色 100ms 换相、OMS 音符命中偏移、非原机键数、七位分数、原 effect 区域内的 OMS Mod 控件和部分文字。原图与几何保真不等于原机完整时序、内部数学、实体手感或正常工作区长期体验验收。

判定标签与 COMBO 按各套原字形宽度排成居中一行，仅当超过 292px 原舞台宽时整体等比缩小，不裁字、不省略数字、不改 PNG。1～7 位按实际位数取比例；受公开轨迹时间范围限制，8～10 位采用可容纳十位整数的保守比例。无 COMBO 时使用独立的居中标签，避免隐藏数字仍占横排宽度。

已提取原 CN/HCN 重复光效研究材料；当前客户端缺少固定在判定线、按长条对象状态计时的专属挂载位置，因此暂未把这些循环假接到普通按键或判定事件。现有 CN/HCN 使用真实源头/体/尾及状态材质。原 `turn_shutter_light` 经指令确认是入场闪光，已保留在原框体动画中，不能因其名字将它改成 Scratch 按下光。

Turntable 中心图沿原投影中心，读取真实 `input.motion-revolutions-1/2`，无运动数据时保持静止；单人 2P 仍取逻辑组 0，DP 右侧才取组 1。全部 40 个原投影都是等比正交变换，原 quad 不变；25 单人 2P 的负行列式对应反向旋转。该映射不使用恒转定时器，不代表原机转速、原程序响应或实体轴已验收。

mania 当前未提供 `scroll.hi-speed` 时数值隐藏，原框体内的 HI-SPEED 标签仍保留；不拿未校准的速度参数冒充原倍率。无 BMS BGA 的玩法显示 OMS 背景，未知难度和等级使用真实文本或留空。

FC17 的 DP 源电影内，COMBO 大字本来宽于轨道，瞬间运动还会继续越界；Graph 开启时会遮住右侧部分字形。当前保留原电影和 Graph 的数据层优先级，未擅自重缩或补一个会裁掉更多字的舞台遮罩。这是可见限制，原游戏宿主的额外变换/裁切尚未确认；其它 FC 选择与默认 FC00 不由这一项推断。

## 验证与原版参照

以下是 v00/r12 的历史验收，不覆盖后来新增的客户端字段、长条挂载、Start/反馈、Gauge 或失败演出。各版结果分别见上方历史交付章节，当前成品状态见[20来源双宿主闭环](#20-来源双宿主闭环)。

离线复核十框体共 100 个源布局与 160 个运动/持续片段；输出无未知指令警告，逐层几何重投影最大误差约 1.14×10⁻¹³。普通键 60907 次源帧矩阵检查未发现该入场片段中键帽位置变化。部件审查逐项核对 2708 个初始文件、1212 次原图复制和 560 个字形像素区域；PG/FC 修订与 Turntable 运动增量另与原部件合并核对。以上均为来源与软件证据，不是游戏实绘验收。

首次实际 Player 暴露出全屏 `decoration` 被 Stage/Group/Lane 继承，BMS 7K 因而重复加载十一份信息层，触发文字预算。作者工具在 Stage 明确抑制继承，只保留 Global 一份；没有放宽客户端预算。验证工具 [StandardSkinCapture](../../tools/StandardSkinCapture/README.md)通过普通导入、模式选择、真实 ReplayPlayer、实际成绩与自然 Results 记录精确包身份和 framebuffer，禁止以静态拼图替代真实演奏。

r11 的29局软件路径通过后，逐图复核发现长 COMBO 的横排行超宽，不能把这些回执当成最终外观验收。真实压力谱用1024个原生mania音符/长条累积到1040 COMBO；10100ms的1024读数在r11越界，r12修后两侧完整居中收拢。正式r12只改14份判定场景，其余文件及全部原图保持；下方最终矩阵重新使用正式同一包，不复用旧包或探针截图。

原版测查直接启动 HDD 本体，使用独立启动配置及空卡游客流程，只备份少量 NVRAM 文件。最初的本机游客服务缺少 `local2` 服务注册，另缺一个无状态到期接口；修复后已进入游客选曲与 1P/2P 实际演奏，宽布局取得 API 图像。游客服务协议沿固定版本的 [IIDX 基类](https://github.com/DragonMinded/bemaniutils/blob/1e66fcd780afb3088ce8e78c88615a143db492ee/bemani/backend/iidx/base.py)与 [Rootage 实现](https://github.com/DragonMinded/bemaniutils/blob/1e66fcd780afb3088ce8e78c88615a143db492ee/bemani/backend/iidx/rootage.py)核对，只在本机运行、不保存卡片/成绩、不转发请求。各次退出以实际 API 监听子进程为准；最后 r7 与游客服务均已停止，恢复后 17 个受保护文件与启动前相同。禁止 computer use；没有创建 HDD 副本、使用真实卡片或上传玩家数据。

正式作者检查通过 2158 个不同代表组合，覆盖各选项及明确条件分支，不代表全部排列。3621 个归档成员与作者闭包逐字节一致，1942 张 PNG、CRC、成员路径和私有收据排除检查通过。48 项 focused 测试及取景宿主 Release 构建通过；客户端运行时代码基线为 `2a1f9a2a`，本次只增加制作/验证工具，未修改玩法引擎。既有五条 ImageSharp 构建告警保留，未重复执行未变的全量产品测试。

最终同包完成 30 局真实 ReplayPlayer：15 个基础玩法/键数/侧别组合、9 个其它框体组合、5 个 Graph 关闭组合，另加一局 mania16 DP 四位数压力谱。全部经过普通导入、原生计分、自然 Full Combo 与普通 Results；压力谱最终为 1,000,000 分、1040 COMBO。180 张实绘 PNG 已检查完整性，其中 44 张逐图审看；不是逐180图视觉签收。BMS 测试谱通过原生 BGA 读取棋盘图片并核对实际纹理/窗口，预览中的棋盘属于测试谱，不是皮肤素材。25 DP 满血时的窄百位“1”另以原图 alpha 与实绘白色笔画复核完整；FC17 的遮挡仍按上文限制保留。

最终包原样复制为 `.v26110500.osk`，与七张原实景、README、VALIDATION 和 SHA256 共11个文件，收存于本机 `deliverables/skins/Standard Model Skin Omni Until 26.v26110500`。详细身份与审图记录保存在私有 evidence 的 `player/final-r12-acceptance.json`、三份视觉报告及 `delivery-r12-receipt.json`。源码制作阶段为 `efd0f70c` / `35fb5b31`，交付需使用已验证基线或后续兼容 OMS；旧窗口先重启再导入。正常工作区长期体验、实体设备、原机完全等价与公开发行未签收；既有 Lightning、静线及原产品门不因此提升。

## 历次专项存储授权

以下为 2026 年 11 月 7～9 日各次许可的具体范围。下次使用前按[本地来源现状](#本地来源现状)核实资料是否仍在。

- 本次beatoraja完整动画因E盘余量不足，新增烘焙和原生皮肤构建允许写入既有`D:\OMS-Development\sources\OMS-Beatoraja-Bakes-20261107\`专用父目录；输出和跨卷复用逐项核路径与摘要。此例外只承接生成的动画、构建包与证明文件，不搬原作者、玩家安装或已有F盘证据，不建junction；后续路径与来源引用取实际清单。版本化ZIP仍放`deliverables/`，安装只向实际播放器添加新版本skin子目录。
- 2026-11-08 用户提供22 PENDUAL并授权装到D盘、继续制作Standard。本轮本体直接一次解包到`D:\OMS-Development\sources\PENDUAL-20261108\`，必要原件备份、独立游客启动配置与运行证据留在该专用父目录；提取、研究、组成库、新作者及必要生成物允许放在`D:\OMS-Development\sources\OMS-Standard-Model-22-20261108\`，不建立完整HDD副本。原24/26作者、已交付Standard及Lightning来源和成品保持原身份，不覆盖或迁移；此存储例外不替代独立验收，也不把归档保留的来源自动列为可生成主题。来源资格与实际运行边界取[Standard记录](#2026-11-08-22-来源接入)，版本化成品仍按下方`deliverables/`约定保存。
- 同日用户继续提供21 SPADA并授权装到D盘、利用本代来源。本体单次部署使用`D:\OMS-Development\sources\SPADA-20261108\`，必要小文件备份及游客参照仍留在该父目录；提取、独立来源身份、新作者、烘焙及宿主候选使用`D:\OMS-Development\sources\OMS-Standard-Model-21-20261108\`。原22/24/26库和成品不覆盖，21原版、22 CUSTOM及26 ARC SCORE同名主题分别判定；附带Omnimix独立盘点，不默认叠加为原版依据，不创建完整HDD副本。
- 2026-11-09用户提供20 tricoro并授权装到D盘、继续利用本代来源。本体单次部署使用`D:\OMS-Development\sources\TRICORO-20261109\`，小文件备份、独立游客配置与原版测查留在该父目录；提取、研究、作者、烘焙与宿主候选使用`D:\OMS-Development\sources\OMS-Standard-Model-20-20261109\`。20主包、附带Omnimix与22 CUSTOM TRICORO分别核来源和软件资格，不覆盖21/22/24/26库、旧成品或玩家安装，不创建完整HDD副本。

## 存储与收尾边界

以下保留 v00～v02 的收尾事实，不代表本轮 24 来源接入已执行相同清理。

旧字体缓存 11.10 GiB 的清理与五个过期小型探针目录删除均被自动批准审查拒绝，未换方法删除；已有证据及恢复备份保留。手动维护脚本只列出经核对的旧字体缓存，存于本机 deliverables/maintenance；未执行即不能声称已释放空间。临时游客规划文件的一次写入也被拒绝，未重试；这不构成游戏来源或成品证据。

初版收尾仅清除一个已确认可再生成的新 Python 字节码缓存。本轮将已停止的合成测试存储归整到 E 盘 evidence，作者源、包、失败候选、截图与恢复备份保留。删除测试输出中非 Windows runtime 的操作也被自动批准审查拒绝，未绕过；这些清理未完成，不将观察到的空闲空间变化归功于本轮删除。
