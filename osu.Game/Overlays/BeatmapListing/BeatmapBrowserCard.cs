// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Beatmaps.Drawables.Cards;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online;
using osuTK;

namespace osu.Game.Overlays.BeatmapListing
{
    /// <summary>The native normal and extra card layouts, populated with actual source metadata.</summary>
    public abstract partial class BeatmapBrowserCard : OsuClickableContainer
    {
        public const float EXTRA_HEIGHT = 112;

        private readonly Bindable<BeatmapCardSize> cardSize = new Bindable<BeatmapCardSize>();
        private readonly BindableBool expanded = new BindableBool();
        private BeatmapCardContent content = null!;
        private Container thumbnail = null!;
        private Container mainArea = null!;
        private Container textArea = null!;
        private Container buttons = null!;
        private Container summary = null!;
        private Sprite cover = null!;
        private Sprite backgroundCover = null!;
        private SpriteIcon placeholder = null!;
        private BeatmapDownloadCardButton expand = null!;
        private float lastWidth;

        protected readonly Bindable<DownloadState> ProgressState = new Bindable<DownloadState>();
        protected readonly BindableDouble Progress = new BindableDouble();
        private SearchTextBox? chartSearch;
        protected SearchContainer<BeatmapBrowserDifficultyRow> ChartList = null!;
        protected TruncatingSpriteText TitleText = null!;
        protected TruncatingSpriteText ArtistText = null!;
        protected TruncatingSpriteText CreatorText = null!;
        protected TruncatingSpriteText SelectedText = null!;
        protected TruncatingSpriteText ExtraText = null!;
        protected TruncatingSpriteText DifficultyText = null!;
        protected TruncatingSpriteText StatusText = null!;
        protected BeatmapCardDownloadProgressBar ProgressBar = null!;
        protected BeatmapDownloadCardButton ActionButton = null!;
        protected BeatmapDownloadCardButton ExternalButton = null!;

        [Resolved(CanBeNull = true)]
        private OsuGame? game { get; set; }

