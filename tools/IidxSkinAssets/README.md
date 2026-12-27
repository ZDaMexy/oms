# IIDX 本地素材与作品工具

读取用户提供的现有 HDD 美术目录，建立来源清单，并在独立非系统盘目录中处理 IFS 副本。原始图、原始 XML / AFP / 几何数据和按 UV 裁切的 PNG 分别保留；`index.html` 可离线搜索、筛选和预览。

## 多作品维护入口

先查[P1-A作品/宿主状态](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)，再按[接续计划](../../doc_md/subline/P1-A/DEVELOPMENT_PLAN.md#多作品与双平台准备)确定本次目标。OMS与beatoraja的作品各自维护；beatoraja研究、安装、交付与真实验证取[适配记录](../../doc_md/other/BEATORAJA_IIDX_SKINS_20261107.md)。下表区分来源、作者与宿主，不能互相代签。

| 层次 | 现有入口 | 维护范围 |
| --- | --- | --- |
| 来源提取与研究 | `build_library.py`、`build_customization_catalog.py`、`build_fullcombo_catalog.py`、`export_customization_animations.py` | 按显式来源保留IFS/UV/AFP/GEO与中立记录；修改解析时追踪两作品实际消费者，资源身份与原软件行为仍分别核对 |
| 共用OMS作者生成 | `build_skin.py`、`customization_modules.py` | 节点、模块和材料闭包有OMS合同；Standard通过`standard_components.py`复用其中函数，不能因共享Python代码就认作beatoraja格式 |
| Standard配方与整合 | `compose_standard_sources.py`、`compose_standard_research.py`、`standard_*.py`、`build_standard_skin.py` | 只消费Standard明确来源及组成库；各来源族的配方与缺口独立 |
| Lightning配方与整合 | `build_omni_skin.py`、`build_lighting_*.py`、`lighting_*.py` | 使用Lightning独立来源、冻结作者及增量链；旧文件名保留，停止边界沿状态页 |
| 两套 OMS 成品的转盘运动 | `python tools/IidxSkinAssets/omni_turntable_motion.py <原有OSK> <新OSK>` | 从原配方导出的 Standard v26111000 或 Lightning v26102902 接续。按 Turntable 模块的实际引用更新盘面，保留左右侧、DP 分组、原图、投影及圆心。输出路径须为新文件，标准输出是生成收据。 |
| OMS检查与实际游玩 | [SkinAuthoring](../SkinAuthoring/)、[StandardSkinCapture](../StandardSkinCapture/README.md)及各作品既有验证入口 | CLI只证明对应作者合同；实际Player证据须匹配候选和宿主，Standard取景不代签Lightning或beatoraja |
| beatoraja原生导出 | `beatoraja_author.py`、`beatoraja_native.py`、`beatoraja_materials.py`、`beatoraja_widgets.py`、`beatoraja_hud.py`、`beatoraja_graph.py`、`beatoraja_decoration.py`、`beatoraja_timing.py`、`beatoraja_covers.py`、`beatoraja_export.py` | 只读一族冻结作者，保留first-match/DP选择、原图尺寸、原生计时与明确gaps；独立导出器用于小切片验证，不修改OMS作者或运行时 |
| beatoraja动画挡板 | `beatoraja_cover_atlas.py`、`beatoraja_covers.py` | 把完整验证帧无损排列为最大2048边长的规则grid；同族Cover/Lift/Graph共享资产，仍使用原生Slider/Hidden/Lift移动与裁切。只读timer精确选格，另按原帧范围控制显示；保留原fps、loopStart、空终止帧、层序与blend。重排逐源PNG和逐目标页处理，缓存只在一个AssetSink内复用；不跨作者共享 |
| beatoraja读数与反馈 | `beatoraja_reading.py`、`beatoraja_gauge.py`、`beatoraja_feedback.py`、`beatoraja_hold.py`、`beatoraja_affine.py`、`beatoraja_barline.py` | 原挡板边缘读数、血条边界与脉冲、真实Gauge/EX变化、长条状态反馈、仿射图与小节线；只使用公开宿主状态，保留时钟、整数几何及alpha量化边界 |
| beatoraja准备期与开场 | `beatoraja_preparation.py`、`beatoraja_entrance.py`、`beatoraja_entrance_art.py` | 原Frame时长、Ready最后1500ms、原位移/透明度/quad与完整录制；只观察公开时钟，不写宿主计时器。缺失READY历史不伪造epoch；整数采样和GPU边缘差异显式保留 |
| beatoraja进度与节拍 | `beatoraja_progress.py`、`beatoraja_beat.py` | 原游标读取宿主歌曲进度；原轨道明暗读取公开节拍时钟。宿主完成余量、STOP与小节相位差异留在收据，不自行推算原谱音乐时钟 |
| beatoraja组件包 | `beatoraja_package.py`、`beatoraja_control_params.py` | 同族共享资产、独立组件片段与稳定选项ID；实际来源逐轴证明可分离的控制生成原生字段值表，其余精确枚举，缺项留在收据。构建前后核工具SHA；CustomTimer同ID须同定义，准备期独占playstart。`tests/BeatorajaPackageProbe.java`用官方JAR核header、片段、完整Frame×Side布局、反序列化及引用闭包；`tests/GraphLuaProbe.java`核宿主Target美术的数值/字体门/原柱高。静态检查不代签游玩 |
| beatoraja证据完整性 | `beatoraja_verify.py` | `package`逐文件核entry/selection、shard与assets摘要、大小、PNG及脚本清单；新收据为`package-receipt.json.txt`，历史`.json`仅在唯一存在时读取，双份拒绝。`capture`核真实完成/退出门与PNG；输出须全新，不改历史收据 |
| beatoraja独立安装 | `Install-BeatorajaOmni.ps1` | 只接受新收据名，短命Python向PowerShell返回名称/族别后退出，再核验源目录、暂存和最终安装的完整清单；不将大侧车树常驻PowerShell。已有版本拒绝，同卷rename不合并。回执写`artifacts/beatoraja-capture/`，不写玩家设置、成绩或当前skin选择 |
| 动画烘焙与beatoraja实际取景 | [IidxSkinBake](../IidxSkinBake/README.md)、[BeatorajaSkinCapture](../BeatorajaSkinCapture/README.md) | 原生产渲染路径的GPU复合验证与实际官方播放器的独立验收分开；不把离线像素检查当作OpenGL性能/视觉通过 |

完整动画导出按需读取选中的烘焙索引，只缓存当前一项；初选规则、显式覆盖顺序、源文件校验及重读时的索引摘要检查分别保留。挡板缓存只保存可复用的像素和帧映射结果，不持有完整输入索引。此边界限制索引缓存，不代表整个导出进程、Java或GPU占用上限；验证入口为`tests/test_beatoraja_bakes.py`与`tests/test_beatoraja_cover_atlas.py`。

### 共用修改的回归范围

改动前列出实际导入/调用关系和受影响输出；以下为选择验证范围的依据，不是每轮无差别重跑清单。先在新目录生成代表输入的结果，确认来源身份、UV/几何、层序、遮罩和动画差异，再按影响进入宿主验证。

| 改动位置 | 必须考虑的消费者与验证 |
| --- | --- |
| 单作品配方、来源别名或素材选择 | 该作品的相关来源族和选项；若同一来源已被两个宿主使用，两边分别验受影响组件 |
| 共用来源解析或中立动画记录 | Standard与Lightning中实际调用该路径的输入；工具测试与代表导出，输出变化后分别验证受影响的OMS与beatoraja消费者 |
| 共用OMS作者生成或客户端皮肤接口 | 两作品的实际消费者；修改客户端时另沿[P1-A验收](../../doc_md/subline/P1-A/DEVELOPMENT_PLAN.md#验证与兼容)覆盖普通包、canonical及相关BMS/mania路径，不只测试某套Omni |
| beatoraja适配器或宿主版本 | 按其实际皮肤加载、完整游玩、配置与重开矩阵验收；触及共用来源处理时再追加受影响OMS线 |
| 仅维护文档 | 仓库文档检查与diff/语义复核，不重建皮肤或刷新产品证据 |

现有Python工具测试入口为`python -B -m unittest discover -s tools/IidxSkinAssets/tests -p 'test_*.py'`；按改动先选相关测试，涉及共用路径时扩大到实际消费者。新适配器focused入口为`python -B -m unittest discover -s tools/IidxSkinAssets/tests -p 'test_beatoraja_*.py'`。每个新shell先执行仓库根`UseDevelopmentStorage.ps1`，完整包与实际Player仍各自验收。冻结旧包只能证明旧包兼容，不能证明改后的生成器；原输入已不可用或没有匹配宿主时明确记为未验，不借另一个系列通过补签。导出参数见`python tools/IidxSkinAssets/beatoraja_export.py --help`；实际运行命令取取景工具README，所有输出要求独立新目录。

来源与派生物目录、身份及证据字段沿[多作品维护约束](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#多作品与双平台维护)。现存库原位保留；首个beatoraja输出使用独立宿主目录，与OMS作者输出及成品分开，原图与中立研究尽量只读复用。每次发布只引用自己的同包收据，详细组件缺口仍回写原作品记录。

开场quad栅格依赖`requirements.txt`固定的NumPy，与现有Pillow共同按原RGBA和两三角UV采样；运行时包只含原生Lua和图像，不要求玩家安装Python或NumPy。工具依赖仍安装或复用非系统盘开发环境，不塞进真实播放器。

原生包默认仍生成`p1,p2,dp`（7/14KEYS）；显式`--modes p1,p2,dp,5p1,5p2`同时生成独立`play5.luaskin`及5KEYS两侧。5K采用源声明的六路，P2位置靠皿；模式和显示侧分别参与缓存、材料和几何选择，不借LR2兼容或截取七键数据。没有10KEYS来源声明。最终包的全主题/模式与实绘验收仍须匹配实际输出。

官方Skin配置递归扫描`.json`，因此审计收据使用`.json.txt`避免菜单完整解析它。`tests/SkinDiscoveryProbe.java`直接调用官方发现逻辑并加载真实header，正式完整包应仅发现`play5/play7/play14.luaskin`；与片段解析、GPU实绘分别验收，不通过移动或省略审计文件降低完整性。

三种源亮度分开处理：Standard lane、Lightning column与lane objects；没有额外全皮肤总亮度。实际来源每个受影响分支只有一层白色brightness carrier。普通drawable用原生RGB，Judge标签和Combo分别放到内部destination；NoteSet不消费外层颜色，因此对选中的原图生成一次RGB衍生，保留alpha、尺寸及透明顶补，默认1保持原像素。Lightning小节线取自己的base原图，Standard没有该slot则保留明确的宿主新增线；几何取整和原arrival fade差异记录在收据。

正式候选的安装示例为`./tools/IidxSkinAssets/Install-BeatorajaOmni.ps1 -Package <已验收组件包目录> -Version v26110700 -Receipt artifacts/beatoraja-capture/install-standard-v26110700.json`，默认目标为实际`D:/beatoraja`。版本号按当日作品/宿主序号选择，不能照例覆盖已有版本。失败保留暂存与回执供诊断；安装后仍须核对本轮建立的个人数据和旧skin保全基线。工具的合成包成功、已有版本拒绝和篡改拒绝测试不代签真实玩家部署。

## 独立 Standard 时期作品

`build_standard_skin.py` 消费来源明确的 Standard 素材库、研究输出及组件目录，基础名称为 **Standard Model Skin Omni Until 26**。来源链区分26、24/26、22/24/26、21/22/24/26及20/21/22/24/26组成库。22来源保留六份框体档案，只有PRESENT、FUTURE及LINCLE/tricoro/SPADA三个CUSTOM主题具备可生成的闭包；22的裸`gmframe0`缺必要字形且没有已证原生加载入口，只留作研究。原21和原20分别使用`source21-gmframe0`/`s21`与`source20-gmframe0`/`s20`独立身份；20组成库的工具枚举为19个可生成主题、20份来源档案，作者生成、打包与各宿主验收仍须分别通过。23 copula与25 CANNON BALLERS仍是后代HDD保留美术，八款26 ARC SCORE仍是活动复刻，不能称3～26连续原版覆盖。来源分类、实际程序身份与未识别边界只在[作品记录](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md)维护，不以生成清单代替成品验收或HDD素材穷尽。

既有版本保留各自历史身份和验证边界，v00/v01/v02取[早期验收](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#v02-验证与交付历史)；当前双宿主交付取[P1-A维护状态](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md#iidx-作品与平台维护状态)。作者生成、正式CLI、归档和Player验收分别成立，复跑须重新核对同包身份，不能沿用旧包结论。工具只复用中立解析及公开合同，不读取Lightning作者包或以其素材补缺。

25框体配对26 HDD的family1 Graph、失败和Classic BGA外框，原十框体中的其余九款使用family0；23/24分别使用24 HDD根族/0族的`s23`/`s24`别名。22独立使用`source22/`框体与组件以及`s22/`公共素材；21使用`source21/gmframe0`和`s21/`五个共用包，20使用`source20/gmframe0`和`s20/`五个共用包。`compose_standard_sources.py`保留原24/26接口，22扩展收固定24个别名，21扩展追加六个core包并保存149个CUSTOM原包与既有来源的严格相等证明。20扩展保留自己的core及三个独立CUSTOM输入；相同像素、素材子集和不同原图分别判定，不因原包不同便复制选项。`source20-turn00`保留本代蓝色内盘，既有Turntable默认`t00`只在20框体中读取该原图，旧主题默认不变。原IFS/AFP/GEO/PNG字节不改，旧组成清单逐层保留。`retained_styles()`与`styles()`按实际输入枚举档案和可生成身份：完整20组成库为20/19，21为19/18，22为18/17。数字`21`始终指既有26 ARC SCORE，不是原21；同名、同图或相同画布不合并来源，也不证明原调用、默认组合或时序一致。

| 入口 | 责任 |
| --- | --- |
| `build_library.py` | 按明确选择提取IFS；显式保留异常纹理名字节，保存原件、XML/UV、AFP/GEO及名称映射 |
| `compose_standard_sources.py` / `standard_source_catalog.py` | 核对独立20/21/22/24/26输入，组成固定别名库并区分保留档案与可生成主题；CUSTOM重复必须以完整原包证明 |
| `compose_standard_research.py` | 复核各来源完整研究闭包；22/21/20扩展分别保留18/19/20份档案，只重绑相同来源文件的路径 |
| `standard_reference.py` | 每款框体完整 narrow/wide/DP 源电影、静态核对图、原几何和 recorded 片段 |
| `standard_components.py` | 原 CUSTOM 图与动画贡献、真实对象状态及共享判定位置；保留源能力与OMS选项适配的区别 |
| `standard_script_masks.py` / `standard_lane_geometry.py` | 离线求值旧FC已核实的矩形脚本遮罩；区分原轨底动画与OMS游玩区域 |
| `standard_presentation_options.py` | 按原绘制顺序拆出轨底与其它框体层，保留祖先、mask、UV 和状态 |
| `standard_reading.py` | 导出各来源的 READY；整合 Start/绿数，只在有对应原图的分支生成专用预览窗与首排提示 |
| `standard_gauge_effect.py` / `standard_failure.py` | 各代原 Gauge 增加电影，以及普通 `miss` 失败电影；完整源帧保留 |
| `standard_controls.py` / `standard_feedback.py` / `standard_cover_readout.py` | 整合时接入真实按键、原 JUDGE/FAST-SLOW 字体与每代钩子，以及实际挡板边缘读数 |
| `standard_graph.py` / `standard_graph_targets.py` | 原 Graph 艺术、实际目标与差分的独立贡献 |
| `standard_graph_notifications.py` | 按来源族导出MYBEST、TARGET、A/AA/AAA和独立update电影，保留完整150帧 |
| `standard_bga.py` | 准备原BGA外框几何JSON；整合时生成手动选择的完整画面/Classic旧式外框贡献 |
| `build_standard_skin.py` | 校验所有贡献属于同一精确来源库或已验证组成库，合并作者闭包；来源收据留在作者目录外 |
| `standard_package_compaction.py` | 在新目录按字段类型缩短身份与引用、复用相同配置文件，保持观察语义身份、素材及几何；输出独立私有校验收据 |

以下是24/26组成库的复跑路径，从仓库根逐条执行，前一阶段成功后再继续；路径须替换为实际已核输入及全新输出。示例的24本体及原下载包已退役，不能直接重跑提取；重新提取须先取得相应HDD，已有来源库与字体可按[来源现状](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#本地来源现状)复用。26库与研究必须互相匹配，且是已恢复异常名字的283包来源；不混用旧282包导出。`--source-font` 必填外部原DF平成Gothic W7 TTC，导出核对实际字体表，不静默换系统字体。24所供TTC与保留26来源字节一致，字号/字格仍属于OMS作者适配，不据此推定24 font ID。`--reading-assets`、`--presentation-assets`、`--gauge-assets`、`--failure-assets`、`--graph-notifications` 均为同一精确库的导出目录，`--bga-geometry` 为独立JSON，六项必填。中间文件、原字体与美术不入公开仓库；复用合格提取库，无需复制整个HDD。

```powershell
. .\UseDevelopmentStorage.ps1
$taskStandardRoot = 'E:/OMS-Development/sources/Standard24-rebuild'
$taskLibrary26 = 'E:/OMS-Development/sources/VerifiedStandard26/library'
$taskResearch26 = 'E:/OMS-Development/sources/VerifiedStandard26/research'
$taskGame24 = 'D:/OMS-Development/sources/LDJ-2017082800'
$taskImageTools = 'F:/zdamexy-workspace/oms/.dev-cache/tools/iidx-assets'
$taskParserRoot = 'F:/zdamexy-workspace/oms/.dev-cache/temp/iidx-afp-research-20261018/sources/bemaniutils'
$taskSourceFont = "$taskGame24/data/font/df-heiseigothic-w7.ttc"
$taskLibrary = "$taskStandardRoot/composed-library"
$taskStyles = 3,8,12,14,16,17,19,21,23,24,25,26
New-Item -ItemType Directory -Path $taskStandardRoot -ErrorAction Stop
python -B tools/IidxSkinAssets/build_library.py --game-root $taskGame24 --graphic-root data/graphic --output "$taskStandardRoot/library24" --selection tools/IidxSkinAssets/selection-24-hdd.json --ifstools-path $taskImageTools
python -B tools/IidxSkinAssets/compose_standard_sources.py --library26 $taskLibrary26 --library24 "$taskStandardRoot/library24" --output $taskLibrary
python -B tools/IidxSkinAssets/standard_reference.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/research23" --styles 23 --common-family s23 --recorded
python -B tools/IidxSkinAssets/standard_reference.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/research24" --styles 24 --common-family s24 --recorded
python -B tools/IidxSkinAssets/compose_standard_research.py --library $taskLibrary --base-research $taskResearch26 --research23 "$taskStandardRoot/research23" --research24 "$taskStandardRoot/research24" --output "$taskStandardRoot/research"
python -B tools/IidxSkinAssets/standard_components.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --frame-maps "$taskStandardRoot/research/frame-maps.json" --output "$taskStandardRoot/components" --modules notes,charge-notes,judgement,explosion,key-beam,lane-cover,lift-art,turntable,graph-area,full-combo
python -B tools/IidxSkinAssets/standard_presentation_options.py --library $taskLibrary --research "$taskStandardRoot/research" --output "$taskStandardRoot/presentation" --styles $taskStyles
python -B tools/IidxSkinAssets/standard_reading.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/reading"
python -B tools/IidxSkinAssets/standard_gauge_effect.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/gauge"
python -B tools/IidxSkinAssets/standard_failure.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/failure"
python -B tools/IidxSkinAssets/standard_graph_notifications.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/graph-notifications"
python -B tools/IidxSkinAssets/standard_bga.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/bga/source-geometry.json"
python -B tools/IidxSkinAssets/build_standard_skin.py --library $taskLibrary --research "$taskStandardRoot/research" --components "$taskStandardRoot/components" --image-tools $taskImageTools --reading-assets "$taskStandardRoot/reading" --presentation-assets "$taskStandardRoot/presentation" --gauge-assets "$taskStandardRoot/gauge" --failure-assets "$taskStandardRoot/failure" --graph-notifications "$taskStandardRoot/graph-notifications" --bga-geometry "$taskStandardRoot/bga/source-geometry.json" --source-font $taskSourceFont --output "$taskStandardRoot/author"
python -B tools/IidxSkinAssets/standard_package_compaction.py --source "$taskStandardRoot/author" --output "$taskStandardRoot/author-compact" --receipt "$taskStandardRoot/receipts/package-compaction.json"
dotnet run --project tools/SkinAuthoring -- check "$taskStandardRoot/author-compact"
dotnet run --project tools/SkinAuthoring -- pack "$taskStandardRoot/author-compact" "$taskStandardRoot/Standard26.osk"
```

纯26复跑仍可使用合格283包库及匹配研究，不经过组成步骤；需重提取时，先重新取得26 HDD，再以 `--graphic-root contents/data/graphic --selection tools/IidxSkinAssets/selection-26-hdd.json --preserve-raw-texture-names` 生成新库。异常名恢复按原始bytes寻找精确MD5条目，使用安全落盘名并保存 `texturelist.original.bin` 与 `texturelist.name-map.json`，不猜字符、不替换原IFS；正常名称沿原解码行为，其它错误仍明确失败。恢复名字不等于这些图已被作品采用。

21追加从已完整核验的155包`library21-r1`和旧22组成库开始；本轮选择文件与`audit_ifs.py`属于本地来源审计，公仓没有可直接套用的`selection-21-hdd.json`。21本体已按[来源现状](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#本地来源现状)退役；需要重新提取时，先重新取得21 HDD并确认选择、原包身份及解析结果，不能把22选单或脚本参数当作21资格。存储边界取[AGENTS](../../AGENTS.md#开发磁盘约束)：保留的原机参照在`D:/OMS-Development/sources/SPADA-20261108/`，提取、研究、作者与宿主候选在独立的`OMS-Standard-Model-21-20261108/`父目录，旧22/24/26来源和Lightning保持原位。

以下仅追加来源及研究；变量指向本机已保留的输入，输出必须全新。完成后，用新的`$taskLibrary`、`$taskStandardRoot/research/frame-maps.json`及下列18个`$taskStyles`继续上方从`standard_components.py`开始的组件、分层、Ready、Gauge、Failure、通知、BGA及作者流程。所有贡献必须重新绑定新组成库，不能直接把旧目录当作新库导出；Source21新增只使用自己的图片与几何，既有17主题输出另做等价核对。

```powershell
. .\UseDevelopmentStorage.ps1
$taskStandardRoot = 'D:/OMS-Development/sources/OMS-Standard-Model-21-20261108/rebuild-new'
$taskLibrary21 = 'D:/OMS-Development/sources/OMS-Standard-Model-21-20261108/library21-r1'
$taskBase22 = 'D:/OMS-Development/sources/OMS-Standard-Model-22-20261108/composed-library-r1'
$taskResearch26 = 'E:/OMS-Development/sources/OMS-Standard-Model-Until26-20261105/family1-r1/research'
$taskResearch23 = 'E:/OMS-Development/sources/OMS-Standard-Model-24-20261107/research23'
$taskResearch24 = 'E:/OMS-Development/sources/OMS-Standard-Model-24-20261107/research24'
$taskResearch22 = 'D:/OMS-Development/sources/OMS-Standard-Model-22-20261108/research22-r1'
$taskSourceFont = 'D:/OMS-Development/sources/OMS-Standard-Model-21-20261108/source-fonts-r1/df-heiseigothic-w7.ttc'
$taskImageTools = 'F:/zdamexy-workspace/oms/.dev-cache/tools/iidx-assets'
$taskParserRoot = 'F:/zdamexy-workspace/oms/.dev-cache/temp/iidx-afp-research-20261018/sources/bemaniutils'
$taskLibrary = "$taskStandardRoot/composed-library"
$taskStyles = 3,8,12,14,16,17,19,21,23,24,25,26,'source22-gmframe0-00','source22-gmframe0-01','source22-gmframe8','source22-gmframe9','source22-gmframe10','source21-gmframe0'
New-Item -ItemType Directory -Path $taskStandardRoot -ErrorAction Stop
python -B tools/IidxSkinAssets/compose_standard_sources.py --base-library $taskBase22 --library21 $taskLibrary21 --output $taskLibrary
python -B tools/IidxSkinAssets/standard_reference.py --library $taskLibrary --bemani-root $taskParserRoot --image-tools $taskImageTools --output "$taskStandardRoot/research21" --styles source21-gmframe0 --common-family s21 --recorded
python -B tools/IidxSkinAssets/compose_standard_research.py --library $taskLibrary --base-research $taskResearch26 --research23 $taskResearch23 --research24 $taskResearch24 --research22 $taskResearch22 --research21 "$taskStandardRoot/research21" --output "$taskStandardRoot/research"
```

20追加使用已核验的21组成库和独立20库，通过`compose_standard_sources.py --library20`接入；`standard_reference.py --styles source20-gmframe0 --common-family s20 --recorded`只生成本代研究，再以`compose_standard_research.py --research20`连同既有输入重新组成研究闭包。20的选择清单和全IFS盘点是本地审计输入，不是可直接套用其它HDD的公有选择文件。组件、分层、READY、Gauge、Failure、通知、BGA及作者都须绑定新的组成库摘要；不能只换主清单而复用未经复核的旧导出。存储边界取[AGENTS](../../AGENTS.md#开发磁盘约束)，独立来源与资格取[20记录](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#2026-11-09-20-原版来源接入)。

`--frame-maps` 必须是JSON文件，不能传研究目录；纯26输入保留十份来源映射，24/26为十二份，22/24/26为十八份，21/22/24/26为十九份，20/21/22/24/26为二十份。后三种输入分别有十七、十八、十九份具有主题生成资格，22裸包始终仅归档。每项指向各自 `skin-reference-map.json`，所有路径须位于该JSON目录下。来源族显式传入，不能从画布尺寸猜测。组成研究只在重新核对全部原输入字节后复用旧导出，不修改旧研究。当前代码从零生成时包含现有组件修正；仅复用早期组件导出时才使用 `--component-overrides` 加载同一来源身份的修订目录。`standard_feedback.prepare_feedback_font()` 生成两张数字atlas和独立静态标签；字形区域放在glyph的 `rect`，资源声明不含 `region`，同一规范化路径只声明一个资源。Start、Graph与挡板读数按各自资格复用这些字体。

21的`effect/playm_ef_rev3`是原程序按名称动态重绑的占位，`s21/common`与`s21/gameparts`存在不同原图，当前尚未确认最终资源owner。`standard_reference.py`只对这一精确身份保留两候选和未决原因；命名占位不作为静态美术选图，真正静态可见引用仍须有唯一来源，其它冲突继续报错。`txt_tutorial`属于未提取的原教程包，不能借普通演奏闭包宣称教程已支持。原字体、HUD hook和当前绿数已分别取证，但完整Start策略、Graph调用时序和原软件机能不由相同AFP字节代签；这些限制与新作者、各宿主实际验收分开。

20研究保留自己的八个电影：`1p_frame`、`2p_frame`、`dp_frame`、`center_frame_sp`、`center_frame_dp`、`center_frame_wide_1p`、`center_frame_wide_2p`及`center_frame_2pp`。实际DP作者只绘一次`dp_frame`与一次`center_frame_dp`，后者包含两个读谱Stage；不能套21的左右DP电影名或重复绘制。第八个电影保留为来源研究，不凭名字推定已支持的软件模式。框体轨底、按键、HUD、BGA外框及默认转盘沿本代原图与GEO，其它CUSTOM图按来源相等证明和宿主投影分别说明；中心位移由本代程序setter单独资格，窄框1P/2P为+35/−35，wide/DP为0。

20的HUD数字取自身表与原锚点链：Score六位、Maxcombo四位及当前BPM三位使用34px advance，小BPM三位使用21px advance，高位空槽为0.3透明度的原0字形；Graph主数字另按本代表使用四位/22px advance，图片宽度不是advance的证据。七位OMS Score缩入原六位字段仍是有界作者适配。Hi-Speed由本代font2重画，自己的TTC、cache22、12×20固定格、左上原点及青色`%1.2f`均有本代调用资格，使用独立HUD字体声明并共享原atlas。Start/Cover的天然GDI多字advance尚未完整资格，其12×20固定格明确是宿主适配；额外Graph差值也保留该适配边界，不能借Hi-Speed资格或26的font5签收。

20的MIN/MAX数值和标签在极值相等时共同隐藏。OMS以已有`timing.bpm-min/max`的非整数极值，经subtract→ceil→min构造显隐门；此作者要求含`b40ee0ce`或更新代码的OMS，并需重启到该运行时，单独更新工具不能补齐core。beatoraja官方0.8.9的`SongData`及公开90/91号只提供整数极值，没有对应浮点极值API，因此128.01→128.99会同为128并隐藏；这是已记录的宿主精度限制，不改官方JAR，也不冒称与OMS小数极值一致。

20的十个Graph电影均无`customize` hook，MAX/baseline属于原panel。`graph-area`对20保留原版固定panel，已有艺术选项不向该框体叠26的层。beatoraja保持Graph Area属性及旧主题菜单，只在20的Frame条目提示`Graph Area: fixed original panel`；该分支的空贡献须逐项确认manifest/scene/INI三条路径确为其blank别名，不放宽其它空输出检查。该提示与导出路径资格不代签最终构建或实绘。20的`playm_music_point`则由独立程序caller绘制，不需要AFP命名hook；自身原图、加色、行程10～415及120tick正弦入场分别取证。作者以2000ms准备期和逐源帧step轨迹表达入场，以宿主`timing.progress`移动游标、`timing.beat`驱动50档相位alpha；原终止事件时长及可变整数beatPeriod未被重建，宿主相位和量化边界留在适配收据。

`standard_bga.py` 的准备入口输出全新私有JSON，`build_standard_skin.py --bga-geometry` 读取并复核其中原文件、几何与完整入场/循环状态。BMS模块 `bga-frame` 默认 `off`（完整画面），`on` 为Classic BGA Frame（旧式外框）；它是人工美术选择，因为OMS没有原IIDX旧曲版本或Camera状态，不自动猜旧曲或模拟Camera。SP保留原PNG/UV与四边形，并裁在现有框体的BGA开口内；DP没有对应Classic源钩子，两项均使用普通开口。原20、原21的DP各自保留Graph开启时的左两窗作者政策，关闭时各按自身透明孔及独立原机证据声明左右四窗，两个BGA Frame选项均适用；不能用21的观察为20补签。其它来源保留既有路由。20的cover原尺寸单独核对；窗口fit、Qpro区域复制和662px公共HUD裁切仍是宿主适配，原机逐像素等价另验。

`standard_graph_notifications.py` 输出目录中的 `graph-notifications.json` 使用 `oms-standard-graph-notifications.v1`，含 `librarySHA256`、`files` 和按输入确定的 `families["0"/"1"/"s23"/"s24"/"s22"/"s21"/"s20"].clips`；每族键为 `mybest/target/aaa/aa/a/update`。每片保留280×720、60fps、150源帧及终止空帧，非循环；A/AA仅替换原 `lv_pass` 命名子对象的原图，其余几何、状态、颜色和帧不变。整合器在现有PACEMAKER分支中声明 `scoreCrossing`：真实PB/目标正阈值用严格超过，A/AA/AAA用达到；每个阈值只消费一次，同一计分更新跨多线时共享update仅重启一次，等级只显示最高已达档。早期来源的通知层序和目标政策属于已明确的OMS适配，不把26调用证据套成其它版本程序事实；s22另有自身层序证据，s21/s20仍各保留该调用边界。`graph-cutin` 默认开启，电影只用真实 `score.crossing` 起点，不用挂载或墙钟补造过线时间，也不延长Results等待；各版实测范围见作品记录。

原26的18款Full Combo与组成库新增的24旧`fcombo00`分开保留；后者的矩形脚本遮罩由离线窄适配器求值，未经核实的形状明确失败，不引入运行时脚本。各P1/P2/DP源电影自动使用无损原像素atlas：逐图核对RGBA，保留nearest/clamp采样并重复边缘像素；不重采样、改色、裁图或旋转。只有纹理引用及UV重定位，反向UV误差须不超过`1e-12`；还原后核对GEO的XYZ、拓扑、层级、mask、滤镜、状态、相机、帧与终止空帧。原图库保留原PNG；成品atlas文件字节不同，不能声称所有成品PNG都是原文件。原时长及已核层序继续保留，真实Player仍须检查完整演出。

压缩步骤读取已生成的作者目录，要求输出目录和收据路径全新、彼此独立，且都在输入目录之外。按字段类型缩短 texture/bitmap-font 引用、track/keyframe/binding/variant/case 声明 ID，以及 node/template/instance ID 与对应的 target/template 引用，不批量替换文字或条件值。取景观察使用的 `.reading.`、`.arrival.`、`.best.`、`.cutin.` 节点及以 `.current.value` 结尾的节点保留完整 ID；animation、machine/state、数值来源、选项及 C3 布局目标身份保持。INI 字节、material marker、PNG 文件字节保持；仅重命名不受 INI/material 保护的资源与录制路径，不因图片同字节合并不同来源的资源。

catalog 实际引用且输出字节完全相同的 manifest/scene/INI 文件可共用字典序第一个原路径，同步改写 catalog 引用；固定的 manifest.scene 合同值不变。scene 身份与引用须通过逆向映射恢复原结构，catalog 改动按路径逐项还原；recorded 文件只改纹理引用，几何、UV、变换、颜色、帧和时间的数值文本保持。私有收据保存完整映射、配置别名、引用改动及逐文件校验，不进入 OSK。按唯一输出文件计算的整包配置按现行归档总限 **32 MiB** 检查，实际选中组合仍限 **384 个资源**。22扩展的配置超过旧16MiB门，需使用本轮更新后的OMS；单条目、总包、压缩比和其它运行预算保持。压缩后必须对 `author-compact` 执行正式 `check`、`pack`，并以同一包完成真实 Player 验收，不能用压缩前目录或逆向校验代替。

Gauge 导出提供原 one-shot 与 loop；整合器按真实增加历史和 Clear 状态组织初始挂载循环。JUDGE 使用 Global `decoration` 全画布信息 marker，BMS/mania 各自按 `layout.ruleset` 显示；失败片段独立挂在直接场景树的 Global `hud.text` 前景，显式 Global 子节点保持完整 SafeBounds，才能覆盖最后的判定。JUDGE 开关、开场隐藏与失败生命周期分别控制，不让窄 footer 的 material-selected 投影裁掉失败画面。失败录制使用公开事件 `gameplay.fail`，不是 `gameplay.failed`；源帧与独立失败演出寿命分别负责素材和宿主行为。Normal 预览只读取唯一原生驱动的实际 phase；26来源的16-note/开合与OMS两音符、首排脉冲、0～1000白字等适配写入收据。21、22及23/24保留分支没有专用Normal预览窗和首排cue原图，不输出这些作者装饰与声明，仍保留OMS原生轨道内预览回退；21/22也不加入后代绿数端点范围。没有专用艺术不等于关闭原生调速能力，不从26补图冒充旧版。

来源收据写在作者目录外，不能随 OSK 打包。作者检查覆盖单选项加其余默认值及明确条件的代表组合，不展开所有选择的笛卡尔积，也不代替[真实 Player 取景](../StandardSkinCapture/README.md)。命令成功只证明各自阶段，最终交付仍须核对同包身份、闭包和实际演奏；原 v00 的检查与图片不可复用为新候选签收。

## 统一 Lightning 时期作品

当前整合入口为 `build_omni_skin.py`，作者作品基础名称更正为 **Lightning Model Skin Omni Until 33**，默认33；27～33和八支BPL进入同一Game Frame选项。旧版的 Lighting 文件名与字节保留，不借本次名称纠正继续开发该作品。各代及BPL的candidate09目录是整合器当前读取的Frame来源，重建时须保留；它们不再作为多套成品交付。Until34不在本轮范围。

Omni 是供作者使用及熟人间私下分享的独立 `.osk`，不内置到 OMS，也不随客户端公开发行或公开制作套件分发。客户端的通用皮肤能力和素材作品分开交付。制作 Omni 不改变[各玩法的首次选择与缺件处理](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#内置皮肤与星轨退役)。

最终Omni交付文件追加`.vyymmddxx`版本，`xx`为当日从`00`开始递增的两位序号，统一收存在[总工作区入口](../../../AGENTS.md)约定的`deliverables/skins/`中，每版附说明、SHA256与原验证记录；日期按Asia/Shanghai，旧版不改名或覆盖。仅为已验证包改文件名时，逐字节核对并保留原验收日期，不重打包或冒充新产品验收。作者源、独立参照与长期研究证据按[开发磁盘约束](../../AGENTS.md#开发磁盘约束)收存，本机统一在`E:\OMS-Development\sources/`与`evidence/`；历史绝对路径按[归并表](../../doc_md/mainline/CHANGELOG.md#2026-10-27oms外置开发目录归并)换算，原收据与来源快照保持。版本化私有产物不作为源码文档的内容依赖。

Omni所有可见开关默认开启，包含Graph Area与实时JUDGE；模式/键数的显式保存值继续按原合同优先，不把BMS设置隐式复制给mania。首排预告保留真实滚动退场，同时受准备阶段约束，与GET READY一起结束。`build_omni_skin.py --repackage-directory`从冻结作者闭包重建时也执行这两项修正，并保留原素材字节。

新增来源工具 `build_customization_catalog.py` 建完整原始UV/AFP/GEO库；`build_fullcombo_catalog.py` 与 `export_customization_animations.py` 输出中立记录数据；`customization_modules.py` 生成共用选项和贡献闭包。整合工具仅打开经过核对的独立库，不打开游戏安装。已有冻结模块可用 `--modules-directory` 重用，逐文件SHA一致后复制，避免重复提取。

```powershell
. .\UseDevelopmentStorage.ps1
$env:PYTHONPATH = (Resolve-Path '.dev-cache/tools/iidx-assets').Path
python -X utf8 tools/IidxSkinAssets/build_omni_skin.py --frames-root 'Y:\FrameCandidates' --custom-library 'Y:\OriginalCustomLibrary' --fc-catalog 'Y:\FullComboLibrary\runtime-v2-catalog.json' --modules-directory 'Y:\FrozenModules' --music-progress-reference 'Y:\MusicProgressReference\source-geometry.json' --output 'Y:\OmniAuthor'
dotnet run --project tools/SkinAuthoring -- check 'Y:\OmniAuthor'
```

重新导出模块时省略 `--modules-directory`，改为提供 `--bemani-root`（与来源收据一致的独立 bemaniutils checkout）、`--image-tools`（下方依赖目录）和 `--frame-maps`。后者是15个Frame ID到各自原始 `skin-reference-map.json` 的JSON映射，路径相对映射文件所在目录并须位于其下；例如 `{"iidx33":"iidx33/skin-reference-map.json",...}`。`customization_modules.py` 接受相同三项参数；单独导出动画也须显式提供前两项，不再依赖某天的研究缓存路径。AFP解析器版本取来源收据，不由脚本自动下载或更新；玩家导入成品只需要对应OMS版本。

实际选项包括15框体、27爆炸、46转盘、21判定、12音符、11套CN/HCN、15光柱、366挡板和25FC；Graph Area可选空白或366同源艺术，LIFT仅保留366款艺术、默认000，紧接Lane Cover。音符/CN尺寸、EXP缩放、光柱长度独立于设计。notes11缺少原尺寸档，复用同11原图做显式作者纵缩，不能换00冒充；HCN额外配色是同款CN原材质的作者选项，不声称已确认官方颜色编号。

`build_lighting_lift_default.py --source 'Y:\OldAuthor' --output 'Y:\FreshSibling'`仅修正冻结包的LIFT目录，不执行旧几何修复或重新导出素材；适用于已压缩本地ID的当前作者。它移除作者额外添加的`blank`纯黑款及其无引用文件，将默认改为`l000`，并把配置放在Lane Cover之后。新目录有1271款/539张预览；保留款式ID、贡献字节与选中上界不变，黑色内层衬底仍是艺术图的组成，不是可选款。普通源生成及旧冻结模块入口采用相同规则；后续亮度/轨底、HUD、高度和百分比工具接受旧1272/540及新1271/539两种父目录，并按实际输入登记保全数量，不改玩家保存值。

`note_geometry.py`在完整导出和旧包重建时分别归一BMS与mania的单点、长条头尾。BMS原22.5载体、模板及身体保持；mania按原00标记图尺寸和实际48参考宽度换算高度/偏移，以不同C4资源名选择专用模板，只复制九张原图为逐字节相同的标记别名。不改图片或公共host，不同时实例化两套音符；CN/HCN资源变体保留。真实游玩须另核原生AutoSize高度、替代Sprite矩形及1080p原图尺寸，codec或自动演奏计分通过不证明音符可见。

根options使用33框体、源00部件、normal尺寸；FC默认为已确认33主题的fc24，fc00标为通用款，全部25个旧选值保留。fcombo24原角色图明示33及果汁主题，原机菜单默认ID尚未实测；生成或重包不会读取、改写玩家已保存选值。Graph等适用开关默认开启。最新细节构建器接入真实当前/理论满分、符合当前用户/谱面/玩法/完整mods的有效本地个人最好，以及BMS EX的AAA/AA/A目标；无记录或非EX玩法不制造目标值，没有联网对手成绩。LIFT仅跟随BMS原生抬升。FC保留三布局终止空帧和原时长，19为3500ms、24为3000ms，其它2500ms；滤镜顺序和真实host设置仍待原版画面校准。

`build_lighting_details.py`在已验证的完整v14作者目录上增量制作开场版本，写入全新作者目录及相邻`.osk`。旧CUSTOM、FC资源和INI保留，只校准上述FC默认与两款标签；`lighting_lane_intro.py`消费15框体各自SP/DP的原始轨道开场记录，`lighting_ready.py`消费完整`1p_ready`父movie（含出现和退场），`lighting_panels.py`换用完整JUDGE原图并声明实际AUTO/有符号偏移与滑入。旧外框组件入场曲线保留，仅切到公开准备时钟；不向规则集加入IIDX布局或演出名字。

Graph开启时收窄SP的原生BGA窗口；DP使用左侧视频，右列留给图表。DP的JUDGE位于右下角，单独开启时限制右侧视频底端；旧27DP窗口跨入底部HUD保留区的问题在作者INI修正，不放宽公共避让检查。Graph/JUDGE、首排预告、外框入场、轨道开场和GET READY均默认开启，可分别切换。预告保留原`start_notes_s/w/b`三图，仅筛选全谱最早同排，并在原生音符进入可视区域前退出，最迟与准备阶段一起退出；空槽或之后各轨的首音不再另播。转盘00两侧顺时针已有实际参照；位置、蓝光波形、血条闪烁周期和转盘常转速度仍为作者适配，不能当作原机精确校准。

`lighting_motion.replace_gauge_front`可在冻结的v15贡献上迁移前沿，不重新解包或改写原图。每个唯一Frame布局调用一次，v15实物宽8px须显式传`gauge_dot_width_px=8`；当前完整fill及其mode分支沿完整UV裁出末端窄条，P2保留原补偿。中性明暗调制使前沿真正闪烁，NORMAL过线及Hard/EX HARD/Hazard跟随本体颜色，通用引擎不写IIDX颜色规则；旧dot声明仅在无引用时退休，物理文件由新闭包排除。迁移冲突不提交半改，重复执行不变；作者发布后仍须检查公开codec和原生绘制。

`lighting_persistent.py`先按原层次重绘并逐RGBA核对旧背景，再排除明确组件重绘；输出独立reference，输入作者和素材只读。已核范围为28的lane-base入场、33及七支S5队伍各自的持续星形，共9框体/27布局。BPL必须保留原safe-BGA开口与DP固定符号层，不套33的组合；原星PNG、UV、mask与源循环分别保全，不擦图或烘焙整屏序列。`upgrade_lighting_components.py --source <原作者> --reference <完整reference.json> --output <全新作者目录>`消费该证据，生成新闭包和相邻OSK；`lighting_local_ids.py`仅缩短CN/Judge的内部声明及类型明确的引用，资源/字形/动画/拓扑/路径/选项键保持，减少配置重复。生成后的预算、codec与实际Player仍须独立验收，详见[持续组件记录](../../doc_md/other/OMNI_OPENINGS_20261021.md#2026-10-24持续组件与原版参照复核)。

Start设置迁移分两步：`build_lighting_start_options.py`消费实际菜单的显式review JSON及原canonical小节线PNG，增加一个共用物件RGB亮度设置；`build_lighting_columns.py`另消费45布局的原轨底分层reference和独立review JSON，增加Column设置。两者均新建作者兄弟目录和相邻OSK，拒绝改旧作者；父目录款式、预览及旧选值保全。物件与轨底是两个设置，不能按五类物件再造五个独立旋钮，具体范围和历史1272/540证据取[Start记录](../../doc_md/other/OMNI_START_OPTIONS_20261024.md)。

`lighting_columns.py`按原网格、UV、mask、Alpha和采样拆开底色，先证实源图重合成一致；保留28开场的base/column交错次序、hold和sentinel，同时退出C4/C5的旧baked游戏纹理。`--mode probe/merge`只产研究reference，`--mode upgrade`必须有完整15框体×三布局及哈希固定的`--reviewed-column`；JSON精确字段和准入见工具模块说明。没有review输入时不推断范围、步长或原版内部混合。构建后仍须现行CLI、实际Player的默认/最低值像素及非column区域验证，离线图不代签GPU或前台性能。

`build_lighting_native_hud.py`在下一份全新作者中，仅为45份Frame manifest的225个既有profile增加公开`modsRect`，将同一个OMS原生ModDisplay放到柜体空位，避免遮住Graph分数。其余布局、scene字节、素材、选项、预览保持；这是OMS摆位适配，不生成IIDX Mod美术或改变输入/计分。

`build_lighting_judgement_position.py`消费独立review JSON中真实游玩−2/0/+1/+10位移和OFF证据，以及225个profile/42组SD-HD贡献的几何审查，新增整体高度配置与独立内层关闭门。位移由既有根与同高关闭门各分半，守单节点绝对位置4预算，不增加额外节点或放宽限制。三种布局沿既有宿主高度换算，原行排版、字体、RGB和生命周期保持；锚点间线性插值、P2/DP沿用位移均明确属于OMS作者适配，未以设置页缩图或其它侧别代签逐像素校准。未取得完整review时拒绝生成。

`build_lighting_gameplay_controls.py`从冻结父作者及独立完整原图库新建游玩Start面板、上下挡板/LIFT白绿字和SUB TARGET。它核原AFP/GEO、窗口/字形来源及白字着色与原绿字逐RGBA相等；上下白字分别读真实Sudden/Hidden单位与active，LIFT位置沿原生已应用offset，mania不显示BMS调速面板。读数在完整Stage坐标跟随真实边缘，横排叶子保持合法像素尺寸，不随挡板长度或透明度缩放。Normal栏位与滑块沿OMS原速度范围，原机档位到倍率整表未推定。SUB只在主目标缺数据时接替，两者缺数据显示NO DATA，不生成对手或全国成绩。

为守原预算，工具先证明15框体三布局的Graph声明归一后相同，再用实际`layout.presentation`和受限x/width变体共用；不依赖DP不适用的保存layout选项。366款LIFT的重复字体/读数改为同一原生边缘模板，FC只给原PNG建立更短的内容路径，原资源ID、像素、动画与选值保持。父作者和原包只读，新包必须另过当前CLI、真实Player和配置保存；闭包/CRC成功不代表引擎或画面验收。完整本轮边界取[游玩调速记录](../../doc_md/other/OMNI_GAMEPLAY_CONTROLS_20261025.md)。

`audit_lighting_asset_usage.py`将冻结作者闭包与独立原图库逐RGBA比较，展开压缩scene、C2选项/条件、INI、字形与atlas裁片，并核对显式派生/tint收据。输出来源引用JSONL、独立像素候选及联系表，区分直接/等像素引用、已确认派生、待核候选、范围外及证据不足；没有直接打包原PNG不等于未使用，候选不等于缺失功能。主库未解包的IFS仍属未查范围。输入保持只读，输出必须是独立新目录，完整清单和图片仅留本地。参数`--derivation-receipt / --tint-receipt / --module-receipt`可重复提供，只接受实际生成收据，不按名称推断派生。

`build_lighting_pacemaker_targets.py`将原graph-target以同ID迁入C2，保留六个旧值/默认并加PACEMAKER NEXT；只发布所选目标及必要SUB树以守原预算。`build_lighting_timing_display.py`在下一独立作者中接四张原FAST/SLOW图片，增加BMS专用A/B/C、Separate Display及OFF，默认A。它必须消费独立`--positions`审查收据，核对15框体/既有全部Judgement款的相同宿主，以及105分支的声明/引用ID；不凭菜单预览推断原生精确坐标。两步均拒绝覆盖父作者和旧OSK，不增加字体/预算；数据资格、真实原版证据与OMS适配边界见[本轮记录](../../doc_md/other/OMNI_GAMEPLAY_COMPLETION_20261026.md)。

`build_lighting_auto_assist.py`在新作者中为真实`object.auto-assist=scratch`接入原AUTO SCRATCH短皿及长皿头身尾，普通物件与完整Autoplay保持原图。每个material模板只保留一个slot owner，逐边验证所有可见/隐藏分支继承；`notes_hcn01_long`的原24px AUTO端点与27px普通端点分支保留各自尺寸，不借joint充当body。`build_lighting_score_graph_roles.py`随后增加独立PB柱并分别使用原蓝/绿/红图，调用须提供父OSK的`--parent-sha256`；固定三柱几何是OMS作者适配，PB/主目标/SUB/NO DATA继续取真实状态。

`lighting_dynamic_cover.py --library ... --output ... --bemani-root ... --image-tools ...`从哈希固定的独立源导出lane345完整cat256@60与border128@60，各自保留循环，不将截短成品重复为后半段。输出带512tick原child和128tick原border证明的reference；`build_lighting_dynamic_cover.py --source ... --output ... --reference ...`将其接入新作者的既有三处消费者。仅一张派生atlas使用lossless/exact WebP以守原编码字节预算，整页RGBA含透明RGB逐字节核对，其余原PNG保持。三步均新建兄弟目录/OSK、保全父包与预览；离线budget/CRC及原图证明不代签C3实际挂载、原机CUSTOM或设备体验。

`build_lighting_combo_states.py --source ... --output ... --library ... --parent-sha256 ...`接续冻结父作者，为21种Judgement接入原blue/white/pink label及对应blue/green/red COMBO字形；yellow继续沿原GREAT规则。蓝→绿→粉各100ms是明确OMS作者节奏，使用真实group的`judgement.hit`起点，不冒称原机精确相位。BMS零连击与两玩法label-only均使用单独居中label，普通mania零数保持。共用模板依据真实`layout.presentation`选择受限y坐标；新增`combo.active`只读真实score。选中字体上限12，其余预算保持；Frame独占且未被INI引用的PNG可缩短路径，每次完整SHA256检查占位碰撞，保留原图字节、Frame场景、全部INI及539预览。生成失败保留诊断，不覆盖父作者或旧OSK；最终仍须当前CLI及实际Player验证。

`build_lighting_gauge_state.py --source ... --output ... --library ... --parent-sha256 ...`在新作者的45个Frame布局读取真实BMS Clear门槛和状态；P2补偿标线方向，survival不画0%线，HAZARD使用明确的生存标识。原图与原有模式分支保留，不据EVENT2文件名认领本代HAZARD，也不借33蓝条；新增子树对mania关闭。`lighting_gauge_state.py`只压缩已证明无任何引用的program/case/keyframe身份，并避开全包其它模块的所有ID；节点/resource/font/material/INI身份保持。私有媒体短别名排除全部C4/INI引用，完整SHA校核占位碰撞。反向身份映射并移除新增子树后必须完整恢复原Frame JSON；旧媒体、非Frame场景、选值和539预览逐字节保全。无新配置、bitmap字体或预算放宽；生成/离线证明仍需当前CLI及真实Player验收。

```powershell
. .\UseDevelopmentStorage.ps1
python -B tools/IidxSkinAssets/audit_lighting_asset_usage.py --author 'Y:\FrozenAuthor' --library 'Y:\OriginalCustomLibrary' --fullcombo 'Y:\FullComboLibrary\v3' --localized 'Y:\LocalizedLibrary' --output 'Y:\FreshUsageAudit'
python -B tools/IidxSkinAssets/build_lighting_pacemaker_targets.py --source 'Y:\FrozenControlsAuthor' --output 'Y:\FreshNextAuthor'
python -B tools/IidxSkinAssets/build_lighting_timing_display.py --source 'Y:\FreshNextAuthor' --library 'Y:\OriginalCustomLibrary' --positions 'Y:\ReviewedTimingPositions.json' --output 'Y:\FreshTimingAuthor'
```

```powershell
. .\UseDevelopmentStorage.ps1
python -B tools/IidxSkinAssets/build_lighting_gameplay_controls.py --source 'Y:\PreviousOmniAuthor' --library 'Y:\OriginalCustomLibrary' --output 'Y:\NextOmniAuthor' --evidence 'Y:\GameplayControlsEvidence'
python -B tools/IidxSkinAssets/test_lighting_gameplay_controls.py
dotnet run --project tools/SkinAuthoring -- check 'Y:\NextOmniAuthor'
```

`build_lighting_percentage_target.py`在再下一份全新作者中追加百分比目标及0..100、步长1、默认50的数值配置。范围/默认取官方说明，review的`authorStep:1`单独记录作者整数步长，不冒称原版十键精度；原版50档实际选中的截图另行固定，旧五档目标保全。原柱使用已有非循环配置采样轴，原数字旁用普通文字显示百分号，不猜算原版EX整数取整、rotate或Ghost。两个工具均保全父作者/OSK及父目录的全部款式和预览，发布前仍须当前CLI与真实Player验收。

```powershell
. .\UseDevelopmentStorage.ps1
python -B tools/IidxSkinAssets/build_lighting_columns.py --mode upgrade --source 'Y:\SharedBrightnessOmniAuthor' --column-reference 'Y:\ColumnSource\reference.json' --reviewed-column 'Y:\ColumnReview\reviewed-column.json' --output 'Y:\ColumnOmniAuthor'
python -B tools/IidxSkinAssets/build_lighting_native_hud.py --source 'Y:\ColumnOmniAuthor' --output 'Y:\NextOmniAuthor'
```

`upgrade_lighting_components.py`同时调用`lighting_motion.retime_turntable_idle`，只将冻结转盘贡献的四条常转轨迹从4000ms改为1000ms一圈，其余几何、方向和设备counts/revolutions轨迹保持。此值是依据参照画面速度量级选择的作者近似，未证明原机固定周期，也不接BPM时钟；历史完整生成器的4000ms默认不追溯改写。冲突先完整校验再拒绝，已升级的输入可幂等复核。

原版新采样已直接证明默认j00的蓝/绿/粉三套标签和数字同步变化，但当前采图速度会影响观测驻留，尚未唯一校准源周期和命中原点。未标定的PG迁移原型只留本地诊断，不参与本入口或发布，不给所有21套套用猜定周期。

各款转盘只在加载期选择当前框体贡献，游玩不计算其它14框体的马达。设备相对counts与校准revolutions分开叠加；数字键/Auto/旧回放没有可证明的带符号运动时仅显示常转。新增纹理使用短内容标识、原PNG字节和原采样；入场声明仅缩短ID，保留全部时间与几何采样。46种转盘按所选清单共用15份相同几何，原图/滤波各自保留；相同INI按原字节去重。scene大小为数字归一化预留空间；整包配置沿现行导入32MiB上限，C2捕获的64MiB结构预算不替代它；本段旧Lightning包的原16MiB验收事实保持。实际选中资源/像素/scene/manifest预算均需检查，普通包不声明这些能力时保持原流程。

```powershell
. .\UseDevelopmentStorage.ps1
$env:PYTHONPATH = (Resolve-Path '.dev-cache/tools/iidx-assets').Path
python -B -X utf8 tools/IidxSkinAssets/build_lighting_details.py --source 'Y:\ValidatedV14OmniAuthor' --library 'Y:\OriginalCustomLibrary' --lane-reference 'Y:\LaneOpeningResearch\reference.json' --ready-reference 'Y:\ReadyResearch\export.json' --output 'Y:\NextOmniAuthor'
```

`--lane-reference`必须完整覆盖15框体各自1P/2P/DP两侧的60条原记录；`lighting_lane_intro.py export`从独立来源库提取开局循环前、实际与轨道相交的原层次/UV/遮罩/混合，排除框外装饰，保留终止空帧。不得用33替代其它代；七支S5是否共用33及SUPERNOVA使用0目录高清来源须逐包证明。`--ready-reference`取完整父movie，裸字母movie缺少退场，不能替代。已有本地化三PNG和外框曲线直接继承v14，不重新读取安装目录。来源记录与生成命令可通过各工具`--help`查看；构建成功只证明引用闭包与离线预算，实际验证及边界取[P1-A状态](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md)。

统一生成器为全部11类、1271款美术选项声明静态缩略图，共539张256×160 PNG、约12MiB编码字节。原六类132张保持；Frame取自身完整静态底图，普通挡板取原美术，动画挡板与25款FC取来源收据核对过的原CUSTOM选项图；Graph/LIFT与挡板的同源设计共用PNG，Graph原空白有明确图示。`choice_previews.py`只生成独立预览，不改游玩图片、动画或默认选值。首次生成动画挡板/FC缩略图时，冻结目录重打包须提供`--choice-preview-library 'Y:\OriginalCustomLibrary'`（含`original-previews.json`）；完整源构建默认用`--custom-library`。已捕获的规范PNG可直接随冻结包重建，无需再次读取源库。预览纳入ZIP引用闭包与独立32MiB预算；设置只解码可见内容、每页最多12款，翻页/收起释放旧图卡。作者检查、实际导入及分页释放取[10月23日原记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-23omni美术预览补齐与分页释放)；原1272款/540图至1271款/539图的变化取[10月24日LIFT修正](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-24lift默认款与配置顺序修正)，两次验证和未完成范围各沿原日期。此工具不把Omni写入玩家目录、canonical或公开制作套件。

2026-10-20按用户反馈，Omni仅提供主游玩画面：移除Lightning副屏、展开/专注/亮度三项配置、Premium背景/图标及专注背景。新导出与冻结模块/旧作者目录重打包都不再声明副屏，发布闭包排除其专用素材；原研究资料及旧版交付保留。Graph仍在主屏显示，不受此项移除影响，公共引擎及其它作者包的辅助屏能力保持。

歌曲进度使用原`playm_music_point.png`和15框体各自的1P/2P/DP几何，DP保留两枚游标，沿用原加色混合。`music_progress.py`只向选中Frame的信息模板添加游标与已有只读`timing.progress`绑定，未修改公共时钟、判定或其它皮肤。进度从首个可玩对象至最后对象结束（包含长条尾）计算，首前/末后夹至0/1，暂停和重试跟随Player时钟。原图22×30，SD框体按原画布投影，DP保留原横缩；左右对称的原像素共用一个PNG，不生成负缩放镜像。

`--music-progress-reference`消费独立来源核对的`oms-iidx-music-progress-reference.v1`文件及同目录原PNG，完整导出必须提供；旧作者目录可用`--repackage-directory 'Y:\PreviousOmniAuthor' --music-progress-reference 'Y:\MusicProgressReference\source-geometry.json' --output 'Y:\NextOmniAuthor'`接入。引用需完整覆盖15框体和三布局，保留每个源实例、端点依据和PNG摘要。已有原纵向端点的布局保留其几何；28～32及SUPERNOVA的DP缺少末端动画位置，以下方E标记顶边减游标高度对齐，属于作者适配。原几何不证明原游戏时间起止、插值或完整歌曲算法；这些仍待实机校准。重打包逐项限制场景/资源改动，其它素材、选项及INI保全；旧codec收据不得冒充改包后的检查。

整合输出只将引用闭包写入OSK，研究/来源收据留在作者目录，不能把generation或独立PNG可解码当作导入/游玩验收。内容目录能力、边界与可复跑CLI检查取[作者参考](../../skin-authoring/docs/REFERENCE.md#按选项组合内容)，本轮实际验证取[P1-A状态](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md)。全部原版素材和作品仍仅留本地忽略目录或仓库外，不进入canonical/制作套件/公开发行。

## 使用

### Omni 单人结算首屏

从未加结算的同族游玩包（本次为 `v26121101`）重建。先核对父包校验和与各库的 `library.json`，再由 [Lightning 时间线](omni_result_motion.py) 或 [Standard 时间线](omni_standard_motion.py) 生成独立中间目录。Lightning 从旧版游玩包构建时先用[全连场景修正](lighting_full_combo.py)生成独立的游玩父包。最后由 [结算配方](omni_results.py) 追加 `ResultsV2.json`、`skin-pages.json` 和 `results/`。输出路径必须未占用。两族独立制作，不能混用图片。

```powershell
$std = @('--library', "20=$bank20", '--library', "21=$bank21", '--library', "22=$bank22", '--library', "24=$bank24", '--library', "26=$bank26")
$ldj = @('--library', "ldj=$custom", '--library', "ldj=$pages", '--library', "ldj=$supplement", '--library', "ldj=$results", '--library', "ldj=$grades", '--library', "ldj=$themes", '--library', "ldj=$controls")
python -B tools/IidxSkinAssets/omni_standard_motion.py @std --bemani-root $bemani --image-tools $imageTools --output $standardMotion
python -B tools/IidxSkinAssets/omni_result_motion.py --library $controls --custom $custom --bemani-root $bemani --image-tools $imageTools --output $lightningMotion
python -B tools/IidxSkinAssets/omni_results.py $previousStandard $nextStandard @std --motion $standardMotion --references $guestManifest > $standardReceipt
python -B tools/IidxSkinAssets/lighting_full_combo.py $previousLightning $fixedGameplay > $gateReceipt
python -B tools/IidxSkinAssets/omni_results.py $fixedGameplay $nextLightning @ldj --motion $lightningMotion --gallery 0 > $lightningReceipt
python -B -m unittest discover -s tools/IidxSkinAssets/tests -p test_omni_results.py
python -B -m unittest discover -s tools/IidxSkinAssets/tests -p test_lighting_full_combo.py
```

- Standard 读取 20、21、22、24、26 的原库，按保留关系使用 23 和 25。11 段装饰出自标题、框体与共用演出。FUTURE 背景与光线同帧叠放，保留两层的节点、遮罩和循环。`--references` 是可选的本机 JSON，按 [空栏与装饰取样表](omni_standard_panel.py) 提供 `20-left` 等九项，各写 `path` 和 `sha256`。附 `20-stage-one` 时使用 `connective-steady-016.jpg` 的首曲标题、空栏、NORMAL 字标和成绩栏小 F，取代 `20-right` 的第二曲纹理。未提供首曲项时保留旧取样和文字路径。当前清单另有 `22-present` 与 `22-double`，用来切换 21 和 22 的 SP、DP 白字标牌。只给其中一项会拒绝构建，两项均省略时仍从 24 库取用。本次 12 项中 11 张入包，`20-right` 仍用于画面对照。须核对实际原图、尺寸、来源和空白区域。包内保留整张无 EXIF 的访客 JPEG，绘制用 UV 选区，不取他人成绩、曲名、机台状态和投币栏。替换输入要重核几何及测试，不能只更新摘要。省略该参数使用自绘栏位，不含访客图。
- 20、22、24 的图窗 F 按同样的八行点阵排布，每行依次为 6、2、2、5、2、2、2、2 格。21 的大 F 只在 BMS 当前成绩为 F 时取自 `21-right`，沿刀锋外缘选区，保留实时血条。其余字形仍有同代 READY、STAGE FAILED 字母与 OMS 点阵的适配。20 的普通血条下层另设底色，保留其它血条的分界与曲线。
- 21 的 FAILED 横扫由 OMS 按三张原盘取样编排，先拉伸，再从左向右退场。22 和 24 从本代两侧空栏取英文页签及 CLEAR TYPE、MISS COUNT、FAST、SLOW 四个共用标题，其他通用成绩板沿用 24。26 的 4∶3 图单独供 FAILED 演出用。20 的 BMS 五格判定使用 `gr_sco` 白色数字，分别按 `best.exists` 和 `best.has-miss-count` 显示历史纪录或红色横线。mania 仍用六项判定。20、21、22、24 的小 F 取自各自的访客留图，只在 BMS 当前评级为 F 时显示。21 取图纵坐标为 263，22 和 24 为 296。22 的 LINCLE 和 tricoro 两款 CUSTOM 共用本代 `gmframe9` 的绿色 BEGINNER 字标。BMS 谱面名恰为 `Beginner` 时，从本代取「易」标记。`Beginner 1` 等照常读数字。中途失败有 `score.dead-note` 才标音符位置，有事件能追溯到 BMS 谱面源小节时才显示 `score.dead-measure`。缺失时不按音符比例推算。原有失败界面与完曲转场由客户端决定。
- 24 库的圆角信息栏在 1280×720 上宽 262、高 20，左右起点为 44 和 976，顶边为 196。21、22 改用分开的难度、标级和音符数栏。两种布局都只取 `txt_notes_time` 上方的 NOTES，21、22 加黄绿色。标级与音符数用五库相同的 `gr_sco` 字模。标级按 `beatmap.difficulty` 选色，数字只取 `beatmap.level`。复核导入时也要覆盖共用灯牌的 `best.clear-type` 数组。
- 20、21、22 的 BMS 目标分和分差使用库内数字。`target.sign` 和 `target.distance` 分别取符号与绝对值，持平显示 `+0000`。21、22 把分差放在外侧，关图时连同底板隐藏。右侧标题通过 `p2Align` 贴外缘，栏内数字仍按原读序排列。Lightning 的百分比目标用 `floor-percent`，`target.percent` 显示生效的比例，分差按整数 EX 计算。
- 两套结算的 BMS COMBO BREAK 用 [`score.combo-break-notes`](../../skin-authoring/docs/REFERENCE.md#单人结算首屏) 逐个累计 BAD 和漏掉的音符，排除空 POOR。`hit.combo_break` 只数已有连击被打断的次数。
- 从 `v26121101` 重建 Lightning 时，主包和五个画集均用 `$fixedGameplay`。原包保留。`lighting_full_combo.py` 只接收未加结算的同族游玩包，核对 25 款特效共用的三种时长场景和目录引用。外层用 `gameplay.full-combo` 控制可见，内层让 `gameplay.complete` 启动的轨道控制动画透明度，防止完曲淡出覆盖未全连时的隐藏条件。检查左右与双打，分别验证全连有画面、断连后通关和失败都不误亮。新做同族游玩包的生成入口也使用这组节点。
- Lightning 的 `$controls` 是含 0、1 两组 `result` 和 `result_j` 的已解析库，`$custom` 为同族框体库。此处的 0、1 两组均由 33 HDD 提供。生成收据中的 `iidx32` 是画面选项，不能用来认定已在 32 HDD 调做。进度依据见[逐代记录](../../doc_md/subline/P1-A/IIDX_SKIN_MAINTENANCE.md#结算来源与缺口)。保留原节点层级、采样和循环，切开固定装饰与实时成绩。31 的两张静态底图沿用 32 动画槽中相同的图片，32 与 33 互斥切换。30、31 使用该库中人物的完整子动画，不作为那两代结算调用证据。`$bemani` 指向已核对的本地解析器源码，`$imageTools` 为本机图像依赖目录。
- 33 无卡访客对照覆盖八档。有明确灯色时，C 至 AAA 在图窗内分段循环大评级，D～F 只在成绩栏显示小字。双打 A 中途失败和右侧 C 完曲失败均有大字，插画仍只在通关时出现。AA、AAA 已见含 GOOD 的手动全连，演出用 `score.full-combo`，纪录和比较保持原灯色。动态背景和图窗按同一画布缩放，额外遮光只作用于 32、33 主包动画后面的底图。插画包保留整幅背景。33 曲名按原盘调灰度、字号与描边，署名另排白字，使用现有字体近似。
- 在 33 当前成绩栏，`score.auto-scratch` 配合 NORMAL CLEAR 或 ASSIST EASY CLEAR 显示 A-CLEAR。上述两种通关和 FAILED 用失误横线，保留实际数据和断连音符。自动打碟局即使断连为 0 也不据此补全连。其余灯色组合待取景。
- 两套血量图的 `aboveThresholdColour` 按通关线分色，`gaugeColours` 为 HARD 和 EX-HARD 指定整条线的颜色。21、33 的 HARD 实拍为红色。33 的 EX-HARD 实拍为黄色，Standard 暂沿用此色。
- 主包 `--gallery 0` 使用 32、33 动态背景。33 的 BMS 通关若为 A、AA、AAA，则覆盖同代 2、6、6 张候选插画中的一张，保留成绩动画。33 的访客留图中，插画、普通通关、失败底图和成绩栏有相同的明度差。合成后仅对 `iidx33` 成绩板叠一层 `00000010`，插画不重复调暗。其余框体和原生底栏保持各自亮度。另从同一父包按 1～5 各生成一份独立的插画包，合计覆盖 139 张普通单曲原图。BMS 通关按 DJ LEVEL 选图，32 用 AAA～B，33 用 AAA～C。其余已知通关、未通关选各自底图，未知灯色不套失败分支。按[作者预算](../../skin-authoring/docs/REFERENCE.md#可选结算与选曲页)拆分，运行时不读取其它册。
- 按命令逐步核对退出码。生成器对照清单逐张核实，写入后逐一回读父包文件和新增文件。结算动画按每段单帧绘制部件的最大值相加，互斥的框体也计入。当前 Standard 有图清单已用满 512 个部件。旧九图输入的 SP、DP 共用一个可换侧的底色块，不能给两个标牌各加一个动画部件。对解包目录执行公开作者工具 `check`，再用[隔离取景](../StandardSkinCapture/README.md#结算首屏)核对实绘、非全连通关、灯色、旧纪录与同局换框。直入 Player 的测试应在载谱时选择对应模式，复查 `toolbarMode` 与实际截图的顶栏高亮。BMS 的 5K、7K、14K 分开核，mania 各键数共用一个入口。时间线输出、来源清单与运行收据单独留在本地。
- 10 月的 `build_lighting_results_page.py`、`build_lighting_song_select.py` 仅作历史保全。保留原选曲、原成绩详情与原生底栏。私有成品、图片和收据不得进入公共仓库、内置皮肤或公开制作套件。

`build_lighting_classic.py`将冻结的旧控制层升级为原Classic数字整条、专用cursor及NOTES TIME锚点；`build_lighting_dp_song_information.py`仅纠正冻结作者中33 DP的曲名/作者几何，并与普通`build_skin.py`的33 DP分支共用同一几何函数。两者必填完整父payload SHA；DP入口另需校正后的私有audit SHA、reference和library。只生成全新sibling与证据，不打包或验收。DP采用原(15,56)/(15,83)锚点，354px有界省略宽度及现字体明确为OMS适配，不能拿重复占位字540px当原机clip/fit。

`upgrade_hi_speed_readouts`为旧作者的Hi-Speed文字添加实际倍率分支，保留相同原图字体/位置；`scroll.hi-speed-available`为true时取`scroll.hi-speed`，否则沿原`scroll.speed`。Floating独占容器内的CURRENT使用`fixed-2-pad2`显示如`01.75`，通过祖先的`scroll.mode`显隐判断，不依赖打包前节点名称；底部读数保持原格式。Normal面板游标仍按所选档位移动，不把实际倍率当档号；mania及legacy回放保持原参数来源。直接受其它控制器驱动的文字须先核对所有权，不能盲目复制；生成新作者后仍需预算、CLI及实际画面验证。

`build_lighting_other_frame_header.py`消费外部私有qualification及其SHA、完整父payload SHA，为29个有来源的非33 BMS布局补原难度/Lv.图：27三布局、28 DP、31/32两侧和七BPL三布局。每套沿自己的PNG/GEO和实际owner，来源按完整draw/layer身份及同hook邻层快照核对；只接reference稳态主图，原入场衰减效果另验。HD仅在原字节完全相同后复用已有h33资源，SD保留自身画布投影，P2文字正向。27 BEGINNER及所有未知/空值沿真实原文fallback，未资格的13布局不改。每个选中布局新增的512字符fallback预留计入既有预算，不新增字体或放宽上限；只生成全新sibling/证据，不打包或宣称原机等价。资格必须绑定当前完整父身份，不能在另一次升级后继续沿用旧scene SHA。

各次升级逐文件保全其它Frame、原图、配置及预览，并保存typed逆转；正式CLI和同包原生画面仍须独立通过。结构成功、原图字节相等或局部父包gate不能代签视觉。当前候选/交付与失败身份只取[P1-A状态](../../doc_md/subline/P1-A/DEVELOPMENT_STATUS.md)。

在 OMS 仓库根目录的新 PowerShell 中运行。Python 3.11 以上；依赖安装到本仓开发缓存，不安装进游戏目录或系统 Python。

```powershell
. .\UseDevelopmentStorage.ps1
python -B -m pip install --target .dev-cache/tools/iidx-assets --no-cache-dir --no-compile -r tools/IidxSkinAssets/requirements.txt
python -B tools/IidxSkinAssets/build_library.py --game-root 'X:\IIDX-HDD' --output 'Y:\IIDX-Art-Library' --ifstools-path .dev-cache/tools/iidx-assets
```

`--output` 必须尚不存在，父目录须已存在；输出不能与整个游戏根目录重叠，也不能落到系统盘。失败时保留已有输出供诊断，`run.json` 仅在整次成功后标记 `complete`，不覆盖或猜测续接。

`selection-33-hdd.json` 是当前 33 HDD 的首批取材清单：27～33 编号框体、00 号共用素材变体与当前界面共用件。它不是历代完整覆盖声明；`00` 等素材编号不能解释成代数。新增当代 HDD 后先核对实际目录，再提供对应选择文件，不猜旧版本的结构。

## 输出与验证

- `source-inventory.json`：只扫描 `contents/data/graphic` 与非 `_cache` 模组的 `graphic`，不读取账号、卡号、游戏配置、曲谱或声音。
- `source-copies/`：经过 SHA-256 对照的 IFS 副本，第三方解包器只接收这些副本。
- `packages/<原相对路径>/raw/`：完整解包文件，保留纹理外沿及动画关联清单。
- 同包 `sprites/`：由 ifstools 按原 `uvrect` 解出的有效纹理，不做缩放或重绘。
- `library.json`：每张图的包来源、原始/UV 矩形、精灵尺寸、图片摘要；相同内容只登记，不删除或跨代替换。
- `run.json`、`packages.json`：完成状态、工具版本与每包回执。成功前核对所有 PNG、有效尺寸、源包摘要及整个美术清单的文件名/大小/最后写入时间。

原版素材、精确源清单与生成库只留本地忽略目录或仓库外，不加入 Git、内置 oms iidx style 或公开发行；独立作品按上方私下分享边界交付。工具本身不启动游戏、不安装注入器、不重打包 IFS、不操作 OMS 玩家数据。

## 旧分代生成器（27～33来源保留）

本节记录旧`build_skin.py`和已保留的分代候选，供统一包取材与复现历史使用；新交付从上方统一入口生成。

`build_skin.py` 消费已核对的独立素材库和 AFP 研究输出，保留原图字形与帧序，生成普通公开作者包及相邻 `.osk`。`--style` 支持 27 HEROIC VERSE、28 BISTROVER、29 CastHour、30 RESIDENT、31 EPOLIS、32 Pinky Crush；省略或指定 33 保持既有 Sparkle Shower 输出。研究输入须包含 `skin-reference-map.json`、`gameplay-assets.json`、`extra-note-library/library.json` 与过滤后的 `static-frames/`，布局包及原画布须与 style 一致；另以 `--fullcombo-research` 指向含 `fcombo00-author-data.json` 的全连研究目录。全连使用原纹理、源帧时间与透视四边形，不烘焙整屏序列。这些来源资料和美术同样只保留本地，不由脚本从游戏安装根读取。

```powershell
. .\UseDevelopmentStorage.ps1
python -B tools/IidxSkinAssets/build_skin.py --style 31 --library 'Y:\IIDX-Art-Library' --research 'Y:\IIDX31-AFP-Research' --fullcombo-research 'Y:\IIDX-FullCombo-Research' --output 'Y:\IIDX31-Author-Candidate' --image-tools-path .dev-cache/tools/iidx-assets --game-root 'X:\IIDX-HDD'
dotnet run --project tools/SkinAuthoring -- check 'Y:\IIDX31-Author-Candidate'
```

输出目录及 `.osk` 均须尚不存在，不能与输入、受保护的游戏根重叠，也不能落系统盘。资源在生成后检查 PNG、总像素和资源数；`generation.json` 只有整包写入成功后标记 complete。作者检查通过仍须正常导入 OMS 并观察真实 Player；`local-study.json` 和 `READ-ME.txt` 明确记录当前还原缺口，不能把生成成功当成完成作品。

27～29 还需 `--legacy-library 'Y:\IIDX-Legacy-Common-Library'`，指向经过独立副本核对的 `0/common` / `0/gameparts` 库；研究输入增加 `effective-bga-viewports.json` 和真实渲染的 `dp_frame_1p-static181.png` 固定符号层，29另需 `candidate-score-slots.json`。源图保持1280×720，生成器明确采用1.5倍作者投影，轨道438×726、白/黑/皿51/39/90、间隔及边距3、双侧间距132；未将当前共用HD音符和击打几何重复放大。小BPM保留28×18原PNG，在scene中按原19×16全UV几何显示。HS按各布局源位置取步进，并独立放置原始小数点；相同度量共用字体，保持最多8套字形预算。分数/BPM的多位排布是框内候选，单个源占位符不证明原版动态数字算法。

27保留原SCORE/MAXCOMBO面板，最高连击读取公开 `combo.maximum`（本局实际已达最高连击）；源181帧没有曲名/作者hook，不在分数面板上叠文字。SD视频使用实际框体透明开口内的安全矩形，将黑底置于原框体下方；窗口候选不证明原版的视频裁切、复制或适配规则，负坐标裸movie矩形不能直接盖在轨道上。旧33来源中的1～26版本标识不足以证明对应原版框体、几何、动画及默认绑定。用户后续提供的26 HDD由独立Standard入口处理，实际来源范围取[作品记录](../../doc_md/other/STANDARD_MODEL_SKIN_20261105.md#身份与来源)，不加入本段Lightning生成器，也不用标识图冒充整代皮肤。

SD源红线按原GEO在scene显示，原生必需判定线槽用透明材质 `Provide` 避免重复；该槽不允许 `Suppress`，不能为作者包放宽合同。28/29双打曲名/作者限制在可见左列，长文本显示省略号；原文字占位图的宽度延到轨道下方，不能直接当成有效可见文字区。这些排布候选仍需当代实机对照。

各代使用当前 HDD 保留的对应 `gmframe` 框体、数字和逐布局转盘坐标；只按实际世界矩阵决定2P镜像，30的转盘正X不沿用31/32负X。普通血槽来自该框体，Hard/EX-Hard采用当前共用包中明确命名的图，Hazard暂沿普通血槽外观。音符、CN/HCN、判定、击打与全连同样来自当前共用包，尚无各代历史默认组合的实机证明；中心平移、轨道背景变换、判定锚点、文字字体与装饰动画也须继续校准。31背景轨道的源矩阵底部约693px，红线和键灯仍在716/728px附近，仅据背景不修改原生演奏高度。不能将33的实机截图记为其它代验收。

使用包含本次作者能力的 OMS 工作区导入 `.osk`。包自身声明BMS5/7/14K和mania5/6/7/8/14/16K，默认1P；在皮肤设置的“皮肤配置项”选择2P，按皮肤和模式独立保存，下次进入游玩生效。5K保留近皿五普通槽；mania5/7/14留空皿位，6/8/16实际占用皿位。留空、白黑贴图、固定转盘中心和七位mania分数排版均由作者包处理；引擎不识别IIDX名字。未支持键数沿原canonical回落，选歌与结算仍是OMS。

`--customization-library`可提供独立核验的notes01..11、beam01..03与lane001..006来源；连同原00变体，包内生成12种音符、4种光柱和7种挡板选择。爆炸有原尺寸/紧凑及0.5..1.5缩放，判定有连击/仅文字，光柱可关闭；这些选项通过同一公开binding/variant使用原资源，不改变判定、输入或长条时序。没有该来源参数时不暴露对应选择。新增素材仍以独立selection交给build_library，保留原包与UV数据，不能给Builder指向游戏根。

上述旧分代生成器仅消费素材子集：FC、爆炸和判定字只消费00设计，连击显示开关不等于判定字体选择，紧凑/缩放不等于爆炸设计选择。该轮来源审查见[P1-A完整性记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-18iidx-custom完整性核对)。统一入口已接入上方完整选项，不修改旧包内generation状态或原字节来刷新历史结论。

爆炸按BMS命中区与mania全列宿主分别定义作者模板，复用同一原始帧、时间和采样；mania通过包内静态坐标保持原帧宽高，不能改公共宿主来适配某套作品。固定转盘中心已归框体，过时的键区转盘模板不再生成。scene仍守512KiB上限，短效果ID用于节省重复引用；框体当前按向下落键设计，反向滚动尚未专门校准。

BPL使用同一生成器，通过`--frame-package`指定实际归档标识、`--identity`给稳定节点前缀、`--name`给本地显示名。研究输入必须逐队对应；同位置或同数字PNG不意味着可以混用战队框体。当前来源含S5七队及0目录SUPERNOVA高清框体；1目录同名旧SD研究另存，不能依据相似文件名或小PNG推定相同画布。若research有effective-bga-viewports.json，HD也使用逐框透明开口和原框下方黑底，避免裸movie矩形覆盖装饰；合成框体显式nearest。原动画仍冻结源181帧，未复刻完整原版界面。

## 直接使用 HDD 本体采集原版参照

按当前工作区约束，直接使用用户现有 HDD，不建立完整游戏副本。启动前核对来源并只备份会改动的小文件，启动配置、补丁选择、截图和日志独立保存在已约定的非系统盘目录；使用空卡与关闭自动插卡的配置，不使用真实卡或账号。结束时通过实际 API 监听进程确认游戏已退出，再保全并恢复发生变化的小文件，逐字节复核；启动器父进程先退出不等于游戏已退出。配置和 API 密码只存本地忽略目录，不进入 Git 或命令输出。原图、XML、AFP、GEO 不原地修改。

`reference_api.py` 只连接会话指定的 `127.0.0.1` Spice API，要求非空独立密码；提供截图、按钮、数字键盘导航、模拟轴、触控及投币，不提供卡、内存、进程或电源操作，也不负责复制或启动游戏。Spice API 服务自身的监听范围须在启动配置中另行核对，本客户端的 localhost 限制不能证明服务只监听回环。

会话 JSON 包含 `host/port/password/captureRoot`。截图仅允许在 `captureRoot` 内新建，不覆盖已有图片；持续导航可用 `with ReferenceApi(session_path) as api` 复用连接，避免每次输入都弹出连接通知。

客户端另需 `pycryptodome==3.23.0`，使用其 C 实现 `Crypto.Cipher.ARC4`。2026-10-27 本机已存在该版本，本轮只复用，未安装或修改系统 Python；缺少依赖的新环境可从 OMS 仓库根目录安装到非系统盘开发缓存：

```powershell
. .\UseDevelopmentStorage.ps1
python -B -m pip install --target .dev-cache/tools/iidx-assets --no-cache-dir --no-compile "pycryptodome==3.23.0"
$env:PYTHONPATH = (Resolve-Path '.dev-cache/tools/iidx-assets').Path
```

每个 TCP 连接只创建一个 ARC4 对象，`drop=0`；请求和响应分块沿同一密钥流连续处理，跨请求保留状态，临时连接关闭后才重新开始。收发不能拆成两个对象，也不能逐请求重置。公开的 `rc4(key)` 生成器继续供已有会话结束辅助脚本使用，不作为实时客户端的性能回退；操作白名单、参数与路径限制、32 MiB 响应上限、EOF、请求 ID 和响应错误校验保持。

同日离线使用48字节 dummy key、249张已保存 JPG 的尺寸以及模拟连接测得：典型317279字节响应的 Python 解码中位45.62ms，C实现0.83ms；真实 `call` 的模拟传输、JSON与base64路径为48.35ms和2.45ms。整体、分块及连续请求已逐字节核对；这些是本机离线吞吐证据，不是原机端到端抓图、游戏时钟或渲染 tick 的证明。公开客户端改动仍须串行回归和独立参照实测。`cryptography` 的 ARC4 在本机实测拒绝48字节 key，不能直接替换。

截图的 `--quality` 范围为1～100，默认100；`--divide` 为本工具限制的1～8整数倍缩小，默认1。例如2使宽高各减半，减少编码、传输与本机保存成本，不改变游戏分辨率或刷新率。[官方capture实现](https://github.com/spice2x/spice2x.github.io/blob/c83496776e4dfa06f286e483d21fd269c331505c/src/spice2x/api/modules/capture.cpp)的第三参数是缩小倍数，不是帧率或等待时间。连续采样须排除旧图/旧时间戳；新时间戳也不是游戏时钟、Present序号或命中帧：该版本在RGB转换完成、入队时记录整数毫秒。D3D9读回占用Present线程，divide在完整读回后才缩小，减小输出图像不能证明捕获不影响原机节奏。来源和适用边界见[参照记录](../../doc_md/other/OMNI_OPENINGS_20261021.md#2026-10-24持续组件与原版参照复核)，没有宣称本地二进制与该源码提交完全匹配。

`keypad-write --keypad 0|1 --keys '2'`向P1/P2依次输入导航字符，仅接受非空的ASCII字符串`0-9/A/D`（A为00，D为小数键）；工具不开放数字键盘持续覆盖，不回显输入内容，不用于真实卡或PIN。[官方keypads实现](https://github.com/spice2x/spice2x.github.io/blob/main/src/spice2x/api/modules/keypads.cpp)每个字符先按下再松开，两段各约70ms；短导航按需发送，不用于逐帧高速输入。Python入口分别为`api.capture(path, screen=0, quality=100, divide=1)`及`api.keypad_write(0, "2")`。

```powershell
. .\UseDevelopmentStorage.ps1
$env:PYTHONPATH = (Resolve-Path '.dev-cache/tools/iidx-assets').Path
python -B tools/IidxSkinAssets/reference_api.py --session 'Y:\IIDX-Reference\api-session.json' screens
python -B tools/IidxSkinAssets/reference_api.py --session 'Y:\IIDX-Reference\api-session.json' capture --screen 0 --output 'Y:\IIDX-Reference\captures\reference-001.jpg'
python -B tools/IidxSkinAssets/reference_api.py --session 'Y:\IIDX-Reference\api-session.json' capture --screen 0 --quality 70 --divide 2 --output 'Y:\IIDX-Reference\captures\reference-fast-001.jpg'
python -B tools/IidxSkinAssets/reference_api.py --session 'Y:\IIDX-Reference\api-session.json' keypad-write --keypad 0 --keys '2'
```

截图用于对位，连续帧辅助观察动画；普通运行日志不保证列出每次纹理绘制。素材关联仍需对照原 XML、AFP / GEO 和实际画面。隔离启动配置中为适配参考环境启用的调整必须单独记录，不作为原安装、设备或原版刷新率的验收结果。Standard 26 本轮明确禁止 computer use，取景与导航只使用 API。

需要在内置浏览器预览时，可从素材库启动只监听本机的 HTTP 服务；该浏览器不允许 `file://`，不调整其安全策略。预览服务只指向生成库，不指向 HDD 或整个工作区。

```powershell
python -B -m http.server 8768 --bind 127.0.0.1 --directory 'Y:\IIDX-Art-Library'
```

当前授权、作品范围与下一步以 [P1-A 计划](../../doc_md/subline/P1-A/DEVELOPMENT_PLAN.md)和[约束](../../doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md)为准；解包成功不代表动画、布局或游玩效果已验收。

Omni光柱使用公开`playfield.lane-surface`，在原生Note/LN下方；Frame透明占位同步退出该槽。新导出及`--repackage-directory`均保留这种分工；光柱校正仅涉及已确认的模板/材料声明与Frame空占位，原图、录制动画和长度保持；副屏内容另按上方主屏范围剔除。光柱验证见[P1-A记录](../../doc_md/subline/P1-A/CHANGELOG.md#2026-10-19omni光柱层级修正)，通用引擎图层不变。
