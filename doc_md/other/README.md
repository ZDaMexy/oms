# 参考与证据索引

当前事实与执行门从[子线路由](../subline/README.md)读取。这里按用途区分使用说明、恢复边界和历史证据；日期报告中的状态只代表当时，不覆盖当前 STATUS/CONSTRAINTS。

## 使用说明与主题参考

- [OMS IR 客户端与生产试运行](OMS_IR_CLIENT_RELEASE_20261003.md)：端内主动连接、保存后交分、待交恢复、公网合同、容量及候选验收边界。
- [OMS 五个游玩模式](OMS_PLAY_MODES_20261201.md)：选曲、谱面列表、旧谱和成绩兼容，以及相关功能的取舍与验收。
- [完整玩家网站与 mania 判定](OMS_PLAYER_SITE_20261005.md)：实际 osu-web 页面采用、批准源原包获取、公开最佳边界及客户端六类判定证据。
- [完整皮肤制作手册](../../skin-authoring/docs/SKINNING.md)：随制作套件提供的入门、元素查表、进阶能力/上限与可运行例子；[旧入口](SKINNING.md)仅保留兼容路由。
- [GAMEPLAY_SKIN_PUBLIC_CATALOG_V1.md](GAMEPLAY_SKIN_PUBLIC_CATALOG_V1.md)：公共 slot、语法、三态和适用性。
- [可选脚本指南](../../skin-authoring/docs/SCRIPTING.md)：数值语言、权限、预算和可运行例子；[旧入口](SKIN_SCRIPT_V1_AUTHORING.md)只作路由。
- [RELEASE.md](RELEASE.md)：打包、便携模式、数据根与覆盖更新。
- [BMS_FORMAT_REFERENCE.md](BMS_FORMAT_REFERENCE.md)：格式、channel、时序、长条与控制流，供 P1-K 定点查阅。
- [BMS_GIMMICK_CHART_RENDERING.md](BMS_GIMMICK_CHART_RENDERING.md)：演出谱视觉机理与方案，当前门归 P1-L。
- [IIDX_REFERENCE_AUDIT.md](IIDX_REFERENCE_AUDIT.md)：外部判定/训练反馈参考。
- [UPSTREAM.md](UPSTREAM.md)：上游锁定点、选择性 cherry-pick 与风险边界。
- [2026-11-24 osu!lazer 上游整合评估](UPSTREAM_AUDIT_20261124.md)：三方模拟、候选及两个修复与 .NET 10 的隔离验证。

## 恢复与视觉验收

