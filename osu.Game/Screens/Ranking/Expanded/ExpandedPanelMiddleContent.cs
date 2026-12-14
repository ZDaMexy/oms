// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Play.HUD;
using osu.Game.Screens.Ranking.Expanded.Accuracy;
using osu.Game.Screens.Ranking.Expanded.Statistics;
using osuTK;

namespace osu.Game.Screens.Ranking.Expanded
{
    /// <summary>
    /// The content that appears in the middle section of the <see cref="ScorePanel"/>.
    /// </summary>
    public partial class ExpandedPanelMiddleContent : CompositeDrawable
    {
        private const float padding = 10;

        private readonly ScoreInfo score;
        private readonly bool withFlair;

        private readonly List<StatisticDisplay> statisticDisplays = new List<StatisticDisplay>();

        private RollingCounter<long> scoreCounter = null!;
        private OsuSpriteText? scoreLabelText;

        [Resolved]
        private ScoreManager scoreManager { get; set; } = null!;

        /// <summary>
        /// Creates a new <see cref="ExpandedPanelMiddleContent"/>.
        /// </summary>
        /// <param name="score">The score to display.</param>
        /// <param name="withFlair">Whether to add flair for a new score being set.</param>
        public ExpandedPanelMiddleContent(ScoreInfo score, bool withFlair = false)
        {
            this.score = score;
            this.withFlair = withFlair;

            RelativeSizeAxes = Axes.Both;
            Masking = true;

            Padding = new MarginPadding(padding);
        }

        internal static string GetDisplayedCreatorText(IBeatmapInfo beatmapInfo)
            => BeatmapLocalMetadataDisplayResolver.GetDisplayCreator(beatmapInfo);

        internal static string GetDisplayedArtistText(IBeatmapInfo beatmapInfo)
            => BeatmapLocalMetadataDisplayResolver.GetDisplayArtist(beatmapInfo);

        internal static string GetDisplayedArtistUnicodeText(IBeatmapInfo beatmapInfo)
            => BeatmapLocalMetadataDisplayResolver.GetDisplayArtistUnicode(beatmapInfo);

