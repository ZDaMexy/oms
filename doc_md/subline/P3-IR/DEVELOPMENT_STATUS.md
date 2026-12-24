# OMS IR 当前状态

## 原生在线服务

2026-12-24，[Windows 候选](../P1-F/CHANGELOG.md#2026-12-24-windows-1223-候选)按[计分版本](TECHNICAL_CONSTRAINTS.md#分版计分)查榜。OMSIR 和官网已上线，公网核对两版玩家榜、版本冲突和空榜。合成账号的双版本写入和同谱名次仅在隔离站验证，真人交分待验。

2026-12-01 谱面列表分为 osu!mania、BMS (5K)、BMS (7K)、BMS (14K)、PMS (9K)，筛选和阅读位置按模式与来源恢复。四个原生 BMS 系模式共享 Ginger Rush / 616，osu!mania 使用 Sayobot。切换时等待首次挂载仍可关闭或改选。12 月 15 日开发版[精确查谱](CHANGELOG.md#2026-12-15-精确查谱保留下载来源)打开官网时保留手选下载源。[Ginger 原谱名称](CHANGELOG.md#2026-12-15-ginger-原谱名称)已按 421 张谱面与目录核对。五模式决定和软件验收取[客户端记录](../../other/OMS_PLAY_MODES_20261201.md)，2026-10-12 [受控内容宽度证据](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-beatmap-browser-mode-snapshot-20261012.md)保留原范围。正常窗口体验取[接续计划](CLIENT_NATIVE_SERVICES_PLAN.md)。

新闻、帮助、排行、玩家、真实 MD5 详情与账号沿原生页面。12 月 14 日开发版[社区回复定位](CHANGELOG.md#2026-12-14-社区回复定位)使用服务端确认的楼层，保存或原文重试后打开回复所在页。已有链接保留页码、每页条数和回复编号。原作者、提交 ID、切账号和返回恢复约束保持。聊天、好友和在线状态后续。

## 玩家当前能做什么

右上角原账号窗口直接注册 / 登录固定 OMSIR；支持的新局在最终本地保存成功后交分。本人个人页展示 UUID 新局、真实判定 / 灯和分页，原账号菜单可翻页查看本账号待交局的谱名、难度、时间和阻塞原因，也可退出与手动补交。未登录或退出后完整离线游玩，匿名局不因中途登录被认领。无待交的匿名启动与打开登录窗口不请求网络。

从所选原谱或本人记录进入公开榜，匿名可主动读取。BMS 支持全部、单个、多个和空来源，完整范围人数 / 名次 / 独立灯与主动同条件沿服务结果；mania 按真实计分条件查询。旧同名身份独立，未知字段如实显示；网页公开最佳和端内私人全历史分别保留。

在官网选择难度，点「复制难度链接」。导入原包，切到对应模式并在选歌框粘贴谱面网址。开发版按[谱面身份](TECHNICAL_CONSTRAINTS.md#身份结算与保存)在本地定位，不改变导入时的默认选中项。等目标难度选中后再确认开局。找不到时可在提示中清空链接。

## 实现来源与适用范围

| 范围 | 已绑定来源 |
| --- | --- |
| 玩家排行首次打开、切换与返回 | 2026-12-13 源码 e55fd85327ba7f9d92f26d064a27b620d6c76d9b，见[延迟、限流与匿名复核](CHANGELOG.md#2026-12-13-玩家排行初次打开与切换玩法) |
| 公开榜单、计分组与单局归属 | 2026-12-13 源码 6d3210e9201f8baa371c07b53e5d9143a87b60a6，见[匿名查榜与错误链接](CHANGELOG.md#2026-12-13-核对公开榜单与计分条件) |
| 官网单谱链接定位与确认 | 2026-12-15 从[官网复制到隔离曲库](CHANGELOG.md#2026-12-15-从官网复制所选难度到开发版)，12 月 14 日[原包与实际加载项](CHANGELOG.md#2026-12-14-确认官网链接时只启动所选难度) |
| 模式→所属来源 / 来源恢复 / 等待关闭 | 2026-10-12 源码 dd795fadde163fc082be550d9344d81c717357a2，[模式分层快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-beatmap-browser-mode-snapshot-20261012.md)；未改卡片布局 / 下载，旧证据仍取 fff09a2 |
| 社区回复定位 | 2026-12-14 源码 `91cdf89bc016d1a1b83155cfa9c7bfceed7f6a36`，[受控回包与原生页面](CHANGELOG.md#2026-12-14-社区回复定位) |
| 其余原生页面、社区归属与内容缓存 | 2026-10-12 源码 6381e120aea1ff63dfdd34ff0e9fe38ac05f1528，[原生页面纠正快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-client-native-pages-snapshot-20261012.md) |
| 原账号统一等待、持久期限、手动账号复核与 JSON 压缩 | 2026-10-11 源码 f3b8a439f0354c2f9b20e8fc2a0ccd467db3dea0，[网络快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-ir-network-snapshot-20261011.md) |
| 固定 OMSIR、直接登录与官方凭据 / 待交隔离 | 2026-10-10 源码 21daf78ddc97c4b801dc5fe5fd92dda48df95525，[账号快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-ir-account-login-snapshot-20261010.md) |

表中是各行为的来源提交，文档 HEAD 不构成新的实现或软件验证。来源 / 适用性以[事实登记](../../../../oms-server/oms_client_bridge_md/doc_md/mainline/facts.md)为准，共同职责取[原生合同](../../../../oms-server/dev_bridge_md/doc_md/mainline/client-native-services.md)与[客户端 / 网页入口](../../../../oms-server/dev_bridge_md/doc_md/subline/oms-player-site/constraints.md#客户端与网页入口)。旧目录删除、默认外跳与保存连接按[本线历史](CHANGELOG.md)读取，不再作为当前操作。

网站和 Backend 保持已部署待验收，准确运行、固定备份与同库回退只取[现行维护](../../../../websites/oms-web/doc_md/production-maintenance.md#当前来源与运行位置)。2026-10-11 服务配套发布取[原收据](../../../../websites/oms-web/doc_md/client-native-services-20261011.md#生产发布与闭环)；旧静态 D1/e6 仅保全 / 回退，旧软件、容量和恢复不签当前源码或真人。

## 当前门

- IR0：源码事实与采用合同已建立，消费者沿两桥登记；旧 osu! API EndpointConfiguration 为空、OnlineFeaturesEnabled 为 false。
- IR1：真实本地服务 / 网页、幂等、会话隔离、重启和空目录恢复已有原日期证据，适用范围沿[外部 IR 进展](../../../../oms-server/dev_bridge_md/doc_md/subline/oms-ir/dev-progress.md)。
- IR2 / IR3：保存后交分、Windows 凭据、持久待交、账号隔离及查询有软件证据；实际完整 BMS / mania、原账号补交、断网重启和两端同范围仍待用户非调试验收。
- IR4：旧小型 v1 基线沿[2026-10-03 报告](../../../../oms-server/oms-backend/doc_md/other/ir4-host-verification-20261003.md)，当前全量 / 网站运行沿现行维护，旧合成规模不代签全量容量。

用户暂缓原账号与手动游玩。正常窗口、IME、DPI、桌面实际导入和粘贴、P/C、设备与发行仍待验。可独立复核公共页面及匿名查榜。

账号菜单可逐局查看本账号的待交、等待重试和拒收原因，个人页及工具栏使用本人待交数。离线/拒收并存与换号隔离取[12月10日记录](CHANGELOG.md#2026-12-10-本账号逐局待交明细)。

## 多来源扩展状态

D01～D09 修订 3 已采纳，OMS M1 / M4 的实际保存 Mod 投射、来源选择与迟到取消有原来源软件证据。JD 与未开放辅助视觉参数继续明确拒绝并保全原待交 body / UUID / owner；接入通道与合成场景不等于真实宿主可用。完整版本、资格、M0～M8 / A01～A12 与旧失败只取[IR 专项矩阵](../../../../oms-server/dev_bridge_md/doc_md/subline/oms-ir/dev-progress.md#多来源-ir-实施)。

先导 P 仍为 OMS＋全量公开历史＋ED7K，完整 C 还需指定播放器、两 Open 架构与全部玩法逐格真人验收；动作见[执行投影](DEVELOPMENT_PLAN.md#多播放器与-lr2-历史榜实施)。地力 / komasan / Walkure 后置，PP 规则、范围和来源资格尚需正式采用，当前指标不标 PP。

## 最近一次验证

12 月 13 日从隔离客户端匿名访问[公开榜单](CHANGELOG.md#2026-12-13-核对公开榜单与计分条件)，核过历史榜三页、清空与恢复来源、BMS 同条件和 mania 计分组。玩法冲突的直达链接不会再展示别的榜单。 从[公开玩家排行进入个人页和原谱再返回](CHANGELOG.md#2026-12-13-玩家排行初次打开与切换玩法)也已复核。公网两条路径均恢复筛选和个人页位置，非零榜单位置用合成满页验证。

两份原包的隔离验收已覆盖身份冲突、提前确认、清空恢复和目标难度加载。12 月 15 日复核加入了官网实际复制按钮。普通玩家窗口和系统剪贴板待验。

12 月 12 日从个人记录进入谱面榜，核对原生页面、网页与计分条件。离线查榜只提示查询失败。当前账号没有待上传成绩时不能点重试，保存待上传记录失败时继续暂停上传。见[隔离验证](../../mainline/CHANGELOG.md#2026-12-12-客户端操作与开销)。

12 月 10 日在隔离账号中验证了[逐局待交](CHANGELOG.md#2026-12-10-本账号逐局待交明细)、重试、退出和切换账号。Ginger Rush 两张原谱与 Sayobot 一张原谱已在隔离窗口完成[下载、入库与自动结算](../P1-A/DEVELOPMENT_STATUS.md#最近一次验证)。616 当次查询返回 HTTP 502。

五模式见[12 月 1 日记录](../../other/OMS_PLAY_MODES_20261201.md)。10 月 12 日的四张图只覆盖控件和内容宽度，实际窗口缩放仍待验。见[原来源勘误](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-beatmap-browser-mode-snapshot-20261012.md#证据范围勘误)和[原布局来源](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-beatmap-browser-lazer-snapshot-20261012.md#证据范围勘误)。

## 文档治理验证

原包下载、完整榜与原账号验收范围见[两桥复核](../../../../oms-server/dev_bridge_md/doc_md/mainline/changelog.md#2026-12-12-原包下载完整榜与原账号验收入口复核)。旧查询和三语入口的调整见[10 月 12 日记录](../../mainline/CHANGELOG.md#2026-10-12客户端当前入口与记忆一致性复核)。
