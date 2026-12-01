// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.IR;
using osu.Game.Rulesets;
using osuTK;

namespace osu.Game.Overlays.Profile
{
    /// <summary>The existing profile header layout, with only facts provided by the OMS account service.</summary>
    public partial class OmsIrProfileHeader : ProfileHeader
    {
        public readonly Bindable<OmsIrAccount?> Account = new Bindable<OmsIrAccount?>();
        public readonly Bindable<string> ServiceAddress = new Bindable<string>(string.Empty);
        public readonly Bindable<OmsIrAccount?> PublicPlayer = new Bindable<OmsIrAccount?>();
        public readonly Bindable<OmsPageRoute?> PublicRoute = new Bindable<OmsPageRoute?>();
        private IBindable<RulesetInfo> ruleset = null!;
        private IBindable<WorkingBeatmap> beatmap = null!;
        private IBindable<ConvertedBeatmapsDisplay> convertedBeatmapsDisplay = null!;
        private IBindable<OmsPlayMode>? playMode;

        private OsuSpriteText username = null!;
        private OsuSpriteText identity = null!;
        private ExternalLinkButton externalLink = null!;
        private Box accountBackground = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        protected override Drawable CreateContent() => new Container
        {
            RelativeSizeAxes = Axes.X,
            Height = 85,
            Children = new Drawable[]
            {
                accountBackground = new Box { RelativeSizeAxes = Axes.Both },
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 85,
                    Padding = new MarginPadding { Horizontal = WaveOverlayContainer.HORIZONTAL_PADDING, Vertical = 10 },
                    Direction = FillDirection.Horizontal,
                    Spacing = new Vector2(10, 0),
                    Children = new Drawable[]
                    {
                        new Container
                        {
                            Size = new Vector2(65),
                            Masking = true,
                            CornerRadius = 20,
                            Children = new Drawable[]
                            {
                                new Box { RelativeSizeAxes = Axes.Both, Alpha = 0.08f },
                                new SpriteIcon { Icon = OsuIcon.Player, Size = new Vector2(34), Anchor = Anchor.Centre, Origin = Anchor.Centre },
                            },
                        },
                        new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Direction = FillDirection.Vertical,
                            Children = new Drawable[]
                            {
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(8, 0),
                                    Children = new Drawable[]
                                    {
                                        username = new OsuSpriteText { Font = OsuFont.GetFont(size: 24) },
                                        externalLink = new ExternalLinkButton { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                    },
                                },
                                identity = new OsuSpriteText { Font = OsuFont.GetFont(size: 14) },
                            },
                        },
                    },
                },
            },
        };

        protected override Drawable CreateTabControlContent() => Empty();

        protected override OverlayTitle CreateTitle() => new OmsProfileTitle();

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours, IBindable<RulesetInfo> currentRuleset, IBindable<WorkingBeatmap> currentBeatmap, OsuConfigManager config,
                          OmsPlayModeSelection? playModeSelection)
        {
            accountBackground.Colour = colours.Background3;
            ruleset = currentRuleset.GetBoundCopy();
            beatmap = currentBeatmap.GetBoundCopy();
            convertedBeatmapsDisplay = config.GetBindable<ConvertedBeatmapsDisplay>(OsuSetting.ConvertedBeatmapsDisplay);
            playMode = playModeSelection?.Current.GetBoundCopy();
            Account.BindValueChanged(_ => updateAccount(), true);
            PublicPlayer.BindValueChanged(_ => updateAccount());
            PublicRoute.BindValueChanged(_ => updateAccount());
            ServiceAddress.BindValueChanged(_ => updateAccount());
            ruleset.BindValueChanged(_ => updateAccount());
            beatmap.BindValueChanged(_ => updateAccount());
            convertedBeatmapsDisplay.BindValueChanged(_ => updateAccount());
            playMode?.BindValueChanged(_ => updateAccount());
        }

        private void updateAccount()
        {
            OmsPageRoute? publicRoute = PublicRoute.Value;
            OmsIrAccount? account = publicRoute == null ? Account.Value : PublicPlayer.Value;
            username.Text = account?.Username ?? (publicRoute == null ? "未登录" : "加载玩家资料…");
            identity.Text = publicRoute != null ? $"OMS #{publicRoute.UserId} · 公开资料"
                : account == null ? "完整游玩记录仅本人可见" : $"OMS #{account.Id} · 本人完整游玩记录";
            externalLink.Link = null;
            if (publicRoute != null && ServiceAddress.Value.Length != 0)
            {
                externalLink.Link = publicRoute.WebsiteUrl(ServiceAddress.Value);
                externalLink.InternalAction = null;
            }
            else if (account != null && ServiceAddress.Value.Length != 0)
            {
                var scope = OmsWebsite.CurrentScope(beatmap.Value.BeatmapInfo, ruleset.Value, playMode?.Value, convertedBeatmapsDisplay.Value);
                externalLink.Link = OmsWebsite.Profile(ServiceAddress.Value, account.Id, scope.Ruleset, scope.Keymode);
                externalLink.InternalAction = () => game?.ShowOmsPublicProfile(account.Id, scope.Ruleset, scope.Keymode);
            }
            else externalLink.InternalAction = null;
            externalLink.Alpha = externalLink.Link == null ? 0 : 1;
        }

        private partial class OmsProfileTitle : OverlayTitle
        {
            public OmsProfileTitle()
            {
                Title = "个人资料";
                Icon = OsuIcon.Player;
            }
        }
    }
}
