# P1-A 当前计划：Skin V1、产品面与 release gate

> 最后核对：2026-11-16（依赖补验回链具名原记录；Standard20维护门保持）
> 全局顺序见[主线计划](../../mainline/DEVELOPMENT_PLAN.md)，当前事实见[STATUS](DEVELOPMENT_STATUS.md)，稳定合同见[TECHNICAL_CONSTRAINTS](TECHNICAL_CONSTRAINTS.md)，历史见[CHANGELOG](CHANGELOG.md)。

## 子线目标

交付 Windows 离线优先的 Skin V1。oms iidx style 和 SimpleTou 均同包支持 BMS 和 mania，共用第三方作者的文件、配置与演出接口。

## IIDX 历代皮肤作品

### 多作品与双平台准备

多作品调度、远期分组及beatoraja首版后的维护沿[维护计划](IIDX_SKIN_MAINTENANCE.md)。下方为OMS作品边界，不阻止已获准的beatoraja维护。

### OMS 两套作品的单人结算

2026-12-26 按用户要求将已有框体的结算纳入制作。当前成品与覆盖依据取[作品状态](DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)。从对应作品和键数选择 Game Frame，核对单人首屏、未过线、原成绩详情及编辑器保存后重开。后续优先补各代独立结算美术与原机布局证据，按[来源分类](IIDX_SKIN_MAINTENANCE.md#结算来源与缺口)逐项替换适配。继续使用现有选曲，保留原玩法包各成员与旧版交付。

### Standard Model Skin Omni Until 26

按实际游玩反馈定位配置、谱面与宿主，再修复及补必要同包回归；已有结果取[20来源闭环](../../other/STANDARD_MODEL_SKIN_20261105.md#20-来源双宿主闭环)。更早代须先取得可靠来源并独立分类；20原版、22 CUSTOM与26 ARC SCORE保持身份。设备、长期体验及完整Start等差异沿[维护门](IIDX_SKIN_MAINTENANCE.md#beatoraja首版后的维护与扩展门)，优先CLI/API。

### Lightning Model Skin Omni Until 33（停止自动推进）

本次只恢复用户点名的 OMS 单人结算。Lightning 其余玩法缺口仍按原停止决定处理，不进入 Standard 或 beatoraja 队列。

若恢复 Lightning 其余玩法，只使用公开作者链，由实际组件不足驱动能力补齐；来源与界面边界取[素材作品约束](TECHNICAL_CONSTRAINTS.md#iidx-素材作品约束)，Lightning 的安排独立于两套内置皮肤。

恢复后按[游玩Start复核](../../other/OMNI_GAMEPLAY_CONTROLS_20261025.md)及[设置复核](../../other/OMNI_START_OPTIONS_20261024.md)在正常窗口重编、重启并导入最新交付，复核读谱/挡板、Graph和真实判定时间。交互与原版资格沿原记录；静态素材、有限运动和隔离Player不代签原机、前台性能或设备。保留Reset、epoch单调、真人PG早晚及模式/键数的显式值和恢复语义。

1. v52交付与核验状态只取[STATUS](DEVELOPMENT_STATUS.md)，原失败保留在[收尾记录](CHANGELOG.md#2026-10-29omni候选核验收尾与停止推进)。若恢复，先明确可见产出，没有新改动或失败时不重做已过门。已有[R13内部精度](CHANGELOG.md#2026-10-29原版独立bpm与内部速度核对)/[R15有限运动](CHANGELOG.md#2026-10-29原版demo自然运动标尺)不外推完整原版等价；模式切换/变速运动、整数挡板、DP字体/clip及27真实文字绑定仍缺可靠来源。原版复测直接使用现有本体HDD，必要修改按[素材约束](TECHNICAL_CONSTRAINTS.md#iidx-素材作品约束)只备份涉及文件，不重建完整副本；原timer/start配置与证据保留，[读谱合同](TECHNICAL_CONSTRAINTS.md#既有产品面硬约束未被-skin-v1-取代)保持。
2. 26与更早来源归上方独立Standard作品，不合并为Lightning的Game Frame。来源资格及依赖取其作品记录；27～33及BPL已完成项从STATUS读取，不重复登记。
3. 已核源结构及已接入组件只取STATUS。进一步原版校准须取得可实际操作的CUSTOM入口、同步游戏/渲染时钟与命中原点；新原机demo已证PGREAT内部blue/green/pink完整配对，现有截图接口仍无法确定精确周期与起相，当前100ms分相明确为OMS作者适配。lane345双循环来源已核，原机parent-loop仍待可靠运行证据。继续保留Hazard、中心平移、判定锚点、数字/视频布局、长条脉冲/松手色及完整FC资格的原机缺口；31背景底693px与红线/键灯716/728px的关系、32纵缩亦不能凭单个源占位升为运行事实。各代截图不互相代签；来源不足按“版本 / 组件 / 已查来源 / 缺口”登记。
4. 10 月取消的两页样机继续与成品分开。当前结算沿 1223 可编辑布局实现，后续原机校准需同代证据。选曲拟真、其它玩法功能与整套原运行时不在此次制作范围。

扩展键数、配置和BPL现状只取[STATUS](DEVELOPMENT_STATUS.md)。恢复后的修改须复验键数/两侧、保存/重置与普通包；新能力随实际作者消费者交付，不得在引擎写死作品特例。原设备、整曲和发行门保持，原版美术不并入canonical或公开发行。

现有Lightning时期资源统一交付为 **Lightning Model Skin Omni Until 33**，27～33与八支BPL只作同一包的Game Frame选项。默认目标是33整套表现；共用部件的序号00不能作为当代默认依据，尚未确认的映射按STATUS登记。Until34暂不纳入。15份candidate09目录保留为Frame重建输入；仅已确认的废弃候选清理沿原记录，作者源与证据保留。作品独立私下分享，不随OMS分发。

恢复后再按正常窗口反馈检查选择器、缩略图、长名称及翻页/收起响应；现状取[STATUS](DEVELOPMENT_STATUS.md)。普通包无声明时保留文字，不自动播放作者动画生成预览；旧人工和发行门保持。

SD的BGA与原机布局仍有缺口，恢复后也不放宽HUD通用避让门。27～33的主屏CUSTOM菜单默认、尺寸/长度的原机对应、滤镜、数字/视频开口、歌曲游标起止/插值及缺少末端的DP对齐仍须可靠参照；9框体持续组件及45布局晚期变化、两侧转盘方向的已核范围取[参照记录](../../other/OMNI_OPENINGS_20261021.md#2026-10-24持续组件与原版参照复核)，此前图表/方向取[原记录](../../other/LIGHTING_DETAILS_20261021.md)。转盘在 OMS 的待机、按键、方向轴与松手行为见[当前作品状态](DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)。待机一秒一圈是作者取值。精确原机周期与反转惯性需要同步拍到手和游戏画面的参照，蓝光/前沿及预告/开场包络仍按各自的原版证据校准。副屏/Premium/Concentration不在作品范围；资源存在、可选择、OMS实际绘制与原版逐像素一致分别登记。

## 下载维护与回归

依赖版本与正规许可取[STATUS](DEVELOPMENT_STATUS.md)，完整BMS补验取[10月24日记录](CHANGELOG.md#2026-10-24omni持续背景与原版参照边界)；无新改动或失败不重跑。最终FFmpeg从零重编/发行输出取[P1-L计划](../P1-L/DEVELOPMENT_PLAN.md#当前执行顺序)。后续改解码/归档库须验坏包终止、实际导入及ZIP/回放读写；不跨net10、绕许可或只改版本号。

改动归档库或下载路径时，按真实坏包复验失败/重试/退出、路径与谱文本声明/实际预算、ZIP资源完整性、RAR/7z取消后释放、旧库保全及原目标打开；不扩大manager捕获来掩盖程序错误。稳定边界见下载合同，已交付结果只在[STATUS](DEVELOPMENT_STATUS.md)和历史记录维护。

修改目录或反馈时，复验搜索/Enter显式恢复、目录与歌曲独立提示、切源/关闭旧回应隔离及本地化单一反馈。维护分组导航时，收起仍保留自身组头、子组继续按层级隐藏，复验鼠标/键盘和实际可见性；具名旧失败须按堆栈及当前用户行为归因，不能凭旧记录认定全是夹具或仅按数量比基线。

修改下载完成或本地可玩查询时，保持浏览页可见，验证首次包请求完成即可直接打开当前原难度，不靠关页重开或第二次下载刷新；覆盖后台提交先于界面谱库更新、完成后目标删除/目录不可用及旧通知打开。该路径已在 Ginger Rush 的 BMS 7K 与 PMS 9K 实网整曲验证。其它来源和慢网交互分别取本线状态。

## Sayobot mania 实网成功验收

公共镜像授权及冻结边界见[下载约束](TECHNICAL_CONSTRAINTS.md#sayobot-mania-浏览下载)，已完成的软件与素材窗口结果见[STATUS](DEVELOPMENT_STATUS.md)；[2026-10-01记录](../../other/MANIA_SAYOBOT_DOWNLOAD_20261001.md)保留当时的安全连接失败证据，不代表节点持续故障。

首跑向导到整曲结算、纯 mania 与混合小包已通过实网验证。[实包断流重试](CHANGELOG.md#2026-12-13-关闭下载通知及慢网重试)使用受控限速。待在自然弱网观察关页与重试。

维护时复验离线启动零请求、旧查询隔离、坏包保护旧库、重复下载复用身份与准确选歌。[32 张原谱](CHANGELOG.md#2026-12-13-sayobot-大包与官网原包逐谱比对)在隔离窗口核过。常用窗口、设备、听感与发行另验。

## 第三方 BMS 剩余体验验收

P1-A拥有浏览产品面，P1-H/P1-K提供谱库及导入合同；两源授权与Phase 3冻结窄例外见[第三方下载约束](TECHNICAL_CONSTRAINTS.md#第三方-bms-浏览下载)。

已交付能力只在[STATUS](DEVELOPMENT_STATUS.md)维护；原[接入](../../other/BMS_DOWNLOAD_20261001.md)、[三级筛选](../../other/BMS_DOWNLOAD_FILTERS_20261001.md)及[视觉复用](../../other/BMS_DOWNLOAD_VISUAL_20261001.md)记录保存实施方案与当时证据。

[159 MB Ginger Rush 原包](CHANGELOG.md#2026-12-13-ginger-rush-空文件名与大包入库)已经在隔离窗口走通下载、关页、入库和通知选歌。常用窗口仍要观察搜索与表筛选、滚动、取消及重试、入库后的游玩按钮、整曲和听感。按改动复验输入边界、旧库保全、精确选歌与离线启动。来源资料变化时先保存实际回应，再维护适配。来源由用户选择，下载地址沿用来源提供的链接。

独立在线音乐试听尚无确认服务；整表补下载、续传及跨重启任务恢复须另行授权，不随既有双源接入自动推进。下载软件/小包桌面证据不代签原 Skin V1、设备、长时和最终发行门。

## 客户端品牌正常窗口验收

资源与软件证据取 [品牌专项记录](CHANGELOG.md#2026-10-13客户端品牌标识专项)。用户通过当前 VS Code 工作区非调试启动，核对主菜单大徽章、选歌角落徽章、启动字标与窗口图标/标题；观察频谱、悬停、按下回弹、菜单展开以及选歌/加载/返回后的标识一致性。重新启动/正常退出时核对已移除欢迎与告别男声、短淡出及其它音乐/音效。隔离截图使用空测试库，不替代用户现有曲库、主题、DPI 和实际窗口体验；Windows 图标缓存的更新表现也以正常启动为准。

品牌字形变动需修改同源资源并复验对应画面。V-001～V-005、设备、听感、长时和发行门沿各自证据。

## 当前执行门与冻结输入

按[当前状态](DEVELOPMENT_STATUS.md#当前产品能力与剩余门)核对两款内置原件、工作副本恢复、分玩法默认、按键数保存、缺件补齐和用户包保全。complex 仅作历史参考。编辑器仍限原组件布局。BGA 作者窗口、游戏持有的播放会话和手册沿用 2026-09-30 起的已有实现。

## oms iidx style 验收

2026-11-27 恢复外观打磨，当前素材见[作者源](../../../skin-authoring/sources/oms-simple/README.md)。仅在正式验收或收到具体反馈时推进。

- 用完整歌曲核对黑白/皿轨比例与note边界、14K第二侧键序、小窗口判定/连击、键区/血槽/仪表衔接；维持旧包等宽兼容和横向布局不改变滚动时间。旧版比例测量见[9 月轨道记录](../../other/SKIN_SIMPLE_LANE_PROPORTIONS_20260913.md)。
- 核对曲名和多表归类截断、作者标级独立性、实时判定读数、BPM变速与HiSpeed、不同宽高比/单双舞台。9 月的[信息区记录](../../other/SKIN_SIMPLE_INFORMATION_20260913.md)仅说明当时的数据接入。
- 继续使用已保存[原始参考与实机反馈](../../other/references/simple-1p-20260912/README.md)作对照；以高质量beatmania style为目标，LITONE仅作功能分区和完成度参考，不复制外框/标识/素材。
- 后续实际修改按影响范围复验公共配置、唯一布局、BMS/mania选择与回落及Release；保留无声明旧包、P1/P2、其它键数、窄屏及canonical恢复。皮肤控制BGA布局，内容/时间线职责仍归P1-L。
- 作者窗口在代表设备、DPI和真实谱中的可读性、遮挡与三种适配仍需验收，步骤与内容保真由[P1-L计划](../P1-L/DEVELOPMENT_PLAN.md)统一维护；工具检查、真实例子挂载和合成图像证据不能代签这些门。
- 按集中清单补未观察的玩法、样式、设备与长期体验，不复用旧安装包或局部认可补签。正式执行 [V-005](../../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md#v-005c6-可选脚本与双规则集-momentum-候选) 前须按其中的当前入口说明区分可操作项与仅存后端的旧格子；不可达项保持未执行，不为清单恢复已删除入口或用自动证据代签。

设置/模式选择与原编辑器的稳定行为仅在 [TECHNICAL_CONSTRAINTS](TECHNICAL_CONSTRAINTS.md#g1选择ui与startup协调) 维护。

## 七个持久Campaign预算与剩余退出门

`SV1-0`～`SV1-7`表示能力与依赖层，不暗示协作轮数。自2026-08-09的campaign启动prompt起，已知Skin V1/P1-A范围及各campaign必须取得终态的产品路线、P1-K layout前置，在最多七个持久campaign内收口；第七个campaign退出时只允许保留集中视觉、真实设备、长时间体验等人工签收。该承诺是campaign prompt预算，不是日历或单提交工期：同一对话可有多次交互、上下文压缩、有意义提交与测试，未过退出门不得生成后续campaign prompt。不通过拆分子campaign或重新计数扩张该预算。

### `C6` 可选脚本与隔离及最终整包reload门

**已闭合，作为冻结输入。** 映射`SV1-6`并最终复核`SV1-2`；公开工具链、真实授权UI、完整三源与双host、安全隔离、宽测和独立复审见[C6证据](../../other/SKIN_SYSTEM_C6_VALIDATION_20260909.md)。没有向C7转移VM、权限、cache、profiler或最终整包门欠账，不重新安排选型或实现。

后续修改继续守[scene/event与脚本合同](TECHNICAL_CONSTRAINTS.md#scene事件与脚本约束)、[C2 publication](TECHNICAL_CONSTRAINTS.md#c2-current-revision与publication)及[测试与发布约束](TECHNICAL_CONSTRAINTS.md#测试与发布约束)。脚本仍为可选能力，不能成为普通音符与必要判定信息显示的前提；历史complex候选证据不恢复其成品身份。

### `C7` canonical双包、Authoring Kit与自动release收口

原 C7 只验了 `oms-simple` 和星轨。当前交付 oms iidx style 和 SimpleTou。`SV1-7` 汇总 `SV1-1`～`SV1-7`。

**作品验收**覆盖 oms iidx style、SimpleTou 的两种玩法与公开作者链。核对按玩法选择的首次默认、升级后的已存选择及 oms iidx style 最终保底。SimpleTou 独立适配原作，重点核对各键数的读谱、短键和长条、按键反馈、皿轨及双舞台。作者从随包源文件完成修改、检查、打包、导入和游玩验证。

**已完成工程输入：** canonical接管、作者/安装/更新链及手册练习分别取[C7证据](../../other/SKIN_SYSTEM_C7_VALIDATION_20260909.md)与[作者能力记录](../../other/BGA_SKIN_AUTHORING_20260930.md)，恢复后不重复开发。旧双包、较早安装包与[WORKSHOP](../../../skin-authoring/docs/WORKSHOP.md)只保留各自历史身份，不能签收后续运行时或作者源改动；最终发行复验归[P1-F](../P1-F/DEVELOPMENT_STATUS.md)。

两套作品均通过[集中验收入口](../../../skin-c7-acceptance/README.md)观察 BMS/mania 键数与样式、单双舞台、分辨率、BGA 与必要信息。记录实际画面和证据环境。原脚本授权和组合演出仍使用原固定输入。V-001～V-004 仍 0/4，V-005 未签收。实体设备、听感和长时间游玩分别记录。旧 OmsSkin 物理删除仍待原实机门。

**后续退出门：** 已完成的canonical、journal/recovery、普通作者接口及安装故障保护继续按[技术约束](TECHNICAL_CONSTRAINTS.md)回归，不以移除旧OmsSkin源码为由削弱恢复证据。新失败按身份及业务栈归因，不为历史夹具恢复已退出的产品入口；按实际修改重新验证第三方/缺件包、canonical修复、启动/切换/reload、keymode/BGA/脚本及发行组合。软件、合同与安全门不能代替集中视觉、真实设备和长时体验；这些人工门及最终发行复验未关闭前，不宣称Skin V1/release完成。

### 共同执行规则

1. 只读审计、GO/NO-GO、路线冻结、红测、foundation、DTO、单个consumer、单个提交或文档同步都不能独占一个campaign，也不能推进编号；它们只能是当前campaign的前段或组成部分。
2. 每个campaign最低终态为`产品红测 → runtime/backend → 真实UI caller → 全部声明涉及的production consumer → 失败回退/owner边界 → focused/full/Release → docs/memory → 独立终审 → 有意义提交`。
3. 当前campaign未闭合就留在同一对话继续；若必须由用户改变产品语义，则在同一对话等待，不生成新的handoff prompt来消耗预算。若提前闭合，在用户授权范围内直接进入下一个campaign也允许；七个prompt是上限而非配额，停止边界遵循[协作规则](../../../AGENTS.md#工作流)。
4. 人工签收发现的新缺陷形成新证据后仍须修复，但不能预先虚构其不存在；七个campaign承诺覆盖2026-08-09已知P1-A范围、各campaign内须取得终态的产品路线及明确的P1-K layout前置，不把P1-B/D/E/G其它产品子线偷塞进Skin预算。

## 跨线依赖

| 子线 | 向 P1-A 提供 | P1-A 不得越权 |
| --- | --- | --- |
| P1-B/P1-D | 只读输入状态、真实硬件结果 | 不修改输入 edge/hold/calibration authority |
| P1-C/P1-E | 判定、LN/CN/HCN 与反馈语义 | 不由皮肤解释规则结果 |
| P1-H | 路径/authority/重扫经验 | 不直接复制谱面 scanner 的删除 authority |
| P1-J/P1-K | lane keysound proof、keymode/topology truth | 不由 renderer 二次猜 lane/keymode |
| P1-L | BGA timeline/content truth | 不让皮肤创建第二套 player/clock |
| P1-G | 用户实机与 release checklist 汇总 | 不用自动测试替代视觉/硬件结论 |

## 验证与兼容

目录管理变更同时覆盖真实设置卡片和独立保留组件的后端安全合同。异步选择夹具须等前一请求的目标与当前owner实际提交，再发同值重选，保留same-ID no-op；不得用固定等待或改变选择语义掩盖竞态。删除回落/重入、失败恢复及外来节点保护按实际路径复验，历史红绿只取[收尾记录](CHANGELOG.md#2026-10-20选曲与皮肤遗留软件问题收尾)。

基础改动面验收按[主线矩阵](../../mainline/DEVELOPMENT_PLAN.md#改动验收矩阵)，皮肤专项宽测、真实caller/consumer矩阵及精确失败比较按[测试与发布约束](TECHNICAL_CONSTRAINTS.md#测试与发布约束)。G1另覆盖importer/scanner/containment/selection与备份根重启删改；layout另覆盖topology/BGA、keymode/style/宽高比/DPI/逐轨；scene/script、两款内置与第三方输入按上方C6/C7门验收，原 `oms-simple` 与星轨的验收结果仅供回查，不能只用局部focused替代。

.osk/[Mania]/[Bms]、nullable ISkin 与普通选择链继续保持；缺少的必要部件由内置包补齐，作者明确关闭的可选内容保持关闭。旧程序化实现仅作隔离历史合同与人工对照，不能因检查适配或发行故障重新接入默认外观。旧F/G术语只用于历史检索，当前执行只按本页C6/C7门，SV1编号仅表示能力依赖。
