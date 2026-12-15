// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Tests.Beatmaps;

namespace osu.Game.Tests.Visual.SongSelect
{
    public partial class TestSceneDifficultyCacheInvalidation : OsuTestScene
    {
        protected override Ruleset CreateRuleset() => new ManiaRuleset();

        [Test]
        public void TestInterruptedChartReadCanStillReceiveAConvertedRating()
        {
            var chart = new BeatmapInfo(new BmsRuleset().RulesetInfo) { StarRating = 46 };
            var decoded = new BmsBeatmapDecoder().DecodeText("#BPM 120\n#00111:01010101\n", "rating.bme");
            var working = new InterruptedBeatmap(new BmsDecodedBeatmap(decoded));
            var mania = new ManiaRuleset();
            mania.RulesetInfo.LastAppliedDifficultyVersion = mania.CreateDifficultyCalculator(working).Version;
            BeatmapDifficultyCache cache = null!;

            AddStep("interrupt the first calculation", () =>
            {
                Add(cache = new BeatmapDifficultyCache());
                cache.EnsureConvertedStarRatingPersisted(chart, working);
            });
            AddAssert("source read attempted", () => working.Attempts, () => Is.EqualTo(1));
            AddAssert("no failure written for an interrupted read", () => !BmsPersistedMetadataResolver.HasCurrentConvertedStarRatingState(chart.Metadata, mania.RulesetInfo));
            AddStep("calculate after reading succeeds", () => cache.EnsureConvertedStarRatingPersisted(chart, working));
            AddAssert("read retried", () => working.Attempts, () => Is.EqualTo(2));
            AddAssert("rating saved for next time", () => BmsStarRatingResolver.TryResolvePersistedConvertedStarRating(chart, mania.RulesetInfo, out _));
            AddAssert("source level preserved", () => chart.StarRating == 46);
        }

        [Test]
        public void TestFailedConversionIsKnownWithoutAStarRating()
        {
            var chart = new BeatmapInfo(new BmsRuleset().RulesetInfo) { StarRating = 46 };
            BeatmapDifficultyCache cache = null!;
            IBindable<StarDifficulty> display = null!;

            AddStep("record failed conversion", () =>
            {
                Add(cache = new BeatmapDifficultyCache());
                BmsPersistedMetadataResolver.SetConvertedStarRatingFailure(chart.Metadata, Ruleset.Value, Ruleset.Value.LastAppliedDifficultyVersion);
                display = cache.GetBindableDifficulty(chart);
            });
            AddAssert("failure is final for this version", () => cache.TryGetCachedDifficulty(chart, out var result, Ruleset.Value) && result == null);
            AddAssert("no calculation or source level on retry", () =>
            {
                var retry = cache.GetDifficultyAsync(chart, Ruleset.Value);
                return retry.IsCompletedSuccessfully && retry.GetResultSafely() == null;
            });
            AddAssert("unrated in mania", () => display.Value.Stars < 0);
            AddAssert("native level unchanged", () => cache.TryGetCachedDifficulty(chart, out var native) && native?.Stars == 46);
            AddStep("switch to source", () => Ruleset.Value = chart.Ruleset);
            AddUntilStep("level restored", () => display.Value.Stars == 46);
            AddStep("switch back to conversion", () => Ruleset.Value = new ManiaRuleset().RulesetInfo);
            AddUntilStep("level cleared", () => display.Value.Stars < 0);
        }

