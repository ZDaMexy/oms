# P1-H 技术约束：存储拓扑支撑线

以下为行为合同；当前实现和验收边界见 [STATUS](DEVELOPMENT_STATUS.md)。谱库索引失效与用户明确物删必须分离；字符串路径检查和目录链接拒绝不构成皮肤 G1 的 held identity 或原子恢复证明。

1. 不得破坏 `chartbms/`、`chartmania/`、`portable.ini -> data/` 与本地优先的数据根约束。
2. 改变导入路径、数据根、外部谱库扫描或重扫策略时，同次同步本线实际受影响的状态、计划、约束和验证记录；涉及发行保存/更新行为时更新 `../../other/RELEASE.md`，只有影响全局优先级、release gate 或硬约束时才向 mainline 回写摘要与链接，不机械刷新四件套日期。
3. `扫描外部谱库` 与 `扫描内部谱库` 必须保持职责分离：前者只处理已注册外部根，后者只重建当前数据根下 `chartbms/` / `chartmania/` 的 managed roots。
4. 单曲刷新只重新登记当前歌曲目录，沿用扫描与解除注册共用的锁；操作开始时复核当前注册／托管根及目录链接，外部曲库仅更新索引。单个外部根可以单独重建。外部与内部两侧都必须显式保留 `重建` 与 `增量` 两种模式：`重建` 允许重走全部候选目录，`增量` 只允许补导当前没有本玩法 active `FilesystemStoragePath` 记录的目录；active 必须同时排除 `DeletePending` 与 `FilesystemUnavailable`，另一玩法的同路径记录不能代替本玩法。BMS 增量匹配继续保留注册根快照。
5. `扫描内部谱库（重建）` 与 `扫描内部谱库（增量）` 必须继续停留在独立的 `内部谱库` subsection，不得重新与外部根管理混放。
6. 托管根的父子目录判定必须先归一化尾部分隔符，再做同目录/父目录链比较；在 Windows 上需继续保持大小写不敏感语义，避免合法的 managed 子目录因路径表示差异被拒绝。
7. `RegisterManagedDirectory()` 路径必须继续写入相对 `FilesystemStoragePath`（如 `chartbms/...`、`chartmania/...`），不得回退成外部绝对路径语义。
8. 任何触碰 managed-root 判定或补扫入口的改动，都必须保留 focused regression coverage，至少覆盖“child-under-parent”和“same-directory”两条路径，并为模式语义保留“增量跳过已索引目录 / 重建不受增量过滤影响”的 scanner 回归。
9. `ExternalLibrarySettings` / `InternalLibrarySettings` 可被 `Settings -> Maintenance` 之外的共享产品表面（如首次启动向导）复用，但不得派生出第二套扫描按钮语义、路径解释或状态统计口径。
10. 不得让存储拓扑回退为需要重新导入或依赖在线迁移的模型。
11. 难度表来源变更后的 **既有 BMS 谱面 metadata 同步** 必须收口为 manager-owned contract；不得继续隐含依赖 importer 链上的 lazy `BmsTableMd5Index` 已先被构造，也不得要求用户通过重启或重导谱面来“补同步”。
12. `Settings -> 游戏模式 -> BMS -> 难度表` 与首次启动向导难度表页虽属 `P1-A` 共享产品表面，但它们触发的导入、刷新、启用、禁用、移除都必须与底层 manager 使用同一条 refresh / sync 语义，不得派生第二套结果合同。
13. `RefreshAllTables()` 不得继续吞掉单源失败后再向上层暴露纯成功语义；调用方必须能拿到结构化成功/失败结果，至少足以区分全成功、部分成功与全失败。
14. HTML wrapper -> `header.json` -> body 的 source identity 与 fallback naming 必须稳定；缺省 `name` 时不得 silently 退化成 `header` 这类瞬时文件名，也不得因此打乱 preset 认领或来源去重语义。
15. `Song Select` 分组与详情面板继续只消费 persisted beatmap metadata；不得在消费端临时增补 live lookup 来掩盖底层同步缺口。
16. correctness 未收口前，不得把异步化、分批执行或 busy/progress UI 当作替代方案；响应性优化只能后置到 metadata 同步与 refresh 结果合同都稳定之后。
17. `BmsFolderImporter` 的 reuse path（包括 internal / external rebuild 与 re-register 命中已有 beatmap set）也必须重新按当前 `BmsTableMd5Index` 套用 difficulty table metadata；不得沿用历史 persisted metadata 直接返回。
18. 当前难度表 chart identity 仍严格绑定原始 `.bms` / `.bme` / `.bml` / `.pms` 文件字节的 MD5；在没有明确迁移方案前，不得因为现场 `Unrated` 反馈就临时放宽匹配口径、改用模糊 fallback 或在 consumer 侧补 live lookup。
    - 设置页只在玩家主动核对时后台读取选中原谱，按当前可见来源编号解释结果。比较完整 MD5 与已启用表的持久化条目，输出不含绝对路径、文件名或自定义来源名。核对不写库、不联网、不触发扫描，换谱或来源变化时舍弃迟到结果。预览持有的元数据不能用来判断谱卡有无刷新。
