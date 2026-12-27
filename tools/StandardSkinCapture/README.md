# OMS Omni 皮肤实际 Player 取景

此工具只在隔离存储中通过普通 OSK 导入、模式选择、原生 Player 输入与计分和普通 Results / FailOverlay 获取证据，不读取正式玩家数据。常规取景使用 ReplayPlayer；读谱设置、Personal Best 与失败专项使用真实 BmsSoloPlayer。合成谱证明此次包的实际绘制与计分路径，不代替原版游戏、完整真实歌曲或实体设备验收。工具不携带原版素材。Standard 与 Lightning 分别提供自己的包、摘要和输出目录。

先从当前源码准备合格的 OMS runtime。每次新 shell 先执行仓库根的 `UseDevelopmentStorage.ps1`；再构建本工具，`CaptureRuntimeDirectory` 指向该 runtime，`OutputPath`、`BaseIntermediateOutputPath` 明确指向非系统盘。宿主运行目录须包含其引用的程序集、`runtimes/win-x64/native` 中的原生依赖和 `Skins/Canonical`，不得从现有程序目录复制 `data`、`cache`、日志或玩家配置。宿主启动时检查当前架构的原生目录和 SDL2，仅将该目录加入自身进程的 PATH，不修改用户或系统 PATH。全部测试共用一份程序依赖即可，不为每个组合复制整套程序。

```powershell
. .\UseDevelopmentStorage.ps1
dotnet build tools/StandardSkinCapture/StandardSkinCapture.csproj -c Release `
  -p:CaptureRuntimeDirectory='E:/OMS-Development/evidence/standard-model-20261105/player/runtime' `
  -p:OutputPath='E:/OMS-Development/evidence/standard-model-20261105/player/runtime/' `
  -p:BaseIntermediateOutputPath='E:/OMS-Development/evidence/standard-model-20261105/player/host-build/' `
  -p:MSBuildProjectExtensionsPath='E:/OMS-Development/evidence/standard-model-20261105/player/host-build/' `
  -p:AppendTargetFrameworkToOutputPath=false `
  -p:AppendRuntimeIdentifierToOutputPath=false
```

工程显式包含本地 C# 文件和公共 ExactVisualTestRunner，不扫描历史 `bin/obj` 中的源码；切换中间输出目录无需删除旧目录。

运行参数均通过 CLI 提供，未知参数、重复值、错误模式和不匹配的 OSK SHA256 会失败。`--output` 必须尚不存在；`--temp-root` 缺省为该目录下的 `temporary`，进程会在创建宿主前将自身 TEMP/TMP 设到这里。运行程序、临时存储及输出都拒绝系统盘和 reparse 路径。皮肤布局以 `--presentation` 指定，不能同时在 `--options` 内另写 `layout`。

```powershell
& 'E:/OMS-Development/evidence/standard-model-20261105/player/runtime/StandardSkinCapture.exe' `
  --package 'E:/Path/Standard Model Skin Omni Until 26.osk' `
  --sha256 '<完整成品SHA256>' `
  --output 'E:/OMS-Development/evidence/standard-model-20261105/player/bms7-p1' `
  --ruleset bms --keys 7 --presentation p1 --long-note-mode cn `
  --options '{"frame":"<包内实际选项值>"}'
