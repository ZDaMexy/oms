// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Rulesets.Bms.SongSelect;
using osu.Game.Rulesets.Mods;
using osu.Game.Tests.Beatmaps;

namespace osu.Game.Rulesets.Bms.Tests
{
    [TestFixture]
    public class BmsNoteDistributionGraphTest
    {
        [Test]
        public void TestBuildSummaryLinesIncludesChartCreditAndInternalLevel()
        {
            var lines = BmsNoteDistributionGraph.BuildSummaryLines(
                new BmsChartMetadata
                {
                    Subtitle = "Extra Stage",
                    SubArtist = "obj: Test Charter",
                    PlayLevel = "12",
                    HeaderDifficulty = 4,
                },
                null,
                Array.Empty<BmsDifficultyTableEntry>());

            Assert.That(lines, Is.EqualTo(new[]
            {
                "Chart by: Test Charter",
                "Internal level: Another 12",
                "Subtitle: Extra Stage",
                "Table: Unrated",
            }));
        }

        [Test]
        public void TestBuildDifficultyTableSummaryLinesReturnsUnratedWhenNoEntries()
        {
            Assert.That(BmsNoteDistributionGraph.BuildDifficultyTableSummaryLines(Array.Empty<BmsDifficultyTableEntry>()),
                Is.EqualTo(new[] { "Table: Unrated" }));
        }

        [Test]
        public void TestBuildDifficultyTableSummaryLinesGroupsLevelsPerTable()
        {
            var lines = BmsNoteDistributionGraph.BuildDifficultyTableSummaryLines(new[]
            {
                new BmsDifficultyTableEntry("Stella", "☆", 3, "☆3", "c", 1),
                new BmsDifficultyTableEntry("Satellite", "★", 2, "★2", "b", 0),
                new BmsDifficultyTableEntry("Satellite", "★", 1, "★1", "a", 0),
                new BmsDifficultyTableEntry("Satellite", "★", 1, "★1", "d", 0),
            });

            Assert.That(lines, Is.EqualTo(new[]
            {
                "Table: Satellite (★1, ★2)",
                "Table: Stella (☆3)",
            }));
        }

        [Test]
        public void TestResolveBeatmapForAnalysisPrefersProjectedWorkingBeatmapSource()
        {
            var beatmapInfo = new BeatmapInfo(new BmsRuleset().RulesetInfo.Clone(), new BeatmapDifficulty(), new BeatmapMetadata());

            var sourceBeatmap = new Beatmap
            {
                BeatmapInfo = beatmapInfo,
            };

            sourceBeatmap.HitObjects.Add(new BmsHitObject { StartTime = 0, Column = 0 });

            var playableBeatmap = new Beatmap
            {
                BeatmapInfo = beatmapInfo,
            };

            var workingBeatmap = new AnalysisWorkingBeatmap(sourceBeatmap, playableBeatmap);
            var resolvedBeatmap = BmsNoteDistributionGraph.ResolveBeatmapForAnalysis(workingBeatmap, new BmsRuleset().RulesetInfo, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(resolvedBeatmap, Is.SameAs(sourceBeatmap));
                Assert.That(workingBeatmap.PlayableBeatmapRequests, Is.EqualTo(0));
            });
        }

        [Test]
        public void TestResolveBeatmapForAnalysisFallsBackToPlayableBeatmapWhenSourceIsNotProjected()
        {
            var beatmapInfo = new BeatmapInfo(new BmsRuleset().RulesetInfo.Clone(), new BeatmapDifficulty(), new BeatmapMetadata());

            var sourceBeatmap = new Beatmap
            {
                BeatmapInfo = beatmapInfo,
            };

            var playableBeatmap = new Beatmap
            {
                BeatmapInfo = beatmapInfo,
            };

            playableBeatmap.HitObjects.Add(new BmsHitObject { StartTime = 0, Column = 0 });

            var workingBeatmap = new AnalysisWorkingBeatmap(sourceBeatmap, playableBeatmap);
            var resolvedBeatmap = BmsNoteDistributionGraph.ResolveBeatmapForAnalysis(workingBeatmap, new BmsRuleset().RulesetInfo, CancellationToken.None);

            Assert.Multiple(() =>
            {
                Assert.That(resolvedBeatmap, Is.SameAs(playableBeatmap));
                Assert.That(workingBeatmap.PlayableBeatmapRequests, Is.EqualTo(1));
            });
        }

        [Test]
        public void TestChangedSelectionDuringLoadCancelsProjectedSourceAnalysis()
        {
            using var selection = new CancellationTokenSource();
            var source = new Beatmap { HitObjects = { new BmsHitObject() } };
            var working = new AnalysisWorkingBeatmap(source, source) { Loaded = selection.Cancel };

            var cancelled = Assert.Catch<OperationCanceledException>(() =>
                BmsNoteDistributionGraph.ResolveBeatmapForAnalysis(working, new BmsRuleset().RulesetInfo, selection.Token));

            Assert.That(cancelled!.CancellationToken, Is.EqualTo(selection.Token));
            Assert.That(working.PlayableBeatmapRequests, Is.Zero);
        }

        private sealed class AnalysisWorkingBeatmap : TestWorkingBeatmap
        {
            private readonly IBeatmap playableBeatmap;
            public int PlayableBeatmapRequests { get; private set; }
            public Action? Loaded { get; init; }

            public AnalysisWorkingBeatmap(IBeatmap sourceBeatmap, IBeatmap playableBeatmap)
                : base(sourceBeatmap)
            {
                this.playableBeatmap = playableBeatmap;
            }

            protected override IBeatmap GetBeatmap()
            {
                Loaded?.Invoke();
                return base.GetBeatmap();
            }

            public override IBeatmap GetPlayableBeatmap(IRulesetInfo ruleset, IReadOnlyList<Mod> mods, CancellationToken token)
            {
                PlayableBeatmapRequests++;
                return playableBeatmap;
            }
        }
    }
}
