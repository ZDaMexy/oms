// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osuTK;

namespace osu.Game.Screens.RankingV2.Extended
{
    public partial class BeatmapInfoPanel : CompositeDrawable
    {
        private UpdateableBeatmapBackgroundSprite beatmapCover = null!;
        private BeatmapSetOnlineStatusPill statusPill = null!;
        private TruncatingSpriteText titleText = null!;
        private TruncatingSpriteText authorText = null!;
        private StarRatingDisplay starRatingDisplay = null!;
        private OsuTextFlowContainer difficultyNameFlow = null!;
        private FillFlowContainer<BeatmapTitleWedge.StatisticDifficulty> statisticsFlow = null!;

        [Resolved]
        private IBindable<WorkingBeatmap> beatmap { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private IBindable<StarDifficulty> starDifficulty { get; set; } = null!;

        private IBindable<LocalisationParameters>? localisationParameters;

        private CancellationTokenSource? cancellationTokenSource;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider, LocalisationManager? localisations)
        {
            RelativeSizeAxes = Axes.X;
            Height = 85;
            Masking = true;
            CornerRadius = 20;

            InternalChildren =
            [
                beatmapCover = new UpdateableBeatmapBackgroundSprite
                {
                    RelativeSizeAxes = Axes.Both,
                },
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = ColourInfo.GradientHorizontal(Colour4.Black.Opacity(0.5f), Colour4.Black.Opacity(0.2f))
                },
                new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding(5),
                    ColumnDimensions =
                    [
                        new Dimension(),
                        new Dimension(GridSizeMode.AutoSize),
                    ],
                    RowDimensions = [new Dimension()],
                    Content = new[]
                    {
                        new Drawable[]
                        {
                            new FillFlowContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Vertical,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Padding = new MarginPadding
                                {
                                    Left = 15,
                                    Vertical = 5,
                                },
                                Children =
                                [
                                    statusPill = new BeatmapSetOnlineStatusPill
                                    {
                                        Animated = false,
                                    },
                                    titleText = new TruncatingSpriteText
                                    {
                                        RelativeSizeAxes = Axes.X,
                                        Font = OsuFont.Style.Title,
                                    },
                                    authorText = new TruncatingSpriteText
                                    {
                                        RelativeSizeAxes = Axes.X,
                                        Font = OsuFont.Style.Heading2,
                                    },
                                ],
                            },
                            new Container
                            {
                                AutoSizeAxes = Axes.X,
                                RelativeSizeAxes = Axes.Y,
                                Masking = true,
                                AlwaysPresent = true,
                                CornerRadius = 15,
                                Children =
                                [
                                    new Box
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Colour = colourProvider.Background6,
                                        Alpha = 0.8f,
                                    },
                                    new FillFlowContainer
                                    {
                                        AutoSizeAxes = Axes.Both,
                                        Anchor = Anchor.TopLeft,
                                        Origin = Anchor.TopLeft,
                                        Padding = new MarginPadding
                                        {
                                            Horizontal = 15,
                                            Vertical = 5,
                                        },
                                        Spacing = new Vector2(5),
                                        Children =
                                        [
                                            starRatingDisplay = new StarRatingDisplay(new StarDifficulty())
                                            {
                                                Anchor = Anchor.CentreLeft,
                                                Origin = Anchor.CentreLeft,
                                                Current = { BindTarget = starDifficulty },
                                            },
                                            difficultyNameFlow = new OsuTextFlowContainer
                                            {
                                                AutoSizeAxes = Axes.Both,
                                                Anchor = Anchor.CentreLeft,
                                                Origin = Anchor.CentreLeft,
                                            }
                                        ],
                                    },
                                    statisticsFlow = new FillFlowContainer<BeatmapTitleWedge.StatisticDifficulty>
                                    {
                                        AutoSizeAxes = Axes.Both,
                                        AlwaysPresent = true,
                                        Anchor = Anchor.BottomLeft,
                                        Origin = Anchor.BottomLeft,
                                        Padding = new MarginPadding
                                        {
                                            Horizontal = 15,
                                            Vertical = 5,
                                        },
                                        Spacing = new Vector2(5),
                                    }
                                ],
                            },
                        },
                    },
                },
            ];

            localisationParameters = localisations?.CurrentParameters.GetBoundCopy();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => updateState(), true);
            localisationParameters?.BindValueChanged(_ => SchedulerAfterChildren.AddOnce(updateStatisticsSizing));
        }

        private void updateState()
        {
            Debug.Assert(score.Value.Beatmap != null);

            beatmapCover.Beatmap.Value = score.Value.Beatmap;
            statusPill.Status = score.Value.Beatmap.Status;

            titleText.Text = new RomanisableString(score.Value.Beatmap.Metadata.TitleUnicode, score.Value.Beatmap.Metadata.Title);
            authorText.Text = new RomanisableString(score.Value.Beatmap.Metadata.ArtistUnicode, score.Value.Beatmap.Metadata.Artist);

            cancellationTokenSource?.Cancel();
            cancellationTokenSource = new CancellationTokenSource();

            var token = cancellationTokenSource.Token;
            var currentScore = score.Value;
            var info = currentScore.Beatmap!;
            var rulesetInstance = currentScore.Ruleset.CreateInstance();
            var mods = currentScore.Mods.Select(m => m.ToMod(rulesetInstance)).ToArray();
            var workingBeatmap = MoreStatisticsView.GetWorkingBeatmap(currentScore, beatmap.Value, beatmaps);

            // File availability affects object counts, not the stored attribution and difficulty name.
            difficultyNameFlow.Clear();
            difficultyNameFlow.AddText(info.DifficultyName, t => t.Font = OsuFont.Style.Heading2);
            difficultyNameFlow.AddText(" mapped by ");
            difficultyNameFlow.AddText(info.Metadata.Author.Username, t => t.Font = OsuFont.Default.With(weight: FontWeight.SemiBold));
            statisticsFlow.Clear();

            Task.Run(() =>
            {
                var playableBeatmap = workingBeatmap.GetPlayableBeatmap(currentScore.Ruleset, mods, token);
                return playableBeatmap.GetStatistics().Select(s =>
                    new BeatmapTitleWedge.StatisticDifficulty.Data(s.Name, s.BarDisplayLength ?? 0, s.BarDisplayLength ?? 0, 1, s.Content)).ToArray();
            }, token).ContinueWith(task => Schedule(() =>
            {
                if (token.IsCancellationRequested || IsDisposed)
                    return;

                try
                {
                    foreach (var count in task.GetAwaiter().GetResult())
                        statisticsFlow.Add(new BeatmapTitleWedge.StatisticDifficulty { Value = count });
                }
                catch (Exception ex) when (WorkingBeatmap.IsFileReadFailure(ex) || ex is OperationCanceledException)
                {
                    // The adjacent score panel reports the missing local chart.
                }

                float leftMargin = statisticsFlow.Count == 0 ? 0 : 30;
                foreach (var attribute in rulesetInstance.GetBeatmapAttributesForDisplay(info, mods))
                {
                    statisticsFlow.Add(new BeatmapTitleWedge.StatisticDifficulty
                    {
                        Value = new BeatmapTitleWedge.StatisticDifficulty.Data(attribute),
                        Margin = new MarginPadding { Left = leftMargin },
                    });
                    leftMargin = 0;
                }

                SchedulerAfterChildren.AddOnce(updateStatisticsSizing);
            }));
        }

        protected override void Dispose(bool isDisposing)
        {
            cancellationTokenSource?.Cancel();
            base.Dispose(isDisposing);
        }

        private void updateStatisticsSizing()
        {
            if (statisticsFlow.Count == 0)
                return;

            float maxLabelWidth = statisticsFlow.Max(s => s.LabelWidth);

            // if the labels do not look to have calculated their widths properly yet,
            // try again next frame.
            if (Precision.AlmostEquals(maxLabelWidth, 0))
            {
                SchedulerAfterChildren.AddOnce(updateStatisticsSizing);
                return;
            }

            float statisticWidth = Math.Max(65, maxLabelWidth);

            foreach (var statistic in statisticsFlow)
                statistic.Width = statisticWidth;
        }

        protected override void Update()
        {
            base.Update();

            var col = starRatingDisplay.ForegroundTextColour;
            difficultyNameFlow.Colour = col;
            foreach (var statistic in statisticsFlow.OfType<BeatmapTitleWedge.StatisticDifficulty>())
                statistic.AccentColour = col;
        }
    }
}