```

BMS 支持 5/7/14K，mania 支持 5/6/7/8/14/16K；单舞台使用 `p1/p2`，14/16K 使用 `dp`。BMS 长条为 `ln/cn/hcn`，缺省 `cn`。包实际未声明的选项不会被猜测或静默替代。

### 结算首屏

- `native-results.png` 取正常完曲后自然出现的首屏。`results.json` 在包声明首屏时保留同一成绩的显示值、血量曲线及选中框体，并检查原生底栏和贴图已加载。测试从 Player 直接进入游玩，先用谱面解码结果选中实际顶栏的模式。`results.json` 中的 `toolbarMode` 必须和成绩所属谱面一致。BMS 分别显示 5K、7K 或 14K，mania 共用一个入口。核对双打时可同时查 `publication.json` 的 `context.KeymodeId` 与首屏的 `score.keys`。
- 可加 `--results-frames 'iidx27,iidx32,iidx33'`，用包内实际 ID，最多 32 个且不重复。正常取景完成后，在隔离设置中逐项改该键数的框体，重载首屏并记录 `frame-*.json` 和 PNG。它验证同一成绩换框，不代表每个框体都独立打过这张谱。
- BMS 的 `--chart no-clear` 在普通血条谱面漏掉最后一组按键。检查完整计分、未触发中途失败、原生存储灯色为 FAILED、首屏未误判通关。它与下方 Hazard 中途失败分开验，要求包已声明新版成绩面板。
- `--results-ms '90,350,670,1280,2020,4310'` 在首屏开始后逐点记录画面。可给 0～20000 毫秒间严格递增的最多 32 个值。`result-*.json` 记录请求时刻、实际发起截图时刻、已应用帧与可见片段。切换外框前先取当前局动画，不能把请求毫秒当作真实呈现或机台同步时间。
- `--chart results-pb` 从下方两局真实保存流程进入结算，核对第二局首屏显示的旧分数、等级和刷新标志。它不要求 `graph-pb` 的指定越线图配置。
- `--chart late-start --miss-chords 3` 用 BMS 谱面开头连续漏按来取不同等级。前八小节各两组等权短音符，第九小节为长条。参数 1～16 只删除对应的回放按键，后续正常演奏，不写判定、分数或灯。CN 可用 3、5、7、9 观察不同结果，取证以实际值为准。图表开启时核实最终达到的 A、AA 或 AAA 提示，并排除高于实得等级的提示。
- BMS 7K 的 `--chart gauge-assist-easy`、`gauge-easy`、`gauge-normal`、`gauge-hard`、`gauge-ex-hard` 以同一谱、同一组 IIDX 血条规则各漏第一组的 Key 1。核对确实只漏一键、实际灯、固定过线值和首屏。漏整组会使 EX-HARD 归零。默认 Legacy 在短谱里漏一键也可能归零。回放允许继续到尾帧，最后一个血量采样不替代已存灯色。

`--chart graph-pb` 只允许 BMS。先经普通 `BmsFolderImporter` 导入合成谱，首局省略原生输入计划中最前两个完整短按和弦：各自从非空按下到随后全空释放必须恰为20ms，对应转换后对象须为普通可计分短音符，不得漏长条。每个动作和区间写入 `personal-best-warmup-omissions.json`，并要求真实Miss恰为7K SP的8个、14K DP的16个（5K为6个），其余输入照原计划投递。首局正常进入Results并由 `Player.ImportScore` 保存；随后通过普通Restart加载第二局，核对原生PB查询命中同一谱面、用户和Mod，再完整投递未删减的真实输入。两局实际投递误差仍须不超过50ms，不加NoFail或改判定标准。工具核对第二局实际超过已保存PB、原图标签可见、差分为正，最后确认两局分别自然保存。没有直接写入成绩库、PB、计分或皮肤事件；转换后的临时Beatmap wrapper ID与实际working map身份分别记录，不为测试改写。`personal-best-*.json` 保存导入、实际输入、原生成绩/查询与越过门槛证据；Results阶段的PB冻结核对读取第二局实际完成时已保留的原生快照。

声明 Graph 通知的 BMS 包另自动记录 `graph-notification-declarations.json` 与 `graph-notification-observations.json`：只读观察真实 `ScoreChanged`、电影已应用帧和实际可见片段，在原电影可见阶段保存 `graph-cutin-*.png`。Graph 或通知关闭时要求没有通知图像；旧包没有这些声明时不假造证据。游玩快照也记录每个录制节点的实际帧号，可用于核对静态框体复用原动画指定帧。这些检查不注入分数、时钟或动画帧，不代签整款原机时序。

`--chart` 缺省为 `standard`，沿用普通矩阵的原合成谱。四位 Combo 专项使用 `--ruleset mania --keys 16 --presentation dp --chart combo-stress`；其它模式、键数或布局不能使用 `combo-stress`。该谱从 2000 毫秒开始，以 125 毫秒行距、每轨 0.2 毫秒偏移生成 64×16 个原生对象：前 63 行为 Note，末行为 700 毫秒 HoldNote，同轨长条不重叠，末行头部位于 9875～9878 毫秒，最后结束于 10578 毫秒。10100 毫秒取景位于末行判定后的 500 毫秒内；该自然取景和完整计分时都要求实际 `ScoreProcessor.Combo` 至少达到 1000，回执保留真实当前 Combo，不向皮肤注入数字。最终计分、full combo 与自然 Results 继续由原生玩法判定，不硬写预期最终 Combo。`host-started.json`、`chart.json`、`player-chart.json`、游玩帧和完成回执均记录 `ChartVariant`，与普通矩阵分开取证。

`--chart long-note-transitions` 使用构造的真实 Replay 帧，由普通 `ReplayPlayer` 和各玩法的原生回放输入器消费；不添加 Autoplay 或 NoFail，不注入皮肤事件。BMS 以 `--long-note-mode cn` / `hcn` 分别验证原生不可重新按下 / 可重新按下的差异，mania 使用自身 HoldNote 作为回归。默认 `standard` 和 `combo-stress` 的自动演奏路径保持不变。

| 长条区间（毫秒） | 实际回放输入 | 检查目的 |
| --- | --- | --- |
| 4000–8000 | 4000 按下、5200 松开、6400 再按、8000 松开 | 持续、释放、HCN/mania 重新按下，CN 提前结束 |
| 10000–14000 | 漏头，11600 才按下、14000 松开 | 直接漏头无凭空瞬间闪光，HCN 断开与恢复 |
| 16000–20000 | 16000 按下、19960 提前松开 | 真实尾判立即完成，源终端闪光播完，谱面 EndTime 不改 |
| 22000–24000 | 准时按下与松开 | 实际固定判定线光效池复用，不继承上一物件的时钟 |

每段同时含三条长条；BMS 使用白键、蓝键、皿，mania 使用前三列。其它轨道的正常输入持续到 28000 毫秒，使真实成绩自然结束。输出九组 `long-note-*.png`、游玩快照与 `*-native.json`，逐帧只读收集实际 object state、PreviousState、StateChangedAt、LastLongNoteTransitionAt、exact object ID、固定线视觉池租约和原动画已应用帧/可见纹理片段；另有完整 `native-input-sequence.json` 与 `long-note-transitions-complete.json`。此专项要求真实存在漏判，不能以 Full Combo 验收；它跳过 Full Combo 尾声取景，继续普通 Results。回执只能说明本次原生回放行为与实际图片，不能代签实体设备输入、seek/retry 或其它尚未运行的场景。

显式选择 `charge-notes=c22` 时，工具先核对实际 publication 及白键、蓝键、皿各自的 `base`／`cn` 六支原22电影，并拒绝混入后代长条电影。原生 HCN 仍按真实状态验证松开、恢复与尾判；其保持画面使用这套来源的 CN 图，断开时没有原22并不存在的 HCN／break 图。逐次取景回执分别记录所选美术、保持图角色与 break 图能力，不把 HCN 玩法等同于原22的美术能力。原 `c00` 的 HCN／break 检查保持不变。

`--assist` 缺省 `none`；`--assist scratch` 只允许 BMS 的 `standard` 谱。此入口添加真实 `BmsModAutoScratch`，使用普通 Replay，并从生成输入中删除全部 scratch attack/motion；不携 Autoplay/NoFail，不给皮肤注入辅助角色。ASCR Mod 的 Tint 明确关闭、原生可见性保留 Visible，使两次 `--options '{"auto-scratch-display":"true"}'` / `false` 运行只改变作者显示项。四张普通游玩图同时输出 `*-auto-scratch.json`，要求实际存在 Scratch 角色和 None 普通键，关闭时所有被观察的 scratch 原音符纹理不可见、普通键仍可见；开启时须有真实纹理可见。`auto-scratch-qualification.json` 记录实际对象的 AutoPlay、CountsForScore 及长条头尾/身体资格，分数和命中数仍取真实 ScoreProcessor。只有原生 Full Combo 为真时捕获尾声；否则写明确的未具资格回执并自然进入 Results，不改变资格来满足取景。

`--chart reading` 只允许 BMS，配合 `--reading-mode normal|floating|classic` 分别运行三局，缺省为 `normal`。该入口继承普通 `BmsSoloPlayer`，使用原生新成绩与录制器，不添加 Autoplay/NoFail，也不调用 `SetReplayScore`。真实产品的 Autoplay 使用 ReplayPlayer 并独占输入，因此读谱专项必须保持普通玩家输入归属。进入与初始时钟 Reset 完成后，工具经 `BmsInputManager.TriggerOmsActionPressed/Released` 合成 `UI_PreStartHold` 和 `Key1P_2`；不在 LoadComplete 提前持有 Start，不直接调用 `SetAdjustmentHeld`，不写入皮肤事件或 GN/Preview 数字。回执明确这是合成原生输入 API 验证，未代签实体键盘或控制器。

读谱专项沿用已核对的 26 组合：Normal/Classic 使用 LIFT+SUDDEN（80/125），Floating 使用 SUDDEN+HIDDEN（125/75）。关闭项保留配置值但不显示边缘读数；不以原版不存在的 Hidden+Lift 三开组合签原型。Normal 从 8 经十二次真实黑键输入升到 20，验证 1–10 与 11–20 分页，Floating 从 2.5、Classic 从 3.5 各调高一档。原标准谱实际含 150→180 BPM 变化，GN、实际 Hi-Speed、绿数范围和 Preview 均读取真实规则集状态。输出 `reading-held`、`reading-first-row`、`reading-adjusted`、`reading-ready` 四组图片、普通游玩快照及 `*-native.json`。默认及 25/26 来源继续要求作者声明的 Normal 侧窗、实际可见的源首排 cue 和 READY 纹理；侧窗内的 Preview 仅在 Normal 模式保持 Start 时显示，Floating/Classic 隐藏它。

早期来源缺席检查仅在显式选中 `iidx23`、`iidx24`、22来源的 `source22-gmframe0-00`、`source22-gmframe0-01`、`source22-gmframe8`、`source22-gmframe9`、`source22-gmframe10`，或独立原版的`source21-gmframe0`、`source20-gmframe0`时启用，并要求实际 publication 选中的 `frame` 与请求一致。这些来源没有专用 Normal 侧窗和首排 cue 美术：工具要求实际 `LayoutSnapshot.HasAuthoredNormalSpeedPreview` 为假，且已准备场景中不存在侧窗与 arrival 节点。OMS 此时仍将原生开局两音符预览放在实际音轨内；Normal、Floating、Classic 三种模式在开局保持 Start 时都须可见，松开后隐藏。`reading-first-row` 记录的是源 cue 缺席，不能作为首排提示已显示的证据。回执记录请求框体、实际布局能力、预览所属容器和视口、源 cue 节点数；其它来源仍走原有严格检查，不因缺少声明而静默跳过。这验证的是 OMS 对所选美术的实际适配，不证明原版具有相同的预览、分页或首排提示能力。裸`source22-gmframe0`是研究档案，不在该例外或可生成主题内。

20、21分别依据自己的IFS元数据采用上述检查，本代调速及READY素材仍各自保留。20作者只显示当前绿数，测试记录的BPM/绿数范围状态不等于本代存在相应源界面；Normal调档及轨内Preview继续按真实OMS状态验证。`source20-gmframe0`不等于22 CUSTOM tricoro的`source22-gmframe9`；`source21-gmframe0`也不等于26 ARC SCORE的`iidx21`或22 CUSTOM的`source22-gmframe10`。这些能力不按年份推广，素材依据、工具断言与实际宿主验收分别记录，取[20来源](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#2026-11-09-20-原版来源接入)及[21来源](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#2026-11-08-21-原版来源接入)。

所有来源均保持 Start 直到真实准备倒计时耗尽，松开后等待自然源 READY 与 chart clock 开始，再按原生生成器提供的动作计划，在 Player 更新中按 InputManager 实际谱面时钟投递到期 OmsAction 键/皿按松，并核对实际投递误差不超过 50ms。计划从不挂载为 Replay；实际成绩、判定与录制内容来自普通玩家路径。`reading-native-chart-input-plan.json` 与 `reading-native-chart-input-complete.json` 保存计划时间、实际投递时间/动作和原生结果，继续四张游玩图、完整计分、Full Combo 尾声及 Results。Start 等待最多写一份初始/1.5 秒诊断快照与 12 条输入/reset 记录，不逐帧写文件。默认 `standard` 与 `combo-stress` 不启用此入口。

`--chart failure` 只允许 BMS，使用标准谱和真实 Hazard Gauge。独立 `BmsSoloPlayer` 先让原生录制器初始化本局元数据，再加载只有 0/60000 毫秒空输入帧的普通 Replay；不携 Autoplay/NoFail，不调用 `PerformFail` 或注入皮肤失败事件，也不采用 ReplayPlayer 的末帧延迟失败逻辑。实际漏判触发原生失败后，在独立失败呈现时钟达到 300/1500/2800 毫秒且源动画已存在可见纹理时取景，要求 chart clock、成绩及已计分命中数不再变化，原生输入已关闭，源动画 AppliedFrame 持续推进。最后等待并拍摄普通 FailOverlay。此分支不经过 Results、不宣称 Passed 或完整计分；`completed.json` 的成功仅表示失败场景验收闭合。可再以 `--options '{"judgement-display":"false"}'` 运行，确认原 Stage Failed 独立于 Judgement 开关。

`--chart failure-skip` 沿用相同真实 Hazard 失败路径，拍摄 300 毫秒后的源动画后，经测试宿主 `InputManager.PressKey(Key.Escape)` 按住 Esc，普通 FailOverlay 出现即松开；保留当前菜单按住确认设置，不直接调用退出、失败或呈现完成函数。外层测试时钟必须证明菜单比原三秒尾声至少提前 250 毫秒出现，chart clock、实际成绩和命中数始终不变，第一次 Esc 仍停留在 Player 的失败菜单。输出 `failure-skip-request.json`、`failure-skip-result.json`、源动画帧与普通失败菜单图。完成回执区分自然结束与 Esc 跳过；它不覆盖第二次退出、QuickExit、Retry 或实体设备验收。

每局记录包和运行程序集的 SHA-256、实际选择、发布内容、材料来源、选项、轨道几何、绑定及各专项的状态。常规谱面会留下四张游玩图、全连尾声、普通 Results 和实际成绩，失败专项记录失败尾声和普通 FailOverlay。核对 `completed.json` 和 `host-exit.json`，仅有截图不能确认测试通过或目视验收。步骤失败时退出码为 1，标准错误和 `host-exit.json` 的 `failure` 都保留出错步骤与原因。

宿主使用真实渲染 API 取景。展示完整 framebuffer 时连同 ManualInputManager 一起移动，保持实际游戏的键盘输入父树。只移动 Game 会使 Esc 仍投递到原先的空输入树。

数值配置按实际数值核对，保留浮点档位归一化允许的舍入误差，不把`0.7`与其G17保存串不同误判为未应用。预览预期可见的读谱图还核对两条原生预览音符已有实际纹理、至少一条进入当前实际视口，并记录各音符可见纹理数与屏幕矩形；侧窗和原生音轨预览都不能只凭父对象active或phase变化证明可见。

常规全连取景要求包提供 `gameplay.complete` 触发的录制动画，且全连至少 300 毫秒后仍有可见的纹理片段。沿自然时钟输出 `full-combo-outro.png`、游玩状态与 `full-combo-observation.json`，随后进入 Results。全程不跳转、不暂停、不改透明度。oms iidx style 和 SimpleTou 未声明这段动画。检查它们的普通导入和演奏请走[作者包取景入口](../../doc_md/subline/P1-A/CHANGELOG.md#2026-12-15-作者示例与内置包)。

对未全连的自然完曲，从计分结束到离开 Player 期间，轮询检查当前实例中由 `gameplay.full-combo` 控制 `visible` 的节点。若某条结束轨道再次点亮该节点，取景失败。其他结束演出不受此检查约束。`full-combo-hidden.json` 记录参与检查的实例和采样时刻。采样为空时不能据此确认动画已隐藏。

`chart.json` 的 `rawWrapperObjects` 是转换前包装对象数，BMS 解码包装在此阶段为零；实际 Player 转换后的 `convertedHitObjects` 单独写入 `player-chart.json` 并要求大于零。该回执另记实际 Mods、曲目元数据、原生 BMS 长条模式及每条长条的模式；捕获要求原生模式符合请求、没有 NoFail，并在普通 Results 确认真正通过。异常日志保留异常链中键名明确的有限数值 `Data`，便于核对引擎给出的场景预算计数，不改变引擎限制。

BMS 每局在自己的 `bga-fixture/` 生成一张 640×480 四色棋盘测试图，含白边、四角编号及 `OMS BGA TEST` 字样；它只用于视口验收，不含原版图像。实际合成 BMS 文件通过 `#BMP01` 和 `#00104:01` 引用它，原生 BGA 播放器经 `WorkingBeatmap.GetStream` 读取该 PNG 的只读文件流。`bga-fixture.json` 保存谱面和图片 SHA256；每张游玩截图的 JSON 记录原生 base layer 实际选中的 image ID、文件、纹理尺寸、读取次数、BGA state/revision、各视口与实际显示窗口的矩形。截图前要求原生纹理确已加载，不能以默认背景或事件声明替代 BGA 图像证据。mania 继续使用原本的合成谱，不注入 BMS BGA。

既有内层测试存储依框架合同在退出时回收；输出证据与共享 runtime 字形缓存保持。工具没有清理旧任务产物的入口。
