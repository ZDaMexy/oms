# AGENTS.md — OMS 协作入口

OMS 是基于 osu!lazer 的 Windows-only 音游客户端：只保留 osu!mania，新增第一类 BMS；离线优先，旧 osu! API endpoint 冻结；固定 OMSIR 的直接登录与按需查榜见 P3-IR。项目介绍见 [README](README.md)。

## 开始工作

本仓位于 ZDaMexy 总工作区。单客户端任务按本入口开展；涉及网站、服务端或桥契约的修改，从 [总工作区入口](../AGENTS.md) 识别并读取全部受影响项目，跨边界采用继续经过 Client Bridge 与 Dev Bridge。

- 改前看 `git status --short --branch`、HEAD 和相关 diff，保留已有工作。接续远端进度先 fetch，干净且仅落后时可 `merge --ff-only`。网络失败时按本地基线说明时效，分叉先查差异。
- 由[文档入口](doc_md/README.md)按任务定位。局部修复直达[子线](doc_md/subline/README.md)的状态、相关约束和实际调用。选下一步、跨线或发行再查[主线状态](doc_md/mainline/DEVELOPMENT_STATUS.md)与[计划](doc_md/mainline/DEVELOPMENT_PLAN.md)的对应章节。
- 皮肤按 [P1-A 任务表](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#按任务定位)查当前合同。涉及异常期归档、恢复基线或旧数据处置时先读[恢复审计](doc_md/other/SKIN_SYSTEM_RECOVERY_20260710.md)。

## 权威与文档

实际表现查当前代码、测试和真机反馈。产品边界查 [OMS_COPILOT](doc_md/mainline/OMS_COPILOT.md) 与子线合同。两者不符时查明偏差再修正。历史与诊断记忆只提供线索。

按[联动规则](doc_md/README.md#联动规则)同次更新改变的事实和使用说明。纯内部整理、原行为不变且没有新结论时，提交说明与测试结果即可。仅可复用、难以从代码推知的诊断方法进入 memory。

## 工作流

1. 从玩家或作者遇到问题的入口复现，优先查真机日志。在拥有规则或状态的模块修复，再从同一入口核实。
2. 按[改动验收矩阵](doc_md/mainline/DEVELOPMENT_PLAN.md#改动验收矩阵)和所属子线合同选择验证。相同代码、配置与输入下，已覆盖目标的整套结果可直接使用。改到文档、检查器或被链接的路径时才做[文档检查](doc_md/README.md#联动规则)。提交前检查本次 diff 和 `git diff --check`。
3. 在当前分支及时提交，不开 PR、不新建分支。阶段性推进或其它合适时机可自行 `git push`。用户要求“进行一次专项项目进度与文档记忆同步，文档记忆一致性同步，文档记忆健康度审查优化”时，审查全仓改动、完成必要验证后 commit 并 push，包括已有代码。忽略产物、私有素材和用户数据不入库。推送不代表部署或验收。

日常实机验收由用户通过 VS Code 非调试启动当前工作区完成。发行构建由用户自行执行；除非用户明确要求打包，不因“实机验收”、服务部署或检查自行生成 Windows 发行包、publish 目录或额外安装副本。必要编译与测试仍按改动验收矩阵执行。

语言使用中文。默认所有面向用户的沟通、进度汇报、交付说明和下阶段提示词使用产品语言：先说明玩家和作者能做什么、还有什么未完成、实际体验与验收结果；不使用技术术语，不以代码量、提交数、测试数或阶段比例代替产品进度。只有用户明确要求技术报告时才切换；仓库技术文档与验证记录仍保留准确细节。对依赖测试/契约的“看似问题”先用产品影响说明取舍，不盲改。

游戏和玩法的专有名词保留现有原文名称与大小写，不擅自汉化或另起中文名；中文用于解释功能和操作。Hi-Speed 类型及 Sudden、Hidden、Lift 等引用应与实际界面名称一致。

用户明确结束本轮或将后续开发留给新对话时，只完成已授权的核对、文档、提交与推送收尾，不自行进入下一开发阶段。

## 实现取舍

- 先改现有路径，删去失效分支。抽象、配置、兼容层或重试要能指出当前调用方、合同或可达故障。测试覆盖用户行为和真实边界。
- 外部谱面与作者包在入口校验，内部直接使用已验证的值。渲染循环避免逐帧重验、复制或扫描。跨异步提交时若选择、授权或 revision 可能变化，写入前仍要复核。保留用户数据、sandbox、资源预算和原子恢复保护。
- 只处理当前层能恢复的失败，保留取消与资源释放语义。缺少必要皮肤部件按合同回落，程序违约如实失败，不能用默认值、静默返回或宽泛捕获掩盖。
- 改善帧时间、分配量或大库扫描前，先用同一谱面或谱库定位开销，再用相同构建配置与操作比较。没有瓶颈证据时避免引入缓存、池或并行调度。

## 并行与验证协调

- 能独立推进的检索、实现和审查按需委派；写任务明确文件负责人，禁止多个 agent 同时改同一文件。简单任务不为凑并行度拆分。
- 共享工作区的 build/test/formatter 由一个执行者串行调度；检查期间暂停相关源文件写入。只有输出目录真正隔离时才并行构建。主 agent 统一审查、暂存与提交。
- `--no-build` 仅用于同一工程、配置、输出目录和当前代码已成功编译的产物。格式化修改代码后也要重编。确认预期用例实际执行，空日志或没有用例的成功退出不能算通过。记录命令、配置和失败身份，按实际错误区分旧问题、锁冲突和旧产物。
- 已授权的常规选择自行完成。仅当产品取舍或信息缺口确需用户决定时才问，说明受影响的操作和依据。

## 常用工程与命令

主要工程：`osu.Game`、`osu.Game.Rulesets.Mania`、`osu.Game.Rulesets.Bms`、`oms.Input`、`osu.Desktop`。

### 开发磁盘约束

- OMS 开发使用非系统盘现有 checkout；本机主目录为 `F:\zdamexy-workspace\oms`。不在 C 盘新建 OMS 工作副本或生成构建、测试产物。确需隔离时先确认非系统盘位置，不使用默认落到 C 盘的工作副本进行编译。
- 不在任何盘符根目录散建 OMS 工作副本、素材、下载、验收或临时目录。本机外置开发资料统一收在 `E:\OMS-Development\`：`sources/` 放素材/作者源及小范围参照输入，`evidence/` 放需长期保留的验收资料；普通临时文件、缓存和日志仍按下方仓库内约定存放。已有目录迁移及历史路径换算见[归并记录](doc_md/mainline/CHANGELOG.md#2026-10-27oms外置开发目录归并)，不要为旧路径在盘符根目录补 junction 或重复副本。
- beatoraja 动画烘焙与 Standard 20、21、22 的 D 盘专用目录沿[历次专项存储授权](doc_md/other/STANDARD_MODEL_SKIN_20261105.md#历次专项存储授权)逐项核适用对象和来源。新任务使用该来源前先核现状。
- HDD研究默认直接使用用户现有本体，不创建或常驻完整游戏副本；必要修改只备份涉及的文件。具体素材、运行与改动范围见[P1-A素材约束](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#iidx-素材作品约束)，不再把“本体只读、必须完整副本”当作开发前提。上方有日期的部署授权不表示本体仍在；当前可用性与保留输入取[来源现状](doc_md/other/STANDARD_MODEL_SKIN_20261105.md#本地来源现状)。
- 历史文档中的 `F:\oms\...` / `F:/oms/...` 按本仓相同相对路径查找；原快照、命令、来源日期和验收结论保留。日常客户端开发以当前本仓目录打开 VS Code / Codex，跨项目任务从总工作区开展。
- **每次新 shell 执行 restore/build/test/format、打包或开发检查脚本前**，先执行 `. .\UseDevelopmentStorage.ps1`；环境只在该进程及子进程生效，不能把前一次工具调用的设置当作仍有效。临时探针也放 `.dev-cache/temp/`，日志和 TRX 放仓库 `artifacts/`。
- 该入口将 TEMP/TMP、NuGet 与 .NET CLI/解包缓存放到当前 checkout 的 `.dev-cache/`，拒绝系统盘 checkout；bin/obj 仍在工程目录。首次切换后重新 restore 对应项目，不用旧 assets 配合 `--no-restore` 假定已迁移。
- 收尾检查本轮新建的临时目录与工作副本；仅清理已确认闲置、可再生成且不混有用户数据的内容。验收证据、存档、谱面、作者包与恢复备份不得整目录当垃圾处理；`.dev-cache` 中依赖缓存复用，不每轮清空重下。需要长期保存的证据不能只留在临时目录。
- Codex 全局聊天/数据库/插件与应用缓存不受此入口控制；不可在其它任务运行时搬迁，也不可清理聊天或工作副本以冒充构建缓存回收。旧路径、旧产物不会自动迁移或删除；受安全策略拦截的清理须如实标为未完成。
- 给用户取用的版本化成品统一放在[总工作区入口](../AGENTS.md)约定的`deliverables/`，本地索引为`../deliverables/README.md`，不与`artifacts/`验收证据或开发缓存混放；一般OMS皮肤使用`名称.vyymmdd.osk`，Omni使用`名称.vyymmddxx.osk`。beatoraja保留相同基础名称与版本格式，使用`.zip`及`skins/beatoraja/`宿主目录；既有OMS目录不迁移。`xx`为同作品同宿主当日从`00`起递增的两位序号，日期按Asia/Shanghai。保留配套校验和原验证边界，旧版不改名或覆盖。该目录不是Git仓库，不作为源码文档的内容依赖；Omni的独立私下分享边界保持。

```powershell
. .\UseDevelopmentStorage.ps1
dotnet build osu.Desktop.slnf -p:Configuration=Release -p:GenerateFullPaths=true -m -verbosity:m
dotnet run --project osu.Desktop
dotnet test osu.Game.Rulesets.Bms.Tests/osu.Game.Rulesets.Bms.Tests.csproj -c Release
```

按验收范围选命令。桌面解决方案包含 BMS 和 mania 测试工程。验证首次设置、下载、OMSIR 等 Core 行为时，单独运行 `dotnet test osu.Game.Tests/osu.Game.Tests.csproj -c Release` 加对应的 `--filter`。清理产物或切换输出目录后，首次测试保留还原和编译。

## 红线

- 不重新引入 Osu/Taiko/Catch。
- 按 [UPSTREAM.md](doc_md/other/UPSTREAM.md) 选择性接续上游。多人联机目前隐藏并关闭，保留以后开放的可能。升级或清理时，按[联机预留](doc_md/other/UPSTREAM.md#联机预留)核对现有实现，不因入口隐藏就删除。
- 旧 osu! API endpoint 为空、旧在线总开关 false，不把在线预留描述成当前能力；固定 OMSIR 的直接登录、保存后上传与匿名公开查榜沿 [P3-IR](doc_md/subline/P3-IR/TECHNICAL_CONSTRAINTS.md)，不扩张聊天、presence、多人与官网谱包。用户主动添加公共 BMS 难度表 URL、已授权的 Ginger Rush / 616 公共 BMS 浏览下载与 Sayobot 原生 mania 镜像下载仍为独立窄例外。下载合同见 [BMS](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#第三方-bms-浏览下载) / [mania](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#sayobot-mania-浏览下载)。
- BMS 直读 `chartbms/`，mania 直读 `chartmania/`；不转 `.osz`，不经通用 hash-backed `files/`。
- 发行物不使用 osu!lazer 原生默认皮肤作为产品外观。开发版已由[只读内置包](doc_md/subline/P1-A/TECHNICAL_CONSTRAINTS.md#内置皮肤与星轨退役) `oms-simple.osk` 补齐必要部件。安装原件损坏时提示修复，禁止切回程序化 `OmsSkin`。保留旧代码供历史与人工对照，画面对照、完整性、原子恢复和实机验收全部通过前不得删除。
- 皮肤异常期归档只能定点取证，禁止整包 cherry-pick/apply。
