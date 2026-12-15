// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings.Sections.Maintenance;
using osu.Game.Rulesets;
using osuTK;

namespace osu.Game.Screens.Select
{
    public partial class NoResultsPlaceholder : VisibilityContainer
    {
        private const string mania_ruleset_short_name = "mania";

        private FilterCriteria filter = null!;
        private Action? clearSearch;
        private Action? disableComposition;

        private LinkFlowContainer textFlow = null!;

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

        internal void ShowFor(FilterCriteria criteria, Action? clearSearch, Action? disableComposition)
        {
            if (filter != criteria || State.Value == Visibility.Hidden)
            {
                this.ScaleTo(0.9f)
                    .ScaleTo(1f, 1000, Easing.OutQuint);
                textFlow.FadeInFromZero(800, Easing.OutQuint);
            }

            // An import can change which suggestions apply even if the same filter still has no matches.
            filter = criteria;
            this.clearSearch = clearSearch;
            this.disableComposition = disableComposition;
            Scheduler.AddOnce(updateText);
            Show();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.Both;

            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;

            InternalChildren = new Drawable[]
            {
                new FillFlowContainer
                {
                    Direction = FillDirection.Vertical,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 300,
                    AutoSizeAxes = Axes.Y,
                    Children = new Drawable[]
                    {
                        new Container
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Margin = new MarginPadding(10),
                            Size = new Vector2(50),
                            Child = icon = new GhostIcon
                            {
                                RelativeSizeAxes = Axes.Both,
                            },
                        },
                        new OsuSpriteText
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Font = OsuFont.Style.Title,
                            Text = SongSelectStrings.NoMatchingBeatmaps
                        },
                        textFlow = new LinkFlowContainer
                        {
                            Alpha = 0,
                            AlwaysPresent = true,
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Padding = new MarginPadding { Top = 20 },
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                        }
                    }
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

            if (filter.IsChartLink)
                textFlow.AddParagraph(OmsSongSelectStrings.LinkedChartNotFound);
            else if (beatmaps.QueryBeatmapSet(s => !s.Protected && !s.DeletePending && !s.FilesystemUnavailable) == null)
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
                    addBulletPoint();
                    textFlow.AddLink(FirstRunSetupOverlayStrings.FirstRunSetupTitle, firstRunSetupOverlay.Show);
                }
            }
            else
            {
                textFlow.AddParagraph(SongSelectStrings.NoMatchingBeatmapsDescription);
                textFlow.AddParagraph(string.Empty);

                // The mania difficulty-table grouping shows only BMS converts, so an empty result has a dedicated cause:
                // either converts are hidden (offer to enable them), or there simply are none to index.
                bool maniaDifficultyTableGrouping = filter.IsManiaDifficultyTable;

                if (maniaDifficultyTableGrouping)
                {
                    textFlow.AddParagraph(OmsSongSelectStrings.DifficultyTableManiaOnlyConverts);

                    if (filter.ConvertedBeatmaps == ConvertedBeatmapsDisplay.Hidden)
                    {
                        addBulletPoint();
                        textFlow.AddLink(OmsSongSelectStrings.DifficultyTableEnableConverts, () => config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Shown));
                    }
                    else
                    {
                        addBulletPoint();
                        textFlow.AddText(OmsSongSelectStrings.DifficultyTableNoConvertsHint);
                    }
                }

                if (filter.UserStarDifficulty.HasFilter)
                {
                    addBulletPoint();
                    string upperStar = filter.UserStarDifficulty.Max?.ToString("N1") ?? "∞";
                    textFlow.AddLink(OmsSongSelectStrings.ResetStars(filter.UserStarDifficulty.Min ?? 0, upperStar), () =>
                    {
                        config.SetValue(OsuSetting.DisplayStarsMinimum, 0.0);
                        config.SetValue(OsuSetting.DisplayStarsMaximum, 10.1);
                    });
                }

                if (!maniaDifficultyTableGrouping && filter is { Ruleset.ShortName: mania_ruleset_short_name, ConvertedBeatmaps: not ConvertedBeatmapsDisplay.Shown })
                {
                    addBulletPoint();
                    textFlow.AddLink(OmsSongSelectStrings.ShowBothChartSources, () => config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Shown));
                }
            }

            if (disableComposition != null)
            {
                addBulletPoint();
                textFlow.AddLink(OmsSongSelectStrings.DisableComposition, disableComposition);
            }

            if (clearSearch != null)
            {
                addBulletPoint();
                textFlow.AddLink(filter.IsChartLink ? OmsSongSelectStrings.ClearChartLink : OmsSongSelectStrings.ClearSearch, clearSearch);
            }

            string query = filter.SearchText.Trim();
            if (filter.IsChartLink || game == null || filter.Ruleset == null || (Uri.TryCreate(query, UriKind.Absolute, out var uri) && (uri.IsFile || uri.Host.Length > 0)))
                return;

            bool bms = filter.Ruleset.ShortName == "bms";
            if (bms ? game.BmsDownloadsEnabled : filter.Ruleset.ShortName == mania_ruleset_short_name && game.ManiaDownloadsEnabled && filter.ChartFilter == null)
            {
                int? keys = filter.BmsPlayMode?.GetKeyCount();
                addBulletPoint();
                textFlow.AddLink(query.Length == 0 ? OmsSongSelectStrings.BrowseOnline : OmsSongSelectStrings.SearchOnline,
                    () => game.ShowOmsChartDownload(query, bms, keys), query);
            }
        }

        private void addBulletPoint()
        {
            textFlow.NewLine();
            textFlow.AddIcon(FontAwesome.Solid.Circle, i =>
            {
                i.Padding = new MarginPadding { Top = 24, Right = 15 };
                i.Scale *= 0.3f;
            });
        }
    }
}