19. `BmsBeatmapLoader` / `BmsImportedBeatmapFactory` 返回给 `WorkingBeatmap.Beatmap` 的 BMS raw wrapper，必须继续复用首次 ruleset conversion 得到的 `ControlPointInfo` / `HitObjects` / `Breaks`；`SongSelect`、`BeatmapTitleWedge` 等 raw working beatmap consumer 必须能直接读取正确 BPM / 时长 / 时序统计，不得回退到默认 `60 BPM`，也不得要求显示层为此再做一次额外 conversion。
20. 难度表写回使用游戏注入的全局 `RealmAccess`。设置页、首次设置和导入器仅在曲库实例与存储路径都相同时共享管理器。同一路径重新打开后，原实例已关闭，不能再用它写回。写回时另建实例会触发 `cleanupPendingDeletions`，提前删除待删谱面集目录，并与现有写事务竞争。
21. 难度表整批持久化事务完成后，经全局 `RealmAccess` 发一次谱面 ID 通知；当前列表合并待处理通知并读取最新已提交 `RulesetDataJson`，更新现有快照后只做一次重新筛选/分组及可见谱卡重绑，保留仍可选的当前谱面身份。订阅必须早于初始列表快照，不能遗漏初始化期间的批次。不得恢复 per-set `DifficultyTableRevision` bump 或在新增通知路径逐 set re-detach；原生 Realm 写通知仍可能产生集合更新，本轮不宣称阻止所有原生通知。历史大库卡死证据见 [CHANGELOG](CHANGELOG.md) 2026-05-31。这里只消费已持久化 metadata，不改为实时难度表 lookup；真实大库响应仍须单独验收。
22. **`BeatmapMetadata.RulesetData` 单列被多个 BMS 子系统共享**：osu.Game 的 `BmsPersistedMetadataData`（转谱星数 `converted_star_ratings`）与 BMS 的 `BmsBeatmapMetadataData`（`difficulty_table_entries` / `chart_filter_stats`）都序列化进同一列。因 `SetRulesetData<T>` 是整体覆盖写、Newtonsoft 默认丢弃未知字段，任何写方**必须**用 `[JsonExtensionData]` 往返保留自己不建模的外部字段，且 `IsEmpty`/置空判断须计入扩展字段（否则置空会 `SetRulesetData(null)` 连带抹掉对方）。违反会整段抹掉对方数据——曾导致转谱星数重算冲掉全部难度表 entries（全 Unrated）、反向冲掉星数触发反复重算的破坏性 ping-pong。新增任何 RulesetData payload 必须遵守此约束或统一容器。
23. schema 58 `FilesystemUnavailable` 表示来源当前不参与选歌索引。缺失、解除注册或同目录有效曲集变化只将旧集合标为不可用，保留原集合、谱面、元数据、成绩及收藏，不写 `DeletePending`。可用性查询、列表与扫描 active 谓词一致排除 unavailable；原路径原有效曲集恢复时复用原集合与谱面身份。BMS 同目录同存储权限重新发布有效曲集时，原谱面 SHA-256 不变的有效成绩在同一事务内关联当前可玩谱面，成绩 ID、回放和收藏 MD5 保持；被移除、内容变化或来自其他目录的谱面成绩仍关联原谱。
24. BMS/mania 在 Realm 按来源权限、规范化目录和玩法匹配。集合 SHA-256 延续原谱字节顺序拼接算法，复用还要核对逐谱摘要与顺序，防止不同文件分界误认。改名要同步 `LocalFilePath`，排序改变且集合摘要改变时按新版本处理。只有 mania 同目录唯一有效集合和当前层全部谱面的文件名、顺序、SHA-256 一致时，重建可以省去重复解码。BMS 仍核对素材、键数和难度表。
    - 只有显式撤销能取消待删除状态。若目录只有待删和历史版本，重扫跳过，不能借文件变化复活旧谱。启动清理保留仍有其他有效曲目或外部引用使用的目录及其父目录。外部引用即使已解除或待删也不授权删除源文件。独立托管目录按用户删除处理。
    - 预览、读谱和补算不得因读取重建缺失目录。读完或拒绝解码即释放谱面文件。选歌不从已失效的来源启动游玩。
