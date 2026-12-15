// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings.Sections.Maintenance;
using osu.Game.Rulesets;
using osu.Game.Screens.Select.Filter;
using osuTK;

namespace osu.Game.Screens.Select
{
    public partial class NoResultsPlaceholder : VisibilityContainer
    {
        private const string mania_ruleset_short_name = "mania";

        private FilterCriteria filter = null!;
        private OmsPlayMode? exactChartMode;
        private Action? clearSearch;
        private Action? disableComposition;

        private LinkFlowContainer textFlow = null!;

        private OsuSpriteText heading = null!;
        private Container illustration = null!;
        private GhostIcon icon = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private FirstRunSetupOverlay? firstRunSetupOverlay { get; set; }

        [Resolved]
        private SettingsOverlay? settings { get; set; }

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        protected override bool StartHidden => true;

        internal void ShowFor(FilterCriteria criteria, OmsPlayMode? exactChartMode, Action? clearSearch, Action? disableComposition)
        {
            if (filter != criteria || State.Value == Visibility.Hidden)
            {
                this.ScaleTo(0.9f)
                    .ScaleTo(1f, 1000, Easing.OutQuint);
                textFlow.FadeInFromZero(800, Easing.OutQuint);
            }

            // An import can change which suggestions apply even if the same filter still has no matches.
            filter = criteria;
            this.exactChartMode = exactChartMode;
            this.clearSearch = clearSearch;
            this.disableComposition = disableComposition;
            Scheduler.AddOnce(updateText);
            Show();
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colour)
        {
            RelativeSizeAxes = Axes.Both;
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;

            InternalChild = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Width = 360,
                AutoSizeAxes = Axes.Y,
                Masking = true,
                CornerRadius = 12,
                Children = new Drawable[]
                {
                    new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Colour = colour.Background6,
                        Alpha = 0.93f,
                    },
                    new FillFlowContainer
                    {
                        Direction = FillDirection.Vertical,
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Padding = new MarginPadding(24),
                        Children = new Drawable[]
                        {
                            illustration = new Container
                            {
                                Anchor = Anchor.TopCentre,
                                Origin = Anchor.TopCentre,
                                Margin = new MarginPadding(10),
                                Size = new Vector2(45),
                                Child = icon = new GhostIcon { RelativeSizeAxes = Axes.Both },
                            },
                            heading = new OsuSpriteText
                            {
                                Anchor = Anchor.TopCentre,
                                Origin = Anchor.TopCentre,
                                Font = OsuFont.Style.Title,
                            },
                            textFlow = new LinkFlowContainer(t => t.Font = OsuFont.GetFont(size: 16))
                            {
                                Alpha = 0,
                                AlwaysPresent = true,
                                TextAnchor = Anchor.TopCentre,
                                LineSpacing = 0.4f,
                                Padding = new MarginPadding { Top = 14 },
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                            },
                        },
                    },
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            icon.Loop(t =>
                t.MoveToY(-10, 2000, Easing.InOutSine)
                 .Then()
                 .MoveToY(0, 2000, Easing.InOutSine)
            );
        }

        protected override void PopIn() => this.FadeIn(600, Easing.OutQuint);

        protected override void PopOut()
        {
            this.FadeOut(200, Easing.OutQuint);
        }

