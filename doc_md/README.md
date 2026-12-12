# OMS 文档入口

`doc_md/` 保存项目状态与合同，`.Codex/memory/` 保存诊断经验。日常只读当前入口和所属子线，历史按需查找。

## 三分钟阅读路径

从 [AGENTS](../AGENTS.md#开始工作) 开始，按问题选一行。状态、合同、计划只读相关章节。

| 问题 | 从哪里查 |
| --- | --- |
| 复现或修复某个操作 | [子线](subline/README.md)的 STATUS、相关 CONSTRAINTS 和实际入口。皮肤可直达 [P1-A 任务表](subline/P1-A/TECHNICAL_CONSTRAINTS.md#按任务定位) |
| 选择下一项、处理跨线依赖或发行 | [主线 STATUS](mainline/DEVELOPMENT_STATUS.md) 与 [PLAN](mainline/DEVELOPMENT_PLAN.md)，再看所属子线的安排 |
| 核对产品边界、旧决定或已知故障 | 按关键词查 [OMS_COPILOT](mainline/OMS_COPILOT.md)、所属 CHANGELOG 或 [memory 索引](../.Codex/memory/MEMORY.md) |
| 确定改后验证范围 | [改动验收矩阵](mainline/DEVELOPMENT_PLAN.md#改动验收矩阵)与子线专项要求。仅文档改动按[联动规则](#联动规则) |

## 分层与唯一职责

| 层 | 保存内容 | 入口 |
| --- | --- | --- |
| mainline | 全局编排、跨线风险、产品硬约束及历史 | [主线入口](mainline/README.md) |
| subline | 一个专项的事实、计划、合同与历史 | [P1-A～M 与 P3-IR](subline/README.md) |
| other | 作者/发行说明、格式参考、带日期的审查和恢复证据 | [参考索引](other/README.md) |
| mini | 没有现成归属、需独立跟踪的事项 | [mini 入口](mini/README.md) |
| memory | 难以从代码直接看出的踩坑、复现条件和诊断方法 | [记忆索引](../.Codex/memory/MEMORY.md) |

| 文件 | 唯一落点 | 不保存 |
| --- | --- | --- |
| STATUS | 当前事实、风险、下一门、最新验证 | 调查流水账和多轮测试数字 |
| PLAN | 未完成工作、依赖、验收、冻结项 | 已完成实现细节、提交日志 |
| CONSTRAINTS | 稳定行为合同和不可破坏的边界 | 临时进度、末尾覆盖前文的补丁条款 |
| CHANGELOG | 按日期倒序的已确认变化、命令与结果 | 活动优先级 |
| memory | 权威链接 + 独有地雷/诊断 | 合同全文、字段大全、当前燃尽和逐日实现史 |

同一事实只维护一个权威落点，其它层摘要并链接。当前状态以 owning STATUS 为准；带日期的报告说明当时验证了什么，不自动变成最新状态。外部参考形成正式决定时，回写 owning PLAN/CONSTRAINTS。

## 低噪声预算

- 检查器的篇幅提示用于发现重复内容。保留影响判断的依据与限制，不因行数压成长段、拆分文件或删减证据。
- 产品验证只写在唯一 `## 最近一次验证`；纯文档结果可另设一个 `## 文档治理验证`。两章不设轮次子标题；没有产品验证时可省略产品章，治理不得刷新产品/实机日期。
- 详细结果只在所属 CHANGELOG 或专项报告保存一次，STATUS 写有效结论、日期和依据链接。跨线审查不向每条子线复制整表。
- 治理 README 只做路由。记忆增长时先检查是否重复合同或已有诊断。
- CHANGELOG 允许增长，通过 `rg -n "日期|P1-X|关键词"` 查找。旧决定和不再影响当前工作的日期化事实退出 STATUS/PLAN，不为减少体积抹除恢复证据。
- 合同就地更新，保留具体输入边界、失败条件和理由；不叠加“以后文为准”。标题改名或拆分时同步修正链接及片段锚点。
- 任务 prompt、会话话术和临时交接不入库。已有归属的小修沿原文件维护，避免另写审计报告。
- 仓库内及总工作区跨项目 Markdown 链接使用相对当前文件的标准路径；含空格路径用 `<...>`，不使用本机盘符目标。历史命令和证据位置保留原路径，导航链接随目录或标题迁移更新。当前入口与记忆保留稳定文件名，合并节点须同步全部引用。
- 生产/用户数据精确 hash、mtime、byte size、会话 ID、个人 home 路径不入文档；保留脱敏结论和仓库外证据位置。通用路径示例和明确的公开制品 checksum 可保留。

## 联动规则

- 计划、状态、合同或验证结论改变时，在同一提交更新对应文件及受影响的使用说明。跨线指定一个主归属。全局优先级、发行条件或产品红线改变才同步主线摘要和链接。
- 新的诊断经验写到相关 memory。新增、合并、改名或检索主题变化时再更新索引。无需为已有主题的每次补充重写索引。
- 改到文档、检查器或被链接的路径时，在仓库根目录执行下面的检查。仅改文档无需跑产品测试。修改检查器时同一环境再跑 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\TestCheckDocumentation.ps1`。

```powershell
. .\UseDevelopmentStorage.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\CheckDocumentation.ps1
git diff --check
```

脚本检查结构、文件与片段链接、索引和约定的隐私残片。通用路径与指纹只汇总，查具体位置可加 `-Verbose`。复杂标题按提示人工核对。另从改动入口走到所引证据，检查读者获得的操作与结论。
