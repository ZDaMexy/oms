# P1-I 当前计划：BMS 选歌筛选与搜索

> 2026-12-15 补充空结果操作。10 月 23 日的隐藏转谱与分组切换复核仍保留。
> 当前事实见 [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md)，稳定筛选/read-model 合同见 [TECHNICAL_CONSTRAINTS.md](TECHNICAL_CONSTRAINTS.md)，I0～I3/I5～I7 的实现史按日期查 [CHANGELOG.md](CHANGELOG.md)。

## 子线职责

P1-I 拥有 BMS Song Select 的分组、搜索、筛选、展示层级和其同步 persisted read-model；不拥有谱库扫描、解析 truth、全局 carousel 新承诺或 gameplay/results 产品面。

当前能力与软件验证见 [STATUS](DEVELOPMENT_STATUS.md)，阶段实现史见 [CHANGELOG](CHANGELOG.md)。本计划仅保留人工体验签收与有现场证据才触发的性能诊断，不扩张新 filter family。

## 当前执行顺序

### 1. 人工交互与显示验收

1. 核对单行单轨拖拽手感、共享边界与窄窗口显示；零宽段必须可经固定入口编辑恢复。
2. 核对数值编辑聚焦、提交、超预算夹紧的反馈以及独立开关；禁用不改数值，重新启用恢复同一上限。
3. 核对三项全开时的无解和精确配比提示，确认玩家能理解空白只是可分配额度。带歌名关闭构成筛选，检查数值与歌名是否保留。只输入 `bpm>250` 后点「清空搜索」，检查歌曲是否恢复。
4. 核对模式往返恢复各自筛选区，尤其BMS难度表→mania隐藏转谱时入口消失且回到未分组；恢复显示转谱不自动选回难度表。展示层级、返回条、scope与Back原行为保持。
5. 用歌名加 `bpm>250` 搜到空列表，点「用当前关键词在线查谱」。选一张低于 250 BPM 的难度，下载后在选歌中打开，核对列表可见、难度正确，Esc 能回到原搜索。

验收：记录实际体验与尚未签收项；自动控件测试通过不等于玩家已认可手感。

### 2. 大库性能只按现场证据继续

1. 仅在当前版本再次复现掉帧时采集 `Ctrl+F11`、线程/GC、refilter/backfill 阶段与当场日志。
2. 先区分 Realm、直读 backfill、JSON/grouping、carousel draw 或其它 owner，再确定最小切片。
3. 不在过滤阶段逐谱 `GetWorkingBeatmap`、重跑 analyzer 或持有全局锁。
4. 结果为空可以是三个最大占比组成的合法无解条件，不新增补偿语义掩盖真实筛选。

验收：同一大库、同一操作给出前后时延和结果一致性；无证据时保持现状。

## 执行边界

沿用 [TECHNICAL_CONSTRAINTS](TECHNICAL_CONSTRAINTS.md) 的互斥计数、完整文本范围、backfill 与共享产品面合同。不得借人工验收新建 per-ruleset `FilterControl` host 或扩为选歌总体重构。
