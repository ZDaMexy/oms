# P1-A 当前状态：Skin V1、产品面与 release gate

> 最近核对：IIDX 转盘与双盘输入见[转盘记录](CHANGELOG.md#iidx-转盘的游玩与回放)。首次找谱及下载记录为 2026-12-10。
> 全局见[主线状态](../../mainline/DEVELOPMENT_STATUS.md)，后续门见[PLAN](DEVELOPMENT_PLAN.md)，稳定合同见[TECHNICAL_CONSTRAINTS](TECHNICAL_CONSTRAINTS.md)，历史见[CHANGELOG](CHANGELOG.md)。

## 一句话状态

本地导入、外链与依赖修复已入树，旧在线保持关闭。BMS将Sudden/Hidden/Lift与Hi-Speed统一到“读谱设置”，局内调整按单一开关成组记忆。构建、回归与依赖取[最近一次验证](#最近一次验证)。

osu!mania 首次默认 SimpleTou，BMS/PMS 首次默认静线。两套可按键数选择，静线也负责保底。V-001～V-005、设备、长时体验及正式发行待验。

## IIDX 作品与平台维护状态

[维护计划](IIDX_SKIN_MAINTENANCE.md)。

| 作品 | 宿主 | 推进状态与证据 |
| --- | --- | --- |
| Lightning Model Skin Omni Until 33 | OMS | `v26121100` 接入常转、数字皿键与方向轴，包含 27～33 和八支 BPL。其它组件按[作品记录](../../other/OMNI_GAMEPLAY_COMPLETION_20261026.md)保留原进度 |
| Standard Model Skin Omni Until 26 | OMS | `v26121100`，19 个主题和 22 种盘贴均支持待机、数字皿键、回放及轴输入。主题来源见[作品记录](../../other/STANDARD_MODEL_SKIN_20261105.md#20-来源-oms-交付) |
| Lightning Until33 | beatoraja | `v26112500`。Lightning 33 和 BPL TAITO STATION Tradz 的左右站位与双打均经[原生 Replay 实绘](../../other/BEATORAJA_IIDX_SKINS_20261107.md#2026-12-11-原生转盘与数字皿输入) |
| Standard Until26 | beatoraja | `v26112500`，19 个主题。20 tricoro 的两种单人站位及 14KEYS 双打均经[原生 Replay 实绘](../../other/BEATORAJA_IIDX_SKINS_20261107.md#2026-12-11-原生转盘与数字皿输入) |
| 静线 IIDX 通用素材版 | OMS | `v261211` 将键座、固定皿圈和活动盘贴分开；5K、7K 右皿和 14K 双盘均已进入实际 Player。内置静线沿用按住旋转、松开停留的原设计 |

安装与缺口取[适配记录](../../other/BEATORAJA_IIDX_SKINS_20261107.md)。OMS选曲/Results沿[原界面决定](CHANGELOG.md#2026-10-28omni两页拟真硬门)。

## 当前产品能力与剩余门

谱面列表按[展示合同](TECHNICAL_CONSTRAINTS.md#谱面列表展示与来源能力)先选模式、所属来源。五模式软件证据见[模式记录](../../other/OMS_PLAY_MODES_20261201.md)，正常窗口体验见[P3-IR](../P3-IR/DEVELOPMENT_STATUS.md)。

| 产品面 | 当前可用结果 | 必须保持的边界与未完成项 |
| --- | --- | --- |
| 客户端品牌 | 主菜单、选歌/加载及节拍残影、普通/节日启动、窗口标题与应用图标共用圆润 OMS 字标；启动/退出男声已移除，退出短淡出 | 同源稿见[品牌资源](../../../assets/branding/README.md)；正常窗口、用户主题/曲库与 DPI 待观察，不代签 gameplay 或发行 |
| 公共 BMS 浏览下载 | Ginger BMS 7K、PMS 9K 均已首次下载并从原难度整曲结算 | 首次打开才联网，原包直读 chartbms。慢网、缩放与听感待验 |
| Sayobot mania 镜像 | 可按编号、关键词和键数筛选。向导首下 Easy 后整曲结算，混合包已核 MD5 | 首次进入才联网。慢网与常用窗口待验 |
| 导入、选择与管理 | 普通.osk、固定chartskin目录；单一卡片按BMS/mania→模式默认或键数设置，未指定键数继承默认；可用的重命名、导出、删除与编辑直接显示并指向卡片皮肤 | 浏览不切模式/谱面/current；失效键数指定依次取模式默认/静线，原ID保留。旧external只读；手动刷新发现目录，编辑需兼容当前谱面 |
| 皮肤配置项 | 作者下拉/开关/数值按皮肤、模式和键数保存并逐层继承；预览整行/箭头可浏览、搜索分页，点图才保存。美术预览按包提供，无预览保留文字 | 下次游玩/重开预览冻结同一选项/INI/布局/美术publication，无进行中换包。图卡可见才解码，每页最多12款，换页/收起释放旧卡；普通包原几何保持 |
| 更新与失败保护 | 设置“刷新皮肤”重新发现固定目录并重载当前整包，失败保留此前外观；开局布局未准备完成时提示重试并回原页，回收未挂资源 | 游玩/预览期间不可 reload；无 watcher 或游玩中替换，不将半载规则集当作成功 |
| 内置选择与恢复 | 分别校验两套原件并准备工作副本。旧内置星轨选择迁回静线，用户包保留 | 静线原件故障需修复安装。仅 SimpleTou 原件故障时其余皮肤仍可用 |
| 静线游玩外观 | Beam 与音符取自 SimpleTou，皿红及两项四档尺寸见[12 月 5 日记录](CHANGELOG.md#2026-12-05-静线-scratch-皿红)。BGA 有框，判定无框、红线贴底，皿盘随输入旋转。双皿边轨[裁切已修复](CHANGELOG.md#2026-12-05-静线读谱区边框) | 实体皿及完整歌曲待验 |
| SimpleTou 游玩外观 | 支持 mania 1～16K、BMS 5K/7K 四站位、9K BMS/PMS 与 14K 双皿。mania 信息贴顶，进度条贴底横贯全屏，[按键光柱](CHANGELOG.md#2026-11-29-simpletou-的-mania-按键光柱开关)默认开启 | [作者源](../../../skin-authoring/sources/oms-simpletou/) |
| 实时演奏信息 | 实时判定与断连统计、EX SCORE/HiSpeed、MIN/当前/MAX BPM；曲名、作者标级与独立的表名/表内等级 | 读取规则真实状态；表归类不替代作者难度，皮肤不改变判定/计分、时间或难度表导入 |
| 皮肤布局与公共页面 | 作者声明stage/lane位置、留空槽和键区，不创建输入；BMS最多16个`BgaViewports`，逐窗fit/fill/stretch或none。通用选曲/Results接口共用真实数据及原操作，默认原界面 | 显式field不被旧BGA自适应挪动；冲突整组零窗并诊断，9K/PMS不套黑白比。BGA归[P1-L](../P1-L/DEVELOPMENT_STATUS.md)；Omni当前两页方案取消、保留OMS原界面 |
| 作者制作与可选演出 | [完整套件](../../../skin-authoring/README.md)含制作、元素文件/尺寸/动画、INI/scene/script字段与预算、刷新打包；示例区分完整包与练习片段，手册/图片随套件发行 | 示例工具检查/打包和真实挂载已验证；历史实机图与素材示意分开。原编辑器可改既有组件并存独立副本，无完整scene/script可视化编辑器；不据手册代签视觉或旧三包演练 |
| Lightning 与 BPL 第三方作品 | 默认33，27～33与八支BPL共15框体；1271款美术/539图，13模块/32项配置。BMS5/7/14、mania5/6/7/8/14/16与两侧/DP保持；当前行为和交付身份取上方作品记录 | 原机数学/变速谱、实体手感、转盘/Graph/外框时序、FAST/SLOW、PG、lane345、CUSTOM、默认/滤镜及DP末端仍有未验项，HCN不由教学代签。26属独立Standard，Until34不在范围；继续独立私下分享 |
| 安装与发行 | [12 月 10 日候选](../P1-F/CHANGELOG.md#2026-12-10-windows-候选与六月升级回退)已验解压、四轮启动、六月升级回退及作者工具 | 独立账户非便携、真实设备与长期体验仍待，公开发行待签收 |

装载和脚本见[技术约束](TECHNICAL_CONSTRAINTS.md)。

## 最近一次验证

12 月 7 日复跑内置皮肤的选择、普通皮肤回退与素材挂载，见[回归记录](CHANGELOG.md#2026-12-07-内置皮肤回归断言更新)。正常窗口和实体设备沿原验收门。

12 月 10 日 Ginger 实谱从首次下载至结算见[同谱实证](../P1-K/CHANGELOG.md#标准-pms-原谱)。原生 mania 也已[整曲结算](CHANGELOG.md#2026-12-10-首次向导到-sayobot-原难度结算)。大包与混合包见[12 月 10 日候选](../P1-F/CHANGELOG.md#2026-12-10-windows-候选与六月升级回退)；616 本次查询返回 HTTP 502。

11 月 25 日，两款 beatoraja [无损重包](../../other/BEATORAJA_IIDX_SKINS_20261107.md#2026-11-25-无损重包)通过逐图、ZIP 回读和隔离回放。次日确认 MinIR 取表导致黑屏，恢复与 OMS-IR 接续见[启动现场](../../other/BEATORAJA_IIDX_SKINS_20261107.md#2026-11-26-minir-启动黑屏)。

Lightning的10月29日候选、产品回归和Release保持[原记录](CHANGELOG.md#2026-10-29omni候选核验收尾与停止推进)；[.v26102902交付](CHANGELOG.md#2026-10-29omniv52私下交付)与候选同字节，Standard不刷新其验证日期。

原版参照的精度、有限运动与退出/保全边界沿[10月29日原记录](CHANGELOG.md#2026-10-29原版demo自然运动标尺)；不代签新候选或完整原机行为。

依赖及旧索引告警取[10 月 22 日记录](CHANGELOG.md#2026-10-22客户端依赖安全修复接入)，BMS 补验取[10 月 24 日记录](CHANGELOG.md#2026-10-24omni持续背景与原版参照边界)。正常窗口、前台性能、长期内存和原机时序待验。原生重编取[P1-L](../P1-L/DEVELOPMENT_STATUS.md)。

10 月旧下载记录见[日志](CHANGELOG.md)，谱库见[扫描审查](../../other/LIBRARY_SCAN_REVIEW_20261010.md)。

首次设置可直接选择模式进入下载，已有谱库从相邻入口注册。读取找谱目录失败时，BMS 玩家可以重试或从上方切换来源，只有 Sayobot 的 mania 页面提示重试。原包下载和入库失败由卡片与通知说明处理办法。软件验证取[12月10日向导及下载记录](CHANGELOG.md#2026-12-10-向导找谱与下载失败反馈)。

## 当前风险与未完成项

- 读谱职责分离取[评估](../../other/OMNI_GAMEPLAY_COMPLETION_20261026.md#2026-10-27mod游戏设置与皮肤职责分离评估)。新计算的归一化不代签原机数学/时序；字体来源已核、曲名/作者绑定未定。HCN、素材与设备缺口沿[作品计划](DEVELOPMENT_PLAN.md#iidx-历代皮肤作品)。

- 原生媒体干净重编结果与剩余门取[P1-L](../P1-L/DEVELOPMENT_STATUS.md)，正常窗口/设备和发行门保持。测试、作者工具与取景宿主须匹配当前构建，沿[开发约束](../../../AGENTS.md#开发磁盘约束)；旧日志/TRX只作历史证据。

- [实网验收](DEVELOPMENT_PLAN.md#sayobot-mania-实网成功验收)接续正常窗口、慢网络／代理、大包与整曲听感。试听走入库后的本地选歌，bmson、24K/48K 等不支持的谱面仍由原导入器处理。

- V-005 的外部注册及工作区行级入口已退出设置，当前可操作项见[集中清单 V-005](../../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md#v-005c6-可选脚本与双规则集-momentum-候选)。
- OmsSkin只保留历史证据与人工对照，源码物理移除仍待原实机门；安装故障不得重新启用它。
- G1 held-root/journal不是filesystem transaction，foreign addition/replacement可导致冻结；未知旧记录及无完整恢复证据的intent不猜测迁移。旧保存根事故只有事后保全，不追溯宣称无损。
- 拖入和扫描遇到仅凭轨道无法定键型的 .bms/.bml 时，玩家可在导入报告中选择该文件、确认兼容键型后重试；所选键型跟随该谱的原始字节。适用范围见 [P1-K](../P1-K/DEVELOPMENT_STATUS.md)。
- BGA内容/seek/decoder归P1-L；本轮会话与作者窗口改动不关闭逐谱视觉门。输入与设备归P1-B/D，真实LN/音频和发行验收仍见对应子线。
