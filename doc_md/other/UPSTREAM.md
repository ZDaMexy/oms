# osu!lazer 上游维护

| 用途 | 固定来源 |
| --- | --- |
| 上游原始基线 | [ppy/osu 2026.305.0-lazer](https://github.com/ppy/osu/releases/tag/2026.305.0-lazer)，`bb289363a2b8e6bf62be355f8570def018f0d7be` |
| OMS 初始快照 | `0b97bbdd4348de47e1d597a65f0a7734ad184000`，单独起算的 Git 历史 |
| 最近一次评估 | [2026.1117.0-lazer](https://github.com/ppy/osu/releases/tag/2026.1117.0-lazer) 至 [2026.1223.1-lazer](https://github.com/ppy/osu/releases/tag/2026.1223.1-lazer)，终点 `fbbb469a0f91864804a1bd2b1f39a03b020a8add`，第一父链 115 条提交 |
| 最近一次采用 | [2026-12-24 全量对照与适配](../mainline/CHANGELOG.md#2026-12-24-按-1223-复核保留功能)。本轮重新比较三月基线至十二月目标，十一月到十二月的增量仅作交叉核对。早期筛选历史见[三月到十一月审查](UPSTREAM_AUDIT_20261124.md)。 |

## 联机预留

[主菜单](../../osu.Game/Screens/Menu/ButtonSystem.cs)按 `OnlineFeaturesEnabled` 隐藏多人入口。[客户端](../../osu.Game/OsuGameBase.cs)当前关闭该开关，旧 osu! API 地址为空，仍保留[多人房间](../../osu.Game/Screens/OnlinePlay/Multiplayer/Multiplayer.cs)、[联机客户端](../../osu.Game/Online/Multiplayer/OnlineMultiplayerClient.cs)和[观战客户端](../../osu.Game/Online/Spectator/OnlineSpectatorClient.cs)。以后可以按需开放联机，服务来源未定。现有 OMSIR 的登录和成绩服务独立运行。

升级时核对保留的联机实现及共用的回放、输入和界面。能在本地模拟房间、回放帧或连接状态下复现的修复，按本轮升级范围接入并验证，同时检查主菜单和旧端点仍关闭。依赖新服务或协议的能力另行评估。本地模拟通过不能代替联网验收。

## 十二月目标采用范围

按上游原始基线、OMS `3622189d72` 和十二月目标做三方对照。复核范围包括 Windows、共享游戏代码、mania、对应测试和自有 BMS 调用。下表记录实际差异。未引回已移除的玩法、移动端或 macOS 工程，不把框架包版本、提交祖先关系或一次构建当作功能验收。

| 入口 | 本次采用与边界 |
| --- | --- |
| Windows | 采用目标项目文件锁定的 [框架](https://github.com/ppy/osu/commit/8fd32cf90b) 和 [资源](https://github.com/ppy/osu/commit/bf343356be)，均为 `2026.1222.0`。保留 OMS 的 Windows 库、Realm 版本、视频旁带、启动与发行方式。 |
| 文件与谱库 | [导入并发](https://github.com/ppy/osu/pull/39224)按批次固定处理器顺序，异步等待期间注销只影响下一批。[本地元数据](https://github.com/ppy/osu/pull/39319)由游戏持有一份，查询和后台补全共用。维持离线禁取。[外链](https://github.com/ppy/osu/commit/8a665636a3)按解析后的目标检查，区分空站点和已配置的 OMSIR。 |
| 菜单、设置与选歌 | [快速切回原背景](https://github.com/ppy/osu/pull/39270)同时取消延迟任务和待交接资源。接入设置分组、按键搜索、下拉框和提示布局。切到成绩时[分离底栏 Mod](https://github.com/ppy/osu/pull/39325)，[转换后对象计数](https://github.com/ppy/osu/pull/39339)使用同一轮选谱、玩法与 Mod，保留 BMS 等级和文件错误处理。 |
| 加载和缩放 | [底栏切换](https://github.com/ppy/osu/pull/39125)、[加载页](https://github.com/ppy/osu/pull/39309)、[缩放更正](https://github.com/ppy/osu/pull/39388)和[宽屏修正](https://github.com/ppy/osu/pull/39389)保留 OMS 的返回权限及加载所有权校验。结算页使用双侧底栏和 Select 操作。从原成绩详情返回时恢复可用状态。 |
| 游玩、回放与编辑器 | [重试和退出](https://github.com/ppy/osu/pull/39279)同步衰减玩法键音。[旧式进度环](https://github.com/ppy/osu/pull/39272)服从回放交互权限，[进度条提示](https://github.com/ppy/osu/pull/39321)跟随拖动。[mania 长条工具](https://github.com/ppy/osu/pull/39276)在合法位置产生零时长时落单键。资源页可预览当前难度的视频。 |
| 皮肤 | 新增[流动按键显示](https://github.com/ppy/osu/pull/38760)和[组件设置本地化](https://github.com/ppy/osu/pull/38194)，保留既有图层编号与默认布局。[作者缺省处理](https://github.com/ppy/osu/pull/39278)限新导入，历史署名不批量改写。外部编辑仍由 OMS 版本发布和只读约束管理，未照搬 [直接替换当前皮肤](https://github.com/ppy/osu/pull/39217)。 |

[上游新结算](https://github.com/ppy/osu/pull/39369)已接到单人完曲、回放、选歌成绩、历史成绩和皮肤编辑器。[目标配置](https://github.com/ppy/osu/blob/fbbb469a0f91864804a1bd2b1f39a03b020a8add/osu.Game/Configuration/OsuConfigManager.cs)提供开关，OMS 固定使用可编辑结算。旧配置中保存的关闭值不影响显示。“原成绩详情”仍可查看同一局的详细数据。布局兼容与作者入口见[结算与选曲](../../skin-authoring/docs/REFERENCE.md#可选结算与选曲页)。

新局沿用目标计分版本 `30000019`。OMS 保留原有 `30000016` 成绩的总分、版本、回放和身份，按录制版本计算 Classic 倍率；[交分与分榜](../subline/P3-IR/TECHNICAL_CONSTRAINTS.md#分版计分)已随 Windows 候选交付，服务端和官网同日部署。BMS 的 EX、点灯和 Gauge 继续由本玩法计算。编辑器工具使用独立变体，在按键设置中可单独修改 mania 的单键和长条工具键，BMS 手台和游戏键仍按原变体。

保留 OMS 的 Windows 音频设备选择与既有校准、mania 独立击键音量、外部皮肤发布检查、Realm 结构、本地偏移及下载来源。不启用官方在线偏移、旧站排名或多人服务。桌面本地状态接口仅在显式设置 `OSU_WEBSOCKET_SERVER=1` 时启动，绑定回环地址，可读取谱面和活动信息。日常使用保持关闭。

1223 在隐藏入口下接入下列修复，采用范围与验证见[联机回归](../mainline/CHANGELOG.md#2026-12-24-联机预留回归)。

- [API 短暂失败](https://github.com/ppy/osu/pull/39218)时保留连接。[断开时](https://github.com/ppy/osu/pull/39225)先撤下旧连接再释放。OMS 的房间和观战调用方在服务器关闭时会主动要求重连，这种请求仍须更换连接。退出与重新登录即使连续发生也要分开处理。
- [多人观战](https://github.com/ppy/osu/pull/38715)先收到通关状态时继续播放余帧，失败和退出仍停止。[聊天框的上下键](https://github.com/ppy/osu/pull/39284)留给房间导航，保留编辑中的草稿。[Daily Challenge 和 Playlists](https://github.com/ppy/osu/pull/39360)切页后忽略迟到的开始操作。赛事计时、排位和官方在线服务未启用。

## 十一月目标采用范围

| 子系统 | 上游来源与 OMS 采用边界 |
| --- | --- |
| 框架与资源 | [框架 2026.1117.0](https://github.com/ppy/osu-framework/releases/tag/2026.1117.0)、[资源 2026.1112.1](https://github.com/ppy/osu-resources/releases/tag/2026.1112.1)。带上 Windows 游戏键 [#35727](https://github.com/ppy/osu/pull/35727) 的适配、资源图标 [#37848](https://github.com/ppy/osu/pull/37848) 和 Retro 配置 [#39165](https://github.com/ppy/osu/pull/39165)；旧 TIFF 局部边界、SDL 所有权与 FFmpeg 采用记录见当日主线。 |
| 谱库与选歌 | 谱库冻结引用 [#38572](https://github.com/ppy/osu/pull/38572)、本地最佳 [#37666](https://github.com/ppy/osu/pull/37666) / [#37722](https://github.com/ppy/osu/pull/37722) / [#37711](https://github.com/ppy/osu/pull/37711)、筛选 [#37701](https://github.com/ppy/osu/pull/37701)、键数 [#37285](https://github.com/ppy/osu/pull/37285)、收藏 [#38549](https://github.com/ppy/osu/pull/38549)、难度 [#37178](https://github.com/ppy/osu/pull/37178)。另接入搜索条件、复用面板、整套恢复、选歌焦点与旧选择纠错。 |
| 游玩与回放 | 滚速 [#37149](https://github.com/ppy/osu/pull/37149) 及[更正](https://github.com/ppy/osu/commit/b3c15339d0)、长条 [#37008](https://github.com/ppy/osu/pull/37008)、回放 [#38006](https://github.com/ppy/osu/pull/38006) / [#38898](https://github.com/ppy/osu/pull/38898)、Mod 组合 [#38267](https://github.com/ppy/osu/pull/38267)、原生 mania 击键音量 [#38990](https://github.com/ppy/osu/pull/38990) / [#39208](https://github.com/ppy/osu/pull/39208)。 |
| 谱面编辑 | Storyboard 保存 [#37790](https://github.com/ppy/osu/pull/37790) / [#38877](https://github.com/ppy/osu/pull/38877) / [#38895](https://github.com/ppy/osu/pull/38895) / [#38332](https://github.com/ppy/osu/pull/38332)、背景偏移 [#37841](https://github.com/ppy/osu/pull/37841)、视频 [#37857](https://github.com/ppy/osu/pull/37857)、Kiai [#38107](https://github.com/ppy/osu/pull/38107)、书签区域格式 [#38451](https://github.com/ppy/osu/pull/38451)、切换难度时钟 [#38042](https://github.com/ppy/osu/pull/38042)。 |

后续判断仍取原[候选条件](UPSTREAM_AUDIT_20261124.md#下一批可取得的收益与条件)和已实施记录。上游 Windows 音频偏移修复以 WASAPI 默认切换为前置。OMS 已有 15 ms Windows 偏移，强制切换前须测既有外设上的听感和判定。归档 200 MiB 单条目补丁源于上游谱面站策略，OMS 的 BMS 大体积 BGA、文件夹谱库及现有包预算走各自实际入口。回放血条与旧成绩处理按十二月采用范围复查，不能直接批量重算已保存的 OMS 成绩。上游联机变动按[联机预留](#联机预留)复查。已移除玩法继续排除。

## 六月至十一月正式发布间的界面

用 [2026.624.0-lazer](https://github.com/ppy/osu/releases/tag/2026.624.0-lazer)（`8c3c1b544bd6bbbd1d9065c76035e87f515a887d`）到 [2026.1117.0-lazer](https://github.com/ppy/osu/releases/tag/2026.1117.0-lazer)（`078f5a226368e62fd2974f8eb167303b41d71cab`）核对发布间隔。第一父链 347 条，其中 186 条触及 `osu.Game` 的 `Graphics`、`Overlays`、`Screens`。数量包含协作、在线和原型提交。

| 正常入口 | 采用与取舍 |
| --- | --- |
| 主菜单、设置和按键 | 主菜单仍是稳定入口。接入设置侧栏 [#38640](https://github.com/ppy/osu/pull/38640)，BMS、mania 各自独立。按键页接入 [#38166](https://github.com/ppy/osu/pull/38166)、[#38316](https://github.com/ppy/osu/pull/38316) 和 [#38296](https://github.com/ppy/osu/pull/38296)，按现有玩法变体保留手台及游戏键绑定。接入连续视差 [#38443](https://github.com/ppy/osu/pull/38443)，从旧开关迁移。[#38608](https://github.com/ppy/osu/pull/38608) 的编辑键变体在十二月复核时接入。 |
| 选歌、暂停和回放 | 接入背景预览区域 [#38105](https://github.com/ppy/osu/pull/38105)、动态底部栏 [#39026](https://github.com/ppy/osu/pull/39026)，保留 OMS 选歌快捷键、Mod 面板和谱库筛选。暂停、失败和对话按钮接入 [#38357](https://github.com/ppy/osu/pull/38357)、[#38429](https://github.com/ppy/osu/pull/38429)；回放焦点和临时加速已在 11 月 25 日接入。 |
| 结算与皮肤 | 稳定 `SoloResultsScreen` 采用详情卡片 [#38643](https://github.com/ppy/osu/pull/38643) 与时间误差图 [#39073](https://github.com/ppy/osu/pull/39073)。BMS 详情和皮肤结算页仍各自拥有布局和数据来源。Argon 和 Legacy 的全屏新结算属于 [#24996](https://github.com/ppy/osu/issues/24996)，十一月 tag 的 `SoloResultsScreenV2` 仅由测试场景实例化。后续入口与采用决定见[十二月复核](#十二月目标采用范围)。传统皮肤继承的 [#39175](https://github.com/ppy/osu/pull/39175) 改动跨 `skin.ini` 和合成默认值，需独立验证 OMS 默认、作者皮肤和外置只读目录。 |
| 编辑器与皮肤编辑器 | 接入时间线效果点、校验长文字换行、时间线选择排序、皮肤组件翻转位置和 Sprite 透明度。保持老皮肤的 `BoxAlpha` 序列化名称，并保留仅改动设置项时的默认外观。 |

## 同步与验收

- 大版本升级先固定目标 tag，列出从原始基线到目标在保留平台和玩法上的完整差异。用上一次对照终点检查增量，同时复核此前暂缓的功能。以目标版的默认值、功能入口、保存、再打开及调用结果为准。每项冲突先查两侧实际保护的行为，明确保留的 OMS 差异。局部补丁按自身影响范围验收。
- 沿用三个月一次的复查周期。出现影响现行 OMS 输入或依赖的紧急修复时，直接追该修复及后续更正。进度按实际采用和验证范围标记。用户可见界面从正常入口验证。
- 用上游原始基线比较上游发布，用 OMS 初始快照追 OMS 自有演进。评估两个当前树的共同改动时以同一个上游提交为基准。Git 历史无共同祖先，原版 tag 与 OMS 初始快照的树也有差异。
- 先确认正常使用路径会触发的问题或新增能力，再读上游补丁、同系列前置和后续修正。记录固定来源、触发条件、实际受影响的功能和验证结果。完整提交适用时可保留原作者与来源，涉及不存在的项目、过期的存储或线上 API 时，只沿 OMS 现有入口移植必要行为，并在提交中注明原 PR 和 commit。
- 要判断一个候选是否可采用，用同一输入对照当前版和候选版。缺陷修复应证明原问题可见、修后消失，性能改动应区分操作次数、耗时和实机帧时间。文本可以自动应用仅说明该文本匹配。
- 将不同的回退边界拆开提交。凡是写入既有数据、改变计分身份、升级运行时或替换原生依赖的候选，独立运行相应回归。单独的上游复核不移动原始基线。后续以评估终点继续筛查新上游变化，并保留已登记、尚未采用的候选。

## OMS 验收边界

| 影响面 | 采用前要证明的行为 |
| --- | --- |
| 启动、设置、菜单和网络入口 | Windows 上只加载 mania 和 BMS。旧 osu! API 地址为空、在线总开关关闭。固定 OMSIR 保持原账号、真实谱面身份及保存后交分。已批准下载和用户主动添加的公共难度表按原合同工作。见 [P3-IR](../subline/P3-IR/TECHNICAL_CONSTRAINTS.md)、[P1-A](../subline/P1-A/TECHNICAL_CONSTRAINTS.md)。 |
| 谱库、Realm 和选歌 | `chartbms/`、`chartmania/` 原位直读。用可恢复的隔离数据根证明升级、重扫及回退保住旧成绩、回放、收藏、外部库、谱面可用性和当前选谱。Realm schema 及数据根由 OMS 负责。见 [P1-H](../subline/P1-H/TECHNICAL_CONSTRAINTS.md)、[P1-I](../subline/P1-I/TECHNICAL_CONSTRAINTS.md)、[P1-F](../subline/P1-F/TECHNICAL_CONSTRAINTS.md)。 |
| 计分、难度、演奏和回放 | 分别对照原生 BMS、原生 mania、BMS→mania。检查历史成绩身份、同谱旧回放、新局成绩保存及结算。涉及长条、输入或时钟时加入真实设备、LN/CN/HCN、暂停、回退和 seek。见 [P1-B](../subline/P1-B/TECHNICAL_CONSTRAINTS.md)、[P1-C](../subline/P1-C/TECHNICAL_CONSTRAINTS.md)、[P1-E](../subline/P1-E/TECHNICAL_CONSTRAINTS.md)、[P1-K](../subline/P1-K/TECHNICAL_CONSTRAINTS.md)。 |
| 皮肤、音频、BGA 和发行 | BMS/PMS 首次默认 oms iidx style，osu!mania 首次默认 SimpleTou。缺少的必要部件由 oms iidx style 补齐。保有现行皮肤选择、缺件回落、外部只读和作者权限。音频保有 BMS 键音与 BGM 的时序及 BGA 共用播放链。涉及依赖时验证实际 Windows 运行库、许可旁带及 portable / 自定义根。见 [P1-A](../subline/P1-A/TECHNICAL_CONSTRAINTS.md)、[P1-J](../subline/P1-J/TECHNICAL_CONSTRAINTS.md)、[P1-L](../subline/P1-L/TECHNICAL_CONSTRAINTS.md)。 |

## 复查命令

在 OMS 客户端目录执行。示例复核最近一次升级。下次将 `$previous` 更新为本次终点，并用发布页确认的稳定 tag 替换 fetch 和 `$upstream` 中的版本。

```powershell
git fetch --no-tags upstream refs/tags/2026.1223.1-lazer:refs/remotes/upstream/lazer-2026.1223.1
$original = 'bb289363a2b8e6bf62be355f8570def018f0d7be'
$previous = '078f5a226368e62fd2974f8eb167303b41d71cab'
$upstream = 'refs/remotes/upstream/lazer-2026.1223.1'
git rev-parse HEAD origin/master $upstream
git merge-base --is-ancestor $original $upstream
git merge-base --is-ancestor $previous $upstream
git diff --stat $previous $upstream
git diff --name-status 0b97bbdd HEAD -- osu.Game osu.Game.Rulesets.Mania
git diff --name-status $original HEAD
git diff --name-status $original $upstream
git log --first-parent --format='%H %s' "${previous}..${upstream}"
git merge-tree --write-tree --name-only --messages --merge-base=$original HEAD $upstream
```

最后一条用于测量整合风险，产生的树只用来核对冲突和被带回的文件。候选在非系统盘的独立工作副本编译和测试。正常分支提交、实机和发行入口沿 [AGENTS](../../AGENTS.md) 及[改动验收矩阵](../mainline/DEVELOPMENT_PLAN.md#改动验收矩阵)。
