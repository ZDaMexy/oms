# 从完整模板制作自己的皮肤

OMS 内置 oms iidx style 与 SimpleTou，两款均可直接选择。BMS/PMS 首次默认 oms iidx style，osu!mania 首次默认 SimpleTou，必要部件由 oms iidx style 保底。本文面向自己的皮肤副本。历史 complex 作者文件仅供参考。

沿用已有 lazer／mania 皮肤时，可以在 `skin.ini` 末尾追加以下设置。游玩时会显示原作的 HUD、判定和轨道。个别玩法需要适配时，可用 `[GameplaySkin.Common:1]` 单独配置该玩法的槽位。例如 SimpleTou 在 BMS 两个舞台的判定槽按等级显示原作的 `mania-hit*` 图，mania 继续使用原判定配置。保留原图、音效及布局 JSON 后直接运行 `check` 和 `pack`。

```ini
[OMS]
GameplayVisuals: Legacy
```

使用此设置时，mania 默认将轨道延伸到窗口安全区域的顶边，连击等原作 HUD 组件保留各自的布局。若在清单中为当前键数指定了舞台矩形，则按该矩形放置轨道。按键光柱默认贴合判定线。`[Mania]` 中的 `LightPosition` 与 `HitPosition` 相同时也会贴线，两个值不同时使用作者单独设置的灯光位置。

在同一 `[OMS]` 节声明 `ManiaPlayfieldHudAnchor: StageTop`，可让 `Playfield.json` 贴着舞台顶边定位。具体组件仍由 JSON 内的锚点、原点和偏移决定，判定位置继续按原游玩布局计算。SimpleTou 使用这一声明，并在 `MainHUDComponents.json` 中设置横跨屏幕底边的相对宽度进度条。

制作分成两个常用方式。改色和复现官方作品时，编辑 `author.json`，然后运行 `generate`。自己画素材、调整舞台或编写演出时，直接编辑 `bms/*.png`、`mania/*.png`、`scene/*.png`、`skin.ini`、`gameplay-skin.scene.json` 和可选 `gameplay-skin.script`，随后运行 `check`、`pack`；此时不要再运行 `generate` 覆盖手工修改。

oms iidx style 的 `author.json` 显式设置 `compactLayout: true`，生成独立 BMS 键区、较大 BGA 和精简信息区。未声明时保留原布局，旧 Aurora 演练作品可以原样重做。这是作者工具的生成选项；游戏只读取生成后的普通皮肤声明，不识别作品名称或这个选项。

具体 JSON 字段、模板实例、状态机、图片变体、脚本指令和完整预算见 [普通作者参考与完整练习](REFERENCE.md)。先完成本页的完整作品流程，再按需要查表。

所有文件相对于作品目录。图片名在 `skin.ini` 中不写扩展名，在场景清单中必须写完整 `.png` 路径。短键、长条头身尾支持 `名字-0.png`、`名字-1.png` 等从 0 连续编号的动画，固定每秒 60 帧。静态同名 PNG 保留可读的封面帧；普通作者同样可使用这条路径。

## 先做一个能完整游玩的版本

1. 从 `sources/oms-simple` 复制新作品，修改名字与作者。它已经含 BMS 全支持键数、mania 每舞台 1～10 键及双舞台组合；不必手工从空文件填写所有覆盖目标。
2. 优先替换 `bms/note-*`、`head-*`、`body-*`、`tail-*` 和 `mania/` 同组文件。头身尾保持一致色彩；长条头和普通音符保留能看清的横向边缘。
3. 调整 `lane`、`divider`、`target` 与 `frame`，保持音符与背景对比。`cover` 必须不透明；用于遮挡谱面的必要区域不能用透明图伪装完成。
4. 保留判定位置、长条、地雷、分道和必要信息。关闭可选部分写明确的 `Suppress`；空字符串或丢失图片并不表示关闭。
5. 检查、打包、普通导入后，按本文末尾清单实际游玩。使用自己的谱面或验收包内的观察谱，先慢速辨认，再观察密集下落。

## 公共设置

