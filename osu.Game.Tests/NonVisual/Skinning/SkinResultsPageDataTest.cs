// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Skinning.Gameplay;
using osu.Game.Skinning.Pages;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.NonVisual.Skinning
{
    [TestFixture]
    public sealed class SkinResultsPageDataTest
    {
        [TestCase(false)]
        [TestCase(true)]
        public void TestPresentationUsesTheSelectedScoresRulesetAndDisplayCountsWithoutMutatingIt(bool bms)
        {
            Ruleset ruleset = bms ? new BmsRuleset() : new ManiaRuleset();
            var score = TestResources.CreateTestScoreInfo(ruleset.RulesetInfo);
            score.Mods = Array.Empty<Mod>();
            score.TotalScore = 12345;
            score.Accuracy = 0.9876;
            score.MaxCombo = 42;
            var originalStatistics = new Dictionary<HitResult, int>(score.Statistics);
            string originalMods = score.ModsJson;
            SkinResultsPageData data = SkinResultsPageData.FromScore(score, 98765);
            Assert.Multiple(() =>
            {
                Assert.That(data.GetText("score.value"), Is.EqualTo("98,765"));
                Assert.That(data.GetText("score.accuracy"), Is.EqualTo("98.76%"));
                Assert.That(SkinResultsPageData.IsAllowedSource("score.accuracy.label"), Is.True);
                Assert.That(data.GetText("score.accuracy.label"), Is.EqualTo("ACCURACY"));
                Assert.That(data.GetText("score.max-combo"), Is.EqualTo("42"));
                Assert.That(SkinResultsPageData.IsAllowedSource("score.max-combo.label"), Is.True);
                Assert.That(data.GetText("score.max-combo.label"), Is.EqualTo("MAX COMBO"));
                Assert.That(data.GetText("score.label"), Is.EqualTo(ruleset.GetResultsScoreLabel(score)?.ToString() ?? string.Empty));
                Assert.That(data.GetText("hit.perfect"), Is.EqualTo(ruleset.GetDisplayCountForHitResult(score, HitResult.Perfect).ToString()));
                Assert.That(score.TotalScore, Is.EqualTo(12345));
                Assert.That(score.Statistics, Is.EquivalentTo(originalStatistics));
                Assert.That(score.ModsJson, Is.EqualTo(originalMods));
                Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)data.Values).Clear());
            });
            score.Statistics[HitResult.Perfect] = 7;
            Assert.That(data.GetText("hit.perfect"), Is.EqualTo(originalStatistics[HitResult.Perfect].ToString()));
        }

        [Test]
        public void TestInapplicableCountsAreUnavailableAndInvalidSourcesFail()
        {
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            SkinResultsPageData data = SkinResultsPageData.FromScore(score, 0);
            Assert.That(data.GetText("score.value"), Is.EqualTo("0"));
            Assert.That(data.GetText("hit.small_bonus"), Is.Empty);
            Assert.Throws<ArgumentException>(() => data.GetText("fake.score"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestDefaultRulesetClearOutcomeUsesItsRealPassedState(bool passed)
        {
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.Passed = passed;
            SkinResultsPageData data = SkinResultsPageData.FromScore(score, 0);
            Assert.That(data.GetBoolean("score.passed"), Is.EqualTo(passed));
            Assert.That(data.GetBoolean("score.cleared"), Is.EqualTo(passed));
        }

        [Test]
        public void TestBmsWithoutReliableStoredClearDoesNotBorrowPassed()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Mods = Array.Empty<Mod>();
            score.Passed = true;
            SkinResultsPageData data = SkinResultsPageData.FromScore(score, 0);
            Assert.That(data.GetBoolean("score.passed"), Is.True);
            Assert.That(data.GetBoolean("score.cleared"), Is.Null);
            Assert.That(data.GetText("score.cleared"), Is.Empty);
        }

        [Test]
        public void TestBmsGradeUsesMaximumExScoreAndStoredLampWinsOverPassed()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Mods = [];
            score.BeatmapInfo!.Difficulty.CircleSize = 14;
            score.Passed = true;
            score.Statistics.Clear();
            score.MaximumStatistics.Clear();
            score.Statistics[HitResult.Perfect] = 8;
            score.MaximumStatistics[HitResult.Perfect] = 9;
            score.Statistics[HitResult.ComboBreak] = 1;
            score.SetRulesetData(new BmsScoreInfoData { ClearLamp = BmsClearLamp.Failed, FinalGauge = 0.625 });
            var data = SkinResultsPageData.FromScore(score, 16, new GameplaySkinOptionChoice("blue", "Blue"));
            Assert.Multiple(() =>
            {
                Assert.That(data.Cleared, Is.False);
                Assert.That(data.GetText("score.grade"), Is.EqualTo("AAA"));
                Assert.That(data.GetText("score.clear-type"), Is.EqualTo("FAILED"));
                Assert.That(data.GetText("score.final-gauge"), Is.EqualTo("62.5%"));
                Assert.That(data.GetText("score.keys"), Is.EqualTo("14K"));
                Assert.That(data.GetText("skin.choice"), Is.EqualTo("blue"));
                Assert.That(data.GetText("skin.choice.label"), Is.EqualTo("Blue"));
                Assert.That(data.Judgements, Is.EquivalentTo(new[] { (HitResult.Perfect, 8) }));
            });
            score.MaximumStatistics.Clear();
            Assert.That(SkinResultsPageData.FromScore(score, 16).GetText("score.grade"), Is.Empty);
        }

        [TestCase(5, BmsGaugeType.Normal, false, "75%")]
        [TestCase(7, BmsGaugeType.Normal, false, "80%")]
        [TestCase(7, BmsGaugeType.AssistEasy, false, "60%")]
        [TestCase(14, BmsGaugeType.Hard, false, "0%")]
        [TestCase(9, BmsGaugeType.Normal, false, "")]
        [TestCase(7, BmsGaugeType.Hard, true, "")]
        public void TestOnlyUnambiguousStoredGaugeBordersAreExposed(int keys, BmsGaugeType gauge, bool shift, string expected)
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.BeatmapInfo!.Difficulty.CircleSize = keys;
            score.SetRulesetData(new BmsScoreInfoData
            {
                GaugeType = gauge,
                GaugeRulesFamily = BmsGaugeRulesFamily.Beatoraja,
                UsesGaugeAutoShift = shift,
                ClearLamp = BmsClearLamp.Failed,
                FinalGauge = 0,
            });
            Assert.That(SkinResultsPageData.FromScore(score, 0).GetText("score.gauge-threshold"), Is.EqualTo(expected));
        }

        [Test]
        public void TestManiaGradeDoesNotBorrowBmsDataOrCountComboBreaks()
        {
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.Rank = ScoreRank.X;
            score.Passed = true;
            var data = SkinResultsPageData.FromScore(score, 1000000);
            Assert.Multiple(() =>
            {
                Assert.That(data.GetText("score.grade"), Is.EqualTo("SS"));
                Assert.That(data.GetText("score.clear-type"), Is.EqualTo("CLEAR"));
                Assert.That(data.GetText("score.final-gauge"), Is.Empty);
                Assert.That(data.GetText("hit.combo_break"), Is.Empty);
                Assert.That(data.GetBoolean("score.has-health"), Is.False);
            });
        }

        [Test]
        public void TestTimelinePreservesOrderAndExtremaWithoutChangingTheReplay()
        {
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.HealthGraph = [new HealthValue(0, 1), new HealthValue(110, 0.8), new HealthValue(90, 0.5), new HealthValue(600, 0.9)];
            var late = SkinResultsPageData.FromScore(score, 0);
            Assert.That(late.Health.Select(h => h.Time), Is.EqualTo(new[] { 0, 110, 110, 600 }));
            Assert.That(late.Health.Select(h => h.Health), Is.EqualTo(new[] { 1, 0.8, 0.5, 0.9 }));
            Assert.That(score.HealthGraph[2].Time, Is.EqualTo(90));
            score.HealthGraph = Enumerable.Range(0, 4000).Select(i => new HealthValue(i, i == 1201 ? 0 : 1)).ToList();
            var full = SkinResultsPageData.FromScore(score, 0);
            Assert.That(full.Health.Count, Is.LessThanOrEqualTo(512));
            Assert.That(full.Health.Min(v => v.Health), Is.Zero);
            Assert.That(full.Health[0].Time, Is.Zero);
            Assert.That(full.Health[^1].Time, Is.EqualTo(3999));
            score.HealthGraph[131] = new HealthValue(double.NaN, 1);
            Assert.That(SkinResultsPageData.FromScore(score, 0).Health, Is.Empty);
        }

        [Test]
        public void TestMetadataIsBoundedByUnicodeCharactersAndRetainedWithoutScoreReferences()
        {
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.BeatmapInfo!.Metadata.Title = string.Concat(System.Linq.Enumerable.Repeat("🎹", 300));
            score.BeatmapInfo.Metadata.Artist = "Artist\nName";
            SkinResultsPageData data = SkinResultsPageData.FromScore(score, 1);
            Assert.That(data.GetText("beatmap.title"), Has.Length.EqualTo(256));
            Assert.That(data.GetText("beatmap.artist"), Is.EqualTo("ArtistName"));
            score.BeatmapInfo.Metadata.Title = "changed";
            Assert.That(data.GetText("beatmap.title"), Has.Length.EqualTo(256));
        }
    }
}