25. 重建只有完整遍历且扫描错误数为零、未取消时才能收敛本根缺失索引；离线根、向扫描器上报的遍历/读取/导入失败不得触发缺失回收。Register 候选目录没有任何有效谱面必须报错，不能让空结果经 Task 降型伪装为成功；普通 Import 的空结果与用户通知合同保持。有有效谱面时，既有重复/无效文件跳过及解析警告不自动升级为整目录失败。mania 分类读取的占用/权限异常必须上报扫描错误，不能吞成非 mania。此前成功的单目录更新不整体回滚，不能把此行为描述为全库事务。增量只补新，不承担已索引目录内容更新。
26. 外部根解除与扫描串行执行，取得锁后按原登记复核。相同路径重新登记后，旧操作不得作用于新登记。遗留的同路径不同玩法须独立解除，其他同类型根仍覆盖的歌曲保持可见。最后一个覆盖根解除只隐去索引，绝不删除外部源文件。托管库的显式删除沿用独立入口。目录表写完并关闭后才能替换旧文件。添加、解除保存失败时保留原登记与索引可用性；加载失败不得拿空列表覆盖原文件。
27. 路径规范化保留盘根语义，统一 FullPath、尾分隔符和大小写比较。新根拒绝重复及父子重叠；新注册和扫描旧根均拒绝根及祖先 reparse 目录，遍历子目录链接或检查失败计错并跳过，阻止缺失回收。这里没有 held no-follow capture，不将路径字符串作为皮肤 mutation authority。
28. 旧版本已经存在的 `DeletePending` 不能自动解释为扫描失效并复活；需区分用户主动删除和旧导入替换证据。跨路径改名建立新来源而保留旧路径历史，不宣称自动跨路径迁移成绩身份。
29. 素材文件名快照只限单次目录导入；下次重新枚举，保留大小写不敏感、规范分隔符及多扩展候选的原枚举先后偏好。性能改动不得借缓存改变原始 MD5/集合 hash、可玩性判定、解析警告或失效/历史保全；增量扫描在根锁内按目录范围、权限、玩法、可用性和 BMS 注册根取本根路径。收集的路径只用于本次判断是否已入库，不跨根或跨扫描复用，也不用于删除和重建。测量区分累计分配、常驻内存、隔离样本与真实大库。
30. 便携数据根的 NativeStorage 必须绑定 GameHost，子 storage 的导出和外部打开沿宿主调用；不为定位文件放宽 Storage 路径包含边界。目录发现与导入取消继续抛出，不把取消当普通错误或完成扫描。扫描进度区分当前目录和已完成数。错误汇总沿根和目录处理顺序保留第一个出错路径，通知显示末级名，定位到记有完整路径的数据库日志。
31. 从文件系统读谱或算星时不创建图片和音轨资源库。每个资源库在首次实际使用时线程安全地创建一次。原谱 MD5 在读文件时校验，Debug 的 Realm 路径检查只适用于按哈希保存的谱面。资源优化不改变星数版本、算法、共享资料、批量写回及游玩时暂停的约定。
32. 缺文件、无权读取或校验失败时，预览允许无结果。算星、统计与进歌必须取得实际读谱结果，禁止用空谱或零值覆盖原记录。选歌和主动进歌可重新发起先前失败的读取，已成功的读取继续复用。切走时释放失败或未完成的请求。取消某个消费者的等待不撤销其他消费者共享的读取。转谱失败的保存条件见 [P1-K](../P1-K/TECHNICAL_CONSTRAINTS.md#k10转谱星导入期就绪与读取加固约束已落地)。