完整 28 项资源目录见 [CATALOG.md](CATALOG.md)，由生产目录生成。目标必须写 `ruleset`、`keymode`、`stage-mode`；按范围再写组、轨道及明确索引。不要删除索引来“适配所有键数”，不要从图片顺序猜转盘位置。完整模板已展开所有支持的目标。

```ini
[GameplaySkin.Common:1]
Target: Lane ruleset=bms keymode=5k stage-mode=single group=bms.group.deck-1 lane=bms.lane.key-1 group-logical=0 group-visual=0 global-logical=1 global-visual=1 group-local-logical=1 group-local-visual=1
object.note: resource Provide "bms/note-white"
effect.key-flash: resource Suppress
```

`Provide` 提供自己的素材；`Inherit` 沿下一层补齐；`Suppress` 仅关闭目录允许的可选部分。必要与推荐部分不能关闭。资源声明的精确规则优先级为玩法、键数、舞台模式、轨道/组/舞台/全局范围，再比较同等级后行；错误的精确声明不会回头拼本包更宽的声明。

BMS `[Bms]` 的 `Keymode` 支持 `5K`、`7K`、`9K`、`9K_PMS`、`14K`。9 键旧字段 `NoteImage0`～`8` 对应公开轨道 `key-1`～`9`。5/7 键 `S` 是转盘，14 键含 `S`、`S2`。mania `[Mania] Keys:` 保留传统字段。mania 的 `KeyImage` 与 `KeyImageD` 分别提供松开和按下图片；模板的 `playfield.key` 显式 `Inherit` 到同包这些普通字段，避免单张公共图把按下态覆盖。关闭可选按键闪光仍保留按下图片。两种玩法可使用不同目录、颜色与布局；[General] 的覆盖文字不代替真正的素材设置。

公开 BMS 布局字段：`PlayfieldWidth` 与 `PlayfieldHeight` 是屏幕比例，普通键/转盘宽度和间距是相对权重，`LongNoteBodyWidth` 是相对车道宽度。`KeyAreaHeight` 可给判定线下方预留独立键盘区，`ScratchKeyWidth`可单独扩大该区转盘视觉而不加宽音轨；`BgaWidth`、`BgaHeight`、`BgaVerticalPosition` 控制 BGA 的最大显示框与竖直位置，范围和适配规则见 [参考](REFERENCE.md)。判定线相对滚动的时序关系不交给作者修改。mania 使用 `ColumnWidth`、`ColumnSpacing`、`HitPosition` 等现有兼容设置。布局必须留出双舞台、必要文字、背景视频区域和不同屏幕比例的空间；不重做视频播放器。

