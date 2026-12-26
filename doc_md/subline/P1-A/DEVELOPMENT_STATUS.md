# P1-A 当前状态：Skin V1、产品面与 release gate

> 2026-12-26 更新 [Omni 单人结算](CHANGELOG.md#2026-12-26-两套-omni-的单人结算)。其余验收保留原日期。
> [主线状态](../../mainline/DEVELOPMENT_STATUS.md) · [计划](DEVELOPMENT_PLAN.md) · [技术约束](TECHNICAL_CONSTRAINTS.md) · [日志](CHANGELOG.md)

## 一句话状态

本地导入和外链可用，旧在线关闭。BMS“读谱设置”可成组记忆 Sudden、Hidden、Lift 和 Hi-Speed。

首次默认按玩法区分，osu!mania 用 SimpleTou，BMS/PMS 用 oms iidx style。两款均可按键数选用。V-001～V-005、设备、长时体验及正式发行待验。

## IIDX 作品与平台维护状态

[维护计划](IIDX_SKIN_MAINTENANCE.md) · [血条去线](CHANGELOG.md#游玩血条移除-clear-竖线) · [OMS 转盘](CHANGELOG.md#iidx-转盘的游玩与回放) · [beatoraja 回放](../../other/BEATORAJA_IIDX_SKINS_20261107.md#2026-12-11-原生转盘与数字皿输入)。

| 作品 | 宿主 | 推进状态与证据 |
| --- | --- | --- |
| Lightning Model Skin Omni Until 33 | OMS | `v26122600`，27～33 和八支 BPL 随 Game Frame 切换结算。32、33 的普通单曲原图分主包及四组画集。保留游玩血条去线、常转、数字皿键和方向轴。[作品记录](../../other/OMNI_GAMEPLAY_COMPLETION_20261026.md) |
| Standard Model Skin Omni Until 26 | OMS | `v26122600`，19 个主题均有单人结算。保留游玩血条去线与 22 种盘贴的常转、皿键、回放及轴输入。[主题来源](../../other/STANDARD_MODEL_SKIN_20261105.md#20-来源-oms-交付) |
| Lightning Until33 | beatoraja | `v26121100`。Lightning 33 和 BPL TAITO STATION Tradz 已验单人左右与双打 |
| Standard Until26 | beatoraja | `v26121100`，19 个主题。20 tricoro 已验单人左右与双打 |
| IIDX 通用素材版（独立候选） | OMS | `v261211` 固定键座皿圈，盘贴独立转动。已验 5K、7K 右皿和 14K 双盘 |

两套新版须使用含成绩面板的 OMS 当前构建。1223 引入了可编辑布局，12 月 24 日的候选尚不含这次新增的面板。选曲和原成绩详情保留。每套包均以隔离回放完曲，另在同一成绩逐项换框核对 19 + 15 种外观。分支测试和截图不等同每个框体独立打过实曲。

Lightning 普通单曲在 32、33 按成绩取图。主包 42 张，四组画集补齐其余 97 张，合计 139 张不同原图。Standard 各库和 Lightning 27～31、BPL 按[各自可用原件](IIDX_SKIN_MAINTENANCE.md#结算来源与缺口)做 OMS 适配，未确认每代原机结算的完整构图和动画。beatoraja 沿[适配记录](../../other/BEATORAJA_IIDX_SKINS_20261107.md)。

## 当前产品能力与剩余门

谱面列表按[展示合同](TECHNICAL_CONSTRAINTS.md#谱面列表展示与来源能力)先选模式、所属来源。五模式软件证据见[模式记录](../../other/OMS_PLAY_MODES_20261201.md)，正常窗口体验见[P3-IR](../P3-IR/DEVELOPMENT_STATUS.md)。

| 产品面 | 当前可用结果 | 必须保持的边界与未完成项 |
| --- | --- | --- |
| 客户端品牌 | 主菜单、选歌/加载及节拍残影、普通/节日启动、窗口标题与应用图标共用圆润 OMS 字标；启动/退出男声已移除，退出短淡出 | 同源稿见[品牌资源](../../../assets/branding/README.md)；正常窗口、用户主题/曲库与 DPI 待观察，不代签 gameplay 或发行 |
| 公共 BMS 浏览下载 | Ginger BMS 7K、PMS 9K 已从首下原谱走到结算 | 进入才联网，chartbms 直读。缩放待验 |
| Sayobot mania 镜像 | 支持编号、关键词、键数。向导首下 Easy 并结算，混合包已核 MD5 | 进入才联网 |
| 导入、选择与管理 | 支持 .osk 和 `chartskin` 目录。卡片按玩法或键数设置，键数未指定时继承玩法默认。重命名、导出、删除和编辑只作用于当前卡片 | 浏览不切模式/谱面/current；失效键数指定依次取模式默认/oms iidx style，原ID保留。旧external只读；手动刷新发现目录，编辑需兼容当前谱面 |
| 皮肤配置项 | 作者下拉/开关/数值按皮肤、模式和键数保存并逐层继承；预览整行/箭头可浏览、搜索分页，点图才保存。美术预览按包提供，无预览保留文字 | 下次游玩/重开预览冻结同一选项/INI/布局/美术publication，无进行中换包。图卡可见才解码，每页最多12款，换页/收起释放旧卡；普通包原几何保持 |
| 更新与失败保护 | 设置“刷新皮肤”重新发现固定目录并重载当前整包，失败保留此前外观；开局布局未准备完成时提示重试并回原页，回收未挂资源 | 游玩/预览期间不可 reload；无 watcher 或游玩中替换，不将半载规则集当作成功 |
| 内置选择与恢复 | 两款独立恢复。升级保留玩法、键数选择和用户包。旧内置星轨迁回 oms iidx style | 缺件由 oms iidx style 补齐，其原件损坏须修复安装。仅 SimpleTou 损坏不影响其余皮肤 |
| oms iidx style 游玩外观 | Beam 与音符取自 SimpleTou，皿红及两项四档尺寸见[12 月 5 日记录](CHANGELOG.md#2026-12-05-静线-scratch-皿红)。BGA 有框，判定无框、红线贴底，皿盘随输入旋转。双皿边轨[裁切已修复](CHANGELOG.md#2026-12-05-静线读谱区边框) | 实体皿及完整歌曲待验 |
| SimpleTou 游玩外观 | 支持 mania 1～16K、BMS 5K/7K 四站位、9K BMS/PMS 与 14K 双皿。mania 信息贴顶，进度条贴底横贯全屏，[按键光柱](CHANGELOG.md#2026-11-29-simpletou-的-mania-按键光柱开关)默认开启 | [作者源](../../../skin-authoring/sources/oms-simpletou/) |
| 实时演奏信息 | 实时判定与断连统计、EX SCORE/HiSpeed、MIN/当前/MAX BPM；曲名、作者标级与独立的表名/表内等级 | 读取规则真实状态；表归类不替代作者难度，皮肤不改变判定/计分、时间或难度表导入 |
| 皮肤布局与公共页面 | 作者声明stage/lane位置、留空槽和键区，不创建输入；BMS最多16个`BgaViewports`，逐窗fit/fill/stretch或none。单人结算首屏可由作者面板显示本局成绩，原操作由 OMS 管理 | 显式field不被旧BGA自适应挪动；冲突整组零窗并诊断，9K/PMS不套黑白比。BGA归[P1-L](../P1-L/DEVELOPMENT_STATUS.md)；选曲及原成绩详情保留原入口 |
| 作者制作与可选演出 | [完整套件](../../../skin-authoring/README.md)含制作、元素文件/尺寸/动画、INI/scene/script字段与预算、刷新打包；示例区分完整包与练习片段，手册/图片随套件发行 | 示例工具检查/打包和真实挂载已验证；历史实机图与素材示意分开。原编辑器可改既有组件并存独立副本，无完整scene/script可视化编辑器；不据手册代签视觉或旧三包演练 |
| Lightning 与 BPL 第三方作品 | 默认33，27～33与八支BPL共15框体；1271款美术/539图，13模块/32项配置。BMS5/7/14、mania5/6/7/8/14/16与两侧/DP保持；当前行为和交付身份取上方作品记录 | 原机数学/变速谱、实体手感、转盘/Graph/外框时序、FAST/SLOW、PG、lane345、CUSTOM、默认/滤镜及DP末端仍有未验项，HCN不由教学代签。26属独立Standard，Until34不在范围；继续独立私下分享 |
| 安装与发行 | [当前候选与升级记录](../P1-F/DEVELOPMENT_STATUS.md#最近一次验证) | 独立账户非便携、真实设备、长期体验与公开发行待验 |

## 最近一次验证

12 月 26 日[单人结算](CHANGELOG.md#2026-12-26-两套-omni-的单人结算)核对真实完曲、低于通关线、历史成绩与编辑保存。BMS 的灯色和 DJ LEVEL 各取本局独立结果，mania 保留自己的评级与成绩。

12 月 15 日[改名与旧配置升级](CHANGELOG.md#oms-iidx-style)、[内置取景与键盘取色](CHANGELOG.md#2026-12-15-桌面键盘与内置皮肤取景)、[独立导入](CHANGELOG.md#2026-12-15-作者示例与内置包)与[退出清理](CHANGELOG.md#2026-12-15-取景工具与临时存储)通过。

12 月 10 日 [Ginger PMS](../P1-K/CHANGELOG.md#标准-pms-原谱) 与 [Sayobot mania](CHANGELOG.md#2026-12-10-首次向导到-sayobot-原难度结算) 实网结算，[候选](../P1-F/CHANGELOG.md#2026-12-10-windows-候选与六月升级回退)另验大包和混合包。

12 月 13 日两源[限速重试](CHANGELOG.md#2026-12-13-关闭下载通知及慢网重试)通过。[混合包](CHANGELOG.md#2026-12-13-混合谱包的初选难度)优先当前模式。[《浄華》](CHANGELOG.md#2026-12-13-ginger-rush-空文件名与大包入库)关页后下完，6 谱摘要一致。[缺表或等级](CHANGELOG.md#2026-12-13-恢复暂时缺失的难度表和等级)可重试或清除。

12 月 15 日[定位与署名](CHANGELOG.md#2026-12-15-长谱包展开定位与分谱署名)已核。[收起卡片](CHANGELOG.md#2026-12-15-收起卡片后仍能看出所选难度)后仍可核对 mania 难度名和同名同级 BMS 的短 MD5。[包内搜索](CHANGELOG.md#2026-12-15-在长谱包里找难度)清空后回到选中行。[列表](../P3-IR/CHANGELOG.md#2026-12-14-谱面列表与官网筛选)与[精确查谱](../P3-IR/CHANGELOG.md#2026-12-15-精确查谱保留下载来源)转网页保留来源。616 恢复后验真包。

12 月 11 日[各宿主转盘与血条](#iidx-作品与平台维护状态)。[MinIR 取表黑屏与 OMS-IR 启动](../../other/BEATORAJA_IIDX_SKINS_20261107.md#2026-11-26-minir-启动黑屏)。

Lightning 自动推进的停止范围见[10 月 29 日决定](CHANGELOG.md#2026-10-29omni候选核验收尾与停止推进)。

正常窗口、前台性能、长期内存和原机时序待验。

[向导](CHANGELOG.md#2026-12-10-向导找谱与下载失败反馈)可找谱或[注册和扫描旧库](../P1-H/DEVELOPMENT_STATUS.md)。12 月 12 日[复验](../../mainline/CHANGELOG.md#2026-12-12-客户端操作与开销) 7K 切键、表重试及禁用下载。来源失败时 BMS 可换源，mania 可重试。

## 当前风险与未完成项

- 读谱职责分离取[评估](../../other/OMNI_GAMEPLAY_COMPLETION_20261026.md#2026-10-27mod游戏设置与皮肤职责分离评估)。新计算的归一化不代签原机数学/时序；字体来源已核、曲名/作者绑定未定。HCN、素材与设备缺口沿[作品计划](DEVELOPMENT_PLAN.md#iidx-历代皮肤作品)。

- [原生媒体](../P1-L/DEVELOPMENT_STATUS.md)已重编。测试、作者工具与取景宿主应使用当前构建。

- [实网验收](DEVELOPMENT_PLAN.md#sayobot-mania-实网成功验收)待常用窗口、自然弱网与听感。[Sayobot 大包](CHANGELOG.md#2026-12-13-sayobot-大包与官网原包逐谱比对)32 谱均与官网原包一致。入库后可试听，bmson、24K/48K 沿用导入器限制。

- V-005 的外部注册及工作区行级入口已退出设置，当前可操作项见[集中清单 V-005](../../other/SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md#v-005c6-可选脚本与双规则集-momentum-候选)。
- OmsSkin只保留历史证据与人工对照，源码物理移除仍待原实机门；安装故障不得重新启用它。
- G1 持有根目录并记日志，无法保证文件系统事务。外部新增或替换可导致冻结。未知旧记录及证据不足的 intent 不迁移。旧保存根只做了事后保全。
- 拖入或扫描时，.bms/.bml 键型不明可从导入报告确认后重试，选择绑定谱面原始字节。见 [P1-K](../P1-K/DEVELOPMENT_STATUS.md)。
- P1-L 管 BGA 内容、跳转与解码，逐谱待验。实体输入归 P1-B/D。真实 LN、听感和发行归各子线。
