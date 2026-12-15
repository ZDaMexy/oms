// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.Bms;
using osu.Game.Overlays.BeatmapListing;
using osu.Game.Rulesets;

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
            RefreshCharts();
        }

        // The card displays the pack title and the chosen difficulty. Two rows can have the same
        // difficulty even if their full song titles differ.
        private static (string Name, int? Keys, int? BrowseKeys, string? Level) difficultyKey(BmsDownloadChart chart)
            => (chart.DifficultyName.Length == 0 ? chart.Title : chart.DifficultyName, chart.KeyCount, chart.BrowseKeyCount, chart.Level);

        protected override void AddChartRows()
        {
            var ambiguous = Package.Charts.GroupBy(difficultyKey)
                                   .Where(group => group.Count() > 1).SelectMany(group => group).ToHashSet();
            foreach (var chart in Package.Charts)
                ChartList.Add(new BmsDownloadChartRow(chart, ambiguous.Contains(chart)) { Action = () => SelectChart(chart.Md5) });
        }

        protected override void UpdateDetails()
        {
            TitleText.Text = Package.Name;
            ArtistText.Text = selected.Artist;
            var details = GetChartDetails(selected);
            var key = difficultyKey(selected);
            var label = key.Name == selected.Title ? LocalisableString.Interpolate($"{selected.Title} · {details}") : details;
            SelectedText.Text = Package.Charts.Any(c => c.Md5 != selected.Md5 && difficultyKey(c) == key)
                ? LocalisableString.Interpolate($"{selected.Md5[..8]}… · {label}") : label;
            DifficultyText.Text = LocalisableString.Interpolate($"BMS · {BmsDownloadStrings.MatchingChartsCount(Package.Charts.Count)}");
            ExtraText.Text = Package.Size.HasValue
                ? LocalisableString.Interpolate($"{selected.Title} · {Package.Size.Value / 1048576.0:0.##} MiB") : selected.Title;
            TooltipText = LocalisableString.Interpolate($"{Package.Name}\n{selected.Title}\n{selected.Artist}\n{details}\n{BmsDownloadStrings.MatchingChartsCount(Package.Charts.Count)}\nMD5 · {selected.Md5}");
            ExternalButton.Alpha = selected.PreviewUrl == null ? 0 : 1;
            ExternalButton.Action = selected.PreviewUrl is { } preview ? () => Game.OpenUrlExternally(preview.AbsoluteUri) : null;
            foreach (var row in ChartList.OfType<BmsDownloadChartRow>())
                row.Selected = row.Chart.Md5 == selected.Md5;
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

    public partial class BmsDownloadChartRow : BeatmapBrowserDifficultyRow
    {
        public readonly BmsDownloadChart Chart;
        public override IEnumerable<LocalisableString> FilterTerms => new LocalisableString[] { Label.Text, Chart.Artist, Chart.FileName ?? string.Empty };

        public BmsDownloadChartRow(BmsDownloadChart chart, bool showIdentity)
        {
            Chart = chart;
            var label = LocalisableString.Interpolate($"{chart.Title} {BmsDownloadCard.GetChartDetails(chart)}");
            Label.Text = showIdentity ? LocalisableString.Interpolate($"{chart.Md5[..8]}… · {label}") : label;
            if (chart.Artist.Length > 0)
                label = LocalisableString.Interpolate($"{label}\n{chart.Artist}");
            TooltipText = showIdentity ? LocalisableString.Interpolate($"{label}\nMD5 · {chart.Md5}") : label;
        }
    }
}
