// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Online.API;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;

namespace osu.Game.Skinning.Gameplay
{
    public partial class GameplaySkinEventRuntimeHost
    {
        private GameplaySkinChartPresentation? chartPresentation;
        private Func<GameplaySkinOffsetStateSnapshot>? appliedOffset;
        private BeatmapInfo? scoreBeatmap;
        private int countedHitEvents;
        private int fastCount;
        private int slowCount;
        private bool automatedTiming;
        private readonly IGameplaySkinArrivalVisibilityProjection? arrivalVisibility;
        private double? arrivalCueFadeStartTime;

        private double? updateArrivalCue(double gameplayTime)
            => arrivalCueFadeStartTime = SampleArrivalCueFadeStart(chartPresentation, arrivalVisibility, gameplayTime, arrivalCueFadeStartTime);

        private void retireArrivalCue(double gameplayTime)
        {
            if (chartPresentation?.ArrivalCueAvailable == true)
                arrivalCueFadeStartTime = gameplayTime - 200;
        }

        internal static double? SampleArrivalCueFadeStart(GameplaySkinChartPresentation? chart, IGameplaySkinArrivalVisibilityProjection? visibility,
                                                          double gameplayTime, double? previousFadeStart)
        {
            if (chart?.ArrivalCueAvailable != true || visibility == null)
                return null;
            if (previousFadeStart is double completed && gameplayTime - completed >= 200)
                return previousFadeStart;

            bool predicted = false;
            for (int i = 0; i < chart.Arrivals.Count; i++)
            {
                GameplaySkinLaneArrival arrival = chart.Arrivals[i];
                if (!chart.IsFirstRow(arrival.LaneId, arrival.GroupId))
                    continue;
                if (visibility.IsArrivalVisible(arrival.LaneId, arrival.Time, gameplayTime))
                    return gameplayTime - 200;
                if (!previousFadeStart.HasValue && !predicted && visibility.IsArrivalVisible(arrival.LaneId, arrival.Time, gameplayTime + 200))
                    predicted = true;
            }

            return previousFadeStart ?? (predicted ? gameplayTime : null);
        }

        private void preparePersonalBest(RealmAccess? realm, IAPIProvider? api)
        {
            GameplaySkinPreparedSceneProgram program = Publication.PreparedScene.Program;
            if (!RequiresPersonalBest(program))
                return;

            if (realm == null || api == null || scoreProcessor == null || scoreBeatmap == null || chartPresentation == null
                || string.IsNullOrEmpty(scoreBeatmap.Hash))
                return;

            var mods = scoreProcessor.Mods.Value.Select(mod => new APIMod(mod)).ToArray();
            int userId = api.LocalUser.Value.Id;
            long? best = realm.Run(r => ComparableScores(r, scoreBeatmap, scoreProcessor.Ruleset, userId, mods)
                .Max(score => (long?)score.TotalScore));
            chartPresentation = new GameplaySkinChartPresentation(chartPresentation.Arrivals, chartPresentation.UsesExScore, best, chartPresentation.ArrivalCueAvailable);
        }

        // Enumerate only inside the caller's read transaction. History must not
        // compare an earlier play against its own saved result or against a score set afterwards.
        internal static IEnumerable<ScoreInfo> ComparableScores(Realms.Realm realm, BeatmapInfo beatmap, Ruleset ruleset, int userId,
                                                                 IReadOnlyList<APIMod> mods, ScoreInfo? before = null)
        {
            JArray normalise(IReadOnlyList<APIMod> items)
                => new JArray(ruleset.GetGameplayComparisonMods(items).OrderBy(mod => mod.Acronym).Select(mod => JObject.FromObject(mod)));

            string hash = beatmap.Hash;
            if (before != null && !ruleset.CanCompareGameplayScore(before))
                return [];

            string? bucket = before == null ? null : ruleset.GetScoreDisplayBucket(before);
            var expected = normalise(mods);
            return realm.All<ScoreInfo>().Where(score => !score.DeletePending && score.BeatmapHash == hash)
                        .AsEnumerable()
                        .Where(score => score.BeatmapInfo?.ID == beatmap.ID && score.Ruleset.ShortName == ruleset.ShortName
                                        && score.UserID == userId && !score.BackgroundReprocessingFailed
                                        && score.TotalScoreVersion == LegacyScoreEncoder.LATEST_VERSION
                                        && score.TotalScore >= 0 && score.Rank != ScoreRank.F && score.MaximumStatistics.Count > 0
                                        && (before == null || (score.ID != before.ID && score.Date < before.Date
                                            && ruleset.GetScoreDisplayBucket(score) == bucket))
                                        && ruleset.CanCompareGameplayScore(score) && JToken.DeepEquals(expected, normalise(score.APIMods)));
        }

        internal static bool RequiresPersonalBest(GameplaySkinPreparedSceneProgram program)
            => program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePersonalBest)
               || program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePersonalBestProgress)
               || program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePersonalBestAvailable)
               || program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePacemakerNext)
               || program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePacemakerNextProgress)
               || program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePacemakerNextLabel)
               || program.UsesBindingSource(GameplaySkinSceneBindingSource.ScorePacemakerNextAvailable);

        private void prepareTimingCounts()
            => automatedTiming = scoreProcessor?.Mods.Value.Any(mod => mod is ModAutoplay) == true;

        private void synchroniseTimingCounts()
        {
            if (scoreProcessor == null)
                return;

            IReadOnlyList<HitEvent> hits = scoreProcessor.HitEvents;
            if (hits.Count < countedHitEvents)
                resetTimingCounts();

            while (countedHitEvents < hits.Count)
            {
                HitEvent hit = hits[countedHitEvents++];
                // Basic successful timing judgements only. This excludes misses, automatic body ticks, parent
                // hold bookkeeping and BMS empty-POOR objects, whose maximum grade is Ok rather than Perfect.
                int direction = TimingDirection(hit, automatedTiming);
                if (direction < 0)
                    fastCount++;
                else if (direction > 0)
                    slowCount++;
            }
        }

        internal static int TimingDirection(HitEvent hit, bool automated = false)
            // Autoplay may apply a judgement on the next update with a frame-sized offset. It is not a
            // measured player input, even though the original judgement offset remains available.
            => !automated && hit.HitObject.Judgement.MaxResult == HitResult.Perfect && hit.Result.IsBasic() && hit.Result.IsHit()
                // Clock-domain arithmetic can leave ~1e-12 ms on exact replay hits. Below one
                // nanosecond this is numerical residue, not an observed early/late input.
                && Math.Abs(hit.TimeOffset) >= 0.000001
                ? Math.Sign(hit.TimeOffset) : 0;

        private void resetTimingCounts()
        {
            countedHitEvents = 0;
            fastCount = slowCount = 0;
        }

        internal void PublishInputMotion(GameplaySkinLaneGroupId groupId, GameplaySkinLaneId laneId, double counts, double revolutions, bool available)
        {
            validateExactTarget(groupId, laneId);
            GameplaySkinInputStateSnapshot old = inputs[laneId];
            if (!available)
                counts = revolutions = 0;
            if (old.MotionCounts == counts && old.MotionRevolutions == revolutions && old.MotionAvailable == available)
                return;
            var state = new GameplaySkinInputStateSnapshot(groupId, laneId, old.IsPressed, old.Strength,
                old.PressedAt, old.ReleasedAt, counts, revolutions, available);
            inputs[laneId] = state;
            publish(AuthoritativeGameplayTime, GameplaySkinEventValue.Input(GameplaySkinEventKind.InputMotionChanged, state), groupId, laneId);
        }
    }
}
