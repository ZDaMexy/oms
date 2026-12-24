// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Argon;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneArgonScoreStatisticsGrid : OsuTestScene
    {
        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        [Cached(typeof(IBindable<PerformanceBreakdown?>))]
        private readonly Bindable<PerformanceBreakdown?> breakdown = new Bindable<PerformanceBreakdown?>();

        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        private ArgonScoreStatisticsGrid grid = null!;
        private SkinnableTestScene.OutlineBox? outline;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("set score", () => setScore(new ManiaRuleset().RulesetInfo));

            AddStep("create component", () => Child = new Container
            {
                AutoSizeAxes = Axes.Both,
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Children =
                [
                    grid = new ArgonScoreStatisticsGrid(),
                    outline = new SkinnableTestScene.OutlineBox(),
                ],
            });
        }

        [Test]
        public void TestAppearance()
        {
            AddToggleStep("toggle outline", t => outline?.Alpha = t ? 1 : 0);
            AddStep("begin animation", () => grid.StartAnimating(Time.Current));
            AddStep("cancel animation", () => grid.FinishAnimating());

            AddStep("perfect accuracy", () => setScore(new ManiaRuleset().RulesetInfo, s => s.Accuracy = 1));
            AddStep("perfect combo", () => setScore(new ManiaRuleset().RulesetInfo, s => s.MaxCombo = s.GetMaximumAchievableCombo()));
            AddStep("perfect accuracy & combo", () => setScore(new ManiaRuleset().RulesetInfo, s =>
            {
                s.Accuracy = 1;
                s.MaxCombo = s.GetMaximumAchievableCombo();
            }));

            AddStep("no pp", () => setScore(new ManiaRuleset().RulesetInfo, s => s.PP = null));
            AddStep("pp on unranked beatmap", () => setScore(new ManiaRuleset().RulesetInfo, s => s.BeatmapInfo!.Status = BeatmapOnlineStatus.Pending));
            AddStep("pp with unranked mod", () => setScore(new ManiaRuleset().RulesetInfo, s => s.Mods = [new ManiaModAutoplay()]));
            AddStep("pp with failed score", () => setScore(new ManiaRuleset().RulesetInfo, s => s.Rank = ScoreRank.F));

            AddStep("almost perfect pp", () =>
            {
                setScore(new ManiaRuleset().RulesetInfo);
                breakdown.Value = new PerformanceBreakdown(
                    new PerformanceAttributes { Total = 998.99999 },
                    new PerformanceAttributes { Total = 999 }
                );
            });
            AddStep("perfect pp", () =>
            {
                setScore(new ManiaRuleset().RulesetInfo);
                breakdown.Value = new PerformanceBreakdown(
                    new PerformanceAttributes { Total = 999 },
                    new PerformanceAttributes { Total = 999 }
                );
            });
            AddStep("perfect pp on unranked beatmap", () =>
            {
                setScore(new ManiaRuleset().RulesetInfo, s => s.BeatmapInfo!.Status = BeatmapOnlineStatus.Pending);
                breakdown.Value = new PerformanceBreakdown(
                    new PerformanceAttributes { Total = 999 },
                    new PerformanceAttributes { Total = 999 }
                );
            });

            AddStep("BMS ruleset", () => setScore(new BmsRuleset().RulesetInfo));
            AddStep("mania ruleset", () => setScore(new ManiaRuleset().RulesetInfo, s =>
            {
                s.Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Perfect] = 500,
                    [HitResult.Great] = 1000,
                    [HitResult.Good] = 200,
                    [HitResult.Ok] = 100,
                    [HitResult.Meh] = 50,
                    [HitResult.Miss] = 25
                };
                s.MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1875,
                };
            }));

            AddStep("no mods", () => setScore(new ManiaRuleset().RulesetInfo, s => s.Mods = []));
            AddStep("mods with settings", () => setScore(new ManiaRuleset().RulesetInfo, s => s.Mods = new Mod[]
            {
                new ManiaModDifficultyAdjust { OverallDifficulty = { Value = 3 } },
                new ManiaModDoubleTime { SpeedChange = { Value = 1.3 } },
            }));
            AddStep("many mods", () => setScore(new ManiaRuleset().RulesetInfo, s => s.Mods = new Mod[]
            {
                new ManiaModNoFail(),
                new ManiaModHardRock(),
                new ManiaModHidden(),
                new ManiaModFlashlight(),
                new ManiaModFadeIn(),
                new ManiaModConstantSpeed(),
                new ManiaModRandom(),
                new ManiaModKey7(),
                new ManiaModCover(),
                new ManiaModHoldOff(),
                new ModWindUp(),
                new ManiaModMuted(),
                new ManiaModNoRelease(),
                new ManiaModInvert(),
                new ManiaModDualStages(),
            }));
        }

        private void setScore(RulesetInfo ruleset, Action<ScoreInfo>? setUp = null)
        {
            var newScore = new ScoreInfo
            {
                BeatmapInfo = CreateBeatmap(ruleset).BeatmapInfo,
                Ruleset = ruleset,
                Accuracy = 0.8475,
                MaxCombo = 727,
                PP = 1003.234,
                Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1343,
                    [HitResult.Ok] = 443,
                    [HitResult.Meh] = 12,
                    [HitResult.Miss] = 3,
                    [HitResult.LargeTickHit] = 78,
                    [HitResult.LargeTickMiss] = 3,
                    [HitResult.SmallTickHit] = 44,
                    [HitResult.SmallTickMiss] = 10,
                    [HitResult.LargeBonus] = 10,
                    [HitResult.IgnoreMiss] = 3,
                },
                MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1801,
                    [HitResult.LargeTickHit] = 81,
                    [HitResult.SmallTickHit] = 54,
                    [HitResult.LargeBonus] = 13,
                },
                Mods = [new ManiaModHidden(), new ManiaModDoubleTime()]
            };

            setUp?.Invoke(newScore);

            score.Value = newScore;

            if (score.Value.PP != null)
            {
                breakdown.Value = new PerformanceBreakdown(
                    new PerformanceAttributes { Total = score.Value.PP.Value },
                    new PerformanceAttributes { Total = 2 * score.Value.PP.Value }
                );
            }
            else
                breakdown.Value = null;
        }
    }
}