        [Test]
        public void TestSwitchFromSourceLevelToConvertedStarsIsImmediate()
        {
            var chart = new BeatmapInfo(new BmsRuleset().RulesetInfo) { StarRating = 46 };
            var mania = new ManiaRuleset().RulesetInfo;
            BmsPersistedMetadataResolver.SetConvertedStarRating(chart.Metadata, mania, 3.25, mania.LastAppliedDifficultyVersion);
            StarRatingDisplay display = null!;
            AddStep("show source level", () =>
            {
                Ruleset.Value = chart.Ruleset;
                var cache = new BeatmapDifficultyCache();
                Add(cache);
                Add(display = new StarRatingDisplay(default, animated: true)
                {
                    Current = (Bindable<StarDifficulty>)cache.GetBindableDifficulty(chart)
                });
            });
            AddUntilStep("native level", () => display.DisplayedStars.Value == 46);
            AddStep("return to mania", () => Ruleset.Value = mania);
            AddUntilStep("conversion available", () => display.Current.Value.Stars == 3.25);
            AddAssert("no animation between incompatible units", () => display.DisplayedStars.Value == 3.25);
        }

        [Test]
        public void TestPendingConversionDoesNotAnimateFromSourceLevel()
        {
            ControlledDifficultyCache cache = null!;
            IBindable<StarDifficulty> display = null!;
            AddStep("start conversion", () =>
            {
                Add(cache = new ControlledDifficultyCache());
                display = cache.GetBindableDifficulty(new BeatmapInfo(new BmsRuleset().RulesetInfo) { StarRating = 46 });
            });
            AddAssert("no rating yet", () => display.Value.Stars < 0);
            AddStep("publish mania difficulty", () => cache.FirstResult.SetResult(new StarDifficulty(3.25, 0)));
            AddUntilStep("show conversion", () => display.Value.Stars == 3.25);
        }

        [Test]
        public void TestFirstCalculationCannotOverwriteNewerDifficulty()
        {
            ControlledDifficultyCache cache = null!;
            IBindable<StarDifficulty> difficulty = null!;

            AddStep("start a difficulty calculation and invalidate the old chart", () =>
            {
                Add(cache = new ControlledDifficultyCache());
                var original = new BeatmapInfo(Ruleset.Value);
                var updated = new BeatmapInfo(Ruleset.Value) { ID = original.ID };

                difficulty = cache.GetBindableDifficulty(original);
                cache.Invalidate(original, updated);
            });

            AddUntilStep("the new calculation publishes", () => difficulty.Value.Stars, () => Is.EqualTo(5));
            AddAssert("the initial computation was cancelled by invalidation", () => cache.FirstCancellationToken.IsCancellationRequested);
            AddStep("the stale calculator returns despite cancellation", () => cache.FirstResult.SetResult(new StarDifficulty(2, 0)));
            AddWaitStep("allow the earlier result to return to the update thread", 2);
            AddAssert("the newer stars remain visible", () => difficulty.Value.Stars, () => Is.EqualTo(5));
        }

        private sealed class InterruptedBeatmap : TestWorkingBeatmap
        {
            public int Attempts { get; private set; }

            public InterruptedBeatmap(IBeatmap source)
                : base(source)
            {
            }

            public override IBeatmap GetPlayableBeatmap(IRulesetInfo ruleset, IReadOnlyList<Mod> mods, CancellationToken token)
            {
                if (++Attempts == 1)
                    throw new OperationCanceledException(new CancellationToken(true));

                return base.GetPlayableBeatmap(ruleset, mods, token);
            }
        }

        private partial class ControlledDifficultyCache : BeatmapDifficultyCache
        {
            public readonly TaskCompletionSource<StarDifficulty?> FirstResult = new TaskCompletionSource<StarDifficulty?>(TaskCreationOptions.RunContinuationsAsynchronously);
            public CancellationToken FirstCancellationToken { get; private set; }

            private bool hasFirstRequest;

            public override Task<StarDifficulty?> GetDifficultyAsync(IBeatmapInfo beatmapInfo, IRulesetInfo? rulesetInfo = null,
                                                                     IEnumerable<Mod>? mods = null, CancellationToken cancellationToken = default, int computationDelay = 0)
            {
                if (hasFirstRequest)
                    return Task.FromResult<StarDifficulty?>(new StarDifficulty(5, 0));

                hasFirstRequest = true;
                FirstCancellationToken = cancellationToken;
                return FirstResult.Task;
            }
        }
    }
}
