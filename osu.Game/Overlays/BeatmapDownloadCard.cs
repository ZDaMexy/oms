// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Threading;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Sprites;
using osu.Game.Beatmaps.Drawables.Cards.Buttons;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Overlays.BeatmapListing;

namespace osu.Game.Overlays
{
    public abstract partial class BeatmapDownloadCard : BeatmapBrowserCard
    {
        private readonly BeatmapDownloadCoverStore covers;
        private readonly Uri? coverUrl;
        private readonly Action<Guid> open;
        private readonly CancellationTokenSource coverCancellation = new CancellationTokenSource();

        [Resolved]
        protected OsuGame Game { get; private set; } = null!;

        protected BeatmapDownloadCard(BeatmapDownloadCoverStore covers, Uri? coverUrl, Action<Guid> open)
        {
            this.covers = covers;
            this.coverUrl = coverUrl;
            this.open = open;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            RebuildCharts();
            RefreshSelection();
            if (coverUrl != null) loadCover(coverUrl);
        }

        private async void loadCover(Uri uri)
        {
            try
            {
                var texture = await covers.GetAsync(uri.AbsoluteUri, coverCancellation.Token).ConfigureAwait(false);
                if (coverCancellation.IsCancellationRequested) return;
                Schedule(() =>
                {
                    if (!IsDisposed) SetCover(texture);
                });
            }
            catch (OperationCanceledException)
            {
            }
        }

        protected abstract void RebuildCharts();
        protected abstract void UpdateDetails();
        protected abstract void UpdateDownload();

        protected void RefreshSelection()
        {
            if (!IsLoaded)
                return;

            UpdateDetails();
            refreshStatus();
        }

        public void Refresh()
        {
            if (IsLoaded)
                refreshStatus();
        }

        private void refreshStatus()
        {
            UpdateDownload();
            UpdateSummaryLayout();
        }

        protected void ShowAvailable(Guid id)
        {
            ProgressBar.Alpha = 0;
            StatusText.Text = BmsDownloadStrings.Available;
            ActionButton.ButtonIcon = FontAwesome.Solid.Play;
            ActionButton.TooltipText = BmsDownloadStrings.Open;
            ActionButton.Action = () => open(id);
        }

        protected void ShowTransfer(Action cancel, long bytes, long? total, bool queued, bool importing)
        {
            StatusText.Text = queued ? BmsDownloadStrings.Queued
                : importing ? BmsDownloadStrings.Importing
                : total > 0 ? BmsDownloadStrings.DownloadProgress((int)Math.Clamp(100.0 * bytes / total.Value, 0, 100))
                : BmsDownloadStrings.Downloading;
            ProgressState.Value = importing ? DownloadState.Importing : DownloadState.Downloading;
            Progress.Value = importing ? 1 : total > 0 ? Math.Clamp((double)bytes / total.Value, 0, 1) : 0;
            ProgressBar.Alpha = 1;
            ActionButton.ButtonIcon = FontAwesome.Solid.Times;
            ActionButton.TooltipText = BmsDownloadStrings.Cancel;
            ActionButton.Action = cancel;
        }

        protected void ShowDownload(Action? start, bool retry)
        {
            ProgressBar.Alpha = 0;
            ActionButton.ButtonIcon = retry ? FontAwesome.Solid.RedoAlt : FontAwesome.Solid.Download;
            ActionButton.TooltipText = retry ? BmsDownloadStrings.Retry : BmsDownloadStrings.Download;
            ActionButton.Action = start;
        }

        protected override void Dispose(bool isDisposing)
        {
            coverCancellation.Cancel();
            coverCancellation.Dispose();
            base.Dispose(isDisposing);
        }
    }

    public partial class BeatmapDownloadCardButton : BeatmapCardIconButton
    {
        private IconUsage buttonIcon;

        public IconUsage ButtonIcon
        {
            get => buttonIcon;
            set
            {
                buttonIcon = value;
                if (IsLoaded) Icon.Icon = value;
            }
        }

        public BeatmapDownloadCardButton(IconUsage icon) => buttonIcon = icon;

        [BackgroundDependencyLoader]
        private void load() => Icon.Icon = buttonIcon;
    }
}
