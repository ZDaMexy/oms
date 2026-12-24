// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Models;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Skinning;
using osu.Game.Tests.Beatmaps.IO;
using osu.Game.Tests.Resources;
using osu.Game.Tests.Visual.Ranking;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneSoloResultsScreenV2 : ScreenTestScene
    {
        [Resolved]
        private OsuGameBase game { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private SkinManager skins { get; set; } = null!;

        private SoloResultsScreenV2 results = null!;

        private SkinnableContainer layer => results.ChildrenOfType<SkinnableContainer>().Single(c => c.Lookup.Lookup == GlobalSkinnableContainers.ResultsV2);

        public override void SetUpSteps()
        {
            base.SetUpSteps();

            AddStep("load a mania chart", () =>
            {
                var set = BeatmapImportHelper.LoadOszIntoOsu(game, virtualTrack: true).GetResultSafely();
                var chart = set.Beatmaps.Single(b => b.DifficultyName == "Normal");
                Beatmap.Value = beatmaps.GetWorkingBeatmap(chart);
                Ruleset.Value = chart.Ruleset;
            });
        }

        [Test]
        public void TestBasic()
        {
            createScreen();
            AddAssert("online replay alone is unavailable offline", () => !results.CanWatchReplay.Value);
            AddAssert("no duplicate grade or footer", () =>
            {
                using var grade = new LegacyRankingGrade();
                using var footer = new ArgonResultsFooter();
                return !grade.CanBePlaced(layer.Components) && !footer.CanBePlaced(layer.Components);
            });
        }

        [Test]
        public void TestStates()
        {
            createScreen();
            showLegacyLayout();
            AddStep("restore OMS layout", () => layer.Reload());
            AddUntilStep("OMS score panel restored", () => layer.ComponentsLoaded && layer.Components.OfType<ArgonTotalScorePanel>().Any());
            AddStep("start animating", () => results.StartAnimating());
            AddStep("finish animating", () => results.FinishAnimating());
        }

        [Test]
        public void TestWatchReplayButtonAvailability()
        {
            createScreen(withReplay: true);
            showLegacyLayout();
            AddUntilStep("legacy watch replay button visible", () => layer.Components.OfType<LegacyRankingWatchReplayButton>().SingleOrDefault()?.Alpha, () => Is.EqualTo(1));

            AddStep("scroll to more statistics", () => results.SetExtendedView(ExtendedResultsView.MoreStatistics));
            AddUntilStep("watch replay button present and enabled", () => this.ChildrenOfType<ShearedButtonWithIcon>().Any(b => b.Text == ResultsScreenStrings.WatchReplayFooterButtonText && b.Enabled.Value));

            AddStep("scroll back up", () => results.SetExtendedView(null));
            AddAssert("legacy watch replay button visible", () => layer.Components.OfType<LegacyRankingWatchReplayButton>().Single().Alpha, () => Is.EqualTo(1));
        }

        private void showLegacyLayout()
        {
            // Exercise the classic component layout without registering a retired skin as the player's current skin.
            AddStep("preview legacy layout", () => layer.Reload((Container)skins.DefaultClassicSkin.GetDrawableComponent(layer.Lookup)!));
            AddUntilStep("legacy layout loaded", () => layer.ComponentsLoaded && layer.Components.OfType<LegacyRankingPanel>().Any());
        }

        private void createScreen(bool withReplay = false)
        {
            AddStep("create screen", () =>
            {
                var score = TestResources.CreateTestScoreInfo(Beatmap.Value.BeatmapInfo);
                score.Mods = [];
                score.Hash = Guid.NewGuid().ToString();
                score.HitEvents = TestSceneHitEventTimingDistributionGraph.CreateDistributedHitEvents();
                score.Accuracy = 0.94;
                score.Rank = score.Ruleset.CreateInstance().CreateScoreProcessor().RankFromScore(score.Accuracy, score.Statistics);
                score.PP = 138.4234;
                score.Statistics[HitResult.Miss] = 2;
                score.TotalScore = 987654;
                score.MaxCombo = 999;
                score.HasOnlineReplay = true;

                for (int i = 0; i < 500; ++i)
                    score.HealthGraph.Add(new HealthValue(1500 * i, RNG.NextDouble()));

                // The replay tracker observes the local score's file association in Realm.
                Realm.Write(r =>
                {
                    var local = new ScoreInfo
                    {
                        Hash = score.Hash,
                        BeatmapHash = score.BeatmapHash,
                        Ruleset = r.Find<RulesetInfo>(score.Ruleset.ShortName)!,
                        BeatmapInfo = r.Find<BeatmapInfo>(score.BeatmapInfo!.ID),
                        User = API.LocalUser.Value,
                    };
                    if (withReplay)
                        local.Files.Add(new RealmNamedFileUsage(new RealmFile { Hash = score.Hash }, "local.osr"));
                    r.Add(local);
                });

                LoadScreen(results = new SoloResultsScreenV2(score)
                {
                    CanRetry = true,
                    AllowWatchingReplay = true,
                    IsLocalPlay = true,
                });

                results.StartAnimating();
            });
            AddUntilStep("results layout ready", () => results.IsLoaded && layer.ComponentsLoaded && layer.Components.OfType<ArgonTotalScorePanel>().Any());
        }
    }
}
