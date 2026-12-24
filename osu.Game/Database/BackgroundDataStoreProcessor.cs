// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Development;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Logging;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Extensions;
using osu.Game.Online.API;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osu.Game.Performance;
using osu.Game.Rulesets;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Screens.Play;
using Realms;

namespace osu.Game.Database
{
    /// <summary>
    /// Performs background updating of data stores at startup.
    /// </summary>
    public partial class BackgroundDataStoreProcessor : Component
    {
        protected Task ProcessingTask { get; private set; } = null!;

        [Resolved]
        private RulesetStore rulesetStore { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmapManager { get; set; } = null!;

        [Resolved]
        private ScoreManager scoreManager { get; set; } = null!;

        [Resolved]
        private RealmAccess realmAccess { get; set; } = null!;

        [Resolved]
        private IBeatmapUpdater beatmapUpdater { get; set; } = null!;

        [Resolved]
        private IBindable<WorkingBeatmap> gameBeatmap { get; set; } = null!;

        [Resolved]
        private ILocalUserPlayInfo? localUserPlayInfo { get; set; }

        [Resolved]
        private IHighPerformanceSessionManager? highPerformanceSessionManager { get; set; }

        [Resolved]
        private INotificationOverlay? notificationOverlay { get; set; }

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private LocalCachedBeatmapMetadataSource metadata { get; set; } = null!;

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        protected virtual int TimeToSleepDuringGameplay => 30000;

        protected virtual bool SkipProcessing => DebugUtils.IsNUnitRunning;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (SkipProcessing)
                return;

            ProcessingTask = Task.Factory.StartNew(() =>
            {
                Logger.Log("Beginning background data store processing..");

                try
                {
                    clearOutdatedStarRatings();
                    populateMissingStarRatings();
                    populateMissingConvertedStarRatings();
                    processOnlineBeatmapSetsWithNoUpdate();
                    // Note that the previous method will also update these on a fresh run.
                    processBeatmapsWithMissingObjectCounts();
                    processScoresWithMissingStatistics();
                    upgradeModMultipliers();
                    convertLegacyTotalScoreToStandardised();
                    upgradeScoreRanks();
                    backpopulateMissingSubmissionAndRankDates(metadata);
                    backpopulateUserTags(metadata);
                }
                catch (ObjectDisposedException)
                {
                    Logger.Log("Background data store processing stopped during shutdown.");
                    return;
                }

                Logger.Log("Finished background data store processing!");
            }, TaskCreationOptions.LongRunning);

            ProcessingTask.ContinueWith(t => Logger.Error(t.Exception!, "Background data store processing failed."), TaskContinuationOptions.OnlyOnFaulted);
        }

        /// <summary>
        /// Check whether the databased difficulty calculation version matches the latest ruleset provided version.
        /// If it doesn't, clear out any existing difficulties so they can be incrementally recalculated.
        /// </summary>
        private void clearOutdatedStarRatings()
        {
            foreach (var ruleset in rulesetStore.AvailableRulesets)
            {
                if (ruleset.ShortName == BmsStarRatingResolver.RulesetShortName)
                    continue;

                // beatmap being passed in is arbitrary here. just needs to be non-null.
                int currentVersion = ruleset.CreateInstance().CreateDifficultyCalculator(gameBeatmap.Value).Version;

                if (ruleset.LastAppliedDifficultyVersion < currentVersion)
                {
                    Logger.Log($"Resetting star ratings for {ruleset.Name} (difficulty calculation version updated from {ruleset.LastAppliedDifficultyVersion} to {currentVersion})");

                    int countReset = 0;

                    realmAccess.Write(r =>
                    {
                        foreach (var b in r.All<BeatmapInfo>())
                        {
                            if (b.Ruleset.ShortName == ruleset.ShortName)
                            {
                                if (BmsStarRatingResolver.TryResolveFromMetadata(b.Metadata, out _))
                                    continue;

                                b.StarRating = -1;
                                countReset++;
                            }
                        }

                        r.Find<RulesetInfo>(ruleset.ShortName)!.LastAppliedDifficultyVersion = currentVersion;
                    });

                    ruleset.LastAppliedDifficultyVersion = currentVersion;

                    Logger.Log($"Finished resetting {countReset} beatmap sets for {ruleset.Name}");
                }
            }
        }

