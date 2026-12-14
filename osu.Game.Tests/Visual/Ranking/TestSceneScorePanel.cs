// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System.Linq;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.Ranking.Expanded;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.Ranking
{
    public partial class TestSceneScorePanel : OsuTestScene
    {
        private ScorePanel panel;

        [Test]
        public void TestNativeBmsChartKeepsItsLevelAndTitleAtResults()
        {
            var score = createBmsScore();
            addPanelStep(score);
            AddUntilStep("expanded", () => content?.IsLoaded == true);
            AddAssert("song title has no difficulty suffix", () => hasLabel("Summer"));
            AddAssert("author's difficulty name remains", () => hasLabel("[9K] Bloom"));
            AddAssert("level is not a star rating", () => content.ChildrenOfType<BmsDifficultyLevelDisplay>().Single().IsPresent
                && hasLabel("HYPER 46") && !content.ChildrenOfType<StarRatingDisplay>().Any(s => s.IsPresent));
        }

        [Test]
        public void TestFailedConversionKeepsLevelInNameOnly()
        {
            var score = createBmsScore();
            score.Ruleset = new ManiaRuleset().RulesetInfo;
            BmsPersistedMetadataResolver.SetConvertedStarRatingFailure(score.BeatmapInfo.Metadata, score.Ruleset, score.Ruleset.LastAppliedDifficultyVersion);
            addPanelStep(score);
            AddUntilStep("expanded", () => content?.IsLoaded == true);
            AddAssert("no source level as stars", () => !content.ChildrenOfType<StarRatingDisplay>().Single().IsPresent);
            AddAssert("no rating in tooltip", () => content.ChildrenOfType<DifficultyIcon>().Single().TooltipType == DifficultyIconTooltipType.None);
            AddAssert("author's level still in chart name", () => hasLabel("[9K] Bloom · HYPER 46"));
        }

        [Test]
        public void TestConvertedBmsChartShowsScoreRulesetDifficulty()
        {
            var score = createBmsScore();
            score.Ruleset = new ManiaRuleset().RulesetInfo;
            BmsPersistedMetadataResolver.SetConvertedStarRating(score.BeatmapInfo.Metadata, score.Ruleset, 3.25, score.Ruleset.LastAppliedDifficultyVersion);
            addPanelStep(score);
            AddUntilStep("expanded", () => content?.IsLoaded == true);
            AddAssert("converted stars, even off the local carousel", () => content.ChildrenOfType<StarRatingDisplay>().Single().Current.Value.Stars == 3.25);
            AddAssert("tooltip uses the same rating", () => content.ChildrenOfType<DifficultyIcon>().Single().Current.Value.Stars == 3.25);
            AddAssert("original title and named chart", () => hasLabel("Summer") && hasLabel("[9K] Bloom · HYPER 46"));
            AddAssert("source unaffected", () => score.BeatmapInfo.StarRating == 46 && score.BeatmapInfo.Metadata.Title == "Summer [Bloom]");
        }

        [Test]
        public void TestReusedTooltipFollowsThePlayRuleset()
        {
            var score = createBmsScore();
            var native = new DifficultyIconTooltipContent(score.BeatmapInfo, new Bindable<StarDifficulty>(new StarDifficulty(46, 0)),
                score.Ruleset, [], DifficultyIconTooltipType.Extended);
            var converted = new DifficultyIconTooltipContent(score.BeatmapInfo, new Bindable<StarDifficulty>(new StarDifficulty(3.25, 0)),
                new ManiaRuleset().RulesetInfo, [], DifficultyIconTooltipType.StarRating);
            DifficultyIconTooltip tooltip = null;
            AddStep("create tooltip", () => Child = tooltip = new DifficultyIconTooltip());
            AddStep("hover source", () => tooltip.SetContent(native));
            AddAssert("source level", () => tooltip.ChildrenOfType<BmsDifficultyLevelDisplay>().Single().IsPresent
                && !tooltip.ChildrenOfType<StarRatingDisplay>().Single().IsPresent);
            AddStep("hover conversion", () => tooltip.SetContent(converted));
            AddAssert("converted stars", () => !tooltip.ChildrenOfType<BmsDifficultyLevelDisplay>().Single().IsPresent
                && tooltip.ChildrenOfType<StarRatingDisplay>().Single().Current.Value.Stars == 3.25
                && tooltip.ChildrenOfType<SpriteText>().Any(t => t.Text.ToString() == "[9K] Bloom · HYPER 46"));
            AddStep("back to source", () => tooltip.SetContent(native));
            AddAssert("source restored", () => !tooltip.ChildrenOfType<StarRatingDisplay>().Single().IsPresent
                && tooltip.ChildrenOfType<SpriteText>().Any(t => t.Text.ToString() == "[9K] Bloom"));
        }

        private ExpandedPanelMiddleContent content => panel.ChildrenOfType<ExpandedPanelMiddleContent>().SingleOrDefault();

        private bool hasLabel(string value) => content.ChildrenOfType<SpriteText>().Any(t => t.Text.ToString() == value);

        private static ScoreInfo createBmsScore()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Mods = [];
            var beatmap = score.BeatmapInfo;
            beatmap.Metadata.Title = beatmap.Metadata.TitleUnicode = "Summer [Bloom]";
            beatmap.Metadata.RulesetDataJson = "{\"chart_metadata\":{\"play_level\":\"46\",\"header_difficulty\":3}}";
            beatmap.DifficultyName = "Hyper 46";
            beatmap.StarRating = 46;
            beatmap.Difficulty.CircleSize = 9;
            return score;
        }

        [Test]
        public void TestDRank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.5;
            score.Rank = ScoreRank.D;

            addPanelStep(score);
        }

        [Test]
        public void TestCRank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.75;
            score.Rank = ScoreRank.C;

            addPanelStep(score);
        }

        [Test]
        public void TestBRank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.85;
            score.Rank = ScoreRank.B;

            addPanelStep(score);
        }

        [Test]
        public void TestARank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.925;
            score.Rank = ScoreRank.A;

            addPanelStep(score);
        }

        [Test]
        public void TestSRank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.975;
            score.Rank = ScoreRank.S;

            addPanelStep(score);
        }

        [Test]
        public void TestAlmostSSRank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.9999;
            score.Rank = ScoreRank.S;

            addPanelStep(score);
        }

        [Test]
        public void TestSSRank()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 1;
            score.Rank = ScoreRank.X;

            addPanelStep(score);
        }

        [Test]
        public void TestAllHitResults()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Statistics[HitResult.Perfect] = 350;
            score.Statistics[HitResult.Ok] = 200;

            addPanelStep(score);
        }

        [Test]
        public void TestContractedPanel()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.925;
            score.Rank = ScoreRank.A;

            addPanelStep(score, PanelState.Contracted);
        }

        [Test]
        public void TestExpandAndContract()
        {
            var score = TestResources.CreateTestScoreInfo();
            score.Accuracy = 0.925;
            score.Rank = ScoreRank.A;

            addPanelStep(score, PanelState.Contracted);
            AddWaitStep("wait for transition", 10);

            AddStep("expand panel", () => panel.State = PanelState.Expanded);
            AddWaitStep("wait for transition", 10);

            AddStep("contract panel", () => panel.State = PanelState.Contracted);
            AddWaitStep("wait for transition", 10);
        }

        private void addPanelStep(ScoreInfo score, PanelState state = PanelState.Expanded) => AddStep("add panel", () =>
        {
            Child = panel = new ScorePanel(score, true)
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                State = state
            };
        });
    }
}
