// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Beatmaps;
using osu.Game.Scoring;
using osuTK;

namespace osu.Game.Screens.RankingV2.Extended
{
    public partial class MoreStatisticsView : CompositeDrawable
    {
        // The editor may preview a saved score from a different chart without changing the current selection.
        internal static WorkingBeatmap GetWorkingBeatmap(IScoreInfo score, WorkingBeatmap current, BeatmapManager beatmaps)
            => score.Beatmap is BeatmapInfo chart && chart.ID != current.BeatmapInfo.ID
                ? beatmaps.GetWorkingBeatmap(chart)
                : current;

        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            InternalChild = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(5),
                Padding = new MarginPadding
                {
                    Horizontal = 30,
                    Vertical = 20,
                },
                Children =
                [
                    new BeatmapInfoPanel(),
                    new PlayerInfoPanel(),
                    new ScoreInfoPanel(),
                ],
            };
        }
    }
}