配置项可通过内容目录选择不同组件。某个choice需要先匹配具体单舞台表现，再使用较宽的双舞台或通用后备时，可显式写 `orderedVariants:true`，把具体条件放在variants数组前面，后备放在后面，取第一项满足条件的完整贡献。只有显式开启才允许不同条件键集合；省略时仍要求同一choice的各分支使用相同条件键。字段和完整边界见[按选项组合内容](REFERENCE.md#按选项组合内容)。

## 声明式演出

`gameplay-skin.json` 固定使用 `oms-gameplay-skin-manifest.v1`，声明固定场景文件、`oms-gameplay-skin-scene.v1`、`oms-gameplay-skin-event.v1` 以及图片资源。资源路径只在本包内有效。

场景根包含 `root`、`tracks`、`stateMachines`、`bindings`、`variants`、`templates`、`instances`。节点必填 `id/type/target/blend/properties/effects/children`；可声明 `slot/resource`。节点类型为 `sprite/projective-sprite/recorded-animation/container/text/mask/clip`，透视四角和记录动画的额外字段见[参考](REFERENCE.md)。根若只分派不同资源槽，使用无资源、无动画、无属性、`blend: inherit` 的容器。一个可见分组必须属于自己显式 `Provide` 的公开资源槽。

| 面 | 公开内容 |
| --- | --- |
| 坐标 | `x/y/width/height/scale-x/scale-y/rotation/z`；相对于引擎给定的区域 |
| 显示 | `opacity/visible/colour/brightness/anchor/origin/fill-mode` |
| 文字与裁剪 | `font-size/text/alignment/mask-mode/clip-mode/corner-radius` |
| 目标 | `global`；带 id/index 的 `stage/group/lane`；`hud`；`bga` |
| 混合 | `inherit/alpha/additive/multiply/screen` |
| 轨迹 | `frame/tween`，`step/linear/in/out/in-out`，缺省毫秒keyframe；可选数值只读 `clock`，显式loop |
| 状态变化 | `gameplay.attach/loaded/start/pause/complete/fail`、`input.key.down/up`、`object.spawn/state`、`judgement.hit`、`timing.stop`、`bga.state` |
| 只读绑定 | 布局、输入、对象、判定、分数/本地最佳、能量、时间/拍点、首音到来、真实运动与已应用偏移；完整source表见[参考](REFERENCE.md#动画状态机绑定变体模板) |
| 图片变体 | 根据 `object.state`、`judgement.result` 或 `bga.content-state` 从清单内选择资源 |

当前场景精确轨道目标不支持“目标不存在则忽略”。同一包跨玩法时用两种玩法都适用的共通目标演出，玩法专属外观使用公开设置中的选择条件与素材。星轨现有作者文件可用作接线与写法参考，但其总体观感已被用户否定，只保留作历史写法参考，不再开发或签收，准确结论见[套件首页](../README.md)。文件中的实现是：普通核心部件由各自公开素材提供，`hud.text` 全局槽拥有包含分数/准确率/连击/速度/判定/能量与谱面进度的完整信息控制台；控台使用只读绑定与生命周期状态机，不需要额外授权。成组装饰使用另一个共同全局槽，脚本只改变这组获准节点。不要把 mania 不适用的地雷或 BGA 场景节点强塞进共同场景。

`score.accuracy` 与 `timing.progress` 的数值都是 0～1；绑定文字时分别显示两位小数准确率百分数和整数进度百分数。进度来自真实谱面可玩起止与游玩时钟，首个物件前为零，末物件后为一，零时长谱为零；暂停不推进，重试或回跳使用新位置。星轨控制台下方的金色细条表示谱面进度，青色细条表示能量。它们只读取游戏状态，不需要组合脚本授权。

入场演出可把frame或tween的 `clock` 设为 `timing.elapsed`，从真实Gameplay Start开始；无Start时保留作者原属性，Reset回无Start时恢复它。常驻动画可继续用默认游玩毫秒或显式 `timing.time`；节拍闪动用 `timing.beat` 或 `timing.beat-phase`，关键帧单位随来源改为拍或拍内比例。clock与trigger互斥，原先省略clock的作品保持原行为。底光和光柱应放在 `playfield.baseplate` 或 `playfield.lane-surface` 的下层表面，让音符保持在上方。

需要从准备连续播放到游玩的装饰可用 `presentation.elapsed`；原记录有一次性开头和重复尾段时可用 `loopStartFrame`。两者沿已有准备/游玩状态，完整可用性、暂停/重置及终止空帧规则见[字段参考](REFERENCE.md#记录动画)，不必为装饰自建时钟或脚本事件。

首次音符预告使用 `arrival.available` 和 `arrival.visible` 控制两层可见性，再用非循环 `arrival.remaining` 轨迹定义提前多久出现与何时消失。首尾关键帧都设为透明，空轨没有entry，便不会把无音符的留白槽误当成到来预告。Lane、Stage/Group、Global分别取该轨、该组或全谱经Mod后的真实首音，暂停、跳转和重试跟随游戏状态；图片位置和提前时间由作者决定，不由素材名推断。

运动反馈分开读取 `input.motion-counts-1/2` 和 `input.motion-revolutions-1/2`，并用 `input.motion-available-1/2` 判断是否可用。编号是逻辑组，单人切到右侧仍用1，双舞台第二组用2。counts是相对移动量，revolutions是圆形轴或摇杆模拟转数；可在不同父子容器用各自clock叠加视觉旋转。当前投影只来自BMS实际接收的方向轴，不能为数字按键、Auto、mania或缺少方向信息的旧回放伪造逆转。常转速度与视觉比例由作品决定，输入灵敏度和判定仍归游戏。

常转的盘贴可以用动画时钟 `input.turntable-revolutions-1` 或 `input.turntable-revolutions-2`。用循环轨道将 0～1 圈映射到 0～360°，盘贴中心作为原点，固定外圈单独绘制。单人两种站位都用第一组，双人右盘用第二组。待机每个游玩秒转一圈，数字皿键或无方向回放按住时转两圈。BMS 收到方向轴运动时，盘贴直接跟随位移（相对轴每 360 计数一圈，校准轴按转数）；松手后从当前角度恢复常速。游玩暂停时定格。回放跳转时，每侧按目标曲时以前实际记录的皿键时长恢复盘面角度。没有 BMS 皿输入的装饰盘只走待机时钟。

oms iidx style 的普通圆形盘面也可用 `[OMS]` 下的 `BmsScratchKeyRotation: Input` 接入原生转动。声明适用于当前包提供的独立 BMS 键区静态皿键图。盘面绕图中心转动，圆形轴按累计转数，相对轴按每 360 计数一圈，数字皿键按住时每个游玩秒正转一圈。已编排的场景节点继续由作者控制。

实时信息可直接读取FAST/SLOW、已应用的显示时机偏移、同条件本地最佳及BMS EX SCORE等级阈值。FAST/SLOW只统计真实基础成功判定，零偏差、数值残差、Miss、长条自动tick和完整Autoplay不计；不要用判定弹字自行累加。偏移当前来自BMS原生VisualOffset和自动调整状态，mania显示不可用；它不是判定窗口或音频延迟。最佳成绩仅在有消费者时后台加载一次，匹配玩家、谱面、玩法、可比较的Mod条件和有效计分版本；BMS查询按既定投影排除指定外观/记忆差异，其它玩法仍精确比较，保存的Mod、回放与传分保持原值。未查得时用available隐藏；AAA/AA/A阈值仅供BMS EX SCORE。来源和精确条件见[绑定表与说明](REFERENCE.md#动画状态机绑定变体模板)，这些能力不增加脚本输入名或操作游戏的权限。

模板中的进度条使用定宽容器包住子图片，把数值绑定到子图片的 `width`。这样零进度时图片宽度真正为零；不要用 `scale-x = 0` 表达空进度，因为底层绘图会保留极小缩放，在宽屏上仍可能出现细线。顶栏也应给标签和实际数字分别留下足够高度，不能只在设计预览中看起来放得下。

允许的效果类型为 `blur/glow/outline/shadow`，仅接受各类型的公开数值与颜色参数；节点最多 8 个效果，全图最多 512 个，仍受准备后的总实例与表面积预算约束。可以直接使用带透明度的几何图片，避免把多层模糊变成基本显示的前置条件。

`gameplay.resume` 不是声明式状态机事件；恢复以完整当前状态重建。游戏负责所有输入、判定、谱面对象、得分、时钟和背景视频内容，演出不能改写这些事实。

## 组合脚本与玩家选择

可从 [普通作者参考](REFERENCE.md) 的完整脚本练习开始。仓库历史星轨脚本曾用最近八次判定间隔驱动装饰，可供额外参考，但当前发行套件不携带该作品。脚本只改变允许的演出属性；拒绝权限后仍应保留静态/声明式外观，基本游玩不能依赖脚本。

文件首行 `oms-script 1`。可请求 `gameplay.snapshot.read`、`gameplay.events.read`、`scene.numeric.write`、`math.random.read`。`required` 缺少授权时脚本不激活；`optional` 通过 `granted` 检查后选择处理；`deny` 不可再授权。写目标仅允许已声明节点的 `alpha/x/y/rotation/scale-x/scale-y`。

`state` 为固定数值，`heap` 为固定数组。支持赋值、四则运算、min/max/lt/eq/clamp、只读输入、已获准随机、节点写入、label/jump/when、load/store、granted、halt。输入含 `time/delta/combo/gauge/beat/bpm/running/event-kind/event-value`。`event-kind=-1` 是固定 60 Hz 游玩时钟更新，40 是判定，42 连击、43 能量；暂停不推进，重试和回跳重建历史。

授权跟随当前皮肤记录与全部内容。修改文件重新导入或重新载入后可能需要重新授权；这不是制作错误。网络、任意文件读写、系统程序、反射和玩法改写永久禁止。设置中可以查询、拒绝和撤销；暂停中撤销同样生效，撤销不是重新载入入口。

## 预算与定位

普通击打声音位于作品根目录，使用 `normal-`、`soft-`、`drum-` 前缀和 `hitnormal`、`hitclap`、`hitfinish`、`hitwhistle` 文件名，格式为 WAV。带滑动音标志的长条还读取各组的 `sliderslide`、`sliderwhistle`；普通长条是否播放这些声音仍由谱面决定，皮肤不改规则。oms iidx style 和演练作品均保留原创声音，制作配方可重新合成；也可用音频编辑器替换同名文件。持续声音的首尾应自然衔接，击打声音应保留清楚但短促的起音，最后在游戏内听实际效果。

| 内容 | 上限 |
| --- | --- |
| 目录皮肤设置 / 名称、作者 | `skin.ini` 1 MiB；名称与作者各 256 字符，不含控制字符 |
| 清单 / 场景 JSON | 64 KiB / 512 KiB；JSON 深度 32 |
| 资源 | 普通包256个，显式内容目录冻结选中组合384个；单个16MiB、合计64MiB；单张16MiP，普通包合计64MiP/解码256MiB、选中组合96MiP/384MiB；完整边界见[参考](REFERENCE.md#预算和错误定位) |
| 位图字体 | 每份清单及选中组合最多12个字体声明，可保留独立字形度量；每字体16字形、每数字节点64字符，图片仍计入资源预算 |
| 节点 | 2048 个、深度 16、每节点 128 子项；模板展开 8192 个 |
| 动画 | 512 条轨迹，每条 512 帧，合计 8192 帧 |
| 状态机 | 128 个，1024 个状态，4096 赋值，2048 条转移 |
| 绑定 / 图片变体 | 各 512；每变体最多 32 分支 |
| 模板 / 实例 | 128 / 1024 |
| 脚本源码 / 字节码 | 64 KiB / 256 KiB |
| 脚本状态 / 数组 | 128 / 512 个数值 |
| 脚本请求 / 写目标 | 32 / 128 |
| 单回调 / 每画面指令 | 4096 / 16384 |
| 每画面脚本写入 / 实际克隆属性应用 | 256 / 16384 |

`check` 使用游戏的目录皮肤准入、公开设置解析、场景解析和脚本编译器，校验图片解码与引用。它是制作前检查，不假称具备当前谱面、屏幕、音符池和实际输入信息；导入后游戏还会按当前游玩场景严格检查完整准备。错误先按 `skin.ini:行号` 或 `OMS-SKIN-SCENE-...`、`OMS-SKIN-SCRIPT-...` 定位；JSON 用文本编辑器检查未知字段、重复 id、拼写、引用和节点范围。在设置 → 皮肤点击“打开皮肤文件夹”，将作品放在 `chartskin/<作品目录>/`，再点击“刷新皮肤”发现新作品或重新载入当前作品；不需要登记目录。当前作品重载失败时原画面仍可用，修正源文件后退出游玩/预览再点“刷新皮肤”。

## 每次作品更新后实际核对

oms iidx style 的BMS判定、连击和血槽现在使用同源素材选择的Stage模板；实时读数、独立暗槽与亮格的写法直接见其`gameplay-skin.scene.json`。参数及无匹配行为见[公开参考](REFERENCE.md)，不能把模板无匹配时不挂载理解为可以引用其它包的素材。

两种玩法各选一张普通谱和长条谱；BMS 再观察转盘侧变换、9 键两种模式、14 键双台与视频区域；mania 通过原生观察谱验证 1～10K 单舞台与 12/14/16/18K 双舞台；当前原生谱面上限是 18K，不能把 20K 文件按读取后的 18K 当作 20K 签收。模板中其余内部支持的双舞台组合由完整自动使用验证覆盖，不要求作者用 DS 按钮猜造入口。切换不同宽高比和缩放，确认最窄键道仍分得清头身尾、地雷和判定线，文字不被遮挡。对含可选脚本的自制作品分别授权、拒绝、撤销，暂停和重试，确认组合演出可选而必要信息始终清楚。最后在设置导出，再普通导入导出的包核对。这些观察不能由制作工具代签。
