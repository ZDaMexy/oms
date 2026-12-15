// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Globalization;
using System.Linq;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.Sayobot;
using osu.Game.Overlays.BeatmapListing;

namespace osu.Game.Overlays
{
    public partial class ManiaDownloadCard : BeatmapDownloadCard
    {
        private readonly ManiaDownloadManager downloads;
        private readonly Func<int, Guid?> findLocal;
        private SayobotBeatmap selected;

        public SayobotBeatmapSet Set { get; private set; }
        public int SelectedBeatmapId => selected.Id;

        public ManiaDownloadCard(SayobotBeatmapSet set, ManiaDownloadManager downloads, BeatmapDownloadCoverStore covers, Func<int, Guid?> findLocal, Action<Guid> open)
            : base(covers, set.CoverUrl, open)
        {
            Set = set;
            selected = set.Beatmaps[0];
            this.downloads = downloads;
            this.findLocal = findLocal;
        }

        public void SelectBeatmap(int id)
        {
            selected = Set.Beatmaps.Single(beatmap => beatmap.Id == id);
            RefreshSelection();
        }

        public void Merge(SayobotBeatmapSet incoming)
        {
            Set = Set with { Beatmaps = Set.Beatmaps.Concat(incoming.Beatmaps).DistinctBy(beatmap => beatmap.Id).ToArray() };
            RefreshCharts();
        }

        protected override void AddChartRows()
        {
            foreach (var beatmap in Set.Beatmaps)
                ChartList.Add(new ManiaDownloadDifficultyRow(beatmap) { Action = () => SelectBeatmap(beatmap.Id) });
        }

        protected override void UpdateDetails()
        {
            TitleText.Text = Set.Title;
            ArtistText.Text = Set.Artist;
            CreatorText.Text = BmsDownloadStrings.CreatedBy(Set.Creator);
            string details = GetBeatmapDetails(selected);
            SelectedText.Text = selected.DifficultyName;
            DifficultyText.Text = LocalisableString.Interpolate($"{statusLabel(Set.Status)} · {selected.KeyCount}K · ★{selected.StarRating.ToString("0.##", CultureInfo.InvariantCulture)} · {BmsDownloadStrings.MatchingChartsCount(Set.Beatmaps.Count)}");
            ExtraText.Text = BmsDownloadStrings.OriginalIds(Set.Id, selected.Id);
            TooltipText = LocalisableString.Interpolate($"{Set.Title}\n{Set.Artist}\n{BmsDownloadStrings.CreatedBy(Set.Creator)}\n{details}\n{BmsDownloadStrings.MatchingChartsCount(Set.Beatmaps.Count)}");
            ExternalButton.Alpha = 0;
            foreach (var row in ChartList.OfType<ManiaDownloadDifficultyRow>())
                row.Selected = row.Beatmap.Id == selected.Id;
        }

        protected override void UpdateDownload()
        {
            if (findLocal(selected.Id) is Guid local)
            {
                ShowAvailable(local);
                return;
            }

            var task = downloads.GetTask(Set.Key);
            var progress = task?.Progress;
            if (progress?.State is ManiaDownloadState.Queued or ManiaDownloadState.Downloading or ManiaDownloadState.Importing)
            {
                ShowTransfer(task!.Cancel, progress.Bytes, progress.TotalBytes,
                    queued: progress.State == ManiaDownloadState.Queued, importing: progress.State == ManiaDownloadState.Importing);
                return;
            }

            StatusText.Text = progress?.State switch
            {
                ManiaDownloadState.Failed => BmsDownloadStrings.ManiaFailure(progress.Failure),
                ManiaDownloadState.Cancelled => BmsDownloadStrings.Cancelled,
                _ => string.Empty,
            };
            ShowDownload(() => downloads.Download(Set, selected.Id), retry: task != null);
        }

        internal static string GetBeatmapDetails(SayobotBeatmap beatmap) => $"{beatmap.DifficultyName} · {beatmap.KeyCount}K · ★{beatmap.StarRating.ToString("0.##", CultureInfo.InvariantCulture)}";

        private static LocalisableString statusLabel(int status) => status switch
        {
            -2 => BeatmapDownloadStrings.Graveyard,
            -1 or 0 => BeatmapDownloadStrings.Pending,
            1 => BeatmapDownloadStrings.Ranked,
            2 => BeatmapDownloadStrings.Approved,
            3 => BeatmapDownloadStrings.Qualified,
            4 => BeatmapDownloadStrings.Loved,
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };
    }

    public partial class ManiaDownloadDifficultyRow : BeatmapBrowserDifficultyRow
    {
        public readonly SayobotBeatmap Beatmap;

        public ManiaDownloadDifficultyRow(SayobotBeatmap beatmap)
        {
            Beatmap = beatmap;
            Label.Text = TooltipText = ManiaDownloadCard.GetBeatmapDetails(beatmap);
        }
    }
}
