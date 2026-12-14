# P1-B 变动日志

## 2026-12-15 输入稳态测量

12 月 14 日 `artifacts/development-20261214/full-final.trx` 的 DirectInput 轴脉冲读到 2,400 字节，6,000 次按下和释放完整。15 次复测为零，其中 6 次重放相同的 70 个测试类。次日全量又在第 4,642 次轮询读到 2,304 字节。隔离进程中，轮询内插入的 2,400 字节对象能采到原生回调栈，异常读数却没有对应的分配回调。

Windows x64 .NET 10.0.16 在[后台回收时丢弃线程分配区尾部](https://github.com/dotnet/runtime/blob/v10.0.0/src/coreclr/gc/gc.cpp#L36309-L36311)。[线程计数](https://github.com/dotnet/runtime/blob/v10.0.0/src/coreclr/vm/comutilnative.cpp#L926)扣除的未用空间随之消失。保留相同存活集，调整计时前的分配量，在不调用 OMS 的空循环中分别复现 2,400、2,304、2,128 和 24 字节。预热后在计时外回收第 0 代，再运行 192 个对照窗口均为零。历史读数有了可复现的解释，旧运行没有同期对象跟踪。

输入测试共用 `InputPerformance.Measure`，保留事件和零分配断言，移除逐次分段计数及空的 `BeginPolling`。回收只发生在测试准备阶段。真实测试代码在后台回收压力下复跑 4,500 组，额外插入的 24、2,304、2,400 字节均按原值检出。原始记录集中在 `artifacts/maintenance-20261215/` 的 `bms-final.trx`、`alloc-marker.alloc`、`alloc-gc.log`、`alloc-empty-sizes.log`、`alloc-proof.log` 和 `input-shared.trx`。

## 2026-11-05模式返回语义同步

静态核对`DrawableBmsRuleset.ToggleHiSpeedMode`、当前读谱设置说明及P1-A合同：Start组合切入Floating后返回本局最近Normal/Classic来源，已经不是固定只返回Normal。修正STATUS遗漏摘要，保留旧输入与真实设备验证日期；没有修改输入实现或运行新产品测试，治理检查取[主线记录](../../mainline/CHANGELOG.md#2026-11-05专项进度与文档语义复核)。

## 2026-10-26专有名词恢复原文

按用户纠正，绑定提示恢复 Sudden、Hidden、Lift、Normal Hi-Speed、Floating Hi-Speed 的原有显示名；Classic Hi-Speed 在后续说明中同样保留原名。中文只解释功能和操作，不将类型另起中文名称。稳定用词偏好写入本仓AGENTS，英文提示也补全 Normal Hi-Speed 全名；保留原翻译key、动作ID、输入及显示行为。

BMS及Game的Release构建、文档健康与diff检查通过，原5条依赖索引警告保留。只改文案，不重复运行此前已通过的绑定行与游玩矩阵；旧记录保留当时表述，当前用词由代码和STATUS维护。构建与检查日志在`artifacts/gameplay-terminology-20261026/`。

## 2026-10-26游玩绑定说明与长文字显示

移除“切换对象/模式”的省略说法，直接说明单按选择鼠标滚轮要调节的上挡板、下挡板或LIFT，按住Start再按此键切换普通调速与浮动调速。中英文完整说明沿同一翻译key；标准绑定行复用既有`TruncatingSpriteText`，按右侧实际按键宽度保留文字空间，放不下时显示省略号并悬停展示全文，HID下拉已使用同类控件。动作ID和用户绑定不变。

Game.Tests及Game/BMS依赖Release构建通过，`TestSceneKeyBindingRow`4项通过，覆盖360/600px、缩窄、增加绑定与恢复默认按钮的显示状态。初次夹具因两种Description属性重名及受保护成员访问而编译失败，改用明确属性类型和控件公开的悬停能力；窄行诊断另确认280px中三块80px按键加保留区已无文字空间，增加第三绑定的检查恢复原受检宽度，不冒称该极窄宽度仍能显示标签。全部原日志与最终TRX在`artifacts/gameplay-binding-help-20261026/`。格式、文档健康与diff检查通过，旧依赖索引警告保留；没有重跑未受影响的游玩/皮肤矩阵。

## 2026-10-26游玩挡板与调速绑定命名

按用户要求将原EFFECT动作的中英文显示改为“游玩：挡板／调速”，说明明确单按切换调节对象、按住Start再按此键切换模式。沿用原动作ID、翻译key及已有绑定，标准按键设置与HID动作选择共用新名称；输入行为和皮肤包不变。

BMS及其共享Game依赖的Release构建通过，保留原5条ImageSharp旧索引警告；仅文案调整，没有重跑已通过的完整输入/Player矩阵。文档检查发现此前两个PLAN的“本轮”措辞，已改为稳定授权范围和复核链接；检查及diff通过，日志在`artifacts/gameplay-cover-speed-label-20261026/`。未新增诊断经验或改写旧交付证据。

## 2026-10-26Start手势与按住时的轴消费

Start短按250ms、双击间隔350ms使用UI时钟，第二次按下即切换配置的上下挡板且可继续长按；长按或已用于调整的手势不计入后续双击。Start与EFFECT切普通/Floating；白键降、黑键升按BMS5/7/14实际键色映射，9K保留既有方向。校准后的轴在按住Start时转入独立原生调整入口，按来源保留带符号亚单位余量、反向抵消和重置，停止、失焦及epoch等不残留手势；不产生皿攻击或增加KPS。

BMS完整3050通过/19跳过，保留首两轮小量分配/异步夹具失败与独立复跑证据，未放宽预算或断言。最终10组BMS普通Player控制取景通过，显式模拟宿主活跃状态和软件动作注入，未代签硬件手感/延迟。原版LIFT/挡板实际行为、共享只读投影、实际验证范围与未完成门见[专项记录](../../other/OMNI_GAMEPLAY_CONTROLS_20261025.md)。

## 2026-10-21真实入口、设备时间与轴用途

共用接收时间队列扩展到 BMS／mania，保留各自的真实绑定解析器；实体键盘独立去重，重复输入不增持有引用。补齐实际父事件与宿主相对鼠标入口，设备批次外层冻结，历史子帧不得读取并倒填当前 HID。DirectInput 改为显式 Acquire 和有序缓冲按钮，首次状态不吞完整 tap；具体实例绑定与旧型号歧义按明确所有权处理。

轴模式明确分为相对位移、环形位置、位置按钮和摇杆模拟，校准参数由同一解释器消费。运动攻击与长皿持有独立并进入回放；KPS只计轨道攻击，统计窗口不再每帧扫整首历史。mania 主区域显式持有原生键盘，中途接管按两路键引用配平最终释放，手柄仍有效；BMS 暂停配置控制继续可用。完整修复、spice2x官方研究和实际验证集中见[输入审查](../../other/INPUT_SIGNAL_REVIEW_20261021.md)，未代签实体硬件延迟或零卡顿。

## 2026-10-19原生事件时间与控制器稳态

原生队列保留单调接收时间，在既有offset/rate后时钟发布的样本间映射；每外层帧冻结批次，由原FrameStability走到事件时刻后再按键，真实判定、RawTime与录制一致。暂停/seek/reset/offset/source/replay所有权按epoch失效，含同帧attach/detach；未来等待、迟到不回写过去，同刻顺序保持。普通框架输入、组合键和其它设备引用合同保留。

DirectInput复用原生state和change buffer，取消HasPendingChanges隐式二次快照；设备Handler/axis稳态不物化临时集合。运行中发现与候选/退休资源释放改到唯一后台任务，Update只提交完成结果，退出封门后锁外join；断开仍当帧松键，独立幂等Dispose修复断线资源泄漏。实际卡顿输入、闭锁provider、通知/退出竞态、原生COM wrapper和完整回归证据集中见[深审记录](../../other/GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md#验证证据)，不代签硬件延迟或所有机器零卡顿。

## 2026-10-19原生键盘线程与单一来源

原WndProc同步进入判定/Drawable的路径改为只入有序transition/reset队列，首个可消费的gameplay Update执行；reset丢旧待发事件并只释放键盘引用，关闭后拒绝晚到事件，exact sink原子替换。监听在桌面初始化安装一次，当前交付范围与SDL ownership一致；原生不可用或不能覆盖整组绑定时统一回退普通键盘，避免两批完整tap重复与混合组合被拆分。

左右实体修饰键共同满足虚拟组合，精确左右绑定仍独立；字母/标点与固定framework的物理位置一致，NumLock关闭的导航/Clear身份保持。handler热路径移除反复动作物化与All委托分配。loaded真判定、混合来源两种批次、左右Ctrl、reset/其它设备引用和独立Windows输入/Break已有证据；修前失败、测量、原生取景与最终完整回归见[集中审查](../../other/GAMEPLAY_REVIEW_20261019.md)。没有新后端或实体硬件签收。

## 2026-09-29

### 输入证据日期与同步职责复核

- 回读 `osu.Game.Rulesets.Bms.Tests/TestResults/total-bms-full.trx`，确认9月22日 scratch bridge 43/43通过；STATUS 将无日期的“当前可通过”改为留存结果及其软件范围，不代签真实控制器。
- 约束回链唯一协作规则，只同步实际受影响文档；不再强制每次刷新四件套与主线。仅文档治理，未运行产品测试、Release或硬件验收。

## 2026-09-09

### 输入 production 与文档边界复核

- 核对 `BmsInputManager`、`OmsInputRouter`、DirectInput provider、desktop settings host 与 `TestSceneOmsScratchGameplayBridge` 源码；软件输入与 first-press/final-release 主链已接线，loaded scene 不能替代真实 HID/控制器覆盖。
- STATUS 删除最新验证外重复的测试数字，保留 cross-device 终态与硬件签收门。本条只记录源码和文档审查，人工验收未推进；全局实测见主线最新验证。

## 2026-07-16

### 文档健康治理：移除已完成建档/B0 噪声

- STATUS/PLAN 保留当前输入主链、未闭合 mixed-source 语义与真实 HID gate；已完成的建档和 desktop settings `B0` 只留历史，不再伪装成未来交付。
- 本次仅改文档，未改代码，未运行产品测试或 Release。

## 2026-05-09

### desktop public settings surface 收口：安全隐藏 upstream mouse/touch/tablet 分区

- `OsuGameDesktop` 现已 override `CreateSettingsSubsectionFor(InputHandler)`，在 desktop Settings -> 输入 中对 `ITabletHandler`、`TouchHandler` 与 `MouseHandler` 返回 `null`，因此上游通用的数位板 / 触屏点击 / 鼠标 subsection 不再继续暴露给最终产品面。
- 这次变更明确属于 **安全隐藏** 而不是 runtime 删除：mouse/touch/tablet handler 与 `MouseDisableButtons` / `MouseDisableWheel` / `ConfineMouseMode` / `TouchDisableGameplayTaps` 的消费链保持不变。
- 该裁剪故意保持在 `OsuGameDesktop` 层而不是下移到 `OsuGameBase`，避免同步改写 test scene / 非 desktop host 的输入设置装配。
- 验证：`dotnet build osu.Desktop -p:Configuration=Release -p:GenerateFullPaths=true -m -verbosity:m` 通过。

## 2026-04-20

### 子线正式建档

- `P1-B` 已建立独立目录与四件套文档。
- 当前仅完成文档结构治理，未新增代码、构建或测试执行。
