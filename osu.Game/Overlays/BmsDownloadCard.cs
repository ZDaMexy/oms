// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.Bms;
using osu.Game.Rulesets;
using osuTK;

namespace osu.Game.Overlays
{
    public partial class BmsDownloadCard : BeatmapDownloadCard
    {
        private readonly BmsDownloadManager downloads;
        private readonly Func<string, Guid?> findLocal;
        private BmsDownloadChart selected;

        public BmsDownloadPackage Package { get; private set; }
        public string SelectedMd5 => selected.Md5;

        public BmsDownloadCard(BmsDownloadPackage package, BmsDownloadManager downloads, BeatmapDownloadCoverStore covers,
                               Func<string, Guid?> findLocal, Action<Guid> open)
            : base(covers, package.CoverUrl, open)
        {
            Package = package;
            // The browser retains unknown key counts alongside matches. Keep source order and prefer a confirmed match.
            selected = package.Charts.FirstOrDefault(chart => chart.BrowseKeyCount.HasValue && !isUnsupported(chart))
                       ?? package.Charts.FirstOrDefault(chart => !isUnsupported(chart))
                       ?? package.Charts[0];
            this.downloads = downloads;
            this.findLocal = findLocal;
        }

        public void SelectChart(string md5)
        {
            selected = Package.Charts.Single(c => c.Md5 == md5);
            RefreshSelection();
        }

        public void Merge(BmsDownloadPackage incoming)
        {
            Package = Package with { Charts = Package.Charts.Concat(incoming.Charts).DistinctBy(c => c.Md5).ToArray() };
            if (IsLoaded)
            {
                RebuildCharts();
                RefreshSelection();
            }
        }

        protected override void RebuildCharts()
        {
            ChartList.Clear();
            var ambiguous = Package.Charts.GroupBy(c => (c.Title, c.DifficultyName, c.KeyCount, c.BrowseKeyCount, c.Level))
                                   .Where(group => group.Count() > 1).SelectMany(group => group).ToHashSet();
            foreach (var chart in Package.Charts)
                ChartList.Add(new BmsDownloadChartRow(chart, ambiguous.Contains(chart)) { Action = () => SelectChart(chart.Md5) });
        }

        protected override void UpdateDetails()
        {
            TitleText.Text = Package.Name;
            ArtistText.Text = Package.Charts[0].Artist;
            var details = GetChartDetails(selected);
            SelectedText.Text = details == string.Empty ? selected.DifficultyName : details;
            DifficultyText.Text = LocalisableString.Interpolate($"BMS · {BmsDownloadStrings.MatchingChartsCount(Package.Charts.Count)}");
            ExtraText.Text = Package.Size.HasValue
                ? LocalisableString.Interpolate($"{selected.Title} · {Package.Size.Value / 1048576.0:0.##} MiB") : selected.Title;
            TooltipText = LocalisableString.Interpolate($"{Package.Name}\n{selected.Title}\n{selected.Artist}\n{details}\n{BmsDownloadStrings.MatchingChartsCount(Package.Charts.Count)}\nMD5 · {selected.Md5}");
            ExternalButton.Alpha = selected.PreviewUrl == null ? 0 : 1;
            ExternalButton.Action = selected.PreviewUrl is { } preview ? () => Game.OpenUrlExternally(preview.AbsoluteUri) : null;
            foreach (var row in ChartList.OfType<BmsDownloadChartRow>())
                row.SetSelected(row.Chart.Md5 == selected.Md5);
        }

        protected override void UpdateDownload()
        {
            if (findLocal(selected.Md5) is Guid local)
            {
                ShowAvailable(local);
                return;
            }

            var task = downloads.GetTask(Package.Key);
            var progress = task?.Progress;
            if (progress?.State is BmsDownloadState.Queued or BmsDownloadState.Downloading or BmsDownloadState.Importing)
            {
                ShowTransfer(task!.Cancel, progress.Bytes, progress.TotalBytes,
                    queued: progress.State == BmsDownloadState.Queued, importing: progress.State == BmsDownloadState.Importing);
                return;
            }

            bool unsupported = isUnsupported(selected);
            StatusText.Text = unsupported ? BmsDownloadStrings.UnsupportedChart : !Package.CanDownload ? BmsDownloadStrings.NoPackage : progress?.State switch
            {
                BmsDownloadState.Failed => BmsDownloadStrings.Failure(progress.Failure),
                BmsDownloadState.Cancelled => BmsDownloadStrings.Cancelled,
                _ => string.Empty,
            };
            ShowDownload(Package.CanDownload && !unsupported ? () => downloads.Download(Package, selected.Md5) : null, retry: task != null);
        }

        private static bool isUnsupported(BmsDownloadChart chart) =>
            chart.KeyCount.HasValue && OmsPlayModeExtensions.FromBmsKeyCount(chart.KeyCount.Value) == null
                                    || string.Equals(Path.GetExtension(chart.FileName), ".bmson", StringComparison.OrdinalIgnoreCase);

        internal static LocalisableString GetChartDetails(BmsDownloadChart chart)
        {
            var parts = new List<object>();
            if (chart.DifficultyName.Length > 0 && chart.DifficultyName != chart.Title)
                parts.Add(chart.DifficultyName);
            if (chart.KeyCount is int reportedKeys)
                parts.Add($"{reportedKeys}K");
            else if (chart.BrowseKeyCount == null)
                parts.Add(BmsDownloadStrings.UnknownKeys);

            if (chart.BrowseKeyCount != chart.KeyCount)
                parts.Add(OmsPlayMode.Pms9K.DisplayName());
            if (!string.IsNullOrEmpty(chart.Level))
                parts.Add(BmsDownloadStrings.AuthorLevel(chart.Level));
            return LocalisableString.Interpolate(FormattableStringFactory.Create(string.Join(" · ", parts.Select((_, i) => $"{{{i}}}")), parts.ToArray()));
        }
    }

    public partial class BmsDownloadChartRow : OsuAnimatedButton
    {
        public readonly BmsDownloadChart Chart;
        private readonly Box selection;

        public BmsDownloadChartRow(BmsDownloadChart chart, bool showIdentity)
        {
            Chart = chart;
            RelativeSizeAxes = Axes.X;
            Height = 26;
            var label = LocalisableString.Interpolate($"{chart.Title} {BmsDownloadCard.GetChartDetails(chart)}");
            TooltipText = showIdentity ? LocalisableString.Interpolate($"{label}\nMD5 · {chart.Md5}") : label;
            AddRange(new Drawable[]
            {
                selection = new Box { RelativeSizeAxes = Axes.Both, Alpha = 0 },
                new SpriteIcon { Icon = OsuIcon.Beatmap, Size = new Vector2(16), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft, X = 4 },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Left = 26, Right = 6 },
                    Child = new TruncatingSpriteText
                    {
                        RelativeSizeAxes = Axes.X,
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Text = showIdentity ? LocalisableString.Interpolate($"{chart.Md5[..8]}… · {label}") : label,
                        Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                    },
                },
            });
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colour) => selection.Colour = colour.Highlight1.Opacity(0.2f);

        public void SetSelected(bool selected) => selection.Alpha = selected ? 1 : 0;
    }
}
