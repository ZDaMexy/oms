// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Screens.Play.HUD;
using osuTK;
using CommonStrings = osu.Game.Localisation.CommonStrings;

namespace osu.Game.Screens.Play
{
    /// <summary>
    /// Displays beatmap metadata inside <see cref="PlayerLoader"/>
    /// </summary>
    public partial class BeatmapMetadataDisplay : Container
    {
        private readonly IWorkingBeatmap beatmap;
        private readonly Bindable<IReadOnlyList<Mod>> mods;
        private readonly Drawable logoFacade;
        private VisibilityContainer loading;
        private Drawable blockingLoadLayer;

        public IBindable<IReadOnlyList<Mod>> Mods => mods;

        public bool Loading
        {
            set
            {
                if (value)
                    loading.Show();
                else
                    loading.Hide();
            }
        }

        private bool userBlocked;

        public bool UserBlocked
        {
            set
            {
                if (value == userBlocked)
                    return;

                userBlocked = value;

                if (userBlocked)
                {
                    using (BeginDelayedSequence(500))
                    {
                        blockingLoadLayer
                            // Slight delay to avoid this flashing briefly during multiplayer load and other scenarios where
                            // load may be blocked for a short period.
                            .FadeIn(300, Easing.Out)
                            .Then()
                            .FadeTo(0.6f, 1000, Easing.In)
                            .Loop();
                    }
                }
                else
                    blockingLoadLayer.FadeOut(500, Easing.OutQuint);
            }
        }

        public BeatmapMetadataDisplay(IWorkingBeatmap beatmap, Bindable<IReadOnlyList<Mod>> mods, Drawable logoFacade)
        {
            this.beatmap = beatmap;
            this.logoFacade = logoFacade;

            this.mods = new Bindable<IReadOnlyList<Mod>>();
            this.mods.BindTo(mods);
        }

        private IBindable<StarDifficulty> starDifficulty;

        private FillFlowContainer versionFlow;
        private StarRatingDisplay starRatingDisplay;
        private BmsDifficultyLevelDisplay bmsLevelDisplay;
        private bool useBmsLevel;
        private OsuSpriteText artistText;
        private MetadataLineInfo creatorText;

        internal string DisplayedArtist => artistText?.Text.ToString() ?? string.Empty;

        internal string DisplayedCreator => creatorText?.Text.ToString() ?? string.Empty;

