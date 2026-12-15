# OMS IR 历史

## 2026-12-15 从官网复制所选难度到开发版

公网 [Crisp Day](https://oms.zdamexy.work/beatmaps?ruleset=bms&md5=bf1c987a7d0f511d5d5ad8deea7844a1&sha256=32e6cbb679d6b6c7ea3db05186a38f3579f5a315117b533a4cb62a7528ead7b3) 切至 Hyper 46，另在 [32 张 mania 谱](https://oms.zdamexy.work/beatmaps?ruleset=mania&sid=2609797&bid=5843600)里选择 Night of Nights 1.14x。在移动宽度的 Edge 截取「复制难度链接」实际写出的内容，导入[上次验证的两份原包](#2026-12-14-确认官网链接时只启动所选难度)，在开发版隔离曲库分别切至 PMS 和 mania 后粘贴。

将 SHA-256 或谱包编号改错，均无结果，确认不启动。清空后恢复 3 张和 32 张。粘贴官网原值，各显示 1 张，进歌后核对实际文件的 MD5、SHA-256 和 mania BID 5843600。测试使用隔离剪贴板，未操作系统剪贴板或默认玩家资料。证据取本机官网 `artifacts/maintenance-20261215/live-links-copied.json`、客户端同名目录下的 `site-copy-handoff.trx` 与 `import-site-copy-handoff-{bms,mania}.ndjson`。

## 2026-12-15 Ginger 原谱名称

开发提交 `7cc954efd98cc830b874ca9bda5043a62d91c4b9`。[下载客户端](../../../osu.Game/Online/Bms/BmsDownloadClient.cs)对 Ginger 谱面只保留文件名，识别正、反斜线。曲名或副标题缺失时用这个名字，作者写的斜线不动。列表搜索和按 MD5 查谱共用这段解析。

用 Windows Release 程序集回放 Ginger 的 `FREEDOM` 搜索与两次 MD5 详情。与目录解析逐包比对，16 包的 421 张原谱在包内顺序、MD5、标题和难度一致。103 张缺少副标题，难度不再带来源目录。未调用真实下载。Debug 和 Release 构建均 0 警告、0 错误。下载回归 239 项通过，2 个目视场景跳过。证据取本机 `artifacts/maintenance-20261215/ginger-public-client.json` 与 `ginger-leaf-final.trx`。

## 2026-12-15 精确查谱保留下载来源

未选表和等级时，在 Ginger Rush、616 两个页签分别搜索 `bf1c987a7d0f511d5d5ad8deea7844a1` 并点击「在网页查看」。旧版给出相同的地址，公网详情两次都选中「自动」。新版由列表传入 `download_source=ginger` 或 `616`。成绩来源 `sources` 保持独立。新闻、帮助中的详情链接若带网页指定的下载源、SHA-256 或谱包编号，仍用原地址在网页查看。选歌框粘贴链接继续使用[本地匹配](#2026-12-13-从官网链接定位已入库难度)。

在隔离游戏窗口按实际页头按钮截取目标地址，再用空会话 Edge 打开公网。375 和 1360 像素下，Ginger 显示同包 11 个难度，616 保留选中状态和重试入口，下载禁用。玩家手选 Ginger 后恢复 11 个难度，未重查成绩、下载或写入。02:02 直查 616 首页、表目录、搜索和按 MD5 取谱均为 502。616 恢复后须以原 MD5 复核。

5 条新增场景先在旧实现失败。核对链接及隔离按钮的 196 项通过，去掉临时捕获代码后，目录、导航、榜单和选歌筛选等 689 项通过。Debug 与 Release 构建均零警告、零错误。本机证据在 `artifacts/maintenance-20261215/catalog-handoff/` 和同批 `catalog-final.trx`。系统实际唤起默认浏览器另见[现场验收](CLIENT_NATIVE_SERVICES_PLAN.md)。

## 2026-12-14 社区回复定位

开发提交 `91cdf89bc016d1a1b83155cfa9c7bfceed7f6a36`。在首屏回复后丢失响应，重试前已有更多回复。旧页面刷新首屏，读不到实际保存的第 39 层。现在 [收据读取](../../../osu.Game/Online/IR/OmsIrService.cs)核对身份与内容后，页面按本帖的楼层和当前每页条数定位。编辑、删除保留原页并回到对应楼层，旧版服务缺少序号时保留当前页。手动翻页清理楼层定位，返回已读页面优先恢复滚动位置。

Windows Release 原生面板与隔离 HTTP 合成验收。第 39 层属于默认第 2 页，改为每页 3 条时属于第 13 页。两次均收到原楼层收据，定位到可见区域，再翻页回顶部。校验官网链接、异常序号、旧版回包、换号及延迟响应。定向 254 项通过，桌面构建零警告零错误。证据在本机 `artifacts/development-20261214/native-position-red.trx`、`native-position-g3.trx`。未使用生产账号或新建真实社区内容。

## 2026-12-14 谱面列表与官网筛选

开发提交 `d7a1b2a4aeaa169614fac8b4cb84b5da322e1458`。原先在 616 点「在网页查看」会变成 Ginger Rush，指定键型也会丢失。站内链接进入列表时同样忽略来源和键型。列表现在用实际来源、查询和可核实的键型生成网页链接。616 原始目录不含键型，沿用来源与关键词。完整 BMS MD5 且没有表或等级时按精确查谱打开官网详情。网页的手选下载来源与成绩榜来源各自独立。

12 月 13 日 03:10 直查 616 返回 502，03:27 官网同源查询失败。14 日 20:33 直查 616 的表、搜索和 MD5 相同失败。20:47 官网查询同一 MD5，Ginger 候选可用，616 请求失败。

隔离游戏窗口点击页头，在宿主打开网址前截取 7 个地址，再从空会话 Edge 访问公网。Ginger 的 `FREEDOM` 在 5K、7K、14K 分别命中 9 / 15 / 7 包。PMS 9K 的 `Crisp Day` 命中 1 包 3 谱，Sayobot 的 4K 谱包 `2609797` 命中 32 谱。官网实际请求、选中筛选及各难度键型一致。展开原谱详情，核对 `ankake_remix_hyper9.pms` 的 MD5 和 SHA-256。616 仍返回 502，保留本源重试。历史 BMS 9K、非首页和继续游标交给浏览器，未替换端内列表。

修复前 16 项失败，修复后 Release 486 项及独立按钮用例通过。桌面 Release 零警告、零错误。证据在 `artifacts/development-20261214/` 的 `catalog-final.trx`、`catalog-buttons.trx`、`catalog/links.txt` 及 OMS Web 同批次的 `catalog-scope.json`、`catalog-exact.json`。首轮查详情时未先展开难度列表，补测已从可见摘要点开核对。普通窗口直接唤起系统浏览器仍待玩家验收。

## 2026-12-14 确认官网链接时只启动所选难度

开发提交 `c9b9f46cbdfc23d349209c1df63e826e9aeca825`。旧版在单谱链接无结果时按确认，会开局播放上次试听的难度。选歌入口现用搜索框正在应用的单谱条件检查所选难度。未完成过滤或无结果时留在选歌，提示可检查模式、筛选和导入情况，并提供清空链接的操作。普通关键词零结果仍可播放试听曲。

- 公网 Edge 再次选择[两份原包](#2026-12-13-从官网链接定位已入库难度)中的第二个难度并从原站下载。隔离游戏窗口导入后，聚焦搜索框，用测试剪贴板粘贴冲突链接。过滤过程中和零结果后确认均未启动旧曲。点击清空后 PMS 恢复 3 张，mania 恢复 32 张。粘贴正确网址并过早确认不会自动开局。等选中后确认，播放器实际加载 Hyper 46（MD5 `bf1c987a7d0f511d5d5ad8deea7844a1`）和 bid 5843600（MD5 `469a38c33b2521b8eb86c502613e08ca`）。
- 本机 `artifacts/development-20261214/` 下 `handoff-press-enter-bms.trx`、`handoff-mania.trx` 和 `handoff/import-with-focus-*.ndjson` 记录两次加载。常规回归 `pasted-link-confirm.trx` 324 项通过，桌面 Release 编译无警告或错误。未验系统剪贴板、普通玩家窗口或实际游玩，未更新公开包。

## 2026-12-13 玩家排行初次打开与切换玩法

开发提交 `e55fd85327ba7f9d92f26d064a27b620d6c76d9b`，未改公开 Windows 包。首次打开 BMS 7K 时，若来源列表尚未返回，页头初始化会选中第一个标签，覆盖玩家指定的玩法并清空键型。现等标签初始化完再接收手动切换，选择页面时就更新可用指标。切换玩法仍清空不适用的键型和条件。

- 限制模拟服务器的响应时机，复现初次打开与切换后的旧指标问题。补测 429 等待期内切换、无效指标和返回缓存，等待期没有额外请求。常规回归 `score-rank-native-all.trx` 702 项通过，桌面 Release 编译无警告、无错误。
- 隔离测试窗口只发匿名 GET。用同一批公开数据复核 BMS 7K 有记录、PMS 9K 空榜、mania 4K 先选真实条件再读排行。另从新闻入口打开两篇文章，跟随帮助链接并返回原阅读位置，逐章打开 8 个帮助章节。收据 `artifacts/catalog-recheck-20261212/native-public-content-v5.trx` 含 3 个场景与构造检查。
- 在 `0e4971cdf02f180f320f48361be2ad6ae89083d8` 的隔离客户端用匿名 GET 打开 BMS 7K 覆盖榜和指定计分条件的 mania 4K 榜。点击公开玩家、再点个人最佳的原谱，连续返回两次。两路各 8 次请求，返回都没有重读，原玩法、键型、来源、计分条件和指标恢复，玩家页滚动位置分别约 459 和 408。见 `rank-live-r1.trx`。两张公网榜当时各一行，另用 20 行合成榜复核从末行点击后返回，滚动位置约 526，见 `rank-live-long-a.trx`。常规测试已改用整页榜单并检查两次返回与请求数，`ranking-long-return.trx` 42 项通过。真人账号与普通玩家窗口待验。

## 2026-12-13 核对公开榜单与计分条件

开发提交 `6d3210e9201f8baa371c07b53e5d9143a87b60a6`。带计分组的 mania 链接可以跳过条件选择。用公开 BMS 测试谱和它自己的组构造这样的链接，v1 返回 HTTP 200，原窗口在 mania 链接下列出了 BMS 的 EX 分数。现在展示前先核对榜单的玩法与 MD5，再核对 mania 计分组及每局归属，或 BMS 的参考榜 / 同条件榜范围。原链接中的 BMS 比较条件已失效时保留条件按钮，允许重新选择。

- 隔离测试窗口只发匿名 GET。同一条错标链接得到明确提示，随后能直接打开正确的 mania 组。历史谱 `0000c7e949345056897b4396deb85c8f` 当时有 43 位玩家，翻过三页后网页链接保留第 3 页。清空来源后显示 0 人，恢复全部后回第 1 页。BMS 同条件与 mania 选组、直达均可用。收据在 `artifacts/catalog-recheck-20261212/` 的 `board-live-observe.trx`、`board-live-guarded.trx`。
- 合成响应另核对错误 MD5、玩法、组、组内单局、榜单模式和缺失条件。常规回归 `score-catalog-all.trx` 共 678 项通过，`board-guard-desktop.log` 桌面 Release 编译 0 警告、0 错误。未使用真实账号，未打包发布或代签普通窗口验收。

## 2026-12-13 从官网链接定位已入库难度

开发提交 `4e2ceb6a92506219789313b55bbdc66c0c8768fe`，未更新公开 Windows 包。先在官网选定难度并复制该页网址，再从网页原站下载并导入。切回对应模式，把链接粘到选歌搜索框即可定位。搜索框为空时悬停可看到用法。保留筛选条件，清空搜索可恢复曲目。此操作只查本地，未导入时不会自动下载。

- 用 Edge 在公网选择两个谱包的第二个难度。隔离 `TestOsuGame` 按桌面注册的处理顺序向 `OsuGame.Import` 提交下载文件的副本，进入 `SoloSongSelect` 后给实际搜索框赋值。旧版两个网址都返回 0 项。新版本用 `[sumomo]ankake_remix.7z` 在 PMS 9K 的 3 张中从默认 Another 49 选中 Hyper 46（`bf1c987a7d0f511d5d5ad8deea7844a1`）。用 Sayobot 无视频包 `2609797.osz` 在 32 张 mania 中从 Delete 选中 `Camellia - Night of Nights 1.14x ([Ska])`（bid 5843600，`469a38c33b2521b8eb86c502613e08ca`）。轮盘和当前谱面 MD5 均与官网目标一致。
- 篡改 BMS SHA-256 或已知 mania sid，各得 0 项。清空后恢复 3 / 32 张。客户端自带链接无需在线编号，测试 HTTP 处理器记录到 0 次 OMS 调用。恢复原先排除的轮盘筛选测试后，常规筛选、原生服务及选歌页面 677 项通过，含 21 项轮盘筛选，桌面 Release 编译 0 警告、0 错误。证据在 `artifacts/catalog-recheck-20261212/` 的 `url-site-carousel-all.trx`、`url-site-desktop.log` 和 `handoff/import-web-*.ndjson`。
- 测试不读系统剪贴板，未操作普通用户资料。普通窗口的实际粘贴、玩家导入和公开发行仍按[验收步骤](CLIENT_NATIVE_SERVICES_PLAN.md#真人验收顺序)核对。

## 2026-12-10 本账号逐局待交明细

账号窗口按每局曲名、难度、时间及阻塞原因显示待交，较多时分页。成功回执点明谱名；工具栏和个人页仅将本账号条目计入本人数字。仍从原待交正文读取，旧正文缺少曲名时以本局 UUID 辨认。当前代码的隔离账号用例覆盖同时存在的断网待交与规则拒收、重试后只剩拒收局、退出及切换账号后详情隔离。结果在 artifacts/oms-improvements-20261210/library-queue.trx。

## 2026-10-13闲置截图探针清理收尾

根目录残留专项中，已重新核对源码保留副本、截图 / 日志和闲置状态，并清除两套临时截图宿主；原10月12日自动审批拒绝及当日未完成记录继续保留。实际删除、保全与验证只取[主线清理收据](../../mainline/CHANGELOG.md#2026-10-13工作区残留专项清理)，本次不更新客户端软件、窗口体验或真人验收日期。

## 2026-10-12客户端当前入口与记忆一致性复核

按 `fff09a2` 已撤出的成绩目录路由，就地移除查询合同后半段残留的 OMS 目录来源条款；三语首页及主合同同步 `dd795fa` 的模式→所属来源和 BMS 恢复操作。当前专项状态、来源登记、真实 MD5 详情 / 榜与原产品验证不变；诊断记忆补“页首已更新、同文件后半及三语入口仍旧”的漏同步原因。范围及文档检查只取[主线收据](../../mainline/CHANGELOG.md#2026-10-12客户端当前入口与记忆一致性复核)，真人与发行原门保持。

## 2026-10-12谱面列表专项进度与文档记忆审查

计划退出已完成实现清单，集中正常OMS窗口对标lazer、真实阅读 / 模式切换 / 关闭恢复；人工420内容区不作为新增玩家场景。状态保留原99 / 4图和旧244 / 26图的实际证据日期，明确未调整宿主窗口、源码复审不代签设计。诊断记忆纠正来源绑定对象，补展开留白重复initializer及覆盖层 / 宿主区别；当前能力仍从状态和合同读取。治理、来源链保真与增量归属取[主线收据](../../mainline/CHANGELOG.md#2026-10-12谱面列表专项进度与文档记忆审查)。

## 2026-10-12谱面列表模式与来源分层

用户纠正三个来源不应顶层并列；源码 dd795fadde163fc082be550d9344d81c717357a2 恢复模式先行：BMS仅Ginger Rush / 616，osu!mania仅Sayobot，切回BMS记住上次来源。原全局来源负责路由，隐藏页只同步所属来源；晚挂载等待中立即撤下旧模式，快速改选 / 返回 / 关闭取消旧目标。616测试目录与搜索输入分开，旧真实MD5详情 / 榜、卡片、筛选 / 阅读位置和后台下载保持。稳定合同取[P1-A](../P1-A/TECHNICAL_CONSTRAINTS.md#谱面列表展示与来源能力)。

最终 dotnet test osu.Game.Tests/osu.Game.Tests.csproj --no-build --no-restore -c Debug --filter 'FullyQualifiedName~TestSceneBmsDownload|FullyQualifiedName~TestSceneManiaDownload|FullyQualifiedName~TestSceneOmsWebsiteWiring|FullyQualifiedName~TestSceneOmsNativeCharts' 为99/99；Game.Tests Debug0错误 / 告警；Desktop Debug / Release均0错误 / 各2条原BMS.Tests告警；whitespace / IDE0005 verify-no-changes通过。四张隔离实际游戏渲染逐图核模式 / 来源宽窄窗口，独立复审无阻断；此前244 / 26图及具名旧失败保留原记录。证据在 artifacts/beatmap-browser-modes-20261012。

新来源仅更新 client-native-service-pages，经Client Bridge / Dev Bridge / Web / Backend采用，原19来源与其它32事实 / 全消费者保持；数量只取[事实登记](../../../../oms-server/oms_client_bridge_md/doc_md/mainline/facts.md)。没有服务实现 / API / 部署或Windows打包，真人 / 发行门保持；文档验收及各仓选择暂存取[主线日志](../../mainline/CHANGELOG.md#2026-10-12谱面列表模式与来源分层)。

## 2026-10-12三来源与 lazer 布局闭环

用户要求根据可实现能力对标 lazer 并规划至闭环，随后纠正仅接 Ginger Rush / 616 / Sayobot。源码 fff09a2431b9cbc80206bf0d83c69192963b5347 已撤出 OMS 目录来源 / UI / 客户端列表读取和重复玩法切换，保留具体原MD5详情 / 榜；落实紧凑实际筛选、普通345×80 / 大卡345×112、固定字号 / 窄窗、稳定包标题、独立匹配谱数 / 收录信息 / 任务状态、真实封面共用纹理与原生展开 / 悬停动作。完整合同取[P1-A](../P1-A/TECHNICAL_CONSTRAINTS.md#谱面列表展示与来源能力)。

最终 Debug filter：

```text
FullyQualifiedName~TestSceneBmsDownload|FullyQualifiedName~TestSceneManiaDownload|FullyQualifiedName~TestSceneOmsNativeCharts|FullyQualifiedName~TestSceneOmsWebsiteWiring|FullyQualifiedName~OmsNativeServiceTests|FullyQualifiedName~SourceBoardsKeepAllEmptyMultipleAndComparableRequestsDistinct|FullyQualifiedName~TestSceneBeatmapCard&FullyQualifiedName!~TestPlayButtonByTouchInput&FullyQualifiedName!~TestThumbnailPreview
```

执行 dotnet test osu.Game.Tests/osu.Game.Tests.csproj -c Debug --no-build --no-restore --filter 上述文本，browser-regression-accepted.trx为244/244、0失败 / 跳过。137项聚焦与其重叠不相加。两项原生卡片失败身份 / 原消息 / 完整归一化堆栈与旧HEAD一致，native-card-failure-comparison.json保存比对，最终filter显式排除。末卡展开的重复网格初始化覆写、原目录等待残留、双Sprite纹理断言及新筛选请求等待均保留红绿证据。Desktop Debug / Release均0错误、各原CS8600 / CA2007；受改两工程 style / whitespace verify-no-changes通过。

F盘独立 PortableInstallation宿主的26张实际PNG已逐图核普通 / 大卡、宽 / 窄、中文长名 / 多排 / 末卡 / 展开、无图 / 合成封面、下载 / 失败 / 重试 / 完成；非实站资料或真人签收。证据、渲染源码和准确修正取[新快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-beatmap-browser-lazer-snapshot-20261012.md)及F:/zdamexy-workspace/oms/artifacts/beatmap-browser-lazer-20261012。独立最终复审无阻断。客户端来源→Client Bridge事实→Dev Bridge共同采用→Web / Backend投影同步，只改 client-native-service-pages，旧社区 / 缓存来源和待复核数保持。没有服务重验、部署、发行包或真人 / 原包 / 整曲 / P-C提升。

文档与收尾：CheckDocumentation通过202 Markdown / 2188相对链接 / 418锚点 / 123 memory链，未增加预算告警，原公开checksum / 通用路径提示保留；workspace校验通过172文档 / 1787链接 / 19来源 / 33事实 / 11待复核。独立核对确认其它32事实 / 87消费者 / 原18来源保真，最后一个旧BeatmapListingOverlay容器称谓已改为实际header与两下载覆盖层。未重跑服务器或未变产品门。

跨仓仅选择暂存本轮增量：Client Bridge f7df985、Dev Bridge 1033ca4、Backend d308c51、OMS Web 961e6985ab；三共享文档从HEAD只加入本轮事实采用，既有重写的完整工作区字节与其它未提交差异保留。工作区仍以当前文档验收，不把旧未提交部分归属本轮。客户端实现提交为fff09a2，本轮不推送。

临时宿主源码及26图、日志已保全于artifacts证据根。包含文档提交与删除F:/zdamexy-workspace/oms/.dev-cache/temp/browser-lazer-render-host的合并收尾命令被自动审批拒绝，仅返回“blocked by policy”，无具体原因；该命令未执行。随后只完成安全的独立文档提交，未重试删除或绕过拦截，临时目录保留为未完成清理。收据为owned-staging-receipt.json、projection-semantic-staging.json、document-commits.json与probe-cleanup.json。

## 2026-10-12证据导航与诊断记忆接续

计划中的网络优化回到带日期的 10 月 11 日记录，M1 / M4 与 OpenR4 回到[多来源状态](DEVELOPMENT_STATUS.md#多来源扩展状态)，避免有效的“最近一次验证”锚点在改成统一浏览软件后仍被当成旧专项证据。查询合同明确 OMS 是同一谱面列表内的目录来源；既有治理记忆只补该语义漂移诊断并同步索引。

本次仅改证据导航与文档职责，不改软件来源 / 结果、产品状态或人工门。客户端 CheckDocumentation 与 git diff --check、工作区检查及补充片段核对分别留原始输出于 artifacts/doc-health-followup-20261012；可复跑范围见 [Dev Bridge 验收方法](../../../../oms-server/dev_bridge_md/doc_md/mainline/verification.md#文档与事实登记)。产品 / 生产未重验，发行仍由用户执行。

## 2026-10-12进度与文档记忆健康同步

原生接续计划退出已完成步骤、基线提交与完整实现合同，只保留实际操作和退出条件；旧步骤及来源已在本线 2026-10-12 交付记录和两份来源快照留存，原计划完整副本在 artifacts/oms-doc-memory-health-20261012/before-docs/。状态按行为列来源，旧 21daf78 / f3b8a439 不再称整客户端当前源码；约束就地接续独立原生页与单一谱面列表，旧目录删除 / 默认外跳归历史。

本轮没有新实现、产品测试、部署或发行物，最新软件与真人缺口保持[原验证](DEVELOPMENT_STATUS.md#最近一次验证)。跨仓纠正文案待办、桌面社区写入、当前来源和回退历史称谓，事实登记 / 历史快照保留；治理、增量与推送收据取[主线记录](../../mainline/CHANGELOG.md#2026-10-12进度与文档记忆健康同步)。


## 2026-10-12统一谱面浏览

统一谱面列表单入口，OMS / Ginger Rush / 616 / Sayobot 来源页签，共用原生搜索 / 筛选 / 卡片显示控制；默认三列、大卡片两列、窄窗一列。来源替换不增加历史，各自搜索 / 筛选 / 滚动及中断恢复意图保留；离开去其它顶部页面或关闭后重开仍保留。只读取当前来源，无启动请求 / 新增轮询或跨源合并；下载任务、准确入库 / 打开沿原管理器。 修复离开至新闻或关闭后丢筛选、快速选择未加载来源时保存键错位、慢目录恢复中等级 / 位置缩水以及新查询失败保留旧卡片。未改Web / Backend源码或重新部署。

源码 589a9624e5605cd872a82bdaab10962c64aec471，Debug 导航 / 下载 / OMS目录与原生服务130项合计226/226；随后仅卡片尾部留白与显示控件回归更新，最终布局 / 下载 / 接线96/96，均0失败、0跳过，两轮有重叠不相加。Desktop.slnf Release / Debug均0错误、各2条原BMS.Tests告警；受改两项目格式和verify-no-changes通过。 准确命令、中途失败与检查取[本次来源](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-unified-beatmap-browser-snapshot-20261012.md)。来源链只更新client-native-service-pages，另两条原生事实仍绑定6381e12；选择暂存 / 推送收据留 artifacts/unified-beatmap-browser-20261012/，旧清理不重做，本次未新建临时探针或工作副本。真人 / 社交 / P-C / 发行仍保留原门。

## 2026-10-12原生页面纠正与闭环

按用户实机反馈删除统一 OMS 服务面板，恢复原新闻 / 帮助 / 排行 / 玩家 / 谱面容器及独立工具栏，真实表格 / 卡片 / 正文与紧凑页头动作。当前源码 6381e120aea1ff63dfdd34ff0e9fe38ac05f1528；完整点击与范围 / 位置恢复、迟到返回和账号 / 草稿归属修复、准确文件 / 命令 / 中途失败只取[新快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-client-native-pages-snapshot-20261012.md)。

格式后 Debug 必要回归315/315，Desktop.slnf Release / Debug各0错误、各2原告警，受改源码格式与验证通过。最终日志 / TRX：artifacts/native-pages-correction-20261011/native-regression-final.*、desktop-*-final.txt、format*-final.txt。服务 API 与内容复用，未改 Web / Backend 代码或重新部署，旧配套日期保持。三事实来源经两桥回写消费者；工作区 / 暂存保全、文档门与提交推送收据留同目录。本轮未创建额外探针或工作副本；开发缓存复用。聊天 / 好友 / 在线状态后续，真人 / P-C / Windows发行未签收。

## 2026-10-11用户清理基线编译输出复核

用户按提供的PowerShell指令清理后确认完成。随后逐项只读复核 `artifacts/native-services-20261011/baseline-handoff-toolbar/cleanup-inventory.json`：六个基线工程的12个bin / obj全部不存在，原清单1,079文件、1,517,700,354 B（约1.413 GiB）的编译输出已移除，清理待办关闭。执行者为用户；本次agent只核对并写记录，没有执行删除。

保留的基线源码仍为787c90aafb0e844e2911fb967a7ae45fba740f19、原tree及6,055个跟踪文件，Git无源码差异；原 `evidence-sha256.json` 中36件验证证据的长度 / SHA256全部匹配。最终301的TRX、双配置构建 / 格式日志、逐项失败对照和原交付收据均在；现主Desktop运行目录和依赖缓存保留。本次复核收据为 `artifacts/native-services-20261011/local-cleanup-user-verification.json`，原 `local-cleanup-rejected.json` 完整保留，仍只描述用户清理前的自动审批拒绝。

容量按原清单逻辑字节登记；没有用户删除前的即时盘账，收据中的F空闲空间仅为复核时点观察，不称净增量，也不并入服务器84.22 MiB清理记录。未重建已删基线产物或重跑产品测试；以后需要复跑基线时须从保留源码重新restore / build，不能沿用已删输出作no-build验证。本次不刷新客户端源码 / 软件验收或生产发布时间，真实体验与发行门仍沿原状态。

## 2026-10-11：原生在线服务与完整链路

实现端内主页 / 玩家榜 / 公开资料 / 真实MD5目录与谱面、社区读写 / 原账号草稿、新闻帮助与内部导航；返回保留范围 / 位置，IR和BMS / mania下载沿现有管理器，BMS准确Resolve MD5、mania明确歌名候选。内容匿名按需、有界ETag缓存；社区复用Bearer / refresh、原正文 / UUID和收据身份，网页原保护保持。准确完整源码、最终301 / Desktop双配置 / 原告警、构造null与mock死锁等已修问题、扩大20失败的独立基线仅取[新快照](../../../../oms-server/oms_client_bridge_md/doc_md/other/oms-client-native-services-snapshot-20261011.md)。服务包 / 同库回退 / 前后备份只取[配套发布](../../../../websites/oms-web/doc_md/client-native-services-20261011.md)；原P-C、实账号 / 整曲 / IME和发行门不提升。

软件原件保留 `artifacts/native-services-20261011/`。当时本机12个精确bin / obj删除被自动审批策略拒绝，约1.413GiB仍在，未绕过；源码 / 证据 / 依赖缓存保留，原工具返回与当时目录核对写入local-cleanup-rejected.json。随后用户完成清理，复核取[上方补记](#2026-10-11用户清理基线编译输出复核)。最终文档与选择本轮增量提交 / 推送在收尾记录，开工各仓已有改动不归属本轮。

## 2026-10-11部署接续与探针编译输出清理

用户随后明确要求部署并清理本机 / 服务器。Web / Backend实际发布、三服务同库往返、准确清理与前后完整备份仅取[跨端发布记录](../../../../websites/oms-web/doc_md/network-service-review-20261011.md#清理后实际发布已部署待验收)，客户端来源仍f3b8a439，原89/89和双配置证据不刷新；未启动用户数据客户端，无Windows发行物，真人 / P/C保持。

每个开发shell加载本仓存储入口，根执行者先核8个确切probe的bin / obj为F盘、无reparse / 活动引用，再仅清16个可再生目录；cs / csproj另完整复制并核SHA，原probe根 / 源码 / 数据 / 运行证据 / 依赖缓存保留。F可用增加5,823,512,576 B（约5.42GiB），包括network-transport-probe及历史BMS / mania下载渲染probe。先前整目录递归清理的审批拒绝仍在下节，不是此次清理失败，也未绕过重试整目录删除。方法、每个确切目标、前后盘账与源码SHA原件为Web `artifacts/network-deploy-20261011/clean-local-probe-outputs.ps1`、`local-cleanup.json` / `.log` 和 `local-probe-source/`；清理未删除旧软件验证日志 / TRX，不用已删bin / obj作新的no-build验证。

## 2026-10-11网络服务审查与负载优化

从干净 `master@7d4d8fa9d7d123aa1962a4e4e3583da7137f3afd` 接续，已在线fetch。客户端改动限定 `OmsIrService.cs`、`OmsIrQueue.cs` 和 `OmsIrServiceTests.cs`，实现提交 `f3b8a439f0354c2f9b20e8fc2a0ccd467db3dea0` 的截止、归属与压缩行为取[本线约束](TECHNICAL_CONSTRAINTS.md#凭据与离线)。网站 / Backend独立改动、生产gzip与发布门只在[跨端审查](../../../../websites/oms-web/doc_md/network-service-review-20261011.md)登记，不能由本地客户端结果代签。

临时服务故障使当前原账号队列统一等待，服务器Retry-After写入原v1 NextAttempt，新局、同账号重登、重启和第五次暂停后的新局遵守截止，未发送条不增加Attempts。恢复文件不含原因，未来截止保守保留；运行中的普通连接恢复可手动重试。409 / 422只暂停本条，原body / UUID / owner和5 / 15 / 45 / 120秒 / 五次预算保持。手动补交在worker→state→queue锁内复核真实session与已发布账号一致，落盘IO / 权限失败明确停上传，本地保存仍先于网络。

每个新shell加载 `UseDevelopmentStorage.ps1`，根执行者冻结源码后串行验证：

- 初次Service Release **48/48**，两条新增ConcurrentQueue.Count的CA1836警告随后改IsEmpty；新增2个账号切换竞态后完整r2仅35项完成即阻塞，由核对精确testhost / 父PID后定点停止，不能算软件通过。r3的60秒、r4的100秒有界Blame也中止，原TRX / Sequence保留。
- r2 / r4真实全线程栈显示登录与Dispose等workerLock，但持锁测试线程已结束。实际Game / Tests IL排除旧产物和“持锁await”猜测：SDK10.0.400 / csc5.9.0的Release结果将外层存储异常筛选器与lockTaken复用同一局部槽；login_required的false筛选先改false，随后finally跳过Monitor.Exit。完整IL / 异常表、工具链、DLL指纹与时间在 `client-retry-filter-il-before.txt`，同型处理器证据在 `client-process-filter-il-before.txt`；不外推所有SDK或把早期猜测当根因。
- 手动补交改为两个明确类型的存储catch，保留失败行为；处理器持锁区域同型存储catch也作同样最小修正，不吞其他异常。专用同步线程的真实登录竞态2例保持，r5 Release **2/2**（382ms），最终r6重新编译的七fixture **89/89**（24秒）且无构建警告。命令：`dotnet test osu.Game.Tests/osu.Game.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~OmsIrServiceTests|FullyQualifiedName~TestSceneOmsAccount|FullyQualifiedName~TestSceneOmsIrOverlay|FullyQualifiedName~TestSceneOmsWebsiteWiring|FullyQualifiedName~OmsWebsiteTests|FullyQualifiedName~TestSceneOmsIrPlayerSave|FullyQualifiedName~OmsIrSubmissionTests' --blame-hang --blame-hang-timeout 60s --blame-hang-dump-type none`，日志 / TRX为 `client-final-r6.log`、`results/oms-network-final-r6.trx`。
- 默认owned HttpClient及实际有界JSON reader的loopback传输探针5例通过：gzip / deflate / identity解码相等，gzip解压后4MiB+11字节明确invalid_response，307明确redirect_rejected；实际请求协商两种压缩且匿名不带cookie / bearer。证据 `client-owned-transport.json` / `.log`，独立探针有6条CA2007，不冒称产品编译警告；未改固定生产origin或启动用户数据客户端。

本轮证据根 `artifacts/network-review-20261011/`，旧73/73仍取下方2026-10-10记录。传输探针两源文件已完整复制并核SHA至 `transport-probe-source/`；自动审批拒绝临时目录递归清理，`.dev-cache/temp/network-transport-probe/`保持，拒绝及保全见 `transport-probe-cleanup.json`，未绕过策略删除。依赖缓存、用户数据和其他历史探针不清理。

格式初次包含Queue整文件时因基线已有internal常量MaximumPayloadBytes的IDE1006返回2；已核它在开工HEAD原样存在，不将旧命名问题归成本轮。Tests首次格式复查发现新增线程initializer的换行及模式匹配，修复后 `client-format-tests-r7.log` 通过；Service完整格式和Queue空白格式分别在 `client-format-service-final.log`、`client-format-queue-whitespace-final.log` 通过，旧常量命名保持。随后重新编译的最终r7 **89/89**（24秒），证据 `client-final-r7.log` / `results/oms-network-final-r7.trx`，不用旧产物配合no-build签收格式变动。

最终普通Desktop Release / Debug均0警告0错误，命令 `dotnet build osu.Desktop/osu.Desktop.csproj -c Release --no-restore` / `-c Debug --no-restore`，原件 `desktop-release-final.log` / `desktop-debug-final.log`。文档初查拒绝PLAN中的会话级“本轮”措辞、主线STATUS超过建议预算，已改为未来动作并精简当前摘要；`client-docs-pre-source-commit-r2.log`通过201 Markdown / 2143相对链接 / 390锚点 / 123 memory链，既有公开指纹和通用路径提示保持，跨仓登记后还须检查最终导航。

跨仓登记后 `client-docs-final-r1.log` 通过201 Markdown / 2144相对链接 / 390锚点 / 123 memory链，`workspace-final-r1.log` 通过164件协作文档 / 1611链接；新来源先快照、再Client Bridge、再Dev Bridge与Web / Backend消费。原14来源 / 28事实对象逐项保全，现15来源 / 30事实 / 79消费者 / 11待复核；上述检查针对保留开工已有改动的工作区。

客户端没有Windows发行物、publish、安装副本或真实完整游玩；原账号 / 旧待交 / 断网重启、DPI、两端同范围及P/C由用户VS Code非调试验收。

## 2026-10-11：专项文档与记忆同步

固定 OMSIR 的现行入口与旧 API 的空 EndpointConfiguration 分开，主约束、发行说明和诊断召回退出旧保存连接步骤；账号 / 谱面榜源码及软件仍取 `21daf78`，来源登记和生产版本未更新。当前状态收简旧账号复查、运行指标和治理轮次，原结果继续按日期进入本线历史 / 外部报告，不代签窗口、原账号 / 待交、P/C 或发行。统一检查见 [主线日志](../../mainline/CHANGELOG.md#专项进度与文档记忆健康同步)。

### 退出当前摘要的历史范围

以下从原 STATUS 迁入；日期、规模和“本轮”均属于段内旧时点，2026-10-11 仅整理，没有重复执行。

2026-10-07 当时采用保存连接后登录，来源6168791的Release与普通Desktop编译通过，首次线程失败和修复见[原轮核验](../../other/OMS_IR_UI_REVIEW_20261007.md)。保存连接交互已被后续直接登录取代，换来源清条件 / 回第一页、详情原位置展开和 mania 实际通过继续保留；旧软件结果不作为新轮复验。

旧D1 / 22b同库往返、正式备份 / 两空恢复、156匿名GET / 880检查及两源307的原结果、失败与工具限制取[2026-10-07日志](#2026-10-07维护收尾与真人门)；未下载原包或签线上浏览器 / 真人，原observer false保持。

2026-10-06 OpenLR2 R4 在3ab源码 / 固定SDK / 专用软件Host上通过双架构非空消费；不证明正式DLL与真实EXE的STL、标准LN、UI、线程或断线。1,002身份、请求 / 统计 / 缓存推断和实际构建来源见本线同日记录。后续25d正式重编不改R4来源，P/C真人仍待。

旧25d / 37f的[host r7](../../../artifacts/oms-player-site-20261005/host-player-report-r7.json)两玩法1,000 / 100,000不同最佳通过，53账号、十次含首；个人≤300ms、榜≤1秒及500MiB / 150%、共享余量、schema3往返留证。仅适用旧来源与实际规模，不签新索引、近三万人口或完整持续门。

2026-10-08当前入口复核将三语首页的旧奖杯登录/待审查说明同步为原账号保存连接、多来源查询与原版官网待验；主合同和发行约束明确已采用网站范围。诊断记忆按故障归位，保存、账号取消、SQL/资源、systemd、备份恢复与原生完整性原因保留，逐轮指标回链历史；范围与文档检查取[当次治理日志](#2026-10-08当前入口与诊断记忆复核)。那次没有新客户端构建、实网/生产观察或真人验收。

同日较早七仓基线和22:30 CST生产/公网只读观察保留在[原治理记录](#2026-10-08进度文档与记忆一致性复核)，不能视为后来重复实测；2026-10-07的client-docs-final-20261007-r2.log / workspace-final-20261007-r2.log及更早失败沿[历史](#2026-10-04专项进度文档与记忆健康同步)。旧通过不替代新轮检查或补签容量、P/C和发行。

## 2026-10-10固定OMSIR登录与谱面榜入口简化

按用户当前反馈，从干净 `master@4df59ebd4910fbea0ae2137fb711a0b36a957f86` 接续。客户端源码提交 `21daf78ddc97c4b801dc5fe5fd92dda48df95525` 固定 OMSIR 为 `https://oms.zdamexy.work/`；原账号窗口删地址、IR 开关、保存连接，账号菜单删连接设置，直接登录 / 注册 / 回车成功后允许后续保存新局上传，退出停止新局归属捕捉。官方 origin 的原凭据可恢复；旧 settings 不读取也不删除，外站凭据 / 待交保留且不重新归属或上传。旧 osu! API 地址空 / 在线false、原 UUID / body / owner 与本地保存优先保持。

顶部通用奖杯按钮和端内目录搜索移除，选歌 / 本人记录继续按具体谱面进入榜，匿名可主动读公开榜。榜标题对应实际谱面，动作换成普通按钮，不再套整行设置表单；加载时可关闭。换谱关闭旧榜，来源 / 条件 / 空选择、真实旧身份、缺字段 / 原灯及 mania 实际分组保持。补核发现隐藏窗口的账号通知尚留 Scheduler 时，重新开榜会先启动请求再被旧通知取消；新读前同步当前账号，退出后立即重开公开榜与关闭时迟到请求均已验证。

主执行者每个新 shell 加载 `UseDevelopmentStorage.ps1`，串行冻结源码后有效运行：`dotnet build osu.Game.Tests/osu.Game.Tests.csproj -c Release --no-restore`、`dotnet test osu.Game.Tests/osu.Game.Tests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName~OmsIrServiceTests|FullyQualifiedName~TestSceneOmsAccount|FullyQualifiedName~TestSceneOmsIrOverlay|FullyQualifiedName~TestSceneOmsWebsiteWiring|FullyQualifiedName~OmsWebsiteTests|FullyQualifiedName~TestSceneOmsIrPlayerSave|FullyQualifiedName~OmsIrSubmissionTests'`。最终 r6 **73/73**；覆盖固定 origin / 无启动请求、直接账号路径、官方和外站凭据 / 待交隔离、公开榜、原记录 / 网站身份、保存优先 / 匿名局不认领与账号 / 谱面 / 迟到取消。

`dotnet build osu.Desktop/osu.Desktop.csproj -c Release`、同项目普通 `-c Debug` 均成功，0 警告 / 0 错误；两个所属工程的 `dotnet format --no-restore --verify-no-changes --include <本轮文件>` 最终通过。只编译必要客户端工程，未重建已清理的其他模板 / 工具；没有启动用户数据客户端或生成 Windows 发行、publish、安装副本。

原件保留于 `artifacts/oms-account-simplify-20261010/`：r1 编译漏删空 if、r2 误实例化抽象 OsuButton 均修复为现有 RoundedButton；r3 72/72 后补外站凭据与关闭场景，r4 72/73 的重开榜失败揭示上述真实通知顺序问题；r5 错用不存在的 slnf 未执行测试，改为实际 Tests 项目。最终 `core-build-r6.log`、`focused-r6.log`、`results/account-and-board-r6.trx`、Desktop 两配置和格式验证日志为有效门。首次命名格式告警亦保留，常量 / Player 私有别名已按规则修正。此前成功和失败不重标为本轮结果。

同步三语首页、P3 当前计划 / 状态 / 约束、主线摘要及 IR 诊断记忆；新源码经 Client Bridge 登记，再由 Dev Bridge 采用，Web / Backend 仅同步文档。本轮未改线上程序 / 配置、进行生产请求或真实点击 / 整曲，原 P/C 与发行门保持待验收；用户从 VS Code 非调试启动当前工作区。

文档 / memory 检查通过：`client-docs-r1.log` 为200 Markdown / 2110相对链接 / 365锚点 / 123 memory链；旧公开checksum与通用绝对路径示例告警保留。根`verify-workspace.mjs`的`workspace-r1.log`通过160文档 /1521链接、14来源 /28事实 /11待复核；新增4消费者后共73，`registry-preservation.json`逐对象确认原13来源 /27事实完整保留。当前源码已提交，跨仓原先未提交差异按事前副本仅暂存本轮增量；检查不签生产 / 真人。

增量暂存采用事前工作文件与 HEAD / 本轮文件三方对照；Dev Bridge 历史头部的相邻插入出现冲突，仅将本轮新段加入 HEAD，旧未提交段落保留在工作区。`prior-diff-preservation.json`确认事实桥13、开发桥32、Backend9个原脏文件的增删行与原补丁逐项一致，没有额外待提交文件；暂存原件留同收据目录，不把此前工作归属本轮。

## 2026-10-10客户端与网站入口恢复

对照固定ppy/osu `adfbb1ca25f7836f0f3577faac334469e6e9e8ae` 的谱面 / 用户覆盖层和原排行职责，恢复当前OMS已实现页面的入口；不恢复旧ppy请求。此前选歌 / 谱集详情与复制被旧在线false和正数OnlineID挡住，结算谱名调用关闭入口，个人网页仅旧users/?id，工具栏无OMS玩家排行，当前谱查榜只支持BMS。现在按真实MD5 / OMS ID / 服务origin连接，谱集逐难度、mania先取真实条件，榜内网页保留来源 / 条件 / 页码；实际OMS身份可打开网页，LR2IR旧身份不映射。网站 / Backend运行源码及配置未改。

主执行者串行加载UseDevelopmentStorage后有效复编：`dotnet test osu.Game.Tests/osu.Game.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~OmsWebsiteTests|FullyQualifiedName~TestSceneOmsWebsiteWiring|FullyQualifiedName~TestSceneOmsIrOverlay|FullyQualifiedName~TestSceneOmsAccount|FullyQualifiedName~OmsIrServiceTests|FullyQualifiedName~OmsIrSubmissionTests'` 最终r5 **65/65**。覆盖默认离线、真实MD5而非OnlineID、64位ID、PMS / BMS9K与mania双舞台键型、个人页随选谱变化、原菜单 / 工具栏、来源含空 / 条件 / 当前mania组、未知旧身份及错MD5拒绝；服务切换清除BMS旧条件与mania旧组。

`dotnet build osu.Desktop.slnf -c Release --no-restore` 和 `dotnet build osu.Desktop/osu.Desktop.csproj -c Debug` 均成功；最初Release复编保留原BMS测试CS8600 / CA2007两警告，最终r5 Release / Debug均无警告。首次r1编译失败是IBindable绑定API使用错误，已改bound copy；r2有未入Realm的测试谱面被原CanHide读取，以及第二测试复用连接状态两项fixture失败；修正有界菜单检查并在同一隔离场景接续mania步骤，r3、r4通过。只读复查发现服务切换仍保留旧条件 / group，已清除并返回目录；新增两玩法行为断言后的最终r5通过。删去目录页外链，防止把网站难度表选择冒称为端内IR全目录同范围。

匿名公网8个页面上下文（BMS / mania MD5、规范64位个人ID、BMS7K / PMS9K / mania4K排行）及空来源实际榜通过；r1探针手抄了33位MD5导致422，改为公开API返回的真实32位MD5，失败脚本仍留存。证据根 `artifacts/client-web-wiring-20261010/`：r1～r5日志 / TRX、desktop-release-r5.log / desktop-debug-r5.log和public-links-r2.json。HTTP只证明路由 / 上下文承接，示例mania / 缺失用户不伪装真实成绩或账号；未做线上浏览器 / 真实客户端点击、整曲、部署 / Windows发行。来源登记和跨仓采用由Client Bridge / Dev Bridge维护，原保存 / 队列、P/C与Phase1.x门保持。

文档检查r1发现本轮STATUS标题变更后PLAN遗留旧锚，已改为当前入口；修复后client-docs-r2.log通过，git diff --check通过。既有64位公开指纹与示例路径提示保留，不改原来源身份。跨仓登记验收在提交绑定后记录于来源桥。

服务变化只清行、不清范围而生成新origin / 旧条件的诊断归入[IR记忆](../../../.Codex/memory/reference_oms_ir.md#凭据界面与持久待交)，当前事实与数字仍只维护在本线及外部事实登记；同步后client-docs-r3.log通过。

## 2026-10-09：迁移后跨项目导航复核

将当前状态 / 计划 / 合同、旧来源报告 / 历史与诊断记忆的跨仓导航改为相对路径；旧治理标题改指 Dev Bridge 实际历史。来源和原日期不刷新，官网继续已部署待验收，6168791 软件与 P/C / 发行真人门不变。检查器与统一七仓的本次验证只在[主线记录](../../mainline/CHANGELOG.md#七项目进度与文档记忆复核)维护，不新增重复进度或诊断叶子。

## 2026-10-08：当前入口与诊断记忆复核

以干净48fa55b、成功fetch后的master/origin为基线，6168791之后仍仅文档/记忆修改。三语首页不再指向奖杯登录或称多来源待审查；按实际原账号保存门、来源查榜、端内本人UUID全历史/网站公开最佳与原版官网已部署待验收同步。主约束明确v1保存/凭据、v2 BMS来源查询和已采用玩家网站的窄例外；默认地址与旧在线false保持。

reference_oms_ir按故障主题整理来源时效、保存/凭据、多来源SDK、SQL/HTTP资源、原生gzip、systemd身份/终态、恢复/证据文件和网站发布，移出逐轮指标与重复状态。复核后保留401先失效/需登录再删凭据、容量调度至确认含429、原sidecar身份与同库回退、终态缺峰和checkpoint逻辑等价等原因；原失败仍回链正式历史。

没有客户端源码、产品编译/测试、发行物、生产操作或新网络观察；真实窗口/账号/下载、P/C与Phase1.x原门不变。文档与差异检查统一取[主线治理记录](../../mainline/CHANGELOG.md#项目进度与文档记忆健康复核)，不复用此前七仓或22:30生产观察充当新实测。

## 2026-10-08：进度文档与记忆一致性复核

七仓已在线fetch且均为0/0、暂存为空，客户端从干净master@514dc645接续，完整[仓库基线](../../../artifacts/oms-ir-doc-health-20261008/repository-baselines.json)保全。确认6168791之后仅文档 / 记忆变更；当前账号 / 查榜软件来源与历史234a9ff分别标记，不以文档HEAD或旧服务验证概括当前客户端。

主线只留当前P3摘要，专项将原版B879 / B0、旧静态D1/e6与更早参考站分开，原日期、版本、失败与适用软件 / 运行 / 恢复证据保持。PLAN退出已完成发布过程，转为固定日备份 / F外取、增长 / 同库回退和普通浏览器、批准源真实包入库、原账号 / 密钥、VS Code非调试OMS及先导P / 完整C真人动作；公开最佳中可见记录与端内本人UUID全历史不混用。记忆只保诊断地雷，移除中途待办、重复合同和逐次新增索引。

2026-10-08 22:30:08 CST真实只读SSH确认current仍B879 / B0，主IR / catalog / PHP enabled running且NRestarts0，backup timer enabled active waiting；即时root余约4.33GiB、MemAvailable约828MiB / swap0只是观察，不重签容量。22:30:57 CST匿名公网`/`、`/ir/`、旧`/users/?id=<OMS ID>`与新`/users/<OMS ID>`均200 / 对应标题，HTML no-cache,private；原版路由保留users/profileLegacy及ir，客户端外链不改。完整原件为[生产只读状态](../../../artifacts/oms-ir-doc-health-20261008/production-readonly-state-r1.json)和[公开入口只读核对](../../../artifacts/oms-ir-doc-health-20261008/public-route-readonly-r1.json)。这只核运行 / 兼容入口，不签普通浏览器视觉 / 登录、真实下载、客户端或P/C。

本轮只修文档、记忆与外部工作区事实定位检查，并作小范围只读观察；没有客户端产品实现或产品build/test/formatter、线上变更、Windows发行物或真人签收，未访问原始用户数据 / 凭据，Phase 1.x全部原门保持。客户端文档检查、七仓工作区与暂存差异检查通过；外部跨仓 / 片段与确切暂存视图检查、定位检查器10项回归及原失败的边界沿[本轮治理记录](../../../../oms-server/dev_bridge_md/doc_md/mainline/changelog.md#2026-10-08-文档与记忆健康度复核)。没有用旧通过替代新检查。

## 2026-10-08：原版官网实际发布

原版osu-web按后续授权实际发布，最终B879 / B0 / schema3。共享主机完整运行、两次实际空恢复与八对 / 最大raw / 2 GiB预算、固定正式备份R7同实例采样与完整F gzip / raw / 22表、旧D1/e6同库回退、公开207检查 / 564请求、新配置完整外存和原timer恢复通过。第一次forward及恢复schema守卫、R6早期注册、Blade / 根链接误判和一次Ginger502的原false保持，后续实际成功另留原件。

准确版本 / 实际终态 / 窗口 / 失败只取[外部正式记录](../../../../websites/oms-web/doc_md/production-deployment-20261007.md#正式发布与收尾)，[维护与真人路径](../../../../websites/oms-web/doc_md/production-maintenance.md)已同步。当前 **已部署待验收**；本轮没有客户端源码、发行物或新真人交分，原6168791 / 234a9ff软件证据保持来源，默认离线、UUID / 归属、原待交不变，P/C和原人工 / 发行门未关闭。

## 2026-10-07（原账号与查榜界面复查）

调整原登录窗口的连接 / 保存与凭据顺序、未保存连接保护，移除重复项目说明；详情原位置展开、换源清条件 / 页码、mania通过语义。Release新编后17/17，普通DesktopRelease通过，首次两例Dispose线程错误原件保全后修复；不改Service / factory / UUID / owner，不签真人、视觉、P/C或发行。详见[本轮证据](../../other/OMS_IR_UI_REVIEW_20261007.md)。

## 2026-10-07：维护收尾与真人门

运行仍d1f052b93a81 / 22b4ee54f237，客户端234a9ff未改。实际新→旧b520→新源码同库往返完成，旧阶段只读补核556574c7bd38、旧HTTP运行 / d1-helper正式备份a2aed221f9dc / F22表af79ca239a06、返回新源码1c9af6e33695分别留证。保留同一当前库，三阶段非配额全表指纹 / 原账号UUID / 外部状态 / 会话 / 社区相同，只有真实GET更新rate_limits；没有生产伪造新写或恢复旧raw。

最终正式backup PID1772424加载Exit0 / PIDgone，Max128MiB / CPU50% / swap0，缓存117,964,800B；原观察器漏采prune PID的55cbe3c15204仍false，未造PID / 改原flags。已发布完整对在F独立全CRC / raw / 22表 / sequence / schema / FK / integrity核验通过f6792617c92c，具体来源取[服务原件](../../../../oms-server/oms-backend/doc_md/other/oms-player-site-verification-20261005.md#生产发布与维护收尾)。

[最终公开报告](../../../artifacts/oms-player-site-20261005/public-player-site-r7-20261006T163617Z-1be7ecbc/public-player-site-report.json)（15c682a35f39）实际156GET / 880检查通过。Ginger与616均ok、有两个真实候选，推荐Ginger入口307到pixeldrain.net未跟随；初次失败 / 616替代保持原记录。公开历史29,202身份与尾页1,461，未证明OMS条件 / 社区帖子时不造数据；普通浏览器多次30秒超时，视觉 / 刷新 / 点击 / 账号真人仍待。

[最终实际空间](../../../artifacts/oms-player-site-20261005/production-final-space-closed-r7-8ce4df6c2091.json)（9d4d14d9546f）通过八对、最大gzip39,475,324B / 临时raw962,183,168B与系统2GiB计账，磁盘4,777,447,424B≥需求3,433,858,016B。worker1786416实际loadedExit0 / PIDgone / 128MiB，峰85,221,376B、OOM0；主机可用约870MiB / 负载0.05 / swap使用0。任务临时90与50-MemoryAccounting均按身份撤销，默认Accountingyes和d1维护pin保持；[恢复原timer](../../../artifacts/oms-player-site-20261005/production-final-restore-timer-r7-5da8b0a16d72.json)（73fd3449a133）enabled / active / waiting，实测下一次04:17:46CST。

回退检查工具两次误判造成停服，原失败保留：catalog停止后先disable导致终态被回收，改为先收终态；秒级journal --until漏亚秒关闭日志，实际日志只读补采后从已停位置继续。Path('/proc')/int导致最后收取失败也只读补核，不重复停服 / 备份 / 恢复。维护和回退只取[当前运行说明](../../../../oms-server/oms-backend/doc_md/other/oms-player-site-maintenance-20261006.md)。

状态保持“已部署待验收”，先OMS＋全量历史＋ED7K先导P，再固定宿主 / 两架构 / 30玩法C；原登录 / 本人UUID / 旧待交归属、两端来源与同条件 / 分页 / 隐私、真实包入库及视觉真人未签。地力 / komasan / Walkure后置，PP后续优先但规则另议。仅文档与记忆同步，无新代码编译、Windows包 / publish / 安装副本。

## 2026-10-06：完整玩家站部署待验收

服务 / 网站运行来源为 d1f052b93a81 / 22b4ee54f237，客户端运行源234a9ff未改。22:39（CST）实际激活通过，22:42 Nginx重新加载通过；[激活原报告](../../../artifacts/oms-player-site-20261005/production-activation-r7-20261006T143857Z-e1c18b13/actor-activation-report.json)（01bce49bc86e）及[实际F终态](../../../artifacts/oms-player-site-20261005/production-activation-r7-20261006T143857Z-e1c18b13/activation-terminal.json)（4ebf5cfcafc7）各自留证。root重新加载收据为 production-root-nginx-reload-r7-20261006T144205Z-70fd765c.json，旧b520保全来源不改。当前“已部署待验收”，无新客户端构建、Windows发行包、publish或安装副本。

新全量R7 / 三库终态R2保留7a18bac / 6daa0b0原来源；[三库完整F保全与精确退役](../../../artifacts/oms-player-site-20261005/retained-position-delta-r7-20261006T130537Z-9063a016/retention-report.json)（d4b8d5ebb801）与[独立空间补门](../../../artifacts/oms-player-site-20261005/position-delta-r7-fresh-space-r2.json)（97a6f9b43f0c）实际通过。原full30 / all_predeployment的false不回写，补门和部署另留收据；原R6 driver268,455,936B超过256MiB上限20KiB的1b4401报告与失败终态保持，不用RSS或容差改判。

[匿名公开报告](../../../artifacts/oms-player-site-20261005/public-player-site-r7-20261006T144252Z-637e7601/public-player-site-report.json)（d97c2bb7f840）完成156 GET / 880检查：首页、下载、新闻、帮助、IR、谱面、玩家页、排行、社区与来源说明按实际路由核对；旧八项ETag / If-Modified-Since获得新200完整body，新ETag获得304，两站正常TLS主页和指定缺失ACME路径保持。热谱按实际资格得到29,202独立历史身份 / 第1,461尾页，原未知条件 / 原灯保留；没有OMS条件，不签同条件真人，没有现存社区帖，不造帖子。只签已请求的公开页面与关系，不以抽样页面代签全档案字节；普通浏览器工具多次30秒超时，视觉 / 刷新 / 点击与真人账号仍待。

下载元数据中Ginger实际失败，616按真实MD5 / SHA匹配，下载入口返回307到 bms.alvorna.com，未跟随下载谱包。外源失败与可用替代分别保留，不将失败写为空命中，也不声明包下载 / 入库完成。独立catalog worker在三个受保护位置实际得到EACCES13，拒读live库 / 备份 / 历史文件；收据 catalog-production-sandbox-root-r7-20261006T144750Z-0b7cd589.json。默认离线、主动请求与原站外链范围未扩。

生产旧core的before备份对已在受保护F完整核验（168608b），其raw与激活前保全一致。新[正式备份收取](../../../artifacts/oms-player-site-20261005/production-post-r7-6c6ae4c8cf6c/backup-collection.json)（b17c63c60003）和[完整F核验](../../../artifacts/oms-player-site-20261005/production-post-r7-6c6ae4c8cf6c/pair-verification.json)（f9b46a9ef354）通过全22表 / sequence / schema / CRC / integrity / FK，维护helper与sidecar实际运行来源分开绑定，不将helper身份写成运行版本。

[两个新空目录恢复](../../../artifacts/oms-player-site-20261005/production-two-empty-restores-root-r7-7b61dc80e981.json)（a7e7972ef068）及各自收取8424b41babec / f52bac7b49d6通过，只触及隔离恢复目标，production_live_restored=false。宿主恢复以完整raw字节相等继承F的全22表指纹，宿主独立全表测量仍false；原失败按各自收据保持。当次旧HTTP同库往返、timer与最终空间尚待，2026-10-07实际收尾见[后续记录](#2026-10-07维护收尾与真人门)，不回写旧门成功。

真人30玩法矩阵、固定宿主交分 / 原生读榜、OMS原工具栏登录 / 个人页、两端来源 / 同条件 / 尾页 / 隐私、原账号待交UUID与离线仍待；接续路线取[计划](DEVELOPMENT_PLAN.md#真实环境验收与剩余门)，用户通过VS Code非调试启动。地力黑星、komasan方向与Walkure后置，标准和客户端方案待讨论，PP后续优先但不自造规则 / 分数。此项只同步客户端文档与记忆，当前文档检查由根执行者另跑，不刷新客户端产品 / 真人日期或关闭P/C。

## 2026-10-06：全量 R7 通过，发布仍待

相同d1 / 22b / 234候选在原资源与HTTP上限下完成新全量R7：七来源查询、四来源各29,204条完整原生数组、120秒重叠 / 突发 / 1,800秒、两新空恢复及两次完整旧21安装升级均通过。实际driver1573435 loaded / Main0 / Code1 / Status0 / Resultsuccess / PID gone，MemoryPeak252,444,672B；2,169检查 / 12,481 HTTP无失败。完整原报告14,860,264B（证据标识7a18bac）与日志 / JSONL整件收F，collection40f4e69通过，完整指纹保存在外部证据。原full30 / all_predeployment=false保留，不据此签真人或生产上线。

新三库终态R2审计PID1631949于UTC13:01以实际loaded Exit0结束，峰118,190,080B，原112High / 128MaxMiB / CPU50% / swap0不变。完整审计548,701B（证据标识6daa0b0）与实际F collection fe99d74通过，完整指纹保存在外部证据；三库全22表 / sequence / schema / FK / integrity、空WAL不可变读取及物理侧文件恒等均核。末次live内核值不当终态，已消失的cgroup不读全局根替代。

原终态R1在Linux解析F路径时于SQLite之前失败，完整失败和单位保留；R2仅修F路径类型和来源标记，原运行、恢复、资源门及候选字节不改。Windows Path.stat / fstat的ctime定义差异只在跨API桥接处按dev / ino / size / mtime / nlink / birthtime核验，同API前后完整ctime和整件SHA继续保留。root首次备份包装提前写入空目录被拒，原失败保留，使用新独占空目录接续。当前完整F备份签收运行中，实际八对空间、生产保全 / 发布、公开缓存与同库回退仍待；生产b520、用户非调试与全部宿主真人 / P/C未提升。详细证据见[当前来源](DEVELOPMENT_STATUS.md#实现来源与适用范围)及其外部验证链接。

## 2026-10-06：全量 R6 完成分项与资源失败

客户端运行源码仍234a9ff，本文档与记忆同步不构成新构建或真人验收。外部当前候选d1f052 / 22b4已实现22表精确人数分布，软件focused121 / full336、小样本及指定b520真实UUID与外部最佳往返通过；实际全量R6于UTC09:13完成七来源 / 四原生完整数组 / 1,800秒 / 两新空恢复与旧21安装分项，但独立验收driver的实际峰值268,455,936B超256MiB上限20,480B，整轮false。完整报告1b440 / 失败收取0c4bc及真实Exit1保留，不能减峰、增容差或由分项代签。

失败三库保全的首次只读审计在恢复库零WAL / 锁SHM恒等检查失败，完整3083 / 实际terminal44d3保全F。后续仅对全部真实角色已关闭、fuser闲置及WAL不存在或零的自有副本采用无副作用读取，非空WAL继续拒绝。R2于UTC10:04实际通过三库全部22表两次核验及全部侧文件恒等，完整4f109 / 实际terminaldba5保全F；三库完整F保全与定点退役已实际通过cbdb39，八份重复gzip亦经全量F核验后退役18870。新全量R7于UTC10:38实际启动、原Max256MiB不变，结果及空间 / 发布门仍待。细节只取[外部当前验证](../../../../oms-server/oms-backend/doc_md/other/oms-player-site-verification-20261005.md#counts22-候选的实际主机检查2026-10-06)。生产仍b520，新网站未部署；地力后置、PP另议，OMS非调试 / 两端 / 指定宿主及P/C真人仍待，无Windows包或额外安装。

## 2026-10-06：新索引主机分项与全量首读失败

客户端运行来源234未改；外部新候选24eef / 22b完成严格导出、两尺度R8、完整旧addon升级及指定b520真实写入返回，F完整保全与退役实际合成raw。新R3七来源查询分项通过，但首次BMS个人622.113ms超300、原PID1309440 Exit1，原false / 报告 / JSONL / 日志保留，尚未到原生、120秒 / 1,800秒或两新空恢复。只读诊断六条件COUNT实际均COVERING、完整内容一致，缓存函数24～38ms不解释原首HTTP。细节和actual来源只取[外部验证](../../../../oms-server/oms-backend/doc_md/other/oms-player-site-verification-20261005.md#新索引全量首读仍失败2026-10-06)，生产仍b520，无新Windows构建 / 包或真人P/C签收。

## 2026-10-06：外部玩家统计与 OpenLR2 软件门投影

仅同步客户端P3-IR四件套和诊断记忆，客户端运行源码仍为 `234a9ff39654cdc30f3d5661cb6a9bf69bb90db6`；原账号适配6bc / 多来源b7来源和原软件日期保留，后续文档HEAD `f05d` 不当新runtime。用户从当前F:/oms经VS Code非调试启动验收原登录 / 个人页、窗口焦点 / 长名、原待交 / UUID / owner、实服分页与网页一致；这些与P/C真人仍未签收。无新构建、Windows发行包、publish、额外安装或生产部署。

OpenR4实际双架构软件HTTP与非空容器消费通过，来源 `3abf9aa3741559f2f6fad310429b5ec9a490f349`、固定SDK v260915 / `c7f1da3e33c6b367bfda068b72d915b6995cf3ae`；SDK SHA256 `59784c97c0d39800de4c17ce3b1a4b5f4df5a523d4a7ff726a67587f69ca1dcf`。专用软件Host SHA不同于formal，仅证明同业务源码 / 固定SDK / 同工具链的专用软件探针。准确[R4报告](../../../artifacts/oms-player-site-20261005/open-nonempty-native-gate/executions/20261005T224112Z-95b17e0972/report.json)与[软件构建record](../../../artifacts/oms-player-site-20261005/open-nonempty-native-gate/runs/20261005T220917Z-6280e6aa/build-record.json)不与25d后续正式构建混源。

每架构83个真实隔离HTTP请求：24次合成交分、50次原生GET、6次单谱元数据、3次本人；完整同谱1,002合成身份 / 本人共享名次1,002 / SDK Top999，21统计与未知BP保留，5K / 7K / 14K各longnote presence 0 / 1共六组。较高EX / 同灯保留旧灯观察，较低EX / 更高灯独立改善，状态ID、原生身份及逐局数守恒；26次缓存回读无新增请求是按精确方法 / 路径总量的推断。正式DLL / 固定真实EXE的非空STL ABI、标准LN解析、原生UI、线程、断线未签；原r1 / r2工具入口失败及r3同灯载体预期错误保留，软件门不签P/C。

新候选 `25d32397c330-37f05e2ca369` 来源Backend `25d32397c330090fe7e6588938bd558d884bfa89` / Web `37f05e2ca3690c5ba6008862121aa5038864f92b`。[共享主机r7](../../../artifacts/oms-player-site-20261005/host-player-report-r7.json)两玩法1,000 / 100,000不同最佳 completed / passed 均true：个人三路径十请求含首次 / p95≤300ms，玩家榜≤1秒。100,000规模BMS三个人页p95为138.090 / 52.387 / 46.825ms，mania为79.907 / 48.437 / 50.945ms，最慢玩家榜437.533ms；实际loopback网络 / 源码 / PID、500MiB / 150%预算、无OOM / 进程与主机swap、共享余量≥512MiB和schema3往返保持。

样本53合成账号，不签近三万人口、1,800秒或千万级档案；根正在运行独立新人口 / 写读重叠 / 两空恢复增量门，当前尚未最终完成。生产仍b520已部署待验收，新完整玩家站候选已准备但未部署；旧3ab独立门和原空间false保留实际来源 / 失败，补账单独记录，正式复用和新增门边界取[共同约束](../../../../oms-server/dev_bridge_md/doc_md/subline/oms-player-site/constraints.md#2026-10-06-本人名次纯读取修订与差异验收)。

后续产品取舍记为地力评级 /Walkure后置，PP优先但规则与来源资格独立讨论后正式采用；现有收录 /通关 /mania累计指标不标PP。PSCore普通Command ACL、WinPS5继承Core模块路径及EncodedCommand三十秒超时只进入技术记忆；原shell失败发生在app创建前，不当业务故障。根执行的client-docs-r9.log记录文档199 / 链接2017 / 锚点310 / 记忆125及workspace124 / 930通过，git diff --check通过；原通用警告保留。本次将STATUS新增细节转入历史，精简后的复检待根执行，未重跑产品或更新真人日期。

## 2026-10-05：完整玩家网站采用与 mania 六类判定

按后续用户要求采用实际 osu-web 的谱面 / 个人 / 排行完整路径，批准两 BMS 源与 Sayobot 网页原包获取，地力后置、BMS PP另议；共同合同与实施门在外部玩家网站专项。客户端只修本人详情对 mania Ok 错套 EMPTY POOR / 漏 Meh 的展示，真实 factory / Create focused Release 11/11，原 BMS 五类、保存、UUID及owner不改；软件命令和未完门见[本次记录](../../other/OMS_PLAYER_SITE_20261005.md)。当前新网站实施中，旧生产版和 P/C / 真人待验收不提升，无Windows发行物。

## 2026-10-05：实际 osu-web 试运行与原账号真人路径

当时采用osu-web设计的旧参考站`b520bcb99015-5d0531c22423` / schema3已部署待验收，最小profile与对应公开源码、同账户网页入口通过服务 / 软件及公开门；全量主机、两空恢复、完整F盘保全 / 补账、旧schema3往返和新日备份已过。这是旧参考站历史，不是2026-10-08原Laravel / Blade / React官网发布。只更新外部来源与剩余门，不重跑未改客户端产品或生成Windows包。详细失败、源码身份、盘账、维护 / 回退及当时浏览器 / 窄屏限制取[外部历史核验](../../../../websites/oms-website/doc_md/other/osu-web-lazer-account-verification-20261005.md)。用户从F:/oms非调试启动原账号 / 个人页，真实新局 / 原UUID待交 / 换账号 / 实服分页与网页对照、P/C当时均待，不由此新签当前真人。

## 2026-10-05：原登录和个人页复用

按用户采用复用 ToolbarUserButton / LoginOverlay / LoginPanel / LoginForm 与 UserProfileOverlay / ProfileHeader / 原分页和内容容器。原账号窗口主动设置服务、启用、登录 / 注册，已登录菜单提供本人个人页 / 补交 / 连接 / 退出；奖杯只读榜并链接原窗口。个人页读取当前账号真实 UUID 新局与灯 / 判定，提供原服务分页、同条件 / 参考榜和无凭据网页外链。默认空地址与旧 OnlineFeaturesEnabled=false、原待交和保存归属合同不变。

集中命令为 `. ./UseDevelopmentStorage.ps1` 后 `dotnet test osu.Game.Tests/osu.Game.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~OmsIr|FullyQualifiedName~OmsAccount|FullyQualifiedName~TestSceneLoginOverlay|FullyQualifiedName~TestSceneToolbarUserButton|FullyQualifiedName~TestSceneUserProfileHeader|FullyQualifiedName~TestSceneUserProfileOverlay' --logger 'trx;LogFileName=client-account-r7.trx' --results-directory F:/oms/artifacts/oms-osu-web-lazer-account-20261005 -v minimal`，64/64 通过。Desktop `dotnet build osu.Desktop.slnf -c Release --no-restore -m:1 -p:GenerateFullPaths=true -v minimal` 成功，两项未改 BMS 测试警告保留。root 串行协调，未制作 Windows 发行包。

r1/r2 缺 Containers import，r3 验收读取 setter-only TextFlowContainer.Text，均编译失败；r4/r5/r6 各 63/64，关闭 / 迟到场景未过，原日志和 TRX 不改写。场景注册步骤的实例方法组提前捕获了上一轮窗口，改为执行时读取当前字段，并明确 Visible→Hidden 后取消 / 释放响应，r7 保留原安全断言通过。Service 在 await 登录响应解析后、发布凭据和身份前复核实际取消，不把关闭窗口后的迟到响应保存为成功。软件门与首次失败范围分开，不因脚本改正代签真实 UI；VS Code 非调试长名 / 焦点 / 实服分页、网页同账号与 P/C 仍待。

## 2026-10-05：外部多来源发布待验收与维护收尾

外部最终同制品/实际网络、全量共享主机/两空恢复/WAL/补账后，服务与网页01:41:04（UTC+8）发布ecca50eab82c-09d7ffdf4bbb/schema3，全量公开历史和五插件可按需使用；公开HTTP/旧IR社区/双站/全部资产和首份正式日备份受保护F盘完整核验通过。详细执行证据取外部Backend/Dev Bridge，不用旧十万条或SDK软件代签真人。

当前“已部署待验收”，OMS产品源码仍b7d0f74d；本次同步外部水位、P先导/C完整真人路径、串行维护/每周外取/增长/保全schema3回退。公开浏览器初次超时保留，随后实际匿名来源切换、首/第二/尾页、深链/同条件空范围及桌面/390px通过；两条检查断言纠正留证。公开账号/密钥/本人、DPI、用户VS Code非调试OMS、原待交/账号/断网、ED7K和全部固定宿主/玩法/原生UI/ABI仍待；无新客户端构建或Windows发行包。记忆补Windows O_TEXT字节写收据截坏JSON的实际故障：修O_BINARY后重新完整核对/独立解析，工具退出码不替代有效收据。

统一执行者文档门通过：198Markdown/2002相对链接/305锚点/125记忆wiki链，外部110文档/739链接与7来源/20事实/11待复核，六仓diff通过；原checksum/通用路径提示保留。来源和产品验证日期未刷新，旧未提交工作保全，按已授权范围选择性提交/推送。

## 2026-10-04：多来源正式采用与客户端查询

承接外部 Dev Bridge 修订 3 的 D01～D09 审查与正式合同，客户端增加当前 BMS 原谱 / 搜索目录直达、多来源参考与主动同条件查询。全部、单 / 多与空来源由服务作用于完整候选集合；保留独立灯、旧同名身份、未收录字段和三类记录语义。有效会话的 v2 本人查询保持原 Bearer / v1 刷新边界，mania 与本人逐局历史仍沿 v1；账号、选谱和来源变化取消旧范围，迟到响应不能重新显示。

M1 不改客户端原待交或玩法代码；服务采用真实规则 Mod 字段一致性，保留原 UUID / 账号 / body，JD 与辅助视觉参数仍拒绝。新增 C# 导出经原生录制初始化、结果准备与保存字段 clone，覆盖实际规则轴、LR2 / LR2G 五轴和 GAS 默认 / 显式 / 下限钳制；默认 GAS settings 仍空，显式原枚举以整数保留，有效规则轴不反写原设置。OMS 灯 family 含最大 EX，直接显示服务 `rule_label`；外部和历史未知灯不造跨条件最佳。

首轮场景在无输入目录查询处失败；诊断记录出现 login request1 与 read-start，但没有第二次 HTTP / response-ready，证伪滚动或遮罩猜测。搜索 `new Bindable<string>()` 默认 null，在 `query.Length` 进入网络前失败，finally 仅恢复按钮；改为内部 `string.Empty` 不变量后原行为断言完整通过，临时 Console 输出已移除。失败日志 / TRX 全部保留，没有以删断言或宽泛 catch 放过。

集中执行者每个开发 shell 先运行 `UseDevelopmentStorage.ps1`，按当前源串行 Release 复编 / 验证：

- `osu.Game.Tests/osu.Game.Tests.csproj`，filter `FullyQualifiedName~OmsIrServiceTests|FullyQualifiedName~TestSceneOmsIrOverlay`：32/32；包含 Service 30 项和场景构造 / 行为 2 项。
- `osu.Game.Rulesets.Bms.Tests/osu.Game.Rulesets.Bms.Tests.csproj`，filter `FullyQualifiedName~BmsOmsIrSubmissionTest`：27/27；原 `OMS_IR_CONTRACT_FIXTURE_DIRECTORY` 指向 F 盘证据目录，导出 18 份合成 JSON，其中新增 17 份。

输出为 `artifacts/oms-ir-multisource-20261004/oms-focused-final.log`、`oms-ir-focused-final.trx`、`bms-ir-contract.log`、`bms-ir-contract.trx` 与 `m1-client-payloads/`；BMS 编译保留其他文件的 CS8600 / CA2007 警告。未生成发行包、publish 或额外安装副本；未签收真人游玩、设备体验、全量主机 / 恢复及目标宿主矩阵，P/C 仍取各正式门。文档 / 记忆同步不代替这些门。

## 2026-10-04：专项进度、文档与记忆健康同步

核对 OMS、Dev Bridge、Backend、Website、Client Bridge 的当前分支/在线跟踪与已有 diff，保全外部既有治理和 Website assets 修改。统一提案修订 2 只校正职责/入口：现行 v1 已试运行、多来源 D01～D09 待正式审查、M0～M8 未实施、先导 P/完整 C 与真人门分别保留。补齐各仓投影，退出已完成的社区收尾待办；旧公网浏览器超时与后续匿名 IR 就绪只读证据分开。

记忆按权威/来源时效、最终保存、凭据队列、构建运行、多源取证分组，纠正旧静态提交被误读为当前 HEAD，保留必要排错地雷，不另立进度或合同。产品/字段采用合同未扩展，原来源日期、事实登记和未复核水位保持；没有读取历史原库、改产品代码、部署、重跑产品测试或制作发行包。文档与健康检查结果见[状态](DEVELOPMENT_STATUS.md#文档治理验证)，长期输出在 `artifacts/oms-ir-doc-sync-20261004/`；后续执行 prompt 仅在对话交付，不入库。

## 2026-10-04：多播放器接入与历史榜详细规划

按用户先规划、随后另做审查的要求，在外部 Dev Bridge 调研区形成唯一详细提案，并在本线维护[客户端执行投影](DEVELOPMENT_PLAN.md#多播放器与-lr2-历史榜实施)。包含先导/完整终点、三类记录、真自由混榜/独立灯、旧身份与隐私语义、现有 OMS LR2/LR2G 接收缺口、第三方最佳状态/原生榜、全量容量/恢复和具名验收。仅文档与静态/既有汇总证据，没有重新扫描原库、改产品代码、导入/上传、部署或打包；当时正式审查未完成，产品门和人工日期不提升。

仅文档验证：`CheckDocumentation.ps1` 通过（198 Markdown、1965 相对链接、284 锚点、125 memory 链）；跨工作区文档检查通过（104 文档、574 本地链接，既有来源待复核状态不提升），`git diff --check` 通过。首轮 PLAN 的“本轮”话术触发规则拒绝，改为稳定的审查采纳 gate 后通过；公开/通用路径和旧制品指纹警告保留，未改检查脚本、未重跑产品或设备验证。完整输出留 `artifacts/oms-ir-multisource-plan-20261004/`。

## 2026-10-03：纠正实机验收与发行构建范围

用户明确日常通过 VS Code 非调试启动验收，发行构建自行执行；不再把真实环境验收解释为 agent 需要打包。清理误生成的本轮 ZIP、publish、两个启动程序副本及字体 / shader 缓存共 2336846647 字节（约 2.18 GiB），保留原有日志、存档、恢复备份和制品清单。既有启动结果保留历史事实，当前入口与协作约定已改为 VS Code；线上 IR 不受此本地清理影响。

## 2026-10-03：完整候选与交付收尾

官方完整 Windows 候选绑定 clean `63f50c7`，ZIP 与 fresh publish 载荷逐项一致；便携首次、自定义根、损坏工作副本恢复及同包覆盖后四次实际启动、保存位置与正常退出通过。首次生产一致备份已外取并核对散列；客户端默认仍空地址 / 关闭 IR。NuGet 系统代理 TLS EOF 的当前进程绕行方式进入诊断记忆，失败记录保留，TLS / 签名验证不变。公网浏览器控制连接超时与真实游玩、独立账户非便携、跨版本及既有设备 / 皮肤门保留，证据归[发布记录](../../other/OMS_IR_CLIENT_RELEASE_20261003.md)。

## 2026-10-03：保存后交分与公网试运行

按用户继续授权实现独立端内入口、最终保存后交分、Windows 凭据、持久待交及原账号恢复；不启用旧在线总开关或默认地址。修复 BMS 可玩谱 clone 空身份、Normal 完整结算与 FAILED 点灯语义、异常设置 / 队列恢复、响应体中断与凭据删除失败后的重登边界。真实 Player / Realm 软件场景和两规则提交适配通过，公网接收未改字段的 C# 合成导出、同局去重、榜 / 本人记录及会话边界通过。

真实主机首轮容量因历史全行排序与灯查询失败，索引 / 查询修复后复测通过；两次空目录恢复与未 checkpoint WAL 会话撤销通过。部署独立 loopback 服务和 OMS 站点 IR include，日备份已启用，原官网 / 个人主页仍 200；真实游玩及此前设备 / 皮肤 / 发行门保留。具体测试、指标、运行限制及证据归[状态](DEVELOPMENT_STATUS.md)与[客户端发布记录](../../other/OMS_IR_CLIENT_RELEASE_20261003.md)。

## 2026-10-03：授权规划与首轮开工

用户确认 50 人、按需服务，并授权详细规划到闭环和按规划开工。取得固定 osu-web 源码并对依赖 / BMS 做评估后，采用独立 FastAPI / SQLite 小型 IR；新建 IR0–IR4 计划和客户端约束，保留默认离线、空 endpoint 及原 Phase 1.x 设备 / 皮肤 / 发行门。

客户端本轮仅静态复核和文档同步，服务 / 网页在原服务器工作区实施；后续验证结论归[状态](DEVELOPMENT_STATUS.md)，不把 fixture、接口通过或网页读榜写成端内已交分。

完成首个本地服务 / 网页闭环，真实账号、成绩接收与查询、同局去重、重启、一致备份空目录恢复及双标签会话验证通过。更新当前门与下一客户端接入动作，保留生产、容量和真实端内门；最终命令与证据归外部 IR1 报告及本线状态。
