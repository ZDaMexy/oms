---
name: reference-song-select-perf
description: 大库选歌定位：受限星级触发查表、同步命中、失败负缓存、Realm与最终filter请求
metadata:
  node_type: memory
  type: reference
---

# 大库 Song Select 性能诊断

现行read-model/筛选合同见 [P1-I CONSTRAINTS](../../doc_md/subline/P1-I/TECHNICAL_CONSTRAINTS.md)，进度读 [STATUS](../../doc_md/subline/P1-I/DEVELOPMENT_STATUS.md)。以下来自历史5万级谱库诊断，不是当前benchmark或新增优化清单。

## 先定位卡在哪一段

Carousel.performFilter依次debounce→update线程snapshot→Matching/Sorting/Grouping→updateYPositions→Items ready for display。日志按op ID看最终未被取代请求；旧op被新请求取消是正常情况。

- 全范围star slider使HasFilter=false，可跳过converted difficulty lookup；收紧任意范围才触发。因此“仅受限slider无限加载”先查getStarRatings，不直接归因UI拖拽。
- 看 `BeatmapCarouselFilterMatching.Run` 中 `matchesMetadata` 后的候选量，再查 `getEffectiveStarRatingsStrict` 的缓存命中与实际读谱。按歌名、单谱链接或谱包缩小范围时，整库数量已不能代表要查的星数。匹配、排序、分组和绘制分别计时。
- 记录实际库量、版本、操作、cache hit/miss、时延/GC与线程；不把历史毫秒数或设备上限变成永久门槛。

## 已踩过的成本与缓存坑

| 症状 | 原因与诊断 |
| --- | --- |
| 全部已persisted仍创建大量Task | Task.WhenAll(Select(async ...))即使内部同步返回也分配每谱state machine；现有sync-first路径用TryGetCachedDifficulty，仅miss进入异步，先确认是否真正走到该路径。 |
| JSON反序列化看起来很重 | BmsPersistedMetadataResolver已有按完整JSON键的parsedDataCache，converted-star写会驱逐旧键；不能再当无缓存重做。其它writer的新JSON可能留旧键，只有分配/存活证据成立才考虑有界策略。 |
| 固定某谱反复等待约 10 秒，或中途换歌后再也算不出星级 | 按 [[reference_converted_star_persistence]] 区分超时和读谱中断。当前版本已知失败时应立即显示未评级。 |

## Realm 与 UI 分开查

- link-traversal predicate可能抛错或静默零结果；BmsChartFilterStatsBackfill先AsEnumerable，再用ruleset helper客户端过滤。Found N应在zero early-return前记，避免只能用缺日志猜流程。
- BmsTableGroupMode有独立分组缓存，不是parsedDataCache的owner；不要跨缓存误归因。难度表变更后的批次重新筛选是另一触发来源：同时观察 ID 通知合并、最新 JSON 读取和可见谱卡重绑，不把它当作缓存失效后逐谱实时查表。
- 滚到极端keysound谱时的stutter曾与TextureAtlas size exceeded相关，独立于star resolution；需现场线程/日志确认。
- native BMS现在显示作者等级/胶囊，converted-mania另走星数；先确认ruleset/实际panel，再用旧“星级动画”截图安排修复。

没有现场复现就保持现状；本节点不要求重复全量benchmark。