        [BackgroundDependencyLoader]
        private void load(RealmAccess realmAccess, BeatmapDifficultyCache beatmapDifficultyCache)
        {
            var beatmap = score.BeatmapInfo!;
            var ruleset = score.Ruleset.CreateInstance();
            var scoreLabel = ruleset.GetResultsScoreLabel(score);
            string creator = GetDisplayedCreatorText(beatmap);

            // A score can carry the persisted converted rating even when its source is no longer installed.
            if (!beatmapDifficultyCache.TryGetCachedDifficulty(beatmap, out var starDifficulty, score.Ruleset, score.Mods)
                && realmAccess.Run(r => r.Find<BeatmapInfo>(beatmap.ID) != null))
                starDifficulty = beatmapDifficultyCache.GetDifficultyAsync(beatmap, score.Ruleset, score.Mods).GetResultSafely();

            if (!BmsStarRatingResolver.IsBmsBeatmap(beatmap))
                starDifficulty ??= new StarDifficulty(beatmap.StarRating, 0);

            Drawable rating = BmsDifficultyLevelDisplay.AppliesTo(beatmap, score.Ruleset)
                ? new BmsDifficultyLevelDisplay().With(level => level.SetDifficulty(beatmap))
                : new StarRatingDisplay(starDifficulty.GetValueOrDefault()) { Alpha = starDifficulty.HasValue ? 1 : 0 };
            rating.Anchor = rating.Origin = Anchor.CentreLeft;

            var topStatistics = new List<StatisticDisplay>
            {
                new AccuracyStatistic(score.Accuracy),
                new ComboStatistic(score.MaxCombo, score.GetMaximumAchievableCombo()),
                new PerformanceStatistic(score),
            };

            var bottomStatistics = new List<HitResultStatistic>();

            foreach (var result in score.GetStatisticsForDisplay())
                bottomStatistics.Add(new HitResultStatistic(result));

            statisticDisplays.AddRange(topStatistics);
            statisticDisplays.AddRange(bottomStatistics);

            var headerChildren = new List<Drawable>
            {
                new ClickableMetadata(beatmap.OnlineID, beatmap),
                new Container
                {
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Margin = new MarginPadding { Top = 40 },
                    RelativeSizeAxes = Axes.X,
                    Height = 230,
                    Child = ruleset.CreateResultsAccuracyDisplay(score, withFlair).With(display =>
                    {
                        display.Anchor = Anchor.Centre;
                        display.Origin = Anchor.Centre;
                        display.RelativeSizeAxes = Axes.Both;
                        display.FillMode = FillMode.Fit;
                    })
                },
            };

            if (scoreLabel.HasValue)
            {
                headerChildren.Add(scoreLabelText = new OsuSpriteText
                {
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Text = scoreLabel.Value,
                    Font = OsuFont.Torus.With(size: 11, weight: FontWeight.Medium),
                    Spacing = new Vector2(1.1f, 0),
                    Alpha = 0,
                });
            }

            headerChildren.Add(scoreCounter = new TotalScoreCounter(!withFlair)
            {
                Margin = new MarginPadding { Top = 0, Bottom = 5 },
                Current = { Value = 0 },
                Alpha = 0,
                AlwaysPresent = true,
            });

            headerChildren.AddRange(new Drawable[]
            {
                new FillFlowContainer
                {
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    AutoSizeAxes = Axes.Both,
                    Spacing = new Vector2(5, 0),
                    Children = new Drawable[]
                    {
                        rating,
                        new DifficultyIcon(beatmap, score.Ruleset, score.Mods)
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Size = new Vector2(20),
                            Current = { Value = starDifficulty.GetValueOrDefault() },
                            TooltipType = starDifficulty.HasValue ? DifficultyIconTooltipType.Extended : DifficultyIconTooltipType.None,
                        },
                        new ModDisplay
                        {
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            ExpansionMode = ExpansionMode.AlwaysExpanded,
                            Scale = new Vector2(0.5f),
                            Current = { Value = score.Mods }
                        }
                    }
                },
                new FillFlowContainer
                {
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.TopCentre,
                    Direction = FillDirection.Vertical,
                    AutoSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        new TruncatingSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Text = BeatmapLocalMetadataDisplayResolver.GetDisplayDifficultyText(beatmap, score.Ruleset, score.Mods),
                            Font = OsuFont.Torus.With(size: 16, weight: FontWeight.SemiBold),
                            MaxWidth = ScorePanel.EXPANDED_WIDTH - padding * 2,
                        },
                        new OsuTextFlowContainer(s => s.Font = OsuFont.Torus.With(size: 12))
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Horizontal,
                        }.With(t =>
                        {
                            if (!string.IsNullOrEmpty(creator))
                            {
                                t.AddText("mapped by ");
                                t.AddText(creator, s => s.Font = s.Font.With(weight: FontWeight.SemiBold));
                            }
                        })
                    }
                },
            });

            AddInternal(new FillFlowContainer
            {
                RelativeSizeAxes = Axes.Both,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(20),
                Children = new Drawable[]
                {
                    new FillFlowContainer
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Children = headerChildren.ToArray()
                    },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(0, 5),
                        Children = new Drawable[]
                        {
                            new GridContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Content = new[] { topStatistics.Cast<Drawable>().ToArray() },
                                RowDimensions = new[]
                                {
                                    new Dimension(GridSizeMode.AutoSize),
                                }
                            },
                            new GridContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Content = new[] { bottomStatistics.Where(s => s.Result <= HitResult.Perfect).ToArray() },
                                RowDimensions = new[]
                                {
                                    new Dimension(GridSizeMode.AutoSize),
                                }
                            },
                            new GridContainer
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Content = new[] { bottomStatistics.Where(s => s.Result > HitResult.Perfect).ToArray() },
                                RowDimensions = new[]
                                {
                                    new Dimension(GridSizeMode.AutoSize),
                                }
                            }
                        }
                    }
                }
            });

            if (score.Date != default)
                AddInternal(new PlayedOnText(score.Date));
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // Score counter value setting must be scheduled so it isn't transferred instantaneously
            ScheduleAfterChildren(() =>
            {
                using (BeginDelayedSequence(AccuracyCircle.ACCURACY_TRANSFORM_DELAY))
                {
                    scoreLabelText?.FadeIn();
                    scoreCounter.FadeIn();
                    scoreCounter.Current = scoreManager.GetBindableTotalScore(score);

                    double delay = 0;

                    foreach (var stat in statisticDisplays)
                    {
                        using (BeginDelayedSequence(delay))
                            stat.Appear();

                        delay += 200;
                    }
                }

                if (!withFlair)
                    FinishTransforms(true);
            });
        }

        public partial class PlayedOnText : OsuSpriteText
        {
            private readonly DateTimeOffset time;
            private readonly Bindable<bool> prefer24HourTime = new Bindable<bool>();

            public PlayedOnText(DateTimeOffset time)
            {
                this.time = time;

                Anchor = Anchor.BottomCentre;
                Origin = Anchor.BottomCentre;
                Font = OsuFont.GetFont(size: 10, weight: FontWeight.SemiBold);
            }

            [BackgroundDependencyLoader]
            private void load(OsuConfigManager configManager)
            {
                configManager.BindWith(OsuSetting.Prefer24HourTime, prefer24HourTime);
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                prefer24HourTime.BindValueChanged(_ => updateDisplay(), true);
            }

            private void updateDisplay()
            {
                Text = LocalisableString.Format("Played on {0}",
                    time.ToLocalTime().ToLocalisableString(prefer24HourTime.Value ? @"d MMMM yyyy HH:mm" : @"d MMMM yyyy h:mm tt"));
            }
        }

        internal partial class ClickableMetadata : OsuHoverContainer
        {
            [Resolved]
            private OsuGame? game { get; set; }

            public ClickableMetadata(int beatmapId, IBeatmapInfo beatmap)
            {
                AutoSizeAxes = Axes.Both;

                Anchor = Anchor.TopCentre;
                Origin = Anchor.TopCentre;

                Child = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Children = new Drawable[]
                    {
                        new TruncatingSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Text = new RomanisableString(BeatmapLocalMetadataDisplayResolver.GetDisplayTitleUnicode(beatmap), BeatmapLocalMetadataDisplayResolver.GetDisplayTitle(beatmap)),
                            Font = OsuFont.Torus.With(size: 20, weight: FontWeight.SemiBold),
                            MaxWidth = ScorePanel.EXPANDED_WIDTH - padding * 2,
                        },
                        new TruncatingSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Text = new RomanisableString(GetDisplayedArtistUnicodeText(beatmap), GetDisplayedArtistText(beatmap)),
                            Font = OsuFont.Torus.With(size: 14, weight: FontWeight.SemiBold),
                            MaxWidth = ScorePanel.EXPANDED_WIDTH - padding * 2,
                        }
                    }
                };

                if (game is { OnlineFeaturesEnabled: false } && osu.Game.Online.IR.OmsWebsite.HasChart(beatmap))
                    Action = () => game.OpenOmsBeatmap(beatmap);
                else if (beatmapId > 0)
                    Action = () => game?.ShowBeatmap(beatmapId);
            }
        }
    }
}
