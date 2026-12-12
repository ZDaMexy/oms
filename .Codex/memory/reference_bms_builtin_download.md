---
name: reference_bms_builtin_download
description: P1-A 公共 BMS 下载、表等级、归档预算/CRC/释放、首次完成旧快照与精确选歌地雷
metadata:
  node_type: memory
  type: reference
---

当前能力与剩余验收见 [P1-A STATUS](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md)，唯一产品合同见 [第三方 BMS 浏览下载](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#第三方-bms-浏览下载)。这里保留接入时已复现的诊断线索，不把两源窄例外扩成全局联网许可。

## 浏览入口与 UI 生命周期

- Framework `ToggleVisibility()` 直接改变 `State`，不会经过 `Show()/Hide()` 重写。网络启动、隐藏取消与 revision 必须订阅 State，并在 LoadComplete replay 当前值；只重写 Show 会出现主菜单打开空页、没有来源请求。
- MainMenu 比异步下载 overlay 更早注入；可选 overlay 参数可能永远缓存 null。三个入口通过游戏当前实例的 `waitForReady`，不能捕获早期空值。
- 下载按钮绑定 `Action` 会改变 `Enabled`。先禁用再赋下载动作，会让缺包、.bmson 和不支持的键数重新可点。`ShowDownload` 对不可下载项传 `null`，改选后重新赋实际动作。用 `TestKnownUnsupportedChartExplainsAvailability` 核对禁用时点击无请求、同卡切回可用难度后能下载，再核本地谱和进行中任务各自能打开或取消。
- 全屏 Loading 层只用于清空结果的初次查询。追加页保留卡片操作，只禁用加载更多；单测在下一页回应挂起时点击实际下载按钮，避免已有结果仍被等待层吞掉输入。
- `OsuGameTestScene`的步骤执行时才创建新Game；看似依赖注入错误也可能是注册步骤时捕获了旧overlay，统一按[步骤捕获诊断](reference_build_and_test.md#测试宿主与产物)核对实例。
- 旧 Toolbar 在 Children 后用 Concat 追加下载按钮，曾把入口放到通知右侧；诊断应核实际子节点顺序及坐标。当前只核唯一谱面列表按钮在音乐、时钟、通知之前，不据旧修复再次新增下载入口。
- BeatmapCardContent展开区超出主卡，父级masking / 后续卡片 / 末排空间会裁切并吞输入；大卡外层Height、BodyHeight和dropdown起点须同步。BMS末卡复现还来自两个overlay的initializer重设Margin，只保留Bottom而抹掉共享网格Top=15默认值；Update仅计算横向Padding。保留共同边距，并用跨行 / 末卡真实坐标核输入。BeatmapCardIconButton加载强制RelativeSizeAxes=Both，需固定动作槽；显示行为取[P1-A合同](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#谱面列表展示与来源能力)。
- `OsuAnimatedButton` 构造器在 Content 放入悬停层，子类再赋值 Children 会清除并释放它。追加难度行用 AddRange 保留。
- 两种玩法共用封面读取与owner；慢图筛选重建、同URL未完成查询、单卡取消和退出清理的独有诊断见[共享封面记忆](reference_mania_sayobot_download.md#共享封面读取与退出)，不在两份叶子复制。
- BasicSearchTextBox继承SearchTextBox的AllowCommit=false；只订阅OnCommit不会触发回车重试。拥有提交动作的子类显式开启AllowCommit，保留原IME处理。ShowMoreButton的文字在加载时才创建，设置Text要等LoadComplete；其点击会开启IsLoading，查询成功/失败须主动结束。
- 真鼠标Click可在下一次update才触发下载动作，同一探针step立即捕获GetTask可能得到旧null；等待任务实际登记再读取，不把探针捕获时序错误当成按钮失效。桌面两源以源页签、表/等级菜单和动作的真实鼠标输入核对。

- 固定模式的来源控件若无条件BindTo全局来源，隐藏header会同步不属本模式的值，晚挂载还可能反写当前来源。来源行只同步所属模式，模式控件从全局来源投影；基类构造器虚调用CreateFilter，所属来源item集合要在派生构造体中收窄。

- 仅在晚挂载回调隐藏旧overlay会残留旧模式来源；提前隐藏后，改选须保留有效导航回调，并把等待视作列表已打开，使再次点击入口能关闭。用held mount / 真实关闭与迟到零查询核对，行为取[P3-IR合同](../../doc_md/subline/P3-IR/TECHNICAL_CONSTRAINTS.md#原生在线服务边界2026-10-12)。

## 完整表等级与包身份

- Ginger `table/selectDataList` 最高100条一页，不能请求大pageSize便把单页当完整表。完整读取后才发布等级；headerID、每页数量、总数/页数要一致，共享JSON预算避免每页限额无限累加。两源资料是独立快照，不能跨源补齐；当时Satellite的不同条目数见[完整表取证](../../doc_md/other/BMS_DOWNLOAD_FILTERS_20261001.md)，不作为当前站点数量。
- Ginger levelOrders 可能为空或仅逗号/空格；仅这些空顺序声明忽略。实际条目level原文保留，616 level/level_order允许字符串或JSON数字；先遵循明确声明，再追加完整表首次出现的其它等级。作者playLevel不是表等级。真实空等级与“全部等级”的UI值分开；Dropdown.Current.Disabled会禁止程序改值，更新Items/Value前先解除，再按可用状态锁定。
- 616 /tables 的 diff_table_url 才是查询用原始表URL，diff_table_full_local_url 是站内镜像header，data_url相对镜像解析；不要把姜站的原始引用URL当616表ID。只读站内HTTPS镜像，不因缺镜像回落未授权原站。
- Ginger表数据行的id/songID不是资源包id。按表内精确MD5调用files/package解析canonical id，才能与目录浏览共用同一下载任务；只保留匹配MD5，避免同包其它等级混回卡片。616同样沿hash→实际song_url身份，未收录/缺包保留表资料且不可下载。
- 表与等级读取消独立于查询，切源/表和隐藏均取消；发布同时核对token、来源及表。切表先清旧等级和完整资料，禁止迟到的旧表把新等级换回。读取失败在等级栏明确显示，搜索按钮手动重试，不循环读取或把半表当成功。
- 实站桌面探针读完整Ginger表可能超过Framework默认单个Until步骤10秒。诊断可仅对该独立进程设置OSU_TESTS_NO_TIMEOUT=1，同时保留ExactVisualTestGame的120秒整体watchdog及外层截止；不改变产品网络期限。控件Text.ToString返回fallback文字，画面已中文也可能仍是Download。中文提示检查须对可见组件使用游戏当前LocalisationManager.GetLocalisedString，而非对fallback字符串断言中文；这证明所选语言解析与可见性，不代替实际字形截图。不能把测试读文本方式错误当作生产功能失败。

## 来源与包格式

- 616 `song_name` 是显示名称，不带包扩展名；暂存固定名称，交给实际 ZIP/RAR/7z 签名识别。不能依据该名称选解压器或拼下载 URL。
- 616 `/preview` 返回原谱字节，`song_preview_url` 是外部看谱链接，都不是音乐试听。Ginger `shardMD5` 也不是目标谱面或压缩包校验值。
- Ginger 已知文件名/键数可提前提示不支持；616 缺资料时用实际原 MD5 与 classic 解码判断，不从标题猜键数。只有实际入库身份能显示可玩。

## 归档输入与释放诊断

- SharpCompress0.39时期，ZIP OpenEntryStream不支持method时抛NotSupportedException而非ArchiveException。真实manager曾Completion fault却仍停Importing、无法同包重试、Dispose再抛；输入和任务收尾须联合验证。异常只在归档边界转换，不扩大manager捕获；原身份见[10月2日修复](../../doc_md/other/BEATMAP_DOWNLOAD_FIXES_20261002.md)，升级后的类型和回归取[依赖迁移](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-22客户端依赖安全修复接入)，不能照搬旧版本的异常分类。
- SharpCompress ZIP流及.NET ZipArchiveEntry.Open都不能代替本链CRC核对；目标谱MD5无法证明音频/图片完整。SharpCompress打开条目会以local头替换central头，合法data descriptor的local size/CRC可为0，须在Open之前保存central声明再比实际读取。用非seekable writer生成合法descriptor正例，并翻转stored资源单字节作坏包反例。
- 0.39的坏输入还曾以Zlib/Zstd、内部LZMA异常及RAR/BZip2/XZ/LzmaStream/7z特定throw site报告。保留具名红身份；库升级后重新核对异常类型所属程序集及TargetSite声明类/方法，不把旧site清单当永久allowlist。新版LZMA provider的`ArgumentException`还须核`ParamName=context`，不能全接ArgumentException、InvalidOperation或NotImplemented来遮住程序错误。
- 新版non-solid RAR不能沿所有archive统一`ExtractAllEntries()`：须把探测后的原流回到0再走`ReaderFactory.OpenReader`，solid RAR/7z仍用archive reader。文件可识别不证明当前入口能读全部条目，迁移须保留真实RAR内容/长度及取消释放回归，见上述依赖迁移记录。
- RAR/7z的EntryStream.Dispose在未到EOF且reader未取消时会SkipEntry，导致预算拒绝或取消后的收尾继续展开。提取catch必须在using入流作用域内先reader.Cancel再rethrow，正常EOF不取消。独立计数探针证明先读1字节后普通Dispose又消费72字节，Cancel后为0；它是库释放语义实验，不是生产解压量测量。底层MemoryStream.Position可在首读时已因缓冲到末尾，不能拿它证明没有继续消费。见[修复记录](../../doc_md/other/BEATMAP_DOWNLOAD_FIXES_20261002.md)。
- 条目预算不限制单路径展开出的隐式前缀；路径长度/深度须在Split及累计字符串前限制。谱文本后续全文复制/解码也不能沿用资源GiB预算：原8MiB填充谱累计分配约76MB，该数字不是峰值。下载预算需验证声明与实际读取、全部classic扩展及合计谱文本；用有界流式素材证明拒绝，不执行GiB内存耗尽，也不为下载改变普通目录解码合同。

## 失败反馈与任务收尾

- 表目录与选中表资料是两次独立读取；目录503后并无选中表，Header.Retry仅读等级/歌曲无法恢复目录。实际鼠标/Enter需核对目录请求、恢复选项、迟到回应及独立提示；歌曲成功不能清掉目录故障。新增错误文案仍用单行组件时，须在受控内容区宽度下检查文字边界，不把中文或英文长提示截在内容区外。
- BMS与Sayobot已处理失败都沿Network/默认Verbose保留完整异常，由页面/本地化任务通知承接。仅把Logger.Error的target改Network仍会转发英文系统诊断；Debug默认可能不留日志。用真实游戏转发器核对本来源无双提示并正向核对完整LogEntry，不能把其它迟到诊断算作下载重复提示。
- `InvalidDataException` 直接继承 SystemException，不属于 IOException；坏 JSON/归档的可恢复失败必须明确列入对应边界，否则任务/UI 异步方法会异常退出而没有失败状态。
- 在任务集合锁内登记 Completion，终态在释放流、独占暂存和队列资源后发布；退出先 cancel + join，再释放 Realm。否则可能漏等任务或让重试替换仍在收尾的所有者。

## 入库完成与精确导航

- Realm LINQ 不支持本链 `Ruleset.ShortName` 嵌套属性比较。沿既有字符串 RQL 查询；`BeatmapManager.QueryBeatmap` 已返回 detached BeatmapInfo，不能再当 Live 调用 PerformRead。
- 后台 importer 已提交而 update Realm 尚未推进时，通知可先报成功；卡片当次查不到本地目标，Completed 会落入已有任务的Retry分支，后续 Realm通知不自动重刷卡片。BMS/mania均在完成回调、刷新现有卡片前同步当前Realm，再沿原可用查询判定；不靠历史Imported直接显示Open，也不在进度帧或全局查询增加刷新。回归在单AddStep内固定旧快照、限时等待真实任务，再调用公有overlay.UpdateSubTree只执行页面完成更新；Drawable.Scheduler是protected，不能直接从测试访问。必须断言一次请求直接Open及原Guid稳定，另测后台删除/不可用与旧通知拒绝。仅关页重开会掩盖此时序。
- 打开选中的原谱用实际持久化 GUID，导航最终回调重新查询可用记录；旧 PresentBeatmap(set, predicate) 会在不命中时回落其它难度，不满足精确选歌。实际 Player 期间只通知，不自动切歌或借完成点击退出游玩。
- 精确选歌必须等 carousel 初次呈现、过滤完成与选择 debounce 后再核对 GUID。真实多谱包暴露两条初始化竞态：先推荐再重映射 GroupedBeatmap 会因旧/null 分组换难度；明确 Present 后 FilterControl 又把 None 改为 DifficultyTable，criteriaChanged 根组重置会清空目标。推荐前按原 GUID 重映射，明确跳转的首次呈现窗口跳过根组 reset；正常进入/用户后续改组继续原合同。主菜单 LoadComplete 要向选歌传递明确目标；等待过滤或 Realm 新项通知时保留目标 GroupedBeatmap，不能后来覆盖玩家手动选择。
- 原 fixture 只选 ANOTHER，恰与自动推荐一致，会掩盖上述换歌。正反目标都要检查，并核对 carousel 与全局选择一致；单纯把对象复制成 Clone 不能复现此问题，CheckModelEquality 已有 BeatmapInfo GUID override。下载打开明确选原生 BMS，不能沿当前 mania 的转谱显示保持模式。
- RealmAccess 会创建空 `files/` 目录。直接 chartbms 验证应检查没有 blob、RealmFile 或 set.Files 引用，不能仅以目录存在判定误走通用存储。