        /// <remarks>
        /// This is split out from <see cref="processOnlineBeatmapSetsWithNoUpdate"/> as a separate process to prevent high server-side load
        /// from the <see cref="beatmapUpdater"/> firing online requests as part of the update.
        /// Star rating recalculations can be ran strictly locally.
        /// </remarks>
        private void populateMissingStarRatings()
        {
            HashSet<Guid> beatmapIds = new HashSet<Guid>();

            Logger.Log("Querying for beatmaps with missing star ratings...");

            realmAccess.Run(r =>
            {
                foreach (var b in r.All<BeatmapInfo>().Where(b => b.StarRating < 0 && b.BeatmapSet != null))
                    beatmapIds.Add(b.ID);
            });

            if (beatmapIds.Count == 0)
                return;

            Logger.Log($"Found {beatmapIds.Count} beatmaps which require star rating reprocessing.");

            var notification = showProgressNotification(beatmapIds.Count, "Reprocessing star rating for beatmaps", "beatmaps' star ratings have been updated");

            int processedCount = 0;
            int failedCount = 0;

            Dictionary<string, Ruleset> rulesetCache = new Dictionary<string, Ruleset>();

            Ruleset getRuleset(RulesetInfo rulesetInfo)
            {
                if (!rulesetCache.TryGetValue(rulesetInfo.ShortName, out var ruleset))
                    ruleset = rulesetCache[rulesetInfo.ShortName] = rulesetInfo.CreateInstance();

                return ruleset;
            }

            foreach (Guid id in beatmapIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, beatmapIds.Count);

                sleepIfRequired();

                var beatmap = realmAccess.Run(r => r.Find<BeatmapInfo>(id)?.Detach());

                // The beatmap may have been deleted between snapshotting the id set and processing it.
                // Skip this single item rather than aborting the whole batch (which would also leave the notification stuck).
                if (beatmap == null)
                    continue;

                try
                {
                    double starRating;

                    if (BmsStarRatingResolver.IsBmsBeatmap(beatmap))
                    {
                        starRating = BmsStarRatingResolver.ResolveOrDefault(beatmap);
                    }
                    else
                    {
                        var working = beatmapManager.GetWorkingBeatmap(beatmap);
                        var ruleset = getRuleset(working.BeatmapInfo.Ruleset);

                        var calculator = ruleset.CreateDifficultyCalculator(working);
                        starRating = calculator.Calculate().StarRating;
                        ((IWorkingBeatmapCache)beatmapManager).Invalidate(beatmap);
                    }

                    realmAccess.Write(r =>
                    {
                        if (r.Find<BeatmapInfo>(id) is BeatmapInfo liveBeatmapInfo)
                            liveBeatmapInfo.StarRating = starRating;
                    });
                    ++processedCount;
                }
                catch (Exception e) when (e is not ObjectDisposedException)
                {
                    Logger.Log($"Background processing failed on {beatmap}: {e}");
                    ++failedCount;
                    if (isInterruptedRead(e))
                        continue;

                    // Keep the existing terminal marker for charts that cannot be calculated.
                    realmAccess.Write(r =>
                    {
                        if (r.Find<BeatmapInfo>(id) is BeatmapInfo liveBeatmapInfo)
                            liveBeatmapInfo.StarRating = 0;
                    });
                }
            }

            completeNotification(notification, processedCount, beatmapIds.Count, failedCount);
        }

        private void processOnlineBeatmapSetsWithNoUpdate()
        {
            HashSet<Guid> beatmapSetIds = new HashSet<Guid>();

            Logger.Log("Querying for beatmap sets to reprocess...");

            realmAccess.Run(r =>
            {
                // BeatmapProcessor is responsible for both online and local processing.
                // In the case a user isn't logged in, it won't update LastOnlineUpdate and therefore re-queue,
                // causing overhead from the non-online processing to redundantly run every startup.
                //
                // We may eventually consider making the Process call more specific (or avoid this in any number
                // of other possible ways), but for now avoid queueing if the user isn't logged in at startup.
                if (api.IsLoggedIn)
                {
                    foreach (var b in r.All<BeatmapInfo>().Where(b => b.OnlineID > 0 && b.LastOnlineUpdate == null && b.BeatmapSet != null))
                        beatmapSetIds.Add(b.BeatmapSet!.ID);
                }
            });

            if (beatmapSetIds.Count == 0)
                return;

            Logger.Log($"Found {beatmapSetIds.Count} beatmap sets which require online updates.");

            var notification = showProgressNotification(beatmapSetIds.Count, "Updating online data for beatmaps", "beatmaps' online data have been updated");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in beatmapSetIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, beatmapSetIds.Count);