        private void updateText()
        {
            textFlow.Clear();
            heading.Text = exactChartMode != null ? OmsSongSelectStrings.ChartInstalled : SongSelectStrings.NoMatchingBeatmaps;
            illustration.Alpha = exactChartMode != null ? 0 : 1;

            if (exactChartMode is OmsPlayMode mode && game != null && mode != game.PlayModes.Current.Value)
            {
                textFlow.AddLink(OmsSongSelectStrings.SwitchToMode(mode.DisplayName()), () => game.PlayModes.Select(mode),
                    creationParameters: t => t.Font = OsuFont.GetFont(size: 20, weight: FontWeight.SemiBold));
            }
            else if (filter.IsChartLink && exactChartMode == null)
                textFlow.AddParagraph(OmsSongSelectStrings.LinkedChartNotFound);
            else if (exactChartMode == null && beatmaps.QueryBeatmapSet(s => !s.Protected && !s.DeletePending && !s.FilesystemUnavailable) == null)
            {
                if (beatmaps.QueryBeatmapSet(s => !s.Protected && !s.DeletePending && s.FilesystemUnavailable) != null)
                {
                    textFlow.AddParagraph(OmsSongSelectStrings.LibraryUnavailable);
                    if (settings != null)
                    {
                        textFlow.NewLine();
                        textFlow.AddLink(ExternalLibrarySettingsStrings.InternalLibraryHeader, settings.ShowAtControl<InternalLibrarySettings>);
                        textFlow.NewLine();
                        textFlow.AddLink(ExternalLibrarySettingsStrings.ExternalLibraryHeader, settings.ShowAtControl<ExternalLibrarySettings>);
                    }

                    return;
                }

                if (settings != null)
                    textFlow.AddLink(FirstRunSetupBeatmapOmsStrings.UseLibrary, settings.ShowAtControl<ExternalLibrarySettings>);

                if (firstRunSetupOverlay != null)
                {
                    textFlow.NewLine();
                    textFlow.AddLink(FirstRunSetupOverlayStrings.FirstRunSetupTitle, firstRunSetupOverlay.Show);
                }
            }
            else
            {
                textFlow.AddParagraph(exactChartMode != null ? OmsSongSelectStrings.ChartOutsideFilters : SongSelectStrings.NoMatchingBeatmapsDescription);

                // The mania difficulty-table grouping shows only BMS converts, so an empty result has a dedicated cause:
                // either converts are hidden (offer to enable them), or there simply are none to index.
                bool maniaDifficultyTableGrouping = filter.IsManiaDifficultyTable;

                if (maniaDifficultyTableGrouping)
                {
                    textFlow.AddParagraph(OmsSongSelectStrings.DifficultyTableManiaOnlyConverts);

                    if (exactChartMode == OmsPlayMode.Mania)
                    {
                        textFlow.NewLine();
                        textFlow.AddLink(OmsSongSelectStrings.LeaveDifficultyTable, () => config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.None));
                    }
                    else if (filter.ConvertedBeatmaps == ConvertedBeatmapsDisplay.Hidden)
                    {
                        textFlow.NewLine();
                        textFlow.AddLink(OmsSongSelectStrings.DifficultyTableEnableConverts, () => config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Shown));
                    }
                    else
                    {
                        textFlow.NewLine();
                        textFlow.AddText(OmsSongSelectStrings.DifficultyTableNoConvertsHint);
                    }
                }

                if (filter.UserStarDifficulty.HasFilter)
                {
                    textFlow.NewLine();
                    string upperStar = filter.UserStarDifficulty.Max?.ToString("N1") ?? "∞";
                    textFlow.AddLink(OmsSongSelectStrings.ResetStars(filter.UserStarDifficulty.Min ?? 0, upperStar), () =>
                    {
                        config.SetValue(OsuSetting.DisplayStarsMinimum, 0.0);
                        config.SetValue(OsuSetting.DisplayStarsMaximum, 10.1);
                    });
                }

                if (!maniaDifficultyTableGrouping && filter is { Ruleset.ShortName: mania_ruleset_short_name, ConvertedBeatmaps: not ConvertedBeatmapsDisplay.Shown })
                {
                    textFlow.NewLine();
                    textFlow.AddLink(OmsSongSelectStrings.ShowBothChartSources, () => config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Shown));
                }
            }

            if (disableComposition != null)
            {
                textFlow.NewLine();
                textFlow.AddLink(OmsSongSelectStrings.DisableComposition, disableComposition);
            }

            if (clearSearch != null)
            {
                textFlow.NewLine();
                textFlow.AddLink(filter.IsChartLink ? OmsSongSelectStrings.ClearChartLink : OmsSongSelectStrings.ClearSearch, clearSearch);
            }

            string query = filter.SearchText.Trim();
            if (exactChartMode != null || filter.IsChartLink || game == null || filter.Ruleset == null || (Uri.TryCreate(query, UriKind.Absolute, out var uri) && (uri.IsFile || uri.Host.Length > 0)))
                return;

            bool bms = filter.Ruleset.ShortName == "bms";
            if (bms ? game.BmsDownloadsEnabled : filter.Ruleset.ShortName == mania_ruleset_short_name && game.ManiaDownloadsEnabled && filter.ChartFilter == null)
            {
                int? keys = filter.BmsPlayMode?.GetKeyCount();
                textFlow.NewLine();
                textFlow.AddLink(query.Length == 0 ? OmsSongSelectStrings.BrowseOnline : OmsSongSelectStrings.SearchOnline,
                    () => game.ShowOmsChartDownload(query, bms, keys), query);
            }
        }
    }
}