        [BackgroundDependencyLoader]
        private void load(BeatmapDifficultyCache difficultyCache, IBindable<RulesetInfo> ruleset, OsuColour colours)
        {
            var beatmapInfo = beatmap.BeatmapInfo;
            var metadata = beatmap.BeatmapInfo.Metadata;
            string displayArtist = BeatmapLocalMetadataDisplayResolver.GetDisplayArtist(beatmapInfo);
            string displayArtistUnicode = BeatmapLocalMetadataDisplayResolver.GetDisplayArtistUnicode(beatmapInfo);
            string displayCreator = BeatmapLocalMetadataDisplayResolver.GetDisplayCreator(beatmapInfo);

            // BMS mode shows the IIDX difficulty-level pill instead of the numeric star rating (converted-mania keeps the star).
            useBmsLevel = BmsDifficultyLevelDisplay.AppliesTo(beatmapInfo, ruleset.Value);

            // BMS mode also replaces the dim + spinner loading indicator with a scanline that brightens the thumbnail
            // left→right (progress-driven by the BGA transcode when one is running, else an indeterminate ping-pong).
            loading = useBmsLevel
                ? new ScanlineLoadingLayer()
                : new LoadingLayer(dimBackground: true) { BlockPositionalInput = false };

            AutoSizeAxes = Axes.Both;
            Children = new Drawable[]
            {
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Origin = Anchor.TopCentre,
                    Anchor = Anchor.TopCentre,
                    Direction = FillDirection.Vertical,
                    Children = new[]
                    {
                        logoFacade.With(d =>
                        {
                            d.Anchor = Anchor.TopCentre;
                            d.Origin = Anchor.TopCentre;
                        }),
                        new OsuSpriteText
                        {
                            Text = new RomanisableString(BeatmapLocalMetadataDisplayResolver.GetDisplayTitleUnicode(beatmapInfo), BeatmapLocalMetadataDisplayResolver.GetDisplayTitle(beatmapInfo)),
                            Font = OsuFont.GetFont(size: 36, italics: true),
                            Origin = Anchor.TopCentre,
                            Anchor = Anchor.TopCentre,
                            Margin = new MarginPadding { Top = 15 },
                        },
                        artistText = new OsuSpriteText
                        {
                            Text = new RomanisableString(displayArtistUnicode, displayArtist),
                            Font = OsuFont.GetFont(size: 26, italics: true),
                            Origin = Anchor.TopCentre,
                            Anchor = Anchor.TopCentre,
                        },
                        new Container
                        {
                            Size = new Vector2(300, 60),
                            Margin = new MarginPadding(10),
                            Origin = Anchor.TopCentre,
                            Anchor = Anchor.TopCentre,
                            CornerRadius = 10,
                            Masking = true,
                            Children = new Drawable[]
                            {
                                new Sprite
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Texture = beatmap.GetBackground(),
                                    Origin = Anchor.Centre,
                                    Anchor = Anchor.Centre,
                                    FillMode = FillMode.Fill,
                                },
                                loading,
                                blockingLoadLayer = new Container
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Alpha = 0,
                                    Children = new Drawable[]
                                    {
                                        new Box
                                        {
                                            Colour = colours.PinkDarker,
                                            Alpha = 0.5f,
                                            RelativeSizeAxes = Axes.Both,
                                        },
                                        new OsuSpriteText
                                        {
                                            Anchor = Anchor.Centre,
                                            Origin = Anchor.Centre,
                                            Font = OsuFont.Style.Heading2,
                                            Text = PlayerLoaderStrings.LoadingPaused
                                        }
                                    }
                                },
                            }
                        },
                        versionFlow = new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(5f),
                            Margin = new MarginPadding { Bottom = 40 },
                            Children = new Drawable[]
                            {
                                new OsuSpriteText
                                {
                                    Text = BeatmapLocalMetadataDisplayResolver.GetDisplayDifficultyText(beatmapInfo, ruleset.Value, mods.Value),
                                    Font = OsuFont.GetFont(size: 26, italics: true),
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                },
                                starRatingDisplay = new StarRatingDisplay(default)
                                {
                                    Alpha = 0f,
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                },
                                bmsLevelDisplay = new BmsDifficultyLevelDisplay
                                {
                                    Alpha = 0f,
                                    Anchor = Anchor.TopCentre,
                                    Origin = Anchor.TopCentre,
                                }
                            }
                        },
                        new GridContainer
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            AutoSizeAxes = Axes.Both,
                            RowDimensions = new[]
                            {
                                new Dimension(GridSizeMode.AutoSize),
                                new Dimension(GridSizeMode.AutoSize),
                            },
                            ColumnDimensions = new[]
                            {
                                new Dimension(GridSizeMode.AutoSize),
                                new Dimension(GridSizeMode.AutoSize),
                            },
                            Content = new[]
                            {
                                new Drawable[]
                                {
                                    new MetadataLineLabel(BeatmapsetsStrings.ShowInfoSource),
                                    new MetadataLineInfo(metadata.Source)
                                },
                                new Drawable[]
                                {
                                    new MetadataLineLabel(CommonStrings.Mapper),
                                    creatorText = new MetadataLineInfo(displayCreator)
                                }
                            }
                        },
                        new ModDisplay
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Margin = new MarginPadding { Top = 20 },
                            Current = mods
                        },
                    },
                }
            };

            if (useBmsLevel)
                bmsLevelDisplay.SetDifficulty(beatmapInfo);

            starDifficulty = difficultyCache.GetBindableDifficulty(beatmapInfo);

            Loading = true;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            starDifficulty.BindValueChanged(d =>
            {
                starRatingDisplay.Current.Value = d.NewValue;

                versionFlow.AutoSizeDuration = 300;
                versionFlow.AutoSizeEasing = Easing.OutQuint;

                // In BMS mode the IIDX level pill replaces the star rating; don't fade the star in.
                if (!useBmsLevel)
                    starRatingDisplay.FadeIn(300, Easing.InQuint);
            }, true);

            if (useBmsLevel)
                bmsLevelDisplay.FadeIn(300, Easing.InQuint);
        }

        private partial class MetadataLineLabel : OsuSpriteText
        {
            public MetadataLineLabel(LocalisableString text)
            {
                Anchor = Anchor.TopRight;
                Origin = Anchor.TopRight;
                Margin = new MarginPadding { Right = 5 };
                Colour = OsuColour.Gray(0.8f);
                Text = text;
            }
        }

        private partial class MetadataLineInfo : OsuSpriteText
        {
            public MetadataLineInfo(string text)
            {
                Margin = new MarginPadding { Left = 5 };
                Text = string.IsNullOrEmpty(text) ? @"-" : text;
            }
        }
    }
}