                sleepIfRequired();

                realmAccess.Run(r =>
                {
                    var set = r.Find<BeatmapSetInfo>(id);

                    if (set != null)
                    {
                        try
                        {
                            beatmapUpdater.Process(set);
                            ++processedCount;
                        }
                        catch (Exception e)
                        {
                            Logger.Log($"Background processing failed on {set}: {e}");
                            ++failedCount;
                        }
                    }
                });
            }

            completeNotification(notification, processedCount, beatmapSetIds.Count, failedCount);
        }

        private void populateMissingConvertedStarRatings()
        {
            var maniaRulesetInfo = rulesetStore.AvailableRulesets.SingleOrDefault(r => BmsPersistedMetadataResolver.SupportsConvertedStarRatings(r));

            if (maniaRulesetInfo == null)
                return;

            var maniaRuleset = maniaRulesetInfo.CreateInstance();
            int currentDifficultyVersion = maniaRuleset.CreateDifficultyCalculator(gameBeatmap.Value).Version;
            // NOTE: realm persistence of mania's LastAppliedDifficultyVersion is owned by clearOutdatedStarRatings, which runs
            // earlier in LoadComplete. This assignment only keeps the in-memory ruleset cache coherent for the reprocess below.
            maniaRulesetInfo.LastAppliedDifficultyVersion = currentDifficultyVersion;

            HashSet<Guid> beatmapIds = new HashSet<Guid>();

            Logger.Log("Querying for beatmaps with missing converted star ratings...");

            realmAccess.Run(r =>
            {
                // NOTE: must filter BMS via client-side `IsBmsBeatmap()` rather than putting `b.Ruleset.ShortName == "bms"`
                // inside the Realm query. The link-traversal predicate isn't reliably translated by Realm here and silently
                // produces zero matches against real libraries, leaving every BMS beatmap forever un-backfilled.
                foreach (var b in r.All<BeatmapInfo>().Where(b => b.BeatmapSet != null))
                {
                    if (!BmsStarRatingResolver.IsBmsBeatmap(b))
                        continue;

                    if (!BmsPersistedMetadataResolver.HasCurrentConvertedStarRatingState(b.Metadata, maniaRulesetInfo))
                        beatmapIds.Add(b.ID);
                }
            });

            // Logged unconditionally (including zero) so the absence of the BMS reprocess pass is diagnosable from the log.
            Logger.Log($"Found {beatmapIds.Count} beatmaps which require converted star rating reprocessing.");

            if (beatmapIds.Count == 0)
                return;

            var notification = showProgressNotification(beatmapIds.Count, "Reprocessing converted star rating for beatmaps", "beatmaps' converted star ratings have been updated");

            // The dominant per-beatmap cost is the BMS decode + BMS→mania conversion + mania strain pass (pure CPU/IO).
            // Run those in parallel to shorten this one-time reprocess, but bound the degree so the game's update and draw
            // threads always keep dedicated cores — this is what prevents the reprocess from starving the UI and dropping
            // frames. Realm access stays on this orchestrator thread (the workers never touch realm), and each chunk's
            // results are flushed in a SINGLE realm write transaction instead of one per beatmap (fewer, larger writes =
            // less realm contention than the previous per-item loop).
            int maxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount - 2, 1, 4);
            var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = maxDegreeOfParallelism };
            const int chunk_size = 64;

            int processedCount = 0;
            int failedCount = 0;

            foreach (Guid[] idChunk in beatmapIds.Chunk(chunk_size))
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                // Realm reads stay on this thread: materialise the chunk's detached beatmaps before fanning out.
                var beatmaps = realmAccess.Run(r => idChunk.Select(id => r.Find<BeatmapInfo>(id)?.Detach()).Where(b => b != null).Select(b => b!).ToList());

                // A null rating is a definitive failure. Transient errors leave the cache untouched.
                var results = new ConcurrentQueue<(BeatmapInfo source, double? starRating)>();

                Parallel.ForEach(beatmaps, parallelOptions, beatmap =>
                {
                    // Yield the worker entirely while gameplay / a high-performance session is active (mirrors the previous
                    // per-item behaviour) so the reprocess never competes with play.
                    sleepIfRequired();

                    try
                    {
                        var working = beatmapManager.GetWorkingBeatmap(beatmap);
                        double? starRating = BeatmapDifficultyCache.CalculateConvertedStarRating(beatmap, maniaRuleset.CreateDifficultyCalculator(working));
                        ((IWorkingBeatmapCache)beatmapManager).Invalidate(beatmap);
                        results.Enqueue((beatmap, starRating));
                    }
                    catch (Exception e)
                    {
                        // Treat any other error as transient: do not persist a failure marker so the beatmap is retried on the next run.
                        Logger.Log($"Background processing failed (transient) on converted star rating for {beatmap}: {e}");
                    }
                });

                realmAccess.Write(r =>
                {
                    foreach (var (source, starRating) in results)
                    {
                        BmsPersistedMetadataResolver.ApplyConvertedStarRating(r.Find<BeatmapInfo>(source.ID),
                            BmsPersistedMetadataResolver.GetExplicitKeymode(source), maniaRulesetInfo, starRating, currentDifficultyVersion);
                    }
                });

                int computed = results.Count(result => result.starRating.HasValue);
                processedCount += computed;
                failedCount += beatmaps.Count - computed;

                updateNotificationProgress(notification, processedCount + failedCount, beatmapIds.Count);
            }

            completeNotification(notification, processedCount, beatmapIds.Count, failedCount);
        }

        private void processBeatmapsWithMissingObjectCounts()
        {
            Logger.Log("Querying for beatmaps with missing hitobject counts to reprocess...");

            HashSet<Guid> beatmapIds = new HashSet<Guid>();

            realmAccess.Run(r =>
            {
                foreach (var b in r.All<BeatmapInfo>().Where(b => b.TotalObjectCount < 0 || b.EndTimeObjectCount < 0))
                    beatmapIds.Add(b.ID);
            });

            if (beatmapIds.Count == 0)
                return;

            Logger.Log($"Found {beatmapIds.Count} beatmaps which require statistics population.");

            var notification = showProgressNotification(beatmapIds.Count, "Populating missing statistics for beatmaps", "beatmaps have been populated with missing statistics");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in beatmapIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, beatmapIds.Count);

                sleepIfRequired();

                realmAccess.Run(r =>
                {
                    var beatmap = r.Find<BeatmapInfo>(id);

                    if (beatmap != null)
                    {
                        try
                        {
                            beatmapUpdater.ProcessObjectCounts(beatmap);
                            ++processedCount;
                        }
                        catch (Exception e)
                        {
                            Logger.Log($"Background processing failed on {beatmap}: {e}");
                            ++failedCount;
                        }
                    }
                });
            }

            completeNotification(notification, processedCount, beatmapIds.Count, failedCount);
        }

        private void processScoresWithMissingStatistics()
        {
            HashSet<Guid> scoreIds = new HashSet<Guid>();

            Logger.Log("Querying for scores to reprocess...");

            realmAccess.Run(r =>
            {
                foreach (var score in r.All<ScoreInfo>().Where(s => !s.BackgroundReprocessingFailed))
                {
                    if (score.BeatmapInfo != null
                        && score.Statistics.Sum(kvp => kvp.Value) > 0
                        && score.MaximumStatistics.Sum(kvp => kvp.Value) == 0)
                    {
                        scoreIds.Add(score.ID);
                    }
                }
            });

            if (scoreIds.Count == 0)
                return;

            Logger.Log($"Found {scoreIds.Count} scores which require statistics population.");

            var notification = showProgressNotification(scoreIds.Count, "Populating missing statistics for scores", "scores have been populated with missing statistics");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in scoreIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, scoreIds.Count);

                sleepIfRequired();

                try
                {
                    var score = scoreManager.Query(s => s.ID == id);

                    if (score != null)
                    {
                        scoreManager.PopulateMaximumStatistics(score);

                        // Can't use async overload because we're not on the update thread.
                        // ReSharper disable once MethodHasAsyncOverload
                        realmAccess.Write(r =>
                        {
                            r.Find<ScoreInfo>(id)!.MaximumStatisticsJson = JsonConvert.SerializeObject(score.MaximumStatistics);
                        });
                    }

                    ++processedCount;
                }
                catch (Exception e) when (e is not ObjectDisposedException)
                {
                    recordScoreFailure(id, "populate maximum statistics", e);
                    ++failedCount;
                }
            }

            completeNotification(notification, processedCount, scoreIds.Count, failedCount);
        }

        private void upgradeModMultipliers()
        {
            Logger.Log("Querying for scores that need mod multiplier upgrade...");

            HashSet<Guid> scoreIds = realmAccess.Run(r => new HashSet<Guid>(
                r.All<ScoreInfo>()
                 .Where(s => !s.BackgroundReprocessingFailed
                             && s.BeatmapInfo != null
                             // Stable scores need the full conversion below. Keep existing OMS scores in their own version.
                             && !s.IsLegacyScore
                             && s.TotalScoreVersion < LegacyScoreEncoder.FIRST_OMS_SCORE_VERSION
                             && s.TotalScoreWithoutMods > 0)
                 .AsEnumerable()
                 // must be done after materialisation, as realm doesn't want to support
                 // nested property predicates
                 .Where(s => s.Ruleset.IsLegacyRuleset())
                 .Select(s => s.ID)));

            Logger.Log($"Found {scoreIds.Count} scores which require mod multiplier upgrade.");

            if (scoreIds.Count == 0)
                return;

            var notification = showProgressNotification(scoreIds.Count, "Upgrading scores to new mod multipliers", "scores have been upgraded to the new mod multipliers");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in scoreIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, scoreIds.Count);

                sleepIfRequired();

                try
                {
                    // Can't use async overload because we're not on the update thread.
                    // ReSharper disable once MethodHasAsyncOverload
                    realmAccess.Write(r =>
                    {
                        ScoreInfo? s = r.Find<ScoreInfo>(id);
                        if (s?.BeatmapInfo == null || s.TotalScoreVersion >= LegacyScoreEncoder.FIRST_OMS_SCORE_VERSION || s.IsLegacyScore || s.TotalScoreWithoutMods <= 0)
                            return;

                        StandardisedScoreMigrationTools.UpdateToLatestScoreMultipliers(s, s.BeatmapInfo.Difficulty);
                        if (s.TotalScoreVersion < 30000013 && s.Rank != ScoreRank.F)
                            s.Rank = StandardisedScoreMigrationTools.ComputeRank(s);

                        s.TotalScoreVersion = LegacyScoreEncoder.LATEST_VERSION;
                    });

                    ++processedCount;
                }
                catch (Exception e) when (e is not ObjectDisposedException)
                {
                    recordScoreFailure(id, "upgrade mod multipliers", e);
                    ++failedCount;
                }
            }

            completeNotification(notification, processedCount, scoreIds.Count, failedCount);
        }

        private void convertLegacyTotalScoreToStandardised()
        {
            Logger.Log("Querying for scores that need total score conversion...");

            HashSet<Guid> scoreIds = realmAccess.Run(r => new HashSet<Guid>(
                r.All<ScoreInfo>()
                 .Where(s => !s.BackgroundReprocessingFailed
                             && s.BeatmapInfo != null
                             && s.IsLegacyScore
                             && s.TotalScoreVersion < LegacyScoreEncoder.FIRST_OMS_SCORE_VERSION)
                 .AsEnumerable()
                 // must be done after materialisation, as realm doesn't want to support
                 // nested property predicates
                 .Where(s => s.Ruleset.IsLegacyRuleset())
                 .Select(s => s.ID)));

            Logger.Log($"Found {scoreIds.Count} scores which require total score conversion.");

            if (scoreIds.Count == 0)
                return;

            var notification = showProgressNotification(scoreIds.Count, "Upgrading scores to new scoring algorithm", "scores have been upgraded to the new scoring algorithm");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in scoreIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, scoreIds.Count);

                sleepIfRequired();

                try
                {
                    // Can't use async overload because we're not on the update thread.
                    // ReSharper disable once MethodHasAsyncOverload
                    realmAccess.Write(r =>
                    {
                        ScoreInfo? s = r.Find<ScoreInfo>(id);
                        if (s?.BeatmapInfo == null || !s.IsLegacyScore || s.TotalScoreVersion >= LegacyScoreEncoder.FIRST_OMS_SCORE_VERSION)
                            return;

                        StandardisedScoreMigrationTools.UpdateFromLegacy(s, beatmapManager.GetWorkingBeatmap(s.BeatmapInfo));
                        s.TotalScoreVersion = LegacyScoreEncoder.LATEST_VERSION;
                    });

                    ++processedCount;
                }
                catch (Exception e) when (e is not ObjectDisposedException)
                {
                    recordScoreFailure(id, "convert total score", e);
                    ++failedCount;
                }
            }

            completeNotification(notification, processedCount, scoreIds.Count, failedCount);
        }

        private static bool isInterruptedRead(Exception error)
            => error is OperationCanceledException || WorkingBeatmap.IsFileReadFailure(error);

        private void recordScoreFailure(Guid id, string operation, Exception error)
        {
            Logger.Log($"Failed to {operation} for {id}: {error}");
            if (!isInterruptedRead(error))
                realmAccess.Write(r => r.Find<ScoreInfo>(id)?.BackgroundReprocessingFailed = true);
        }

        private void upgradeScoreRanks()
        {
            Logger.Log("Querying for scores that need rank upgrades...");

            HashSet<Guid> scoreIds = realmAccess.Run(r => new HashSet<Guid>(
                r.All<ScoreInfo>()
                 .Where(s => s.TotalScoreVersion < 30000013 && !s.BackgroundReprocessingFailed) // last total score version with a significant change to ranks
                 // A deferred conversion or multiplier update must keep its old version for the next run.
                 .Where(s => !s.IsLegacyScore && s.TotalScoreWithoutMods == 0)
                 .AsEnumerable()
                 // must be done after materialisation, as realm doesn't support
                 // filtering on nested property predicates or projection via `.Select()`
                 .Where(s => s.Ruleset.IsLegacyRuleset())
                 .Select(s => s.ID)));

            Logger.Log($"Found {scoreIds.Count} scores which require rank upgrades.");

            if (scoreIds.Count == 0)
                return;

            var notification = showProgressNotification(scoreIds.Count, "Adjusting ranks of scores", "scores now have more correct ranks.");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in scoreIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, scoreIds.Count);

                sleepIfRequired();

                try
                {
                    // Can't use async overload because we're not on the update thread.
                    // ReSharper disable once MethodHasAsyncOverload
                    realmAccess.Write(r =>
                    {
                        ScoreInfo? s = r.Find<ScoreInfo>(id);
                        if (s == null || s.TotalScoreVersion >= 30000013 || s.IsLegacyScore || s.TotalScoreWithoutMods != 0)
                            return;

                        if (s.Rank != ScoreRank.F)
                            s.Rank = StandardisedScoreMigrationTools.ComputeRank(s);

                        // No unmultiplied total is available to apply the newer scoring changes.
                        s.TotalScoreVersion = 30000013;
                    });

                    ++processedCount;
                }
                catch (Exception e) when (e is not ObjectDisposedException)
                {
                    recordScoreFailure(id, "update rank", e);
                    ++failedCount;
                }
            }

            completeNotification(notification, processedCount, scoreIds.Count, failedCount);
        }

        private void backpopulateMissingSubmissionAndRankDates(LocalCachedBeatmapMetadataSource localMetadataSource)
        {
            if (!localMetadataSource.Available)
            {
                Logger.Log("Cannot backpopulate missing submission/rank dates because the local metadata cache is missing.");
                return;
            }

            try
            {
                if (!localMetadataSource.IsAtLeastVersion(2))
                {
                    Logger.Log("Cannot backpopulate missing submission/rank dates because the local metadata cache is too old.");
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error when trying to query version of local metadata cache: {ex}");
                return;
            }

            Logger.Log("Querying for beatmap sets that contain missing submission/rank date...");

            // find all ranked beatmap sets with missing date ranked or date submitted that have at least one difficulty ranked as well.
            // the reason for checking ranked status of the difficulties is that they can be locally modified or unknown too, and for those the lookup is likely to fail.
            // this is because metadata lookups are primarily based on file hash, so they will fail to match if the beatmap does not match the online version
            // (which is likely to be the case if the beatmap is locally modified or unknown).
            // that said, one difficulty in ranked state is enough for the backpopulation to work.
            HashSet<Guid> beatmapSetIds = realmAccess.Run(r => new HashSet<Guid>(
                r.All<BeatmapSetInfo>()
                 .Filter($@"{nameof(BeatmapSetInfo.StatusInt)} > 0 && ({nameof(BeatmapSetInfo.DateRanked)} == null || {nameof(BeatmapSetInfo.DateSubmitted)} == null) "
                         + $@"&& ANY {nameof(BeatmapSetInfo.Beatmaps)}.{nameof(BeatmapInfo.StatusInt)} > 0")
                 .AsEnumerable()
                 .Select(b => b.ID)));

            if (beatmapSetIds.Count == 0)
                return;

            Logger.Log($"Found {beatmapSetIds.Count} beatmap sets with missing submission/rank date.");

            var notification = showProgressNotification(beatmapSetIds.Count, "Populating missing submission and rank dates", "beatmap sets now have correct submission and rank dates.");

            int processedCount = 0;
            int failedCount = 0;

            foreach (var id in beatmapSetIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, beatmapSetIds.Count);

                sleepIfRequired();

                try
                {
                    // Can't use async overload because we're not on the update thread.
                    // ReSharper disable once MethodHasAsyncOverload
                    bool succeeded = realmAccess.Write(r =>
                    {
                        BeatmapSetInfo beatmapSet = r.Find<BeatmapSetInfo>(id)!;

                        var beatmap = beatmapSet.Beatmaps.First(b => b.Status >= BeatmapOnlineStatus.Ranked);

                        bool lookupSucceeded = localMetadataSource.TryLookup(beatmap, out var result);

                        if (lookupSucceeded)
                        {
                            Debug.Assert(result != null);
                            beatmapSet.DateRanked = result.DateRanked;
                            beatmapSet.DateSubmitted = result.DateSubmitted;
                            return true;
                        }

                        Logger.Log($"Could not find {beatmapSet.GetDisplayString()} in local cache while backpopulating missing submission/rank date");
                        return false;
                    });

                    if (succeeded)
                        ++processedCount;
                    else
                        ++failedCount;
                }
                catch (ObjectDisposedException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    Logger.Log($"Failed to update ranked/submitted dates for beatmap set {id}: {e}");
                    ++failedCount;
                }
            }

            completeNotification(notification, processedCount, beatmapSetIds.Count, failedCount);
        }

        private void backpopulateUserTags(LocalCachedBeatmapMetadataSource localMetadataSource)
        {
            if (!localMetadataSource.IsAtLeastVersion(3))
            {
                Logger.Log(@"Local metadata cache doesn't exist, or has too low version to backpopulate user tags, attempting refetch...");
                localMetadataSource.FetchCache().WaitSafely();

                if (!localMetadataSource.IsAtLeastVersion(3))
                {
                    Logger.Log(@"Local metadata cache refetch failed. Aborting user tags backpopulation.");
                    return;
                }
            }

            var lastPopulation = config.Get<DateTime?>(OsuSetting.LastOnlineTagsPopulation);
            // dropping time data here completely is intentional, because storing the date to config is a lossy operation
            // (truncates some ticks off of the date when it's being converted to string and back).
            // therefore, if precision isn't explicitly constrained, the condition below would always fail just because the date stored to config
            // is less accurate than the cache file's fetch date which is stored with higher precision in the filesystem metadata.
            var metadataSourceFetchDate = localMetadataSource.GetCacheFetchDate()?.Date;

            if (metadataSourceFetchDate <= lastPopulation)
            {
                Logger.Log(
                    $@"Skipping user tag population because the local metadata source hasn't been updated since the last time user tags were checked ({lastPopulation.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)})");
                return;
            }

            Logger.Log(@"Updating user tags");

            // while this is constrained to run every month or so (every time a new online.db cache is retrieved), there's some chance that this will still run much too often and be annoying to users.
            // if that turns out to be the case we may need a better way to debounce this (or just delete the backpopulation logic after some time has passed?)
            HashSet<Guid> beatmapIds = realmAccess.Run(r => new HashSet<Guid>(
                r.All<BeatmapInfo>()
                 .Filter($"{nameof(BeatmapInfo.StatusInt)} IN {{ 1,2,4 }}")
                 .AsEnumerable()
                 .Select(b => b.ID)));

            if (beatmapIds.Count == 0)
                return;

            Logger.Log($@"Checking for tag updates for {beatmapIds.Count} beatmaps.");

            var notification = showProgressNotification(beatmapIds.Count, @"Updating user tags",
                @"beatmaps have had their tags updated. This runs once a month to allow searching user tags.");

            int processedCount = 0;
            int updatedCount = 0;
            int failedCount = 0;

            foreach (var id in beatmapIds)
            {
                if (notification?.State == ProgressNotificationState.Cancelled)
                    break;

                updateNotificationProgress(notification, processedCount, beatmapIds.Count);

                sleepIfRequired();

                try
                {
                    var beatmap = realmAccess.Run(r => r.Find<BeatmapInfo>(id)?.Detach());

                    if (beatmap == null) continue;

                    bool lookupSucceeded = localMetadataSource.TryLookup(beatmap, out var result);

                    if (lookupSucceeded)
                    {
                        Debug.Assert(result != null);

                        HashSet<string> userTags = result.UserTags.ToHashSet();

                        if (!userTags.SetEquals(beatmap.Metadata.UserTags))
                        {
                            ++updatedCount;
                            realmAccess.Write(r =>
                            {
                                beatmap = r.Find<BeatmapInfo>(id);

                                if (beatmap == null)
                                    return;

                                beatmap.Metadata.UserTags.Clear();
                                beatmap.Metadata.UserTags.AddRange(userTags);
                            });
                        }
                    }
                    else
                    {
                        Logger.Log(@$"Could not find {beatmap.GetDisplayString()} in local cache while backpopulating missing user tags");
                    }

                    ++processedCount;
                }
                catch (ObjectDisposedException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    Logger.Log(@$"Failed to update user tags for beatmap {id}: {e}");
                    ++failedCount;
                }
            }

            // Report the updated item count rather than the total processed. Users don't really care about noops here.
            completeNotification(notification, updatedCount, updatedCount, failedCount);

            config.SetValue(OsuSetting.LastOnlineTagsPopulation, metadataSourceFetchDate);
        }

        private void updateNotificationProgress(ProgressNotification? notification, int processedCount, int totalCount)
        {
            if (notification == null)
                return;

            notification.Text = notification.Text.ToString().Split('(').First().TrimEnd() + $" ({processedCount} of {totalCount})";
            notification.Progress = (float)processedCount / totalCount;

            if (processedCount % 100 == 0)
                Logger.Log(notification.Text.ToString());
        }

        private void completeNotification(ProgressNotification? notification, int processedCount, int totalCount, int? failedCount = null)
        {
            if (notification == null)
                return;

            if (totalCount == 0)
            {
                notification.CompleteSilently();
            }
            else if (processedCount == totalCount)
            {
                notification.CompletionText = $"{processedCount} {notification.CompletionText}";
                notification.Progress = 1;
                notification.State = ProgressNotificationState.Completed;
            }
            else
            {
                notification.Text = $"{processedCount} of {totalCount} {notification.CompletionText}";

                // We may have arrived here due to user cancellation or completion with failures.
                if (failedCount > 0)
                    notification.Text += $" Check logs for issues with {failedCount} failed items.";

                notification.State = ProgressNotificationState.Cancelled;
            }
        }

        private ProgressNotification? showProgressNotification(int totalCount, string running, string completed)
        {
            if (notificationOverlay == null)
                return null;

            if (totalCount < 10)
                return null;

            ProgressNotification notification = new ProgressNotification
            {
                Text = running,
                CompletionText = completed,
                State = ProgressNotificationState.Active
            };

            notificationOverlay?.Post(notification);

            return notification;
        }

        private void sleepIfRequired()
        {
            // Importantly, also sleep if high performance session is active.
            // If we don't do this, memory usage can become runaway due to GC running in a more lenient mode.
            while (localUserPlayInfo?.PlayingState.Value != LocalUserPlayingState.NotPlaying || highPerformanceSessionManager?.IsSessionActive == true)
            {
                Logger.Log("Background processing sleeping due to active gameplay...");
                Thread.Sleep(TimeToSleepDuringGameplay);
            }
        }
    }
}
