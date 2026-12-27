// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Skinning.Pages
{
    /// <summary>
    /// Ruleset-neutral presentation values copied from the selected real score. Result names and counts are supplied
    /// by that score's ruleset, including its compatibility handling for older scores; no skin calculates scoring.
    /// </summary>
    public sealed class SkinResultsPageData
    {
        private static readonly FrozenDictionary<HitResult, string> result_sources = Enum.GetValues<HitResult>()
            .Where(result => result is not (HitResult.None or HitResult.IgnoreHit or HitResult.IgnoreMiss))
            .ToFrozenDictionary(result => result, result => "hit." + typeof(HitResult).GetMember(result.ToString()).Single()
                .GetCustomAttribute<EnumMemberAttribute>()!.Value!);

        private static readonly FrozenSet<string> allowed_sources = new[]
            {
                "beatmap.title", "beatmap.artist", "beatmap.version", "beatmap.difficulty", "beatmap.level", "score.value", "score.label",
                "score.accuracy", "score.accuracy.label", "score.max-combo", "score.max-combo.label", "score.rank", "score.passed", "score.cleared",
                "score.grade", "score.clear-type", "score.final-gauge", "score.gauge-threshold", "score.gauge-type", "score.keys", "score.ruleset", "score.player", "skin.choice", "skin.choice.label",
                "score.miss-count", "score.poor", "score.combo-break-notes", "score.fast", "score.slow", "score.notes", "score.dead-note", "score.dead-measure",
                "best.grade", "best.clear-type", "best.value", "best.miss-count",
                "target.kind", "target.label", "target.percent", "target.value", "target.difference", "target.sign", "target.distance",
            }.Concat(result_sources.Values.SelectMany(source => new[] { source, source + ".label" }))
            .ToFrozenSet(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, string> Values { get; }
        public bool Passed { get; }
        public bool? Cleared { get; }
        internal IReadOnlyList<HealthValue> Health { get; }
        internal IReadOnlyList<(HitResult Result, int Count)> Judgements { get; }
        internal uint ArtworkIndex { get; }
        private bool playerTwo { get; init; }
        private bool improved { get; init; }
        private bool improvedGrade { get; init; }
        private bool improvedLamp { get; init; }
        private bool improvedMissCount { get; init; }
        private bool fullCombo { get; init; }
        private bool doublePlay { get; init; }
        private bool autoScratch { get; init; }
        private bool comboBreaksAvailable { get; init; }
        internal double? GaugeThreshold { get; private init; }
        private long? noteCount { get; init; }
        private int fastCount { get; init; }
        private int slowCount { get; init; }

        private SkinResultsPageData(Dictionary<string, string> values, ScoreInfo score, bool? cleared, List<(HitResult Result, int Count)> judgements)
        {
            Values = new ReadOnlyDictionary<string, string>(values);
            Passed = score.Passed;
            Cleared = cleared;
            Judgements = judgements.AsReadOnly();
            Health = snapshotHealth(score.HealthGraph);
            ArtworkIndex = unchecked((uint)score.ID.GetHashCode());
        }

        public static bool IsAllowedSource(string source) => allowed_sources.Contains(source);

        internal static bool IsJudgementSource(string source)
            => source.StartsWith("hit.", StringComparison.Ordinal) && !source.EndsWith(".label", StringComparison.Ordinal) && IsAllowedSource(source);

        internal static string SourceFor(HitResult result) => result_sources[result];

        internal static SkinSelectionScope? GetScope(ScoreInfo score)
        {
            if (score.Ruleset.ShortName is not ("bms" or "mania"))
                return null;
            int? keys = score.BeatmapInfo == null ? null : score.Ruleset.CreateInstance().GetGameplaySkinKeyCount(score.BeatmapInfo, score.Mods);
            return new SkinSelectionScope(score.Ruleset.ShortName, keys);
        }

        // A player's highest score, highest grade, strongest lamp and fewest misses may
        // belong to four different attempts. Consume the live query once, inside Realm.
        internal static (ScoreInfo? Best, Ruleset.ResultsDisplayValues Records) SelectRecords(IEnumerable<ScoreInfo> scores, Ruleset ruleset)
        {
            ScoreInfo? highScore = null;
            Ruleset.ResultsDisplayValues records = default;
            foreach (ScoreInfo candidate in scores)
            {
                if (highScore == null || (candidate.TotalScore, candidate.Date).CompareTo((highScore.TotalScore, highScore.Date)) > 0)
                    highScore = candidate;

                var row = ruleset.GetResultsDisplayValues(candidate);
                if (records.Grade == null || row.GradeOrder > records.GradeOrder)
                    records = records with { Grade = row.Grade, GradeOrder = row.GradeOrder };
                if (records.ClearType == null || row.LampOrder > records.LampOrder)
                    records = records with { ClearType = row.ClearType, LampOrder = row.LampOrder };
                if (records.MissCount == null || row.MissCount < records.MissCount)
                    records = records with { MissCount = row.MissCount };
            }

            return (highScore, records);
        }

        public static SkinResultsPageData FromScore(ScoreInfo score, long displayedScore, GameplaySkinOptionChoice? choice = null,
                                                    bool playerTwo = false, ScoreInfo? previousBest = null, long? bestDisplayedScore = null)
            => FromScore(score, displayedScore, choice, playerTwo, previousBest, bestDisplayedScore, default);

        internal static SkinResultsPageData FromScore(ScoreInfo score, long displayedScore, GameplaySkinOptionChoice? choice,
                                                      bool playerTwo, ScoreInfo? previousBest, long? bestDisplayedScore, SkinResultsTarget target,
                                                      Ruleset.ResultsDisplayValues? records = null)
        {
            ArgumentNullException.ThrowIfNull(score);
            var ruleset = score.Ruleset.CreateInstance();
            bool? cleared = ruleset.GetResultsClearState(score);
            var beatmap = score.BeatmapInfo;
            var difficulty = beatmap == null ? (Label: string.Empty, Level: (int?)null) : ruleset.GetResultsDifficulty(beatmap);
            var details = ruleset.GetResultsDisplayValues(score);
            int? keys = beatmap == null ? null : ruleset.GetGameplaySkinKeyCount(beatmap, score.Mods);
            var best = previousBest == null ? default : records ?? ruleset.GetResultsDisplayValues(previousBest);
            var values = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["score.ruleset"] = score.Ruleset.ShortName,
                ["score.player"] = bounded(score.RealmUser?.Username ?? string.Empty),
                ["score.keys"] = keys is int count ? count.ToString(CultureInfo.InvariantCulture) + "K" : string.Empty,
                ["score.grade"] = bounded(details.Grade ?? string.Empty),
                ["score.notes"] = details.Notes?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.poor"] = details.Poor?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.combo-break-notes"] = details.ComboBreakNotes?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.miss-count"] = details.MissCount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.dead-note"] = details.DeadNote?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.dead-measure"] = details.DeadMeasure?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["best.value"] = previousBest == null ? string.Empty : (bestDisplayedScore ?? previousBest.TotalScore).ToString("N0", CultureInfo.InvariantCulture),
                ["best.grade"] = bounded(best.Grade ?? string.Empty),
                ["best.clear-type"] = bounded(best.ClearType ?? string.Empty),
                ["best.miss-count"] = best.MissCount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.clear-type"] = bounded(details.ClearType ?? string.Empty),
                ["score.gauge-type"] = details.GaugeType ?? string.Empty,
                ["score.gauge-threshold"] = details.GaugeThreshold?.ToString("0%", CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.final-gauge"] = details.FinalGauge is double gauge && double.IsFinite(gauge) ? gauge.ToString("0.0%", CultureInfo.InvariantCulture) : string.Empty,
                ["skin.choice"] = choice?.Value ?? string.Empty,
                ["skin.choice.label"] = bounded(choice?.Label ?? string.Empty),
                ["beatmap.title"] = bounded(beatmap == null ? string.Empty : BeatmapLocalMetadataDisplayResolver.GetDisplayTitle(beatmap)),
                ["beatmap.artist"] = bounded(beatmap == null ? string.Empty : BeatmapLocalMetadataDisplayResolver.GetDisplayArtist(beatmap)),
                ["beatmap.version"] = bounded(beatmap?.DifficultyName ?? string.Empty),
                ["beatmap.difficulty"] = bounded(difficulty.Label),
                ["beatmap.level"] = difficulty.Level?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                ["score.value"] = displayedScore.ToString("N0", CultureInfo.InvariantCulture),
                ["score.label"] = bounded(ruleset.GetResultsScoreLabel(score)?.ToString() ?? string.Empty),
                ["score.accuracy"] = (score.Accuracy * 100).ToString("0.00", CultureInfo.InvariantCulture) + "%",
                ["score.accuracy.label"] = "ACCURACY",
                ["score.max-combo"] = score.MaxCombo.ToString(CultureInfo.InvariantCulture),
                ["score.max-combo.label"] = "MAX COMBO",
                ["score.rank"] = score.Rank.ToString(),
                ["score.passed"] = score.Passed ? "true" : "false",
                ["score.cleared"] = cleared is bool outcome ? outcome ? "true" : "false" : string.Empty,
            };
            target.Populate(values, score.Ruleset.ShortName == "bms", details.MaximumScore, displayedScore, bestDisplayedScore ?? previousBest?.TotalScore);
            int fast = 0, slow = 0;
            if (score.HitEvents.Count > 0)
            {
                bool automated = score.Mods.Any(mod => mod is ModAutoplay);
                foreach (var hit in score.HitEvents)
                {
                    int direction = GameplaySkinEventRuntimeHost.TimingDirection(hit, automated);
                    if (direction < 0)
                        fast++;
                    if (direction > 0)
                        slow++;
                }
                values["score.fast"] = fast.ToString(CultureInfo.InvariantCulture);
                values["score.slow"] = slow.ToString(CultureInfo.InvariantCulture);
            }
            var judgements = new List<(HitResult Result, int Count)>();
            foreach (var (result, displayName) in ruleset.GetHitResultsForDisplay())
            {
                string source = result_sources[result];
                int hits = ruleset.GetDisplayCountForHitResult(score, result);
                values.Add(source, hits.ToString(CultureInfo.InvariantCulture));
                values.Add(source + ".label", bounded(displayName.ToString()));
                if (result != HitResult.ComboBreak && hits > 0)
                    judgements.Add((result, hits));
            }
            return new SkinResultsPageData(values, score, cleared, judgements)
            {
                playerTwo = playerTwo,
                improved = previousBest != null && score.Passed && score.TotalScore > previousBest.TotalScore,
                improvedGrade = score.Passed && details.GradeOrder > best.GradeOrder,
                improvedLamp = score.Passed && details.LampOrder > best.LampOrder,
                improvedMissCount = score.Passed && details.MissCount < best.MissCount,
                fullCombo = details.FullCombo,
                doublePlay = details.DoublePlay,
                autoScratch = details.AutoScratch,
                comboBreaksAvailable = details.ComboBreaksAvailable,
                GaugeThreshold = details.GaugeThreshold,
                noteCount = details.Notes,
                fastCount = fast,
                slowCount = slow,
            };
        }

        // Long-note judgements can arrive behind a newer timestamp. Preserve the actual gauge changes
        // in judgement order, keeping the time axis monotonic. A short drop must survive downsampling.
        private static IReadOnlyList<HealthValue> snapshotHealth(IReadOnlyList<HealthValue> values)
        {
            if (values.Count < 2)
                return Array.Empty<HealthValue>();

            const int max_samples = 512;
            var result = new List<HealthValue>(Math.Min(max_samples, values.Count));
            double time = double.NegativeInfinity;
            int stride = Math.Max(1, (int)Math.Ceiling((values.Count - 2) / ((max_samples - 2) / 2d)));
            for (int i = 0; i < values.Count;)
            {
                int first = i;
                int end = i == 0 || i == values.Count - 1 ? i + 1 : Math.Min(i + stride, values.Count - 1);
                int low = first, high = first;
                HealthValue minimum = default, maximum = default;
                for (; i < end; i++)
                {
                    var point = values[i];
                    if (!double.IsFinite(point.Time) || !double.IsFinite(point.Health))
                        return Array.Empty<HealthValue>();
                    time = Math.Max(time, point.Time);
                    if (i == first || point.Health < minimum.Health)
                    {
                        low = i;
                        minimum = new HealthValue(time, point.Health);
                    }
                    if (i == first || point.Health > maximum.Health)
                    {
                        high = i;
                        maximum = new HealthValue(time, point.Health);
                    }
                }
                result.Add(low < high ? minimum : maximum);
                if (low != high)
                    result.Add(low < high ? maximum : minimum);
            }

            double span = result[^1].Time - result[0].Time;
            return span > 0 && double.IsFinite(span) ? result.AsReadOnly() : Array.Empty<HealthValue>();
        }

        internal float TimingFraction(string source, double? fullAtNoteRatio = null)
        {
            int count = source switch
            {
                "score.fast" => fastCount,
                "score.slow" => slowCount,
                _ => throw new ArgumentException("Unknown timing source.", nameof(source)),
            };
            if (fullAtNoteRatio.HasValue && noteCount is > 0)
                return (float)Math.Min(1, count / (fullAtNoteRatio.Value * noteCount.Value));

            return count == 0 ? 0 : count / (float)(fastCount + slowCount);
        }

        public bool? GetBoolean(string source) => source switch
        {
            "score.passed" => Passed,
            "score.cleared" => Cleared,
            "score.has-health" => Health.Count > 1,
            "score.has-grade" => !string.IsNullOrEmpty(Values["score.grade"]),
            "score.has-clear" => Cleared != null,
            "score.has-gauge" => !string.IsNullOrEmpty(Values["score.final-gauge"]),
            "score.has-combo-break" => comboBreaksAvailable && Values.ContainsKey("hit.combo_break"),
            "score.full-combo" => fullCombo,
            "score.has-timing" => Values.ContainsKey("score.fast"),
            "score.has-miss-count" => Values["score.miss-count"].Length != 0,
            "score.has-death" => Values["score.dead-note"].Length != 0,
            "score.has-dead-measure" => Values["score.dead-measure"].Length != 0,
            "score.double" => doublePlay,
            "score.auto-scratch" => autoScratch,
            "best.exists" => Values["best.value"].Length != 0,
            "best.has-lamp" => Values["best.clear-type"].Length != 0,
            "best.has-miss-count" => Values["best.miss-count"].Length != 0,
            "best.improved" => improved,
            "best.improved-grade" => improvedGrade,
            "best.improved-lamp" => improvedLamp,
            "best.improved-miss-count" => improvedMissCount,
            "skin.p2" => playerTwo,
            "target.enabled" => Values.ContainsKey("target.kind"),
            "target.available" => Values.ContainsKey("target.difference"),
            _ => throw new ArgumentException("Unknown skin results boolean source.", nameof(source)),
        };

        /// <summary>An allowed but inapplicable result is unavailable, rather than a fabricated zero count.</summary>
        public string GetText(string source)
        {
            if (!IsAllowedSource(source))
                throw new ArgumentException("Unknown skin results source.", nameof(source));
            return Values.GetValueOrDefault(source, string.Empty);
        }

        private static string bounded(string value)
        {
            var output = new StringBuilder(Math.Min(value.Length, SkinPageContracts.MAX_TEXT_CHARACTERS));
            foreach (Rune character in value.EnumerateRunes())
            {
                if (Rune.IsControl(character))
                    continue;
                if (output.Length + character.Utf16SequenceLength > SkinPageContracts.MAX_TEXT_CHARACTERS)
                    break;
                output.Append(character.ToString());
            }
            return output.ToString();
        }
    }
}
