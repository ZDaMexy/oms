// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.ControlPoints;
using osu.Game.Rulesets.Bms.Audio;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Objects;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    public class BmsBeatmapConverter : BeatmapConverter<HitObject>
    {
        private const double fallback_initial_bpm = 120;

        /// <summary>
        /// Lower clamp applied when deriving a beat length from BPM. Keeps timeline progression finite for a zero/near-zero
        /// BPM while still honouring legitimate sub-1 BPM soflan values (the BMS spec allows BPM well below 1).
        /// </summary>
        private const double minimum_effective_bpm = 1e-3;

        /// <summary>
        /// <see cref="TimingControlPoint.BeatLength"/> written into a <see cref="BmsStopFreezeTimingControlPoint"/>
        /// to freeze scroll during a BMS STOP. The dedicated subclass — not this value — is the marker used by
        /// <see cref="BmsToManiaBeatmapConverter"/>; this just picks the bindable's minimum so the BMS-side
        /// playable surface renders the stop as a hard freeze.
        /// </summary>
        private const double stop_freeze_beat_length = 6;

        private readonly RulesetInfo rulesetInfo;

        public BmsBeatmapConverter(IBeatmap beatmap, Ruleset ruleset)
            : base(beatmap, ruleset)
        {
            rulesetInfo = ruleset.RulesetInfo;
        }

        public override bool CanConvert() => Beatmap is BmsDecodedBeatmap;

        protected override Beatmap<HitObject> ConvertBeatmap(IBeatmap original, CancellationToken cancellationToken)
        {
            if (original is not BmsDecodedBeatmap decodedBeatmap)
            {
                return new BmsBeatmap
                {
                    BeatmapInfo = new BeatmapInfo(rulesetInfo, new BeatmapDifficulty(), new BeatmapMetadata())
                };
            }

            return convertDecodedChart(decodedBeatmap.DecodedChart, cancellationToken);
        }

        private BmsBeatmap convertDecodedChart(BmsDecodedChart decodedChart, CancellationToken cancellationToken)
        {
            var beatmap = new BmsBeatmap
            {
                BmsInfo = decodedChart.BeatmapInfo.Clone(),
                BeatmapInfo = new BeatmapInfo(rulesetInfo, new BeatmapDifficulty(), new BeatmapMetadata())
            };

            populateMetadata(beatmap, decodedChart.BeatmapInfo);
            buildControlPointsAndHitObjects(beatmap, decodedChart, cancellationToken);

            beatmap.BeatmapInfo.UpdateStatisticsFromBeatmap(beatmap);

            if (string.IsNullOrEmpty(beatmap.BeatmapInfo.Metadata.AudioFile) && beatmap.HitObjects.Count > 0)
                beatmap.BeatmapInfo.Length = beatmap.GetLastObjectTime();

            beatmap.BeatmapInfo.TotalObjectCount = beatmap.HitObjects.Count(h => h is BmsHitObject);
            beatmap.BeatmapInfo.EndTimeObjectCount = beatmap.HitObjects.Count(h => h is BmsHoldNote);

            return beatmap;
        }

        private static void populateMetadata(BmsBeatmap beatmap, BmsBeatmapInfo bmsInfo)
        {
            float overallDifficulty = OsuOdJudgementSystem.MapRankToOverallDifficulty(bmsInfo.Rank);
            int keyCount = BmsRuleset.GetKeyCount(bmsInfo.Keymode);

            beatmap.Difficulty.CircleSize = keyCount;
            beatmap.Difficulty.OverallDifficulty = overallDifficulty;
            beatmap.Difficulty.SliderMultiplier = 1;
            beatmap.BeatmapInfo.Difficulty.CircleSize = keyCount;
            beatmap.BeatmapInfo.Difficulty.OverallDifficulty = overallDifficulty;
            beatmap.BeatmapInfo.Difficulty.SliderMultiplier = 1;

            var chartMetadata = BmsChartMetadata.FromBeatmapInfo(bmsInfo);

            string internalLevel = chartMetadata.GetInternalLevelDisplay();
            beatmap.BeatmapInfo.DifficultyName = string.IsNullOrWhiteSpace(internalLevel) ? "BMS" : internalLevel;
            beatmap.BeatmapInfo.StarRating = BmsStarRatingResolver.TryParsePlayLevel(chartMetadata.PlayLevel, out double starRating)
                ? starRating
                : 0;

            var metadata = beatmap.BeatmapInfo.Metadata;
            string rawArtist = string.IsNullOrWhiteSpace(bmsInfo.Artist) ? "Unknown" : bmsInfo.Artist;
            string displayArtist = BmsChartMetadata.GetDisplayArtist(rawArtist);

            metadata.Title = string.IsNullOrWhiteSpace(bmsInfo.Title) ? "Unknown" : bmsInfo.Title;
            metadata.TitleUnicode = metadata.Title;
            metadata.Artist = string.IsNullOrWhiteSpace(displayArtist) ? rawArtist : displayArtist;
            metadata.ArtistUnicode = metadata.Artist;
            metadata.Tags = string.Empty;
            metadata.BackgroundFile = bmsInfo.GetPreferredBackgroundAssetReference() ?? string.Empty;

            string? chartCreator = chartMetadata.TryGetChartCreator(rawArtist);

            if (!string.IsNullOrWhiteSpace(chartCreator))
                metadata.Author.Username = chartCreator;

            metadata.SetChartMetadata(chartMetadata);
        }

        private static void buildControlPointsAndHitObjects(BmsBeatmap beatmap, BmsDecodedChart decodedChart, CancellationToken cancellationToken)
        {
            var timeline = buildEventTimeline(beatmap.ControlPointInfo, decodedChart, cancellationToken);
            var eventTimes = timeline.EventTimes;
            var hitObjects = new List<HitObject>(decodedChart.ObjectEvents.Count + decodedChart.LongNoteEvents.Count);

            // Memoise keysound-sample materialisation by WAV slot for this conversion. The KeysoundTable is fixed per
            // chart, so the same #WAVxx slot referenced by thousands of notes resolves to one shared (immutable)
            // BmsKeysoundSampleInfo instead of re-running filename normalisation + allocating a fresh copy per note.
            var keysoundCache = new Dictionary<int, BmsKeysoundSampleInfo?>();

            beatmap.SetMeasureStartTimes(timeline.MeasureStartTimes);
            beatmap.ScrollProfile = timeline.ScrollProfile;
            beatmap.TimingProfile = timeline.TimingProfile;

            foreach (var objectEvent in decodedChart.ObjectEvents)
            {
                cancellationToken.ThrowIfCancellationRequested();

                double time = eventTimes[new BmsEventTimeKey(objectEvent.MeasureIndex, objectEvent.FractionWithinMeasure)];

                if (objectEvent.AutoPlay)
                {
                    hitObjects.Add(new BmsBgmEvent
                    {
                        StartTime = time,
                        KeysoundId = objectEvent.ObjectId,
                        KeysoundSample = createKeysoundSample(decodedChart.BeatmapInfo, objectEvent.ObjectId, keysoundCache),
                    });

                    continue;
                }

                hitObjects.Add(new BmsHitObject
                {
                    StartTime = time,
                    SourceMeasure = objectEvent.MeasureIndex,
                    LaneIndex = mapLaneIndex(decodedChart.BeatmapInfo.Keymode, objectEvent.Channel),
                    KeysoundId = objectEvent.ObjectId,
                    KeysoundSample = createKeysoundSample(decodedChart.BeatmapInfo, objectEvent.ObjectId, keysoundCache),
                    Keymode = decodedChart.BeatmapInfo.Keymode,
                    IsScratch = IsScratchLane(decodedChart.BeatmapInfo.Keymode, objectEvent.Channel),
                    AutoPlay = false,
                });
            }

            foreach (var longNoteEvent in decodedChart.LongNoteEvents)
            {
                cancellationToken.ThrowIfCancellationRequested();

                double startTime = eventTimes[new BmsEventTimeKey(longNoteEvent.StartMeasureIndex, longNoteEvent.StartFractionWithinMeasure)];
                double endTime = eventTimes[new BmsEventTimeKey(longNoteEvent.EndMeasureIndex, longNoteEvent.EndFractionWithinMeasure)];

                hitObjects.Add(new BmsHoldNote
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    SourceMeasure = longNoteEvent.StartMeasureIndex,
                    EndSourceMeasure = longNoteEvent.EndMeasureIndex,
                    LaneIndex = mapLaneIndex(decodedChart.BeatmapInfo.Keymode, longNoteEvent.LaneChannel),
                    HeadKeysoundId = longNoteEvent.HeadObjectId,
                    HeadKeysoundSample = createKeysoundSample(decodedChart.BeatmapInfo, longNoteEvent.HeadObjectId, keysoundCache),
                    TailKeysoundId = longNoteEvent.TailObjectId,
                    TailKeysoundSample = createKeysoundSample(decodedChart.BeatmapInfo, longNoteEvent.TailObjectId, keysoundCache),
                    Keymode = decodedChart.BeatmapInfo.Keymode,
                    IsScratch = IsScratchLane(decodedChart.BeatmapInfo.Keymode, longNoteEvent.LaneChannel),
                    AutoPlay = false,
                });
            }

            beatmap.HitObjects = hitObjects.OrderBy(h => h.StartTime).ToList();

            foreach (var hitObject in beatmap.HitObjects)
                hitObject.ApplyDefaults(beatmap.ControlPointInfo, beatmap.Difficulty, cancellationToken);

            buildLaneKeysoundTimelines(beatmap, decodedChart, eventTimes, keysoundCache);
            buildMines(beatmap, decodedChart, eventTimes);
            buildBgaTimeline(beatmap, decodedChart, eventTimes);
        }

        // Resolves the base/poor/layer BGA channel events into a time-ordered, rendering-only timeline on the playable
        // beatmap (P1-L Phase 5). Like buildMines this stays OUT of HitObjects and never feeds judgement/scoring. Each
        // event's bitmap id is resolved to a real asset filename through the chart's BitmapTable (already normalised to
        // on-disk files at import time), and classified image vs video by extension.
        private static void buildBgaTimeline(BmsBeatmap beatmap, BmsDecodedChart decodedChart, IReadOnlyDictionary<BmsEventTimeKey, double> eventTimes)
        {
            beatmap.PoorBgaMode = decodedChart.BeatmapInfo.PoorBgaMode ?? BmsPoorBgaMode.Default;

            var bitmapTable = decodedChart.BeatmapInfo.BitmapTable;
            bool showPoor = beatmap.PoorBgaMode != BmsPoorBgaMode.Undisplayed;
            var entries = new List<BmsBgaTimelineEntry>(decodedChart.BgaEvents.Count);

            foreach (var bgaEvent in decodedChart.BgaEvents)
            {
                if (bgaEvent.Layer == BmsBgaLayer.Poor && !showPoor)
                    continue;

                if (bitmapTable.TryGetValue(bgaEvent.BitmapId, out string? assetFile) &&
                    eventTimes.TryGetValue(new BmsEventTimeKey(bgaEvent.MeasureIndex, bgaEvent.FractionWithinMeasure), out double time))
                    addEntry(time, bgaEvent.Layer, assetFile);
            }

            // #BMP00 supplies the miss image until the first channel 06 switch, even in charts without BGA events.
            if (showPoor && bitmapTable.TryGetValue(0, out string? initialPoor) && !entries.Any(e => e.Layer == BmsBgaLayer.Poor && e.StartTime == 0))
                addEntry(0, BmsBgaLayer.Poor, initialPoor);

            if (entries.Count > 0)
                beatmap.BgaTimeline = entries.OrderBy(entry => entry.StartTime).ToList();

            void addEntry(double time, BmsBgaLayer layer, string assetFile)
            {
                if (BmsBgaTimelineEntry.TryCreate(time, layer, assetFile, BmsBgaTimelineEntry.IsVideoAsset(assetFile), out BmsBgaTimelineEntry entry))
                    entries.Add(entry);
            }
        }

        private static void buildMines(BmsBeatmap beatmap, BmsDecodedChart decodedChart, IReadOnlyDictionary<BmsEventTimeKey, double> eventTimes)
        {
            if (decodedChart.MineEvents.Count == 0)
                return;

            var keymode = decodedChart.BeatmapInfo.Keymode;
            // Bound by the playfield lane count (keys + scratch), NOT the key count: scratch occupies lane 0, so the
            // rightmost key maps to lane index = keyCount (e.g. 7K key 7 -> lane 7) and must not be rejected.
            int laneCount = BmsRuleset.GetLaneCount(keymode);
            var mines = new List<BmsMine>(decodedChart.MineEvents.Count);

            foreach (var mineEvent in decodedChart.MineEvents)
            {
                // Mine channels D1-D9 / E1-E9 mirror the visible note channels 11-19 / 21-29 (offset 0xC0).
                int visibleChannel = mineEvent.Channel - 0xC0;

                if (!(visibleChannel is (>= 0x11 and <= 0x19) or (>= 0x21 and <= 0x29)))
                    continue;

                if (!eventTimes.TryGetValue(new BmsEventTimeKey(mineEvent.MeasureIndex, mineEvent.FractionWithinMeasure), out double time))
                    continue;

                int laneIndex = mapLaneIndex(keymode, visibleChannel);

                if (laneIndex < 0 || laneIndex >= laneCount)
                    continue;

                mines.Add(new BmsMine { StartTime = time, LaneIndex = laneIndex });
            }

            if (mines.Count > 0)
                beatmap.Mines = mines.OrderBy(mine => mine.StartTime).ToList();
        }

        private static void buildLaneKeysoundTimelines(BmsBeatmap beatmap, BmsDecodedChart decodedChart, IReadOnlyDictionary<BmsEventTimeKey, double> eventTimes, Dictionary<int, BmsKeysoundSampleInfo?> keysoundCache)
        {
            var keymode = decodedChart.BeatmapInfo.Keymode;
            // Lane indices include scratch. In 5K/7K scratch shifts the rightmost key to index == key count, while
            // 14K additionally places K14/S2 at indices 14/15. Bounding by key count silently drops their armed
            // visible/LN/invisible keysounds; the canonical topology authority is the full lane count.
            int laneCount = BmsRuleset.GetLaneCount(keymode);
            var laneKeysounds = new Dictionary<int, List<BmsLaneKeysoundEntry>>();

            void add(int laneIndex, double time, int? keysoundId, BmsKeysoundSampleInfo? sample)
            {
                if (sample == null || !keysoundId.HasValue || laneIndex < 0 || laneIndex >= laneCount)
                    return;

                if (!laneKeysounds.TryGetValue(laneIndex, out var list))
                {
                    list = new List<BmsLaneKeysoundEntry>();
                    laneKeysounds[laneIndex] = list;
                }

                list.Add(new BmsLaneKeysoundEntry(time, keysoundId.Value, sample));
            }

            foreach (var hitObject in beatmap.HitObjects)
            {
                switch (hitObject)
                {
                    case BmsHoldNote hold:
                        add(hold.LaneIndex, hold.StartTime, hold.HeadKeysoundId, hold.HeadKeysoundSample);
                        add(hold.LaneIndex, hold.EndTime, hold.TailKeysoundId, hold.TailKeysoundSample);
                        break;

                    case BmsHitObject note:
                        add(note.LaneIndex, note.StartTime, note.KeysoundId, note.KeysoundSample);
                        break;
                }
            }

            // Invisible objects (channels 31-49) carry no visible note but DO assign the lane's current keysound.
            foreach (var invisible in decodedChart.InvisibleObjectEvents)
            {
                int visibleChannel = invisible.Channel - 0x20;

                if (!(visibleChannel is (>= 0x11 and <= 0x19) or (>= 0x21 and <= 0x29)))
                    continue;

                if (!eventTimes.TryGetValue(new BmsEventTimeKey(invisible.MeasureIndex, invisible.FractionWithinMeasure), out double time))
                    continue;

                add(mapLaneIndex(keymode, visibleChannel), time, invisible.ObjectId, createKeysoundSample(decodedChart.BeatmapInfo, invisible.ObjectId, keysoundCache));
            }

            if (laneKeysounds.Count == 0)
                return;

            var timelines = new Dictionary<int, IReadOnlyList<BmsLaneKeysoundEntry>>(laneKeysounds.Count);

            foreach (var pair in laneKeysounds)
            {
                pair.Value.Sort((left, right) => left.Time.CompareTo(right.Time));
                timelines[pair.Key] = pair.Value;
            }

            beatmap.LaneKeysoundTimelines = timelines;
        }

        private static TimelineBuildResult buildEventTimeline(ControlPointInfo controlPointInfo, BmsDecodedChart decodedChart, CancellationToken cancellationToken)
        {
            var eventTimes = new Dictionary<BmsEventTimeKey, double>();
            var measureStartTimes = new List<double>();
            var eventFractionsByMeasure = new SortedDictionary<int, SortedSet<double>>();
            var bpmEventsByKey = decodedChart.BpmChangeEvents
                                             .GroupBy(toKey)
                                             .ToDictionary(group => group.Key, group => (IReadOnlyList<BmsBpmChangeEvent>)group.ToList());
            var stopEventsByKey = decodedChart.StopEvents
                                              .GroupBy(toKey)
                                              .ToDictionary(group => group.Key, group => (IReadOnlyList<BmsStopEvent>)group.ToList());
            var scrollEventsByKey = decodedChart.ScrollEvents
                                                .GroupBy(toKey)
                                                .ToDictionary(group => group.Key, group => (IReadOnlyList<BmsScrollEvent>)group.ToList());

            int maxMeasureIndex = 0;

            register(decodedChart.ObjectEvents.Select(e => new BmsEventTimeKey(e.MeasureIndex, e.FractionWithinMeasure)));
            register(decodedChart.LongNoteEvents.SelectMany(e => new[]
            {
                new BmsEventTimeKey(e.StartMeasureIndex, e.StartFractionWithinMeasure),
                new BmsEventTimeKey(e.EndMeasureIndex, e.EndFractionWithinMeasure),
            }));
            register(decodedChart.BpmChangeEvents.Select(toKey));
            register(decodedChart.StopEvents.Select(toKey));
            register(decodedChart.ScrollEvents.Select(toKey));
            register(decodedChart.InvisibleObjectEvents.Select(e => new BmsEventTimeKey(e.MeasureIndex, e.FractionWithinMeasure)));
            register(decodedChart.MineEvents.Select(e => new BmsEventTimeKey(e.MeasureIndex, e.FractionWithinMeasure)));
            register(decodedChart.BgaEvents.Select(e => new BmsEventTimeKey(e.MeasureIndex, e.FractionWithinMeasure)));

            double currentTime = 0;
            double currentBpm = getInitialBpm(decodedChart);
            double currentBeat = 0;

            // Parallel accumulation of the BMS stop-motion scroll profile D(t) (P1-L Phase 2), built from the same
            // unclamped walk that produces note times. Distance is accumulated in scroll-weighted beats here and scaled
            // into base-BPM ms once the most-common BPM is known (a global constant factor, so post-multiplying is
            // equivalent). STOP regions advance time but not distance => a true freeze; extreme BPM covers large
            // distance in near-zero time => a visual snap. This is rendering-only data and never feeds judgement.
            double currentScroll = 1;
            double currentDistance = 0;
            var knotTimes = new List<double> { 0 };
            var knotDistances = new List<double> { 0 };
            var bpmDurations = new Dictionary<double, double>();
            var timingSegments = new List<BmsTimingSegment>
            {
                new BmsTimingSegment(0, 0, currentBpm, false, currentScroll),
            };

            addTimingControlPoint(controlPointInfo, 0, currentBpm);

            for (int measureIndex = 0; measureIndex <= maxMeasureIndex; measureIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                measureStartTimes.Add(currentTime);

                double beatsPerMeasure = 4 * decodedChart.BeatmapInfo.GetMeasureLengthMultiplier(measureIndex);
                double previousFraction = 0;

                if (eventFractionsByMeasure.TryGetValue(measureIndex, out var fractions))
                {
                    foreach (double fraction in fractions)
                    {
                        double fractionDelta = fraction - previousFraction;

                        if (fractionDelta > 0)
                            advance(fractionDelta * beatsPerMeasure);

                        var key = new BmsEventTimeKey(measureIndex, fraction);

                        if (bpmEventsByKey.TryGetValue(key, out var bpmEvents))
                        {
                            foreach (var bpmEvent in bpmEvents)
                            {
                                currentBpm = bpmEvent.Bpm;
                                addTimingControlPoint(controlPointInfo, currentTime, currentBpm);
                                addTimingSegment(false);
                            }
                        }

                        if (stopEventsByKey.TryGetValue(key, out var stopEvents))
                        {
                            foreach (var stopEvent in stopEvents)
                            {
                                double stopDuration = stopEvent.StopValue / 192.0 * 4.0 * GetBeatLength(currentBpm);

                                if (stopDuration <= 0)
                                    continue;

                                addTimingSegment(true);
                                controlPointInfo.Add(currentTime, new BmsStopFreezeTimingControlPoint { BeatLength = stop_freeze_beat_length });
                                currentTime += stopDuration;

                                // Freeze: time advances, distance does not -> a flat plateau in D(t).
                                knotTimes.Add(currentTime);
                                knotDistances.Add(currentDistance);

                                addTimingControlPoint(controlPointInfo, currentTime, currentBpm);
                                addTimingSegment(false);
                            }
                        }

                        if (scrollEventsByKey.TryGetValue(key, out var scrollEvents))
                        {
                            foreach (var scrollEvent in scrollEvents)
                            {
                                addEffectControlPoint(controlPointInfo, currentTime, scrollEvent.ScrollValue);
                                currentScroll = scrollEvent.ScrollValue;
                                addTimingSegment(false);
                            }
                        }

                        eventTimes[key] = currentTime;

                        previousFraction = fraction;
                    }
                }

                advance((1 - previousFraction) * beatsPerMeasure);
            }

            // Scale scroll-weighted beats into base-BPM milliseconds so D(t) ~= t for a normal (most-common BPM,
            // scroll 1) section and the bypass degenerates to constant scroll. The base is the raw, UNCLAMPED
            // most-common BPM by playing time (132 for DEAD SOUL), not the clamped control-point value.
            double baseBeatLength = GetBeatLength(computeBaseBpm(bpmDurations, currentBpm));

            for (int i = 0; i < knotDistances.Count; i++)
                knotDistances[i] *= baseBeatLength;

            return new TimelineBuildResult(
                eventTimes,
                measureStartTimes,
                new BmsScrollProfile(knotTimes, knotDistances, baseBeatLength),
                new BmsTimingProfile(timingSegments, measureStartTimes));

            // Advances the timeline by the given number of beats at the current BPM, accumulating the scroll profile
            // distance and a per-BPM playing-time histogram, and recording a knot. Beats <= 0 are no-ops.
            void advance(double beats)
            {
                if (beats <= 0)
                    return;

                double dt = beats * GetBeatLength(currentBpm);
                currentTime += dt;
                currentBeat += beats;
                currentDistance += currentScroll * beats;
                bpmDurations[currentBpm] = bpmDurations.GetValueOrDefault(currentBpm) + dt;
                knotTimes.Add(currentTime);
                knotDistances.Add(currentDistance);
            }

            void addTimingSegment(bool isStopped)
            {
                var segment = new BmsTimingSegment(currentTime, currentBeat, currentBpm, isStopped, currentScroll);

                if (timingSegments[^1].StartTime == currentTime)
                    timingSegments[^1] = segment;
                else
                    timingSegments.Add(segment);
            }

            void register(IEnumerable<BmsEventTimeKey> keys)
            {
                foreach (var key in keys)
                {
                    maxMeasureIndex = Math.Max(maxMeasureIndex, key.MeasureIndex);

                    if (!eventFractionsByMeasure.TryGetValue(key.MeasureIndex, out var measureFractions))
                    {
                        measureFractions = new SortedSet<double>();
                        eventFractionsByMeasure[key.MeasureIndex] = measureFractions;
                    }

                    measureFractions.Add(key.FractionWithinMeasure);
                }
            }
        }

        private static BmsEventTimeKey toKey(BmsBpmChangeEvent bpmChangeEvent) => new BmsEventTimeKey(bpmChangeEvent.MeasureIndex, bpmChangeEvent.FractionWithinMeasure);

        private static BmsEventTimeKey toKey(BmsStopEvent stopEvent) => new BmsEventTimeKey(stopEvent.MeasureIndex, stopEvent.FractionWithinMeasure);

        private static BmsEventTimeKey toKey(BmsScrollEvent scrollEvent) => new BmsEventTimeKey(scrollEvent.MeasureIndex, scrollEvent.FractionWithinMeasure);

        private static BmsKeysoundSampleInfo? createKeysoundSample(BmsBeatmapInfo beatmapInfo, int? keysoundId, Dictionary<int, BmsKeysoundSampleInfo?> cache)
        {
            if (!keysoundId.HasValue)
                return null;

            if (cache.TryGetValue(keysoundId.Value, out var cached))
                return cached;

            var sample = beatmapInfo.KeysoundTable.TryGetValue(keysoundId.Value, out string? filename) && BmsKeysoundSampleInfo.TryCreate(filename, out var created)
                ? created
                : null;

            cache[keysoundId.Value] = sample;
            return sample;
        }

        private static double getInitialBpm(BmsDecodedChart decodedChart)
        {
            if (decodedChart.BeatmapInfo.InitialBpm != 0)
                return decodedChart.BeatmapInfo.InitialBpm;

            var firstBpmEvent = decodedChart.BpmChangeEvents.FirstOrDefault();
            return firstBpmEvent.Bpm != 0 ? firstBpmEvent.Bpm : fallback_initial_bpm;
        }

        /// <summary>
        /// Picks the BMS scroll profile base BPM: the raw BPM with the most accumulated (non-stop) playing time. This is
        /// the unclamped analogue of <see cref="IBeatmap.GetMostCommonBeatLength"/>; extreme-BPM
        /// snap regions occupy near-zero time so they never become the base.
        /// </summary>
        private static double computeBaseBpm(IReadOnlyDictionary<double, double> bpmDurations, double fallbackBpm)
        {
            double bestBpm = 0;
            double bestDuration = -1;

            foreach (var pair in bpmDurations)
            {
                if (pair.Value > bestDuration)
                {
                    bestDuration = pair.Value;
                    bestBpm = pair.Key;
                }
            }

            return bestBpm != 0 ? bestBpm : fallbackBpm;
        }

        private static void addTimingControlPoint(ControlPointInfo controlPointInfo, double time, double bpm)
            => controlPointInfo.Add(time, new TimingControlPoint { BeatLength = GetBeatLength(bpm) });

        private static void addEffectControlPoint(ControlPointInfo controlPointInfo, double time, double scrollSpeed)
            => controlPointInfo.Add(time, new EffectControlPoint { ScrollSpeed = scrollSpeed });

        internal static double GetBeatLength(double bpm) => 60000.0 / Math.Max(minimum_effective_bpm, Math.Abs(bpm));

        private static int mapLaneIndex(BmsKeymode keymode, int channel)
        {
            if (keymode == BmsKeymode.Key9K_Pms && channel is >= 0x22 and <= 0x25)
                return 5 + (channel - 0x22);

            if (keymode == BmsKeymode.Key9K_Bms || keymode == BmsKeymode.Key9K_Pms)
                return channel - 0x11;

            if (keymode == BmsKeymode.Key5K || keymode == BmsKeymode.Key7K)
            {
                return channel switch
                {
                    0x16 => 0,
                    0x11 => 1,
                    0x12 => 2,
                    0x13 => 3,
                    0x14 => 4,
                    0x15 => 5,
                    0x18 => 6,
                    0x19 => 7,
                    _ => channel - 0x11,
                };
            }

            if (keymode == BmsKeymode.Key14K)
            {
                return channel switch
                {
                    0x16 => 0,
                    0x11 => 1,
                    0x12 => 2,
                    0x13 => 3,
                    0x14 => 4,
                    0x15 => 5,
                    0x18 => 6,
                    0x19 => 7,
                    0x21 => 8,
                    0x22 => 9,
                    0x23 => 10,
                    0x24 => 11,
                    0x25 => 12,
                    0x28 => 13,
                    0x29 => 14,
                    0x26 => 15,
                    _ => channel - 0x11,
                };
            }

            return channel - 0x11;
        }

        /// <summary>
        /// Authoritative scratch-lane classifier shared by note conversion and the lightweight chart-filter-stats
        /// counting path (<see cref="BmsChartFilterStatsBackfill.ComputeFromDecodedChart"/>). Both must agree, so this is
        /// the single source of truth — do not duplicate the channel rule elsewhere.
        /// </summary>
        internal static bool IsScratchLane(BmsKeymode keymode, int channel)
        {
            if (keymode == BmsKeymode.Key5K || keymode == BmsKeymode.Key7K)
                return channel == 0x16;

            if (keymode == BmsKeymode.Key14K)
                return channel == 0x16 || channel == 0x26;

            return false;
        }

        private readonly struct TimelineBuildResult
        {
            public Dictionary<BmsEventTimeKey, double> EventTimes { get; }

            public IReadOnlyList<double> MeasureStartTimes { get; }

            public BmsScrollProfile ScrollProfile { get; }

            public BmsTimingProfile TimingProfile { get; }

            public TimelineBuildResult(
                Dictionary<BmsEventTimeKey, double> eventTimes,
                IReadOnlyList<double> measureStartTimes,
                BmsScrollProfile scrollProfile,
                BmsTimingProfile timingProfile)
            {
                EventTimes = eventTimes;
                MeasureStartTimes = measureStartTimes;
                ScrollProfile = scrollProfile;
                TimingProfile = timingProfile;
            }
        }

        private readonly struct BmsEventTimeKey : IEquatable<BmsEventTimeKey>
        {
            public int MeasureIndex { get; }

            public double FractionWithinMeasure { get; }

            public BmsEventTimeKey(int measureIndex, double fractionWithinMeasure)
            {
                MeasureIndex = measureIndex;
                FractionWithinMeasure = fractionWithinMeasure;
            }

            public bool Equals(BmsEventTimeKey other)
                => MeasureIndex == other.MeasureIndex && FractionWithinMeasure.Equals(other.FractionWithinMeasure);

            public override bool Equals(object? obj)
                => obj is BmsEventTimeKey other && Equals(other);

            public override int GetHashCode()
                => HashCode.Combine(MeasureIndex, FractionWithinMeasure);
        }
    }
}
