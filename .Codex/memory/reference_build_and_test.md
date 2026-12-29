---
name: reference-build-and-test
description: OMS 构建、formatter、测试宿主和环境误判的诊断召回
metadata:
  node_type: memory
  type: reference
---

# 构建与测试召回

执行入口见 [AGENTS](../../AGENTS.md#并行与验证协调)；范围按[主线验收矩阵](../../doc_md/mainline/DEVELOPMENT_PLAN.md#改动验收矩阵)和 owning 合同。当前结果从主线 STATUS 路由，历史按所属 CHANGELOG 查询。

## 测试宿主与产物

- `GC.GetAllocatedBytesForCurrentThread()` 发生单次跳变时，同一窗口的 `GC.CollectionCount` 没变也不能排除更早开始的后台回收。用相同存活集、计时前不同分配量的空循环做对照，再插入已知大小的对象核对检出。输入专项复用[已有测量入口](../../osu.Game.Rulesets.Bms.Tests/InputPerformance.cs)，勿把准备阶段的回收带到实际游玩。见[复现记录](../../doc_md/subline/P1-B/CHANGELOG.md#2026-12-15-输入稳态测量)。

- NUnit 4.6.1 在非游戏线程也安装 `SafeSynchronizationContext`。临时 Realm 若在这里登记原生调度器，关闭后队列仍可能进入 `scheduler_invoke_function`，直接使测试宿主以 `0xC0000005` 中止。注册订阅的游戏 Update 线程保留自身调度器，短生命周期后台 Realm 创建时暂时清除环境上下文。首次失败可用 `dotnet test --blame` 定位最后启动的夹具，逐项从实际 Realm 与测试宿主验证。见[十一月接续](../../doc_md/mainline/CHANGELOG.md#2026-11-25-osulazer-十一月底座接续)。

- `osu.sln` 和 `osu.Desktop.slnf` 都不含 Core 测试工程。新建 `--artifacts-path` 后，桌面编译能产出两套玩法测试，但 Core 用 `--no-build` 可能退出 0、日志为空且没有 TRX。已有输出目录还可能静默复用旧 DLL。先查本次构建日志中是否有 `osu.Game.Tests ->`，缺少时按[独立工程入口](../../AGENTS.md#常用工程与命令)重跑，确认指定用例出现在本次结果中。

- 跨目标框架升级后，同一个 `bin` 可并存历史测试产物、现行产物和仍在使用的旧便携资料。判定清理范围前，先读取正常启动入口及 `data/storage.ini` 的实际指向，再用测试工程的目标框架和现行产物定位可再生输出。十一月切换实例见[开发环境](../../doc_md/mainline/DEVELOPMENT_STATUS.md#工作区与开发环境)。

- 清理后核对目标残留时，`UseDevelopmentStorage.ps1`会重新创建已配置的缓存空目录；路径存在不代表旧内容残留。按原清单条目、实际内容与执行回执核对，不能因此重删共享缓存。实例取[空间回收记录](../../doc_md/mainline/CHANGELOG.md#2026-10-29工作区空间清查与待执行回收)。

- `AddStep`/`AddUntilStep`注册时就会求描述、参数和method group；后续步骤才赋值的字段仍是null或上一实例。`AddStep(..., overlay.Hide)`会捕获旧overlay，跨实例动作须用lambda在执行时读取。固定预期从scenario或Program已初始化的`CaptureSettings.Current`取得，需等执行才可观察的状态用委托；不能用空值回退或删除真实模式/publication断言掩盖时序。具体来源见[P1-A收尾记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-29omni候选核验收尾与停止推进)与[Standard取景工具](../../tools/StandardSkinCapture/README.md)。
- 调速夹具只解析白/黑键还不足以演奏实际谱面，须按全部真实计分lane解析binding；不能为了通过删掉第7键音符。原失败与修后范围见上述P1-A收尾记录。

- OSR往返的`Statistics`不能按字典键集合直接等同：生产`LegacyReplaySoloScoreInfo.FromScore`明确省略零计数。比较两侧所有key并集的实际次数，缺项按该格式的0计，同时保留EX/Combo/Clear/读谱及真实Replay核对；不能删除非零项或修改解码成绩迎合断言。私有整曲失败及修正取[P1-A实谱记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-29omni实谱整曲与回放)。

- `BmsReplayRecorder`在`EndRecording()`才把读谱timeline回写ScoreInfo；开场直接检查该字段为空不能判为录制丢失。实际验收应在自然开始后产生真实输入、自然Results后读取，再由ScoreManager导出实际OSR核对；保留过早读取的失败，见[CURRENT修正记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-29current-hi-speed前导零)。

- `ClockBackedTestWorkingBeatmap.TrackVirtualManual`挂在真实AudioManager时，即使Rate=0，音频Update仍会读改写`accumulated`。Update线程直接Seek可被该旧值覆写，使一次跳时后的整个主时钟停在0；`SeekAsync`也是同步包装。测试先捕获source/offset，再经公开`GameHost.AudioThread.Scheduler`串行跳时，保留真实`OnSeek`区别与业务断言；`IAudioChannel.EnqueueAction`是framework内部成员，不可外调。日志未含source快照时，不宣称已唯一重放历史交错。见[P1-A取证](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-20选曲与皮肤遗留软件问题收尾)。

- ruleset测试中的`osu.Game.Tests.Visual`基础类型来自Game内共享测试支撑，不表示它们引用Core测试程序集。跨两玩法共用取景代码应显式link同一internal测试源码，不为此新增生产依赖；Core单独编译成功不能证明BMS/mania能引用该helper。
- `osu.Game` 是library，历史曾因NUnit test scene被C# Dev Kit误认作test project，缺runtimeconfig、当时的AutoMapper及测试平台程序集。诊断须使用真实core/BMS/mania测试工程，不为这个红节点复制依赖或改library身份；旧错误里的包名不代表当前仍依赖该库。
- 第三方程序集可通过 deps/runtimeconfig 从 NuGet cache 加载，输出目录没有单独 DLL 不足以证明依赖缺失。
- 缺Test SDK依赖时，`dotnet test --no-restore`可能未发现/执行测试却退出0；须确认实际执行摘要及TRX，修复对应工程依赖后重新编译。具名案例见[TOTAL报告](../../doc_md/other/BMS_TOTAL_RULES_AUDIT_20260922.md#验证状态)。
- NUnit生成的TRX可能将`Counters.notExecuted`写成0，实际`UnitTestResult outcome="NotExecuted"`却有条目；核对逐例outcome及total/executed差，不能只读一个计数就把跳过写成0。真实来源见[复核记录](../../doc_md/mainline/CHANGELOG.md#2026-10-25专项进度与文档记忆复核)，不为复核旧TRX重新执行产品测试。
- 源文件存在也不代表 fixture 已编译。旧 `TestSceneGameplaySampleTriggerSource` 依赖已移除的 OsuRuleset，被工程排除；对它的过滤无匹配不算空击验证。2026-09-30 改用真实转谱 Player 和当前容器用例，具体覆盖与过滤器见[性能记录](../../doc_md/other/GAMEPLAY_PERFORMANCE_20260930.md)。
- `FullyQualifiedName~Skin`是子串匹配，会包含BackgroundDataStoreProcessorTests的skin处理方法。安全迁移前，混合QuickOsz实际只导入3张mania却仍断言12张；载入异常被headless容许后宿主持续空转，日志不增长但CPU消耗不能算测试推进。该旧断言随后已按实际支持内容修正，不能据历史认定现行fixture仍坏。遇新阻塞先保存具名栈并核本次进程，扩大检查的中止不算通过，focused也不代签full。原失败见[Autoplay记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-22autoplay跳转与omni反馈修复)，修正见[依赖迁移](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-22客户端依赖安全修复接入)。
- 混合谱包的修改/删除测试须选实际支持的mania文件；本地改包会清掉online ID，不能让公共helper一律断言原线上ID。`RealmLive`的update-thread快路径也不会自动推进快照；后台更新完成后的测试须刷新当前Realm再核历史元数据；同帧配置重建也一样：Save锁已等待后台提交不等于update读视图推进，重启夹具须刷新复用的Realm视图，日期使用明显不同的固定旧值，避免“相差不到一秒”掩盖读取旧值。具名故障和正确生命周期取[依赖迁移记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-22客户端依赖安全修复接入)。
- 低空闲内存时，按fixture哈希分批也不能保证峰值下降：单个`BmsManagedFolderSelectionProductTest`就包含数百组绘制，宿主可继续增长至约2.6GiB。需核具体worker、系统余量和实际测试名，停止的进程保留为中断；不要反复扩大/重跑无关产品矩阵。导入改动按矩阵走importer focused + Release，若确需全量，再在可用资源内细分该fixture。具名中断与本轮范围见[安全筛查记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-22全工作区安全筛查与本地导入边界)。
- 桌面 `--exact-test` 有三处存储。场景目录若留下 `client.realm`、锁和 `game.ini`，核对内层游戏是否仍挂载。场景开始释放后可能已离开更新线程，不能再移除子对象。游戏隔离目录若只留下 `framework.ini` 和 `input.json`，核对宿主退出时写回配置的顺序。普通桌面宿主另在 AppData，改 TEMP 或 APPDATA 不会重定向 Windows 已解析的特殊目录。
- 本地探针复用 `ExactVisualTestGame.RunIsolated`。要把宿主留在非系统盘，在独立的 `.dev-cache/temp/` 输出中用框架 PortableInstallation，不能指向正式客户端或玩家数据。直接引用 DLL 的工具还要核对 `.deps.json` 中 SQLitePCLRaw 的 core、batteries 和 provider。见[取景与退出实测](../../doc_md/subline/P1-A/CHANGELOG.md#2026-12-15-取景工具与临时存储)。
- ExactVisualTestGame/TestOsuGame 不具备 OsuGameDesktop 缓存的 IHighPerformanceSessionManager。原生宿主会绘图、Player 能完整结束，不代表实际桌面的 GC 会话条件一致；应由真实 PlayerLoader 解析生产服务并记录 IsSessionActive/LatencyMode，不能手工切 GC 模式后冒充产品路径。Window.Raise 也不保证取得 Windows 前台；以逐帧 active 证据区分后台限帧与前台样本，始终后台的整曲只证明运行/结果，不证明前台流畅度。具名误判与保留原样本见[判定与性能深审](../../doc_md/other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md#实机采样方法)。
- 选曲进入真实Player后，converted beatmap的`BeatmapInfo`可能是Converter新建对象；stored ID应核`Player.Score.ScoreInfo`，再分别核实际hash与converted title，不能把两种ID相等作为入曲证明。大作者包的正常异步加载也可能超过小fixture的deadline；保留原超时/ID失败证据，按实际加载和身份修取景，不将夹具预设直接记为产品bug或放松真实选曲断言。
- BMS Start/EFFECT手势属于`BmsSoloPlayer`，普通`ReplayPlayer`与Autoplay回放保持独占输入；不能用直接Trigger绕过回放owner后把每帧空释放当作正常手势故障。游玩操作取景应使用普通Player/无Autoplay。后台host不活动也会释放输入；若无法实际取得焦点，可在隔离软件夹具里显式模拟活动并同时记录观察值与模拟标志，不能冒称真实前台/设备验收。合成谱手动正EX需在到达真实游玩时间的同一个predicate中按键；再加一个50ms step会额外迟到，不能删去正EX断言或改判定窗口来凑通过。过程取[游玩复核](../../doc_md/other/OMNI_GAMEPLAY_CONTROLS_20261025.md)。
- UntilStepButton有固定10秒上限，调大TestScene.TimePerAction不会放宽大型作者包导入期限。opt-in取景可在有120秒外层watchdog的准备step完成导入，再展示设置；不能超时后Dispose尚在写入的Realm。普通ImportTask成功会消费来源归档，取景须先复制可删除输入，不能直接交付作者OSK原件。来源摘要及失败/成功证据见[键数设置记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-19按键数皮肤设置与素材预览)。
- 可回读的TRX/截图不代表原宿主仍可运行。清理后先分清要复跑历史运行时还是当前源码：从[当前清理记录](../../doc_md/mainline/DEVELOPMENT_STATUS.md#工作区与开发环境)找受影响任务的同版本保留映射，补回依赖或从冻结源码重建；不能塞入当前DLL冒充旧环境。beatoraja旧正式展开树即使Lua入口、assets目录和历史完整回执仍在，assets也可能已精简，须先按[来源与恢复说明](../../doc_md/other/BEATORAJA_IIDX_SKINS_20261107.md)补回同字节资产。当前源码则重编对应宿主、测试工程及依赖图，只保留Desktop输出不足以运行Core/BMS/mania测试或作者CLI。比较既有失败须逐项核名称、错误、堆栈与实际程序集，不仅比较总数。
- 隔离取景宿主直接引用测试DLL时，重新build会覆盖手工合并的deps，原生SDL等依赖可能不可达；须从实际当前依赖图重新准备并校验，不按BMS→mania→Game复制顺序认定最新。同名生产DLL须取显式构建成功的拥有工程，核编译引用与最终运行的源/目标摘要；旧Core拒绝新variant018不能靠改包或放宽codec掩盖，来源见[游玩复核](../../doc_md/other/OMNI_GAMEPLAY_CONTROLS_20261025.md)。PowerShell 7.6用`Environment.SetEnvironmentVariable(name,null,Process)`可能留下空串；严格ENV缺省从Env提供器移除。其它具名失败取[Start复核](../../doc_md/other/OMNI_START_OPTIONS_20261024.md#验证与剩余验收)。
- 拥有工程的主DLL和`locale/*.resources.dll`必须一起选取。只覆盖主DLL仍可能混入旧Core-test传递副本；`Current source differs from the private host's compiled reference`须核编译器实际复制的satellite与当前owner摘要，从声明的resources项选同一owner后重新准备，不能放宽一致性检查或盲合其它测试图。保留原deps、准备失败与来源证明；准备通过不等于已启动/验收，具名范围取[P1-A记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-28omniauto状态与最终候选续验)。
- 临时替换旧源码做 before 时，Copy-Item 会保留备份 mtime；若早于已有 DLL，增量 build 可继续复用 after 程序集。替换与恢复都显式更新时间或强制重编译；关键红绿可读取实际输出 DLL 的 PE type/field metadata 验证版本。一次 build exit 0 不证明替换的旧源码已编译，具名误判见[游玩审查](../../doc_md/other/GAMEPLAY_REVIEW_20261019.md)。
- `UseFreshStoragePerRun` 不表示每个测试方法都重建 Realm/目录：固定 framework 复用同一个 scene，依赖创建时才分配根。保存的组合键或未收尾的目录变更会污染后例；失败的视觉步骤又会跳过后置 `TearDownSteps`。随机选择还可能抽到前例故意损坏 owner／缺 ini 的记录，产品正确拒绝而测试无条件等提交；先核候选身份，再局部准备本例完整允许集合，不能因偶发通过就排除该分支。输入审查留有[确定两例红绿](../../doc_md/other/INPUT_SIGNAL_REVIEW_20261021.md#失败定位与有效修后证明)。需明确每例重置与真正兜底责任，不抹 journal 或放宽生产目录校验；其它探针边界见上述游玩审查。
- 固定framework的`UseTestSceneRunner.AfterTest`在NUnit单例`TearDown`之后才执行视觉步骤；单例收尾只能清前例，`RunAfterTest`也可能被失败跳过。末例应在派生fixture的`OneTimeTearDown`中、基类关闭host之前调度Update收尾，并有界等待/传播异常。`Clear(true)`异步Dispose，若join前必须释放holder/lease，使用现有`Remove(child, disposeImmediately:true)`逐个同步释放；不要为夹具改通用runner。具名来源与验证见上述游玩审查。
- framework未加载的Drawable会忽略普通失效传播；直接new Sprite后改四角再读缓存包围盒，不能证明实际裁切失效。几何/绘制边界回归需把组件真实加载到headless场景，先读取初帧再变更并更新，核对屏幕四角和裁切范围；原始失败及修正见[IIDX33记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-18iidx33-游玩皮肤与公共表现能力)。
- 初始关闭的C5内门会使子树暂不执行LoadComplete；等待其Sprite.IsLoaded后才发首次开门输入会形成夹具死锁。先核controller/创建队列/层与fault，再真实开门、等子树加载，随后核`.4→0→.4`的继承颜色。手工PreparedSceneNode还须传真实`ResolvedTexture`；资源variant后写可掩盖漏传，移除variant后才暴露null。具名过程见[Start复核](../../doc_md/other/OMNI_START_OPTIONS_20261024.md)。
- 先前 relevant 范围未覆盖的方法，不能只凭修改日期认定旧失败。`TestRegisterExternalDirectoryWithOnlyNonManiaBeatmapsReturnsNull` 的旧 null 预期与 InvalidDataException 合同冲突，2026-09-30 full 发现后，以恢复原生产 HEAD 并重新编译的具名单项确认基线，再逐字节恢复优化；过程见上述性能记录。该旧名称已退休，现行回归为 `ManiaImportIntegrationTest.TestRegisterExternalDirectoryWithOnlyNonManiaBeatmapsReportsFailure`，验证明确失败、零记录及源文件保全，来源见 [P1-H 扫描记录](../../doc_md/subline/P1-H/CHANGELOG.md#扫描性能与便携日志定位)。复制旧过滤器无匹配不能算通过。

- 隔离DesktopGameHost / ExactVisualTestGame的PNG属于测试资料渲染；设置overlay.RelativeSizeAxes / Width只改变覆盖层内容区，不改变宿主窗口 / DPI。先核尺寸作用对象，不能由“narrow”文件名或实际像素截图推定玩家缩窗和设计已验。正常OMS窗口的lazer体验仍须实际使用反馈，具名误称与范围见[来源勘误](../../../oms-server/oms_client_bridge_md/doc_md/other/oms-beatmap-browser-mode-snapshot-20261012.md#证据范围勘误)。

## formatter 与并发误判

- 本机 `dotnet format --include` 传绝对路径曾成功退出但 report 为 0，漏掉实际 `ENDOFLINE`；从仓库根传 `git diff/ls-files` 的相对路径后才真正命中。检查 report 与已知改动，不以退出码单独证明 include 范围已执行。
- 正常 format 修复过一次也不等于最终 `--verify-no-changes` 通过；C6 最终检查仍检出内部 static readonly 字段与新增 private overload 的 IDE1006。按实际符号修正并重新编译，保留 public overload 名称；不要加 suppression 或把首次 exit 0 当作最终格式证据。
- `dotnet format --include` 曾对新/未跟踪测试误报 `IDE0005`，删去实际使用的 `System.Collections.Generic` / `System.Reflection` 后，`HashSet<>` / `BindingFlags` 编译失败。先核对符号，再以 owning csproj 编译裁决，不能以 formatter 摘要替代编译器。
- solution-level whitespace verify 曾对新测试漏报 `ENDOFLINE`，也曾出现聚合噪声。新/未跟踪文件按 owning csproj 定点校验，修改后重新编译和暂存；`git diff --cached --check` 核对最终字节。
- 共享工程并发 build/test 会争用 `obj`/输出，触发 `CS2012`、`MSB3026`。统一调度或真正隔离输出；冲突那次不算 gate，不靠循环重试掩盖。

## 检查脚本与环境

- Windows同卷移动父目录返回`WinError 5`也可能是其子目录仍有打开句柄，并非ACL错误。先只读取证具体占用；本次可直接移动该子目录到已校验的同卷临时位置，再移动父目录并归回子目录，NTFS身份与完整文件清单保持。不得强关其它进程句柄或默默转成复制/删除；来源/目标、子目录边界或身份不明时停止。实例见[归并记录](../../doc_md/mainline/CHANGELOG.md#2026-10-27oms外置开发目录归并)。
- 作者CLI先独立准备片段，再遍历代表组合；`GameplaySkinRecordedPreparedFrame.vector`越界不能按最后模块标题归为坏素材，组合还带其它默认贡献。该例已收敛至合法共享状态的颜色组合产出零长数组，改用明确分配/逐项计算后通过回归及完整目录；这证明代码修正有效，不证明.NET根因，也不应继续列当前故障。若再现，保留同SHA程序集、choice/布局/clip/帧及Multiply/Add长度，定点通过不代签长跑，不凭相似异常认定旧ArrayBuilder同源。原失败与修正分别取[10月23日](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-23omni默认显示与开场交接修复)与[10月24日](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-24omni持续背景与原版参照边界)。

- `osu.Game` 内新增 `Resources/Textures/` 资源时，`DllResourceStore` 只剥程序集名称，仍保留 `Resources/`。直接加 store 后按 `Textures/` 请求会返回 null；应通过 `NamespacedResourceStore` 接入该目录。控件 `IsLoaded` 和旧启动测试可在缺图时通过，须核实际绘制尺寸或截图。`LogoAnimation` 的 R/G 分别是时间/覆盖率，不能换成普通 RGBA 图；其高亮先于填充绘制，外侧描边才能保留。资源合同见 [品牌资源](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#客户端品牌资源)，失败与修正来源见 [品牌日志](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-13客户端品牌标识专项)。

- Pylance提示大量源文件时，先按目录枚举`.py/.pyi`，缓存 / 验证产物可能含成千依赖文件。工作区`python.analysis.exclude`排除目录扫描，打开或被实际源码导入的文件仍可分析；`ignore`只静音诊断，不能替代排除。区分目录数量、配置验证与重新加载后的实际编辑器结果；本机实例和采用范围取[2026-10-10日志](../../doc_md/mainline/CHANGELOG.md#2026-10-10)。
- 仓库在非系统盘不代表开发零占用系统盘：旧工作副本有独立 bin/obj，默认 NuGet/TEMP 与 Codex 聊天也分开存放。每个新 shell 按 [开发磁盘约束](../../AGENTS.md#开发磁盘约束)加载 `UseDevelopmentStorage.ps1`；进程环境不跨工具调用保留，旧 assets 的绝对 packageFolders 也不会随环境变量自动重写，切换后先 restore。运行数据和验收资料不能因位于 bin/artifacts/AppData 就认定为垃圾；清理被策略拦截时不能记为已释放。
- 清理构建输出前须查看真实内容：Desktop的`bin/.../data`可能含正在使用的Realm、谱库和配置，应保护整个运行目录；Game的`obj/canonical`还可能残留退役皮肤包，先按内容摘要确认独立保留副本，不能仅凭`bin/obj`名或忽略规则删除。清除`obj`后需正常restore / build；容量复核区分文件逻辑大小与磁盘可用空间差值。实例和边界取[清理日志](../../doc_md/mainline/CHANGELOG.md#确认后清理构建输出)。
- 动画复用树按卷、文件 ID 与链接数核实占用，仍有硬链接的文件不计回收。NTFS 压缩前后从 `GetFileInformationByHandleEx(FileStandardInfo).AllocationSize` 取分配差。`GetCompressedFileSizeW` 曾返回 166,872 字节，簇分配仍为 167,936 字节，两者直接相减会虚报收益。无节省就还原压缩标记，原路径复核 SHA、长度、身份、mtime 和属性。[本次核算](../../doc_md/mainline/CHANGELOG.md#2026-12-30-开发存储与试包恢复)保留了回执。操作中断先复读现场，见[早期存储记录](../../doc_md/mainline/CHANGELOG.md#2026-11-19本机存储复核与冷记录压缩)。
- 临时目录可能仍被外盘烘焙清单或交付回执引用。先查实际路径。旧 Windows 宿主的非目标平台运行库按相对路径和摘要核对保留件，重跑前按映射还原。原始取景文件和仍被引用的作者输入保留。见[11 月 22 日记录](../../doc_md/mainline/CHANGELOG.md#2026-11-22客户端存储清理与文档记忆复核)。
- 保留件指向持续重编的目录时，路径存在也要逐批比对摘要。两次验收中的 `build.sh` 和 `runtime-manifest.json` 各有同一路径、不同内容的记录，按路径合并会选错版本。用原路径与 SHA-256 一起查[旧版恢复来源](../../doc_md/mainline/CHANGELOG.md#如何复跑旧版)，优先取已校验的版本包。
- 如果 Windows 开发构建又带回 Android、iOS 或 Linux 库，先在对应工程用 `dotnet msbuild -t:ResolvePackageAssets -getItem:RuntimeTargetsCopyLocalItems` 看实际复制清单，再对照输出和 `.deps.json`。本机曾在 Windows 上读到空的 `$(OS)`，按该值筛选时多复制了 97 个文件。[开发构建](../../Directory.Build.targets)直接检查 MSBuild 宿主平台，保留原启动目录。

- Windows `DirEntry.stat()`的目录缓存可能给出零`st_ino/st_nlink`，据此按device/inode去重会把不相同文件错误归为同一实体。粗盘只签文件数与逻辑量；物理盘账改用直接`Path.stat/os.stat`并拒绝零身份，再用Win32句柄取link count/AllocationSize。保留错误粗盘并明确撤销其物理合计，不能只换标题使其变成可执行清单；具名案例见[11月16日清理](../../doc_md/mainline/CHANGELOG.md#2026-11-16工作区清理与tricoro来源退役)。
- 复制循环同时算SHA只证明源读流，不证明目标落盘字节；ZIP成员及CRC全过仍可能有额外尾部或可变头字段差异。转移后须实读目标整文件长度/SHA并核全部成员，再原子改名；回执记录实际目标摘要。低空间时可先在已核任务目录生成和完整验证ZIP，再按实际归档大小及余量发布到成品盘，保留失败partial和完整stage，不能仅凭ZIP存在签成功。原缺口及反例见同一恢复记录。
- JavaScript 字符串调用 PowerShell regex 有两层转义；普通 template literal 可能吞掉 `\[`，`String.raw` 仍会插值 `${...}`。优先运行已审查脚本，不能把带错误的 `BROKEN 0` 当作结果。
- `rg --files` 默认不包含 hidden memory；枚举要包括 `.Codex` 并排除 `.git`。根目录 Markdown 的 parent 也须正确解析。链接以文件所在目录为准，不从仓库根再猜一次。
- `dotnet --info` 曾在 workload `InstallerBase` 初始化失败，但同环境实际 Release build/test 可运行。诊断命令失败不等于产品构建失败，不据此修改 SDK、安装 workload 或加 runtime fallback。
- 不恢复全局 `NoWarn` 隐藏依赖告警；失败按具体测试身份、消息和原因归类，不只对比数量。
- ImageSharp的v3补丁需对照维护者公告与实际DLL来源；过宽NuGet范围不要求盲跨v4，亦不能靠屏蔽审计制造零风险。restore成功后还须真实Release与适用程序集许可检查，初次许可失败不能写成升级完成。正规文件只通过`SixLaborsLicenseFile`提供，不改引用形状绕检查；实际已完成结果和CI文件前提取[依赖迁移记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-22客户端依赖安全修复接入)，记忆不另存密钥或当前告警清单。
- GPG首次导入公钥显示“imported”后仍可因自动启动secret-key agent失败返回2。纯公钥验签使用`--no-options --no-autostart --no-auto-key-retrieve`，仍严格检查退出码、固定指纹及`VALIDSIG`；给子命令超时并保留有界stderr，不能接受exit2后继续或跳过签名。无原始Content项的MSBuild工程必须从有身份的source item解析`Filename`，否则旁带源码/许可会被复制到空文件名目标。两类故障及正反验证取[原生媒体记录](../../doc_md/subline/P1-L/CHANGELOG.md#2026-10-22进程内ffmpeg原生依赖升级)。
- VS Code 的“无调试运行”不是构建配置名；以实际 launch/task 与用户构建输出区分 Debug/Release，不能由保存目录推断程序位置。NU1902 在 restore/build 重复显示不是多份独立漏洞；保留 advisory 身份，修补真实依赖，不屏蔽类别。

- 切换目标框架也会换 Debug/Release 程序目录。旧开发目录带便携标记时，先确认原 bootstrap 是否有自定义指针，在新程序旁沿现有 `portable.ini` 与 `data/storage.ini` 延续已确认资料根，保留原文件和缓存位置的区别。自包含打包的默认 runtime patch 取 SDK 知道的版本，运行时列表里装了更新补丁也不会替代 SDK 选择。两处都按实际入口检查，见[上游整合记录](../../doc_md/mainline/CHANGELOG.md#2026-11-24-osulazer-底层升级实施)。
- restore 成功或不再发告警不等于完整依赖审计清洁。还需按范围核 `dotnet list ... package --vulnerable --include-transitive`，保留具名例外和传递依赖实情；实际修复版本、边界与兼容检查见 [C7 启动反馈](../../doc_md/other/SKIN_SYSTEM_C7_VALIDATION_20260909.md#交付后默认皮肤提示与构建警告修复)。

- 读谱重进夹具明确拥有完整dependency tree时，先用立即移除/释放结束其callbacks，再dispose manager；只等layout owner退役不能证明drawable已离开全局异步释放队列。每例prepare也须清理失败前例，不能依赖可能跳过的TearDownSteps。确定性后台保存/同帧重建红绿证据取[P1-A记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-29读谱夹具快照与原字体来源)。
