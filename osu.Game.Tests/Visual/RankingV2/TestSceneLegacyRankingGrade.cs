// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Testing;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mania;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Legacy;
using osuTK;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneLegacyRankingGrade : SkinnableTestScene
    {
        protected override Ruleset CreateRulesetForSkinProvider() => new ManiaRuleset();

        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        [TearDownSteps]
        public void ReleaseGrades()
        {
            // The grid owns the applause channels. Dispose its cells while their update scheduler still runs.
            AddStep("remove grade previews", () =>
            {
                for (int i = 0; i < Rows * Cols; i++)
                {
                    var cell = Cell(i);
                    var preview = cell.Children.SingleOrDefault();
                    cell.Clear(false);
                    preview?.Dispose();
                }
            });
        }

        [Test]
        public void TestAppearance()
        {
            AddStep("set score", () => score.Value = createScore(ScoreRank.A));
            AddStep("create content", () => SetContents(_ => new LegacyRankingGrade
            {
                Scale = new Vector2(0.8f),
            }));

            AddToggleStep("toggle outline", t =>
            {
                foreach (var outline in this.ChildrenOfType<OutlineBox>())
                    outline.Alpha = t ? 1 : 0;
            });
            AddStep("begin animation", () =>
            {
                foreach (var indicator in this.ChildrenOfType<LegacyRankingGrade>())
                    indicator.StartAnimating(Time.Current);
            });
            AddStep("cancel animation", () =>
            {
                foreach (var indicator in this.ChildrenOfType<LegacyRankingGrade>())
                    indicator.FinishAnimating();
            });

            foreach (var scoreRank in Enum.GetValues<ScoreRank>())
                AddStep($"rank {scoreRank}", () => score.Value = createScore(scoreRank));
        }

        private static ScoreInfo createScore(ScoreRank rank)
        {
            var score = new ScoreInfo
            {
                Rank = rank,
            };
            return score;
        }
    }
}
