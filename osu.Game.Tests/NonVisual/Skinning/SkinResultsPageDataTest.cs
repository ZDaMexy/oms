// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Rulesets.Bms.Mods;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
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

        [TestCase(3, "10", "Hyper 10", "Hyper", "10")]
        [TestCase(4, "12", "Another 12", "Another", "12")]
        [TestCase(3, "10", "Special 10", "Special 10", "")]
        [TestCase(3, "10.5", "Hyper 10.5", "Hyper 10.5", "")]
        [TestCase(2, "03", "Normal 03", "Normal 03", "")]
        [TestCase(5, "100", "Insane 100", "Insane 100", "")]
        [TestCase(null, "7", "7", "7", "")]
        public void TestLevelNeedsAnExactChartHeader(int? header, string playLevel, string version, string label, string digits)
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.BeatmapInfo!.DifficultyName = version;
            score.BeatmapInfo.Metadata.SetChartMetadata(new BmsChartMetadata { HeaderDifficulty = header, PlayLevel = playLevel });
            var data = SkinResultsPageData.FromScore(score, 0);
            Assert.That(data.GetText("beatmap.version"), Is.EqualTo(version));
            Assert.That(data.GetText("beatmap.difficulty"), Is.EqualTo(label));
            Assert.That(data.GetText("beatmap.level"), Is.EqualTo(digits));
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
                Assert.That(data.GetBoolean("score.double"), Is.True);
                Assert.That(data.GetText("skin.choice"), Is.EqualTo("blue"));
                Assert.That(data.GetText("skin.choice.label"), Is.EqualTo("Blue"));
                Assert.That(data.Judgements, Is.EquivalentTo(new[] { (HitResult.Perfect, 8) }));
            });
            score.MaximumStatistics.Clear();
            Assert.That(SkinResultsPageData.FromScore(score, 16).GetText("score.grade"), Is.Empty);
        }

        [Test]
        public void TestDeathMeasureFollowsTheJudgedNoteAcrossBarLines()
        {
            var ruleset = new BmsRuleset();
            const string chart = """
                                 #TITLE Boundaries
                                 #BPM 130
                                 #LNTYPE 1
                                 #00011:01
                                 #00202:0.5
                                 #00251:0100
                                 #00551:0001
                                 #00919:01
                                 """;
            var options = new BmsBeatmapDecoderOptions(BmsKeymode.Key7K);
            var beatmap = new BmsDecodedBeatmap(new BmsBeatmapDecoder().DecodeText(chart, "boundaries.bms", options));
            var converted = (BmsBeatmap)new BmsBeatmapConverter(beatmap, ruleset).Convert();
            var hold = converted.HitObjects.OfType<BmsHoldNote>().Single();
            var score = TestResources.CreateTestScoreInfo(ruleset.RulesetInfo);
            score.Mods = [];
            score.Passed = false;
            score.HitEvents.Clear();
            score.MaximumStatistics[HitResult.Perfect] = 4;
            score.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = BmsClearLamp.Failed, FinalGauge = 0 });

            check(converted.HitObjects.First(), "0");
            check(hold.Head!, "2");
            check(hold.Tail!, "5");
            check(converted.HitObjects.Last(), string.Empty);

            void check(HitObject note, string measure)
            {
                score.HitEvents.Add(new HitEvent(0, 1, HitResult.Miss, note, null, null));
                var data = SkinResultsPageData.FromScore(score, 0);
                Assert.That(data.GetText("score.dead-measure"), Is.EqualTo(measure));
                Assert.That(data.GetBoolean("score.has-dead-measure"), Is.EqualTo(measure.Length > 0));
            }
        }

        [Test]
        public void TestTimingAndFailPointRequireActualPlayerJudgements()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Mods = [];
            score.Passed = false;
            score.HitEvents.Clear();
            score.MaximumStatistics[HitResult.Perfect] = 32;
            score.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = BmsClearLamp.Failed, FinalGauge = 0 });
            var absent = SkinResultsPageData.FromScore(score, 0);
            Assert.That(absent.GetBoolean("score.has-timing"), Is.False);
            Assert.That(absent.GetText("score.fast"), Is.Empty);
            Assert.That(absent.TimingFraction("score.slow"), Is.Zero);
            Assert.That(absent.TimingFraction("score.fast", 0.5), Is.Zero);
            Assert.That(absent.GetBoolean("score.has-death"), Is.False);
            foreach ((double offset, HitResult result) in new[] { (-4d, HitResult.Perfect), (0, HitResult.Perfect), (-6, HitResult.Great), (15, HitResult.Great), (45, HitResult.Miss) })
                score.HitEvents.Add(new HitEvent(offset, 1, result, new HitObject(), null, null));
            var data = SkinResultsPageData.FromScore(score, 6);
            Assert.Multiple(() =>
            {
                Assert.That(data.GetText("score.fast"), Is.EqualTo("2"));
                Assert.That(data.GetText("score.slow"), Is.EqualTo("1"));
                Assert.That(data.TimingFraction("score.fast"), Is.EqualTo(2f / 3));
                Assert.That(data.TimingFraction("score.slow"), Is.EqualTo(1f / 3));
                Assert.That(data.TimingFraction("score.fast", 0.5), Is.EqualTo(2f / 16));
                Assert.That(data.TimingFraction("score.slow", 0.5), Is.EqualTo(1f / 16));
                Assert.That(data.TimingFraction("score.fast", 0.05), Is.EqualTo(1));
                Assert.That(data.GetText("score.notes"), Is.EqualTo("32"));
                Assert.That(data.GetBoolean("score.has-death"), Is.True);
                Assert.That(data.GetText("score.dead-note"), Is.EqualTo("5"));
                Assert.That(data.GetBoolean("score.has-dead-measure"), Is.False);
                Assert.That(data.GetText("score.dead-measure"), Is.Empty);
                Assert.That(data.GetText("score.miss-count"), Is.Empty);
            });
            score.Passed = true;
            Assert.That(SkinResultsPageData.FromScore(score, 6).GetBoolean("score.has-death"), Is.False,
                "A completed failed lamp is not an early death.");
            score.MaximumStatistics.Clear();
            Assert.That(SkinResultsPageData.FromScore(score, 6).TimingFraction("score.fast", 0.5), Is.EqualTo(2f / 3));
        }

        [Test]
        public void TestAutoScratchIsIndependentOfTheAssistEasyGaugeAndMissCount()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Passed = true;
            score.Statistics.Clear();
            score.Statistics[HitResult.Meh] = 1;
            score.Statistics[HitResult.Miss] = 1;
            score.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = BmsClearLamp.AssistEasyClear, FinalGauge = 1 });
            score.Mods = [new BmsModGaugeAssistEasy()];
            var assisted = SkinResultsPageData.FromScore(score, 0);
            score.Mods = [new BmsModGaugeAssistEasy(), new BmsModAutoScratch()];
            var automatic = SkinResultsPageData.FromScore(score, 0);
            Assert.That(assisted.GetBoolean("score.auto-scratch"), Is.False);
            Assert.That(automatic.GetBoolean("score.auto-scratch"), Is.True);
            Assert.That(assisted.GetText("score.miss-count"), Is.EqualTo("2"));
            Assert.That(automatic.GetText("score.miss-count"), Is.EqualTo("2"));
        }

        [TestCase(BmsClearLamp.NormalClear, "NORMAL CLEAR")]
        [TestCase(BmsClearLamp.AssistEasyClear, "ASSIST EASY CLEAR")]
        public void TestGoodKeepsTheCurrentComboAnimationWithoutUpgradingTheLamp(BmsClearLamp lamp, string display)
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Passed = true;
            score.Mods = lamp == BmsClearLamp.AssistEasyClear ? [new BmsModGaugeAssistEasy()] : [];
            score.Statistics.Clear();
            score.MaximumStatistics.Clear();
            score.MaximumStatistics[HitResult.Perfect] = score.MaxCombo = 488;
            score.Statistics[HitResult.Perfect] = 362;
            score.Statistics[HitResult.Great] = 119;
            score.Statistics[HitResult.Good] = 7;
            score.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = lamp, FinalGauge = 1 });

            var data = SkinResultsPageData.FromScore(score, 843, previousBest: score.DeepClone());
            Assert.Multiple(() =>
            {
                Assert.That(data.GetBoolean("score.full-combo"), Is.True);
                Assert.That(data.GetText("score.miss-count"), Is.EqualTo("0"));
                Assert.That(data.GetText("score.clear-type"), Is.EqualTo(display));
                Assert.That(data.GetText("best.clear-type"), Is.EqualTo(display));
                Assert.That(data.GetBoolean("best.improved-lamp"), Is.False);
                Assert.That(score.GetRulesetData<BmsScoreInfoData>()!.ClearLamp, Is.EqualTo(lamp));
            });

            void incomplete(Action<ScoreInfo> change)
            {
                var other = score.DeepClone();
                change(other);
                Assert.That(SkinResultsPageData.FromScore(other, 843).GetBoolean("score.full-combo"), Is.False);
            }

            incomplete(s => s.Passed = false);
            incomplete(s => s.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = BmsClearLamp.Failed, FinalGauge = 0 }));
            incomplete(s => s.MaximumStatistics.Clear());
            incomplete(s => s.MaxCombo--);
            incomplete(s => s.Statistics[HitResult.Good]--);
            incomplete(s => s.Statistics[HitResult.Ok] = 1);
            incomplete(s => s.Statistics[HitResult.ComboBreak] = 1);
            incomplete(s => s.Mods = [new BmsModAutoScratch()]);
        }

        [Test]
        public void TestEmptyPoorAddsToMissCountWithoutBreakingAnotherNote()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Passed = true;
            score.Statistics.Clear();
            score.MaximumStatistics.Clear();
            score.MaximumStatistics[HitResult.Perfect] = 435;
            score.Statistics[HitResult.Perfect] = 114;
            score.Statistics[HitResult.Great] = 137;
            score.Statistics[HitResult.Good] = 168;
            score.Statistics[HitResult.Meh] = 11;
            score.Statistics[HitResult.Miss] = 5;
            score.Statistics[HitResult.Ok] = 2;
            score.TotalScore = score.TotalScoreWithoutMods = 365;
            score.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = BmsClearLamp.NormalClear, FinalGauge = 1 });
            var data = SkinResultsPageData.FromScore(score, score.TotalScore);
            Assert.Multiple(() =>
            {
                Assert.That(data.GetText("score.notes"), Is.EqualTo("435"));
                Assert.That(data.GetText("score.value"), Is.EqualTo("365"));
                Assert.That(data.GetText("score.grade"), Is.EqualTo("D"));
                Assert.That(data.GetText("score.poor"), Is.EqualTo("7"));
                Assert.That(data.GetText("score.miss-count"), Is.EqualTo("18"));
                Assert.That(data.GetText("score.combo-break-notes"), Is.EqualTo("16"));
            });
        }

        [Test]
        public void TestComboBreakingNotesAndInterruptedCombosAreIndependent()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Passed = true;
            score.Statistics.Clear();
            score.SetRulesetData(new BmsScoreInfoData { Version = 7, ClearLamp = BmsClearLamp.Failed, FinalGauge = 0.02 });
            Assert.That(SkinResultsPageData.FromScore(score, 0).GetText("score.combo-break-notes"), Is.Empty);
            score.Statistics[HitResult.Miss] = 435;
            var missed = SkinResultsPageData.FromScore(score, 0);
            Assert.Multiple(() =>
            {
                Assert.That(missed.GetText("score.combo-break-notes"), Is.EqualTo("435"));
                Assert.That(missed.GetText("hit.combo_break"), Is.EqualTo("0"));
                Assert.That(missed.GetText("score.miss-count"), Is.EqualTo("435"));
            });

            score.Passed = false;
            score.Statistics[HitResult.Miss] = 61;
            score.Statistics[HitResult.Meh] = 35;
            score.Statistics[HitResult.Ok] = 110;
            score.Statistics[HitResult.ComboBreak] = 3;
            var interrupted = SkinResultsPageData.FromScore(score, 0);
            Assert.Multiple(() =>
            {
                Assert.That(interrupted.GetText("score.poor"), Is.EqualTo("171"));
                Assert.That(interrupted.GetText("score.combo-break-notes"), Is.EqualTo("96"));
                Assert.That(interrupted.GetText("hit.combo_break"), Is.EqualTo("3"));
                Assert.That(interrupted.GetText("score.miss-count"), Is.Empty);
                Assert.That(missed.GetText("score.combo-break-notes"), Is.EqualTo("435"));
            });
        }

        [TestCase(5, "5", false)]
        [TestCase(7, "4", true)]
        public void TestBestIsASeparateSnapshotWithItsOwnPoorCompatibility(int version, string misses, bool hasBreaks)
        {
            var ruleset = new BmsRuleset().RulesetInfo;
            var best = TestResources.CreateTestScoreInfo(ruleset);
            best.Mods = [];
            best.Passed = true;
            best.TotalScore = 208;
            best.Statistics.Clear();
            best.Statistics[HitResult.Meh] = 1;
            best.Statistics[HitResult.Miss] = 2;
            best.Statistics[HitResult.Ok] = 1;
            best.Statistics[HitResult.ComboBreak] = 2;
            best.SetRulesetData(new BmsScoreInfoData { Version = version, ClearLamp = BmsClearLamp.NormalClear, FinalGauge = 1 });
            var score = best.DeepClone();
            score.SetRulesetData(new BmsScoreInfoData { Version = version, ClearLamp = BmsClearLamp.Perfect, FinalGauge = 1 });
            score.TotalScore = 224;
            var data = SkinResultsPageData.FromScore(score, 224, previousBest: best);
            Assert.Multiple(() =>
            {
                Assert.That(data.GetText("best.value"), Is.EqualTo("208"));
                Assert.That(data.GetText("best.clear-type"), Is.EqualTo("NORMAL CLEAR"));
                Assert.That(data.GetText("best.miss-count"), Is.EqualTo(misses));
                Assert.That(data.GetBoolean("best.improved"), Is.True);
                Assert.That(data.GetBoolean("score.full-combo"), Is.True);
                Assert.That(data.GetBoolean("score.has-combo-break"), Is.EqualTo(hasBreaks));
                Assert.That(data.GetText("score.combo-break-notes"), Is.EqualTo(hasBreaks ? "3" : ""));
            });
            best.TotalScore = 224;
            Assert.That(data.GetText("best.value"), Is.EqualTo("208"));
            Assert.That(SkinResultsPageData.FromScore(score, 224, previousBest: best).GetBoolean("best.improved"), Is.False);
            Assert.That(SkinResultsPageData.FromScore(score, 224).GetText("best.value"), Is.Empty);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestRecordRowsRetainIndependentBestsAndOnlyMarkStrictImprovements(bool reverse)
        {
            var ruleset = new BmsRuleset();

            ScoreInfo play(int perfect, int misses, BmsClearLamp lamp)
            {
                var score = TestResources.CreateTestScoreInfo(ruleset.RulesetInfo);
                score.Mods = [];
                score.Passed = true;
                score.MaximumStatistics.Clear();
                score.MaximumStatistics[HitResult.Perfect] = 100;
                score.Statistics.Clear();
                score.Statistics[HitResult.Perfect] = perfect;
                score.Statistics[HitResult.Good] = 100 - perfect - misses;
                score.Statistics[HitResult.Miss] = misses;
                score.TotalScore = perfect * 2;
                score.SetRulesetData(new BmsScoreInfoData { ClearLamp = lamp, FinalGauge = 1 });
                return score;
            }

            ScoreInfo high = play(86, 8, BmsClearLamp.NormalClear);
            ScoreInfo lamp = play(79, 4, BmsClearLamp.HardClear);
            ScoreInfo misses = play(76, 1, BmsClearLamp.EasyClear);
            ScoreInfo[] candidates = [high, lamp, misses];
            var previous = SkinResultsPageData.SelectRecords(reverse ? candidates.Reverse() : candidates, ruleset);
            SkinResultsPageData compare(ScoreInfo score)
                => SkinResultsPageData.FromScore(score, score.TotalScore, null, false, previous.Best, null, default, previous.Records);

            var tie = compare(play(86, 1, BmsClearLamp.HardClear));
            var morePoints = compare(play(87, 3, BmsClearLamp.NormalClear));
            var fewerMisses = compare(play(70, 0, BmsClearLamp.FullCombo));
            var grade = compare(play(90, 6, BmsClearLamp.NormalClear));
            var first = SkinResultsPageData.FromScore(high, high.TotalScore);
            Assert.Multiple(() =>
            {
                Assert.That(previous.Best, Is.SameAs(high));
                Assert.That(tie.GetText("best.value"), Is.EqualTo("172"));
                Assert.That(tie.GetText("best.grade"), Is.EqualTo("AA"));
                Assert.That(tie.GetText("best.clear-type"), Is.EqualTo("HARD CLEAR"));
                Assert.That(tie.GetText("best.miss-count"), Is.EqualTo("1"));
                foreach (string name in new[] { "best.improved", "best.improved-grade", "best.improved-lamp", "best.improved-miss-count" })
                {
                    Assert.That(tie.GetBoolean(name), Is.False, name);
                    Assert.That(first.GetBoolean(name), Is.False, name);
                }
                Assert.That(morePoints.GetBoolean("best.improved"), Is.True);
                Assert.That(morePoints.GetBoolean("best.improved-grade"), Is.False);
                Assert.That(morePoints.GetBoolean("best.improved-lamp"), Is.False);
                Assert.That(morePoints.GetBoolean("best.improved-miss-count"), Is.False);
                Assert.That(fewerMisses.GetBoolean("best.improved"), Is.False);
                Assert.That(fewerMisses.GetBoolean("best.improved-lamp"), Is.True);
                Assert.That(fewerMisses.GetBoolean("best.improved-miss-count"), Is.True);
                Assert.That(grade.GetBoolean("best.improved-grade"), Is.True);
            });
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
                Assert.That(data.GetText("score.combo-break-notes"), Is.Empty);
                Assert.That(data.GetBoolean("score.has-health"), Is.False);
            });
        }

        [TestCase("aaa", "185", "-35", "-", "35")]
        [TestCase("aa", "162", "-12", "-", "12")]
        [TestCase("a", "139", "+11", "+", "11")]
        [TestCase("next-midpoint", "150", "0", "+", "0")]
        [TestCase("next", "151", "-1", "-", "1")]
        [TestCase("next-increment", "140", "+10", "+", "10")]
        [TestCase("personal-best", "139", "+11", "+", "11")]
        [TestCase("floor-percent", "166", "-16", "-", "16")]
        [TestCase("percentage", "", "-7.88%", "", "")]
        [TestCase("maximum", "208", "-58", "-", "58")]
        public void TestTargetsUseTheSelectedPolicyAndMatchTheScoreBeforeThisPlay(string policy, string total, string difference, string sign, string distance)
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Mods = [];
            score.MaximumStatistics.Clear();
            score.MaximumStatistics[HitResult.Perfect] = 104;
            score.TotalScore = 150;
            var best = score.DeepClone();
            best.TotalScore = 139;
            var data = SkinResultsPageData.FromScore(score, 150, null, false, best, null, new SkinResultsTarget(policy, null, 80));
            Assert.Multiple(() =>
            {
                Assert.That(data.GetBoolean("target.enabled"), Is.True);
                Assert.That(data.GetBoolean("target.available"), Is.True);
                Assert.That(data.GetText("target.kind"), Is.EqualTo(policy));
                Assert.That(data.GetText("target.value"), Is.EqualTo(total));
                Assert.That(data.GetText("target.difference"), Is.EqualTo(difference));
                Assert.That(data.GetText("target.sign"), Is.EqualTo(sign));
                Assert.That(data.GetText("target.distance"), Is.EqualTo(distance));
                Assert.That(data.GetText("target.percent"), Is.EqualTo(policy is "percentage" or "floor-percent" ? "80%" : ""));
                Assert.That(data.GetText("best.value"), Is.EqualTo("139"));
            });
        }

        [Test]
        public void TestAbsentBestDoesNotCreateARecordAndSubTargetIsOnlyUsedWhenNecessary()
        {
            var score = TestResources.CreateTestScoreInfo(new BmsRuleset().RulesetInfo);
            score.Mods = [];
            score.MaximumStatistics.Clear();
            score.MaximumStatistics[HitResult.Perfect] = 112;

            SkinResultsPageData data(string? policy, string? fallback = null)
                => SkinResultsPageData.FromScore(score, 192, null, false, null, null, new SkinResultsTarget(policy, fallback, null));

            Assert.Multiple(() =>
            {
                Assert.That(data(null).GetBoolean("target.enabled"), Is.False);
                Assert.That(data(null).GetText("target.sign"), Is.Empty);
                Assert.That(data(null).GetText("target.distance"), Is.Empty);
                Assert.That(data("next").GetText("target.kind"), Is.EqualTo("unavailable"));
                Assert.That(data("next").GetBoolean("target.available"), Is.False);
                Assert.That(data("next").GetText("target.sign"), Is.Empty);
                Assert.That(data("next").GetText("target.distance"), Is.Empty);
                Assert.That(data("next", "maximum").GetText("target.difference"), Is.EqualTo("-32"));
                Assert.That(data("personal-best", "aaa").GetText("target.difference"), Is.EqualTo("-8"));
                Assert.That(data("aaa", "maximum").GetText("target.difference"), Is.EqualTo("-8"));
                Assert.That(data("next-midpoint").GetText("target.value"), Is.EqualTo("150"));
                Assert.That(data("next-increment").GetBoolean("best.exists"), Is.False);
            });
        }

        [Test]
        public void TestManiaMaximumIncludesTheModMultiplierAndCannotBeUsedAsAnExScore()
        {
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.Mods = [new osu.Game.Rulesets.Mania.Mods.ManiaModNoFail()];
            score.TotalScoreVersion = osu.Game.Scoring.Legacy.LegacyScoreEncoder.LATEST_VERSION;
            score.MaximumStatistics.Clear();
            score.MaximumStatistics[HitResult.Perfect] = 96;
            var data = SkinResultsPageData.FromScore(score, 480000, null, true, null, null, new SkinResultsTarget("aaa", "maximum", null));
            Assert.That(data.GetText("target.kind"), Is.EqualTo("maximum"));
            Assert.That(data.GetText("target.value"), Is.EqualTo("500000"));
            Assert.That(data.GetText("target.difference"), Is.EqualTo("-20000"));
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