- [Standard Model Until 26 独立作品](STANDARD_MODEL_SKIN_20261105.md)：20～26来源分类、原版/保留/复刻边界、双宿主交付及 API / Player 验证；不是连续原版覆盖。
- [beatoraja IIDX双作品适配](BEATORAJA_IIDX_SKINS_20261107.md)：官方0.8.9安装保全、独立原生导出、实际宿主证据及开发缺口；不转签OMS作品。
- [oms iidx style 1P 外部参考凭据](references/simple-1p-20260912/README.md)：用户提供的五张原始对照图及来源标识，供布局打磨随时对照。
- [oms iidx style 布局调整与验证](SKIN_SIMPLE_LAYOUT_20260912.md)：底部信息、独立键区和 BGA 作者参数，以及当时包的实际检查记录。
- [oms iidx style 机台结构打磨](SKIN_SIMPLE_CABINET_20260912.md)：完整底板、原创材质、分立仪表与实际渲染证据；保留整体视觉未签收边界。
- [oms iidx style 判定与血槽细节](SKIN_SIMPLE_STAGE_HUD_20260913.md)：图10之后的薄音符、同源舞台模板、固定血槽外框与真实读数。
- [oms iidx style 演奏信息与键区比例](SKIN_SIMPLE_INFORMATION_20260913.md)：实时判定、MIN/BPM/MAX、曲名/难度、Score/HiSpeed，通用信息区域及实际画面验证。
- [oms iidx style 黑白轨与皿轨比例](SKIN_SIMPLE_LANE_PROPORTIONS_20260913.md)：参考图测量、独立黑键轨宽、皿旁间隔及音符透明边修正。
- [历史双内置构建与后续退役](SKIN_BUILTIN_BUILD_20260912.md)：开发启动、build/publish 的源文件同步及当时发行证据。当前构建输入见[发行说明](RELEASE.md#发行物内容)。
- [历史双内置选择验证](SKIN_BUILTIN_SELECTION_20260912.md)：当时无需导入的选择、重启保留、游玩与安装恢复。现行选择与故障处理见[内置合同](../subline/P1-A/TECHNICAL_CONSTRAINTS.md#内置皮肤与星轨退役)。
- [皮肤恢复审计](SKIN_SYSTEM_RECOVERY_20260710.md)：皮肤任务必读；恢复锚点、撤回范围与重新准入。
- [schema 56 清点](SKIN_SYSTEM_SV1_0_INVENTORY_20260713.md)：副本取证与 SV1-0 历史证据，不授权重复操作生产数据。
- [Skin V1 架构依据](SKIN_SYSTEM_V1_ARCHITECTURE_20260710.md)：设计解释；现行合同归 P1-A。
- [普通短键动画手工素材](SKIN_BMS_NOTE_ANIMATION_MANUAL_GATE.md)：确定性测试素材及验收步骤。
- [集中视觉清单](SKIN_V1_VISUAL_ACCEPTANCE_CHECKLIST.md)：待签收项、状态定义和用户反馈记录。

## 带日期的审查与交付证据

这些文件保存当时的基线、验证范围和限制；不因后续代码或网络状态变化改写原始结论。

- [2026-10-21 重进游玩交接崩溃](PLAYER_LOADER_CRASH_20261021.md)：正常非调试启动日志、后台Ready与所有权竞态、双玩法Autoplay退出再进及资源回收的红绿验证。
- [2026-10-21 Omni全框体开场](OMNI_OPENINGS_20261021.md)：各代原轨道演出、完整GET READY/JUDGE、首排预告与统一准备，普通皮肤边界及实际Player验证。
- [2026-10-24 Omni Start设置复核](OMNI_START_OPTIONS_20261024.md)：普通/详细菜单、亮度、判定高度/关闭、目标图表及移植边界。
- [2026-10-25～26 Omni游玩调速](OMNI_GAMEPLAY_CONTROLS_20261025.md)：Start、LIFT/上下挡板白绿字、Floating甩盘与SUB TARGET的原版观察和本轮验证。
- [2026-10-26 Omni gameplay增量与素材审计](OMNI_GAMEPLAY_COMPLETION_20261026.md)：NEXT、FAST/SLOW分离、真实参照与未引用/派生素材的区分。
- [2026-10-21 设备输入与校准审查](INPUT_SIGNAL_REVIEW_20261021.md)：spice2x研究、真实父输入／相对鼠标、HID缓冲／身份、四种轴用途、持续测试与长皿回放的修复和验收边界。
- [2026-10-21 Omni与真实游玩状态](LIGHTING_DETAILS_20261021.md)：主屏目标图/JUDGE、真实方向转盘、首音预告和组件入场，与输入工作的接通及原版校准边界。
- [2026-10-19 游玩性能与判定深审](GAMEPLAY_PERFORMANCE_JUDGEMENT_20261019.md)：卡顿输入时刻、同批松键、note lock、跨轨撤销、自动演奏结算、失败回放和组件/实机前后证据。
- [2026-10-19 较早游玩链路审查](GAMEPLAY_REVIEW_20261019.md)：输入线程与组合键、长条倒带、声音/BGA、共享动画、编辑器退出及无用回放复制的修复、测量和验证边界。

- [2026-10-10 外部谱库扫描与日志定位](LIBRARY_SCAN_REVIEW_20261010.md)：逐素材枚举、增量全库对象拉取与便携宿主绑定的修复，受控前后收益及真实大库人工门。

- [2026-10-07 原账号与查榜界面复查](OMS_IR_UI_REVIEW_20261007.md)：连接保存与凭据边界、换源清旧条件、详情就地展开、实际失败和软件结果；窗口与真人门保留。

- [2026-10-01 两源 BMS 浏览下载](BMS_DOWNLOAD_20261001.md)：实施规划、Ginger Rush/616 接口与真实包、后台任务、精确选歌、桌面及自动验证边界。
- [2026-10-01 下载入口与三级筛选](BMS_DOWNLOAD_FILTERS_20261001.md)：原浏览位置、来源→表→等级联动、完整表资料、精确匹配与真实两源桌面下载选歌。
- [2026-10-01 下载页原浏览视觉复用](BMS_DOWNLOAD_VISUAL_20261001.md)：原筛选行、紧凑展开卡片与下载反馈的闭环方案，窄布局/长标题、真实鼠标路径及原卡片失败基线。
- [2026-10-02 谱面下载全量审查](BEATMAP_DOWNLOAD_REVIEW_20261002.md)：四次增改、六项已复现缺口、低量安全探针与导航逐项基线；未改生产代码。
- [2026-10-02 下载审查修复](BEATMAP_DOWNLOAD_FIXES_20261002.md)：六项修复的开工方案、归档输入与目录恢复、任务/提示联合验证和保留门。
- [2026-10-01 Sayobot mania 下载](MANIA_SAYOBOT_DOWNLOAD_20261001.md)：闭环规划、镜像筛选/游标、原sid/bid与安全入库、统一浏览入口及软件/桌面验收边界。
- [2026-09-30 原生与转谱 gameplay 性能](GAMEPLAY_PERFORMANCE_20260930.md)：原生判定/长条、音频分配、转谱池化与 BGA 共享的前后证据和验证边界。
- [2026-09-30 BGA 皮肤与作者手册](BGA_SKIN_AUTHORING_20260930.md)：游戏持有的播放会话、作者窗口、完整教程与可运行例子的验证和边界。

- [2026-09-29 谱库、声音与选歌体验闭环](EXPERIENCE_CLOSURE_20260929.md)：缺失恢复与历史保全、当前页难度表、暂停续播、手动长条和单轨筛选的验证与剩余人工门。

- [2026-09-22 BMS TOTAL](BMS_TOTAL_RULES_AUDIT_20260922.md)：作者声明、各家族缺省、辅助前后物量与历史成绩版本的来源和验证。
- [2026-09-09 全项目进度审查](PROJECT_PROGRESS_AUDIT_20260909.md)：P1-A～M 生产链对照及本次实测矩阵。
- [2026-09-09 C6 验证](SKIN_SYSTEM_C6_VALIDATION_20260909.md)：可选脚本、作者工具、授权隔离与最终整包/G1 证据。
- [2026-09-09 C7 验证](SKIN_SYSTEM_C7_VALIDATION_20260909.md)：完整双包、制作体验、安装恢复与最终自动检查；人工事实独立保留。
- [2026-09-09 C7 暂停检查点](SKIN_SYSTEM_C7_RESUME_20260909.md)：当日成果、未验修改及配方与旧成品差异；旧续接步骤已由后续 C7 交付及 P1-A 当前停止边界取代。
- [2026-09-03 C5](SKIN_SYSTEM_C5_SCENE_EVENT_COMPLETION_HANDOFF_20260903.md)：scene/event、slot hosts、预算与 publication 验证。
- [2026-08-31 C4](SKIN_SYSTEM_C4_CODEC_MATERIAL_COMPLETION_HANDOFF_20260831.md)：codec/catalog/resolver/material 完成证据。
- [2026-08-30 C3](SKIN_SYSTEM_C3_LAYOUT_COMPLETION_HANDOFF_20260830.md)：keymode/lane 前置、唯一 layout 与消费矩阵。
- [2026-08-13 C1](SKIN_SYSTEM_C1_COMPLETION_HANDOFF_20260813.md)：作者工作区与 archive 安全退出门。
- [2026-07-31 皮肤阶段审查](SKIN_SYSTEM_PROGRESS_AUDIT_20260731.md)：历史快照；其中选择竞态的后续修复见 P1-A CHANGELOG。

参考结论成为正式决定时回写 owning PLAN/CONSTRAINTS；新证据改变当前状态时更新 owning STATUS。维护规则见[文档入口](../README.md)。
