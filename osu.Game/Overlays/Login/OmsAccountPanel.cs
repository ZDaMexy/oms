// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.IR;
using osu.Game.Overlays.Settings;
using osuTK;

namespace osu.Game.Overlays.Login
{
    public partial class OmsAccountPanel : FillFlowContainer
    {
        public Action? ShowProfile;

        [Resolved]
        private OmsIrService ir { get; set; } = null!;

        private OsuTextFlowContainer status = null!;
        private readonly OmsIrAccount account;
        private const int plays_per_page = 5;
        private SettingsButton nextPage = null!;
        private int page;
        private readonly List<SettingsButton> buttons = new List<SettingsButton>();
        private CancellationTokenSource? operation;

        public OmsAccountPanel(OmsIrAccount account)
        {
            this.account = account;
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Direction = FillDirection.Vertical;
            Spacing = new Vector2(0, SettingsSection.ITEM_SPACING);
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            Children = new Drawable[]
            {
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Padding = new MarginPadding { Horizontal = SettingsPanel.CONTENT_MARGINS },
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(0, SettingsSection.ITEM_SPACING),
                    Children = new Drawable[]
                    {
                        new OsuSpriteText { Text = "已登录", Font = OsuFont.GetFont(size: 18, weight: FontWeight.Bold) },
                        new GridContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = 48,
                            ColumnDimensions = new[] { new Dimension(GridSizeMode.Absolute, 60), new Dimension() },
                            Content = new[] { new Drawable[]
                            {
                                new Container
                                {
                                    Size = new Vector2(48),
                                    Masking = true,
                                    CornerRadius = 4,
                                    Children = new Drawable[]
                                    {
                                        new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background3 },
                                        new SpriteIcon { Icon = OsuIcon.Player, Size = new Vector2(26), Anchor = Anchor.Centre, Origin = Anchor.Centre },
                                    },
                                },
                                new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Vertical,
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                    Children = new Drawable[]
                                    {
                                        new TruncatingSpriteText { RelativeSizeAxes = Axes.X, Text = account.Username, Font = OsuFont.GetFont(size: 20) },
                                        new OsuSpriteText { Text = $"OMS #{account.Id}", Font = OsuFont.GetFont(size: 14) },
                                    },
                                },
                            } },
                        },
                        status = new OsuTextFlowContainer(sprite => sprite.Font = OsuFont.GetFont(size: 14))
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                        },
                    },
                },
                nextPage = new SettingsButton
                {
                    Action = () =>
                    {
                        page++;
                        applyState(ir.State);
                    },
                },
                button("个人资料", () => ShowProfile?.Invoke()),
                button("重试上传", () => run(ir.RetryPendingAsync)),
                button("退出账号", () => run(ir.LogoutAsync)),
            };
            ir.StateChanged += stateChanged;
            applyState(ir.State);
        }

        private SettingsButton button(string label, Action action)
        {
            var result = new SettingsButton { Text = label, Action = action };
            buttons.Add(result);
            return result;
        }

        private void stateChanged(OmsIrState state) => Schedule(() => applyState(ir.State));

        private void applyState(OmsIrState state)
        {
            var lines = new List<string>();
            var plays = ir.GetPendingPlays(account.Id);
            int pages = (plays.Count + plays_per_page - 1) / plays_per_page;
            page = page < pages ? page : 0;
            nextPage.Alpha = pages > 1 ? 1 : 0;
            if (pages > 1)
                nextPage.Text = page + 1 == pages ? "返回第一页" : $"下一页（{page + 1}/{pages}）";
            if (plays.Count > 0)
            {
                lines.Add($"本账号待上传 {plays.Count} 条");
                foreach (var play in plays.Skip(page * plays_per_page).Take(plays_per_page))
                {
                    string when = play.PlayedAt?.ToLocalTime().ToString("MM-dd HH:mm") ?? string.Empty;
                    string reason = play.BlockedReason ?? (play.WaitingForRetry ? "等待重新上传" : "等待上传");
                    lines.Add($"{when} {play.ChartLabel} · {reason}".TrimStart());
                }
            }
            if (state.WaitingOtherAccountCount > 0)
                lines.Add($"其他账号有 {state.WaitingOtherAccountCount} 条待上传成绩，请登录原账号重试。");
            if (state.Message.Length > 0)
                lines.Add(state.Message);
            status.Text = string.Join("\n", lines);
        }

        private async void run(Func<CancellationToken, Task> action)
        {
            if (operation != null)
                return;
            var cancellation = operation = new CancellationTokenSource();
            foreach (var item in buttons)
                item.Enabled.Value = false;
            try
            {
                await action(cancellation.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
            catch (OmsIrException exception)
            {
                Schedule(() => { if (!cancellation.IsCancellationRequested) status.Text = exception.Message; });
            }
            finally
            {
                Schedule(() =>
                {
                    if (ReferenceEquals(operation, cancellation))
                    {
                        operation = null;
                        foreach (var item in buttons)
                            item.Enabled.Value = true;
                    }
                    cancellation.Dispose();
                });
            }
        }

        public void CancelAccountOperation()
        {
            operation?.Cancel();
            operation = null;
            foreach (var item in buttons)
                item.Enabled.Value = true;
        }

        protected override void Dispose(bool isDisposing)
        {
            if (ir != null)
                ir.StateChanged -= stateChanged;
            CancelAccountOperation();
            base.Dispose(isDisposing);
        }
    }
}