        protected BeatmapBrowserCard()
        {
            Width = BeatmapCard.WIDTH;
            Height = BeatmapCardNormal.HEIGHT;
            Action = ToggleCharts;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colour)
        {
            Child = content = new BeatmapCardContent(Height);
            content.Expanded.BindTarget = expanded;
            content.MainContent = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    thumbnail = new Container
                    {
                        CornerRadius = BeatmapCard.CORNER_RADIUS,
                        Masking = true,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = colour.Background4 },
                            placeholder = new SpriteIcon
                            {
                                Anchor = Anchor.Centre, Origin = Anchor.Centre,
                                Size = new Vector2(28), Icon = OsuIcon.Beatmap, Colour = colour.Light1,
                            },
                            cover = new Sprite { RelativeSizeAxes = Axes.Both, FillMode = FillMode.Fill },
                        },
                    },
                    mainArea = new Container
                    {
                        RelativeSizeAxes = Axes.Y,
                        CornerRadius = BeatmapCard.CORNER_RADIUS,
                        Masking = true,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = colour.Background3 },
                            backgroundCover = new Sprite { RelativeSizeAxes = Axes.Both, FillMode = FillMode.Fill, Alpha = 0.15f },
                            textArea = new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Children = new Drawable[]
                                {
                                    new FillFlowContainer
                                    {
                                        RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y,
                                        Direction = FillDirection.Vertical,
                                        Children = new Drawable[]
                                        {
                                            TitleText = text(18, FontWeight.SemiBold),
                                            ArtistText = text(14, FontWeight.SemiBold),
                                            CreatorText = text(11, FontWeight.SemiBold),
                                            SelectedText = text(11, FontWeight.SemiBold),
                                            ExtraText = text(11),
                                        },
                                    },
                                    summary = new DifficultySummary(content)
                                    {
                                        RelativeSizeAxes = Axes.X,
                                        Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft,
                                        Action = ToggleCharts,
                                        TooltipText = BmsDownloadStrings.Expand,
                                        Child = DifficultyText = text(11, FontWeight.SemiBold),
                                    },
                                    StatusText = new TruncatingSpriteText
                                    {
                                        RelativeSizeAxes = Axes.X,
                                        Font = OsuFont.GetFont(size: 10),
                                        Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft,
                                    },
                                },
                            },
                            ProgressBar = new BeatmapCardDownloadProgressBar
                            {
                                RelativeSizeAxes = Axes.X, Height = 3,
                                Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft,
                                State = { BindTarget = ProgressState }, Progress = { BindTarget = Progress }, Alpha = 0,
                            },
                        },
                    },
                    buttons = new Container
                    {
                        Anchor = Anchor.TopRight, Origin = Anchor.TopRight,
                        Width = 24, RelativeSizeAxes = Axes.Y, AlwaysPresent = true, Alpha = 0,
                        Children = new Drawable[]
                        {
                            buttonSlot(ActionButton = new BeatmapDownloadCardButton(FontAwesome.Solid.Download), 0),
                            buttonSlot(expand = new BeatmapDownloadCardButton(FontAwesome.Solid.ChevronDown)
                            {
                                TooltipText = BmsDownloadStrings.Expand, Action = ToggleCharts,
                            }, 1),
                            buttonSlot(ExternalButton = new BeatmapDownloadCardButton(FontAwesome.Solid.ExternalLinkAlt)
                            {
                                TooltipText = BmsDownloadStrings.ExternalPreview, Alpha = 0,
                            }, 2),
                        },
                    },
                },
            };
            content.ExpandedContent = new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Padding = new MarginPadding { Horizontal = 8, Vertical = 10 },
                Child = ChartList = new SearchContainer<BeatmapBrowserDifficultyRow>
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, 3),
                },
            };
            ArtistText.Colour = colour.Light2;
            CreatorText.Colour = colour.Light2;
            ExtraText.Colour = colour.Light2;
            DifficultyText.Colour = colour.Light1;
            StatusText.Colour = colour.Light2;
        }

        private static TruncatingSpriteText text(float size, FontWeight weight = FontWeight.Regular) => new TruncatingSpriteText
        {
            RelativeSizeAxes = Axes.X,
            Font = OsuFont.GetFont(size: size, weight: weight),
        };

        private static Drawable buttonSlot(BeatmapDownloadCardButton button, int index) => new Container
        {
            RelativeSizeAxes = Axes.Y,
            RelativePositionAxes = Axes.Y,
            Width = 24,
            Height = 1f / 3,
            Y = index / 3f,
            Child = button,
        };

        protected override void LoadComplete()
        {
            base.LoadComplete();
            if (game != null) cardSize.BindTo(game.BeatmapBrowserCardSize);
            cardSize.BindValueChanged(_ =>
            {
                updateLayout();
                UpdateSummaryLayout();
            }, true);
            expanded.BindValueChanged(state =>
            {
                expand.ButtonIcon = state.NewValue ? FontAwesome.Solid.ChevronUp : FontAwesome.Solid.ChevronDown;
                updateHover();

                if (!state.NewValue)
                {
                    if (chartSearch != null)
                        chartSearch.Text = string.Empty;
                    return;
                }

                // Large packs can have hundreds of rows. Keep them after the first expansion until the pack changes.
                if (ChartList.Count == 0)
                    RefreshCharts();

                revealSelectedChart();
            });
        }

        private void revealSelectedChart() => content.ScrollIntoView(ChartList.Single(row => row.Selected));

        protected abstract void AddChartRows();
        protected abstract void UpdateDetails();

        protected void RefreshCharts()
        {
            if (!IsLoaded)
                return;

            ChartList.Clear();
            if (expanded.Value)
            {
                AddChartRows();

                // Six rows fit without scrolling. Short packs keep the full space for their rows.
                if (ChartList.Count > 6 && chartSearch == null)
                {
                    chartSearch = new DifficultySearch(ChartList);
                    chartSearch.Current.BindValueChanged(change =>
                    {
                        ChartList.SearchTerm = change.NewValue;
                        if (change.NewValue.Length > 0)
                            content.ScrollToStart();
                        else if (expanded.Value)
                            revealSelectedChart();
                    });
                    content.AddExpandedHeader(new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 36,
                        Padding = new MarginPadding { Horizontal = 8, Top = 6 },
                        Child = chartSearch,
                    });
                }
            }
            UpdateDetails();
        }

        protected override void Update()
        {
            base.Update();
            if (lastWidth != Width) updateLayout();
        }

        protected void UpdateSummaryLayout()
        {
            bool extra = cardSize.Value == BeatmapCardSize.Extra;
            CreatorText.Alpha = CreatorText.Text == string.Empty ? 0 : 1;
            SelectedText.Alpha = SelectedText.Text == string.Empty ? 0 : 1;
            ExtraText.Alpha = extra && ExtraText.Text != string.Empty ? 1 : 0;

            // Keep the selected difficulty between the mapper and the download summary on an 80px card.
            bool hasStatus = StatusText.Text != string.Empty;
            bool compact = !extra && hasStatus && CreatorText.IsPresent;
            textArea.Padding = new MarginPadding { Horizontal = 10, Vertical = compact ? 2 : 4 };
            summary.Height = compact ? 11 : 16;
            summary.Margin = new MarginPadding { Bottom = hasStatus ? 11 : 0 };
        }

        private void updateLayout()
        {
            lastWidth = Width;
            Height = cardSize.Value == BeatmapCardSize.Extra ? EXTRA_HEIGHT : BeatmapCardNormal.HEIGHT;
            content.BodyHeight = Height;
            thumbnail.Size = new Vector2(Height);
            mainArea.X = Height - BeatmapCard.CORNER_RADIUS;
            mainArea.Width = Width - mainArea.X - (IsHovered || expanded.Value ? 24 : BeatmapCard.CORNER_RADIUS);
        }

        protected override bool OnHover(HoverEvent e)
        {
            updateHover();
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            updateHover();
            base.OnHoverLost(e);
        }

        private void updateHover()
        {
            bool showDetails = IsHovered || expanded.Value;
            buttons.FadeTo(showDetails ? 1 : 0, BeatmapCard.TRANSITION_DURATION, Easing.OutQuint);
            backgroundCover.FadeTo(showDetails ? 0.08f : 0.15f, BeatmapCard.TRANSITION_DURATION, Easing.OutQuint);
            mainArea.ResizeWidthTo(Width - mainArea.X - (showDetails ? 24 : BeatmapCard.CORNER_RADIUS), BeatmapCard.TRANSITION_DURATION, Easing.OutQuint);
        }

        protected void SetCover(Texture? texture)
        {
            cover.Texture = backgroundCover.Texture = texture;
            placeholder.Alpha = texture == null ? 1 : 0;
        }

        public void ToggleCharts() => expanded.Toggle();

        private partial class DifficultySearch : SearchTextBox
        {
            public DifficultySearch(SearchContainer<BeatmapBrowserDifficultyRow> charts)
            {
                RelativeSizeAxes = Axes.X;
                Height = 30;
                PlaceholderText = BeatmapDownloadStrings.FilterSet;
                TextFlow.Padding = new MarginPadding { Right = 72 };
                var count = new OsuSpriteText
                {
                    Anchor = Anchor.CentreRight,
                    Origin = Anchor.CentreRight,
                    Margin = new MarginPadding { Right = 10 },
                    Font = OsuFont.GetFont(size: 13, weight: FontWeight.SemiBold),
                };
                Add(count);
                charts.FilterCompleted += () => count.Text = $"{charts.Count(row => row.IsPresent)} / {charts.Count}";
            }
        }

        private partial class DifficultySummary : OsuClickableContainer
        {
            private readonly BeatmapCardContent content;
            public DifficultySummary(BeatmapCardContent content) => this.content = content;

            protected override bool OnHover(HoverEvent e)
            {
                content.ExpandAfterDelay();
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                if (!content.Expanded.Value) content.CancelExpand();
                base.OnHoverLost(e);
            }
        }
    }

    public abstract partial class BeatmapBrowserDifficultyRow : OsuAnimatedButton, IFilterable
    {
        public bool FilteringActive { get; set; }
        public bool MatchingFilter { set => Alpha = value ? 1 : 0; }
        public virtual IEnumerable<LocalisableString> FilterTerms => new[] { Label.Text };

        protected readonly TruncatingSpriteText Label;
        private readonly Box selection;

        public bool Selected
        {
            get => selection.Alpha > 0;
            set => selection.Alpha = value ? 1 : 0;
        }

        protected BeatmapBrowserDifficultyRow()
        {
            RelativeSizeAxes = Axes.X;
            Height = 26;
            AddRange(new Drawable[]
            {
                selection = new Box { RelativeSizeAxes = Axes.Both, Alpha = 0 },
                new SpriteIcon { Icon = OsuIcon.Beatmap, Size = new Vector2(16), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, X = 4 },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Left = 26, Right = 6 },
                    Child = Label = new TruncatingSpriteText
                    {
                        RelativeSizeAxes = Axes.X,
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                    },
                },
            });
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colour) => selection.Colour = colour.Highlight1.Opacity(0.2f);
    }
}
