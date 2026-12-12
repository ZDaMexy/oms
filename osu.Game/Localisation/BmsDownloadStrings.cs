// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Localisation;
using osu.Game.Online;

namespace osu.Game.Localisation
{
    public static class BmsDownloadStrings
    {
        private static LocalisableString text(string key, string fallback, params object[] args) => new TranslatableString("osu.Game.Localisation.BmsDownload:" + key, fallback, args);

        public static LocalisableString Title => text("title", "Browse BMS");
        public static LocalisableString Description => text("description", "Find BMS charts, download and play.");
        public static LocalisableString Search => text("search", "Search title, artist or chart");
        public static LocalisableString SearchNow => text("search_now", "Search");
        public static LocalisableString AllTables => text("all_tables", "All difficulty tables");
        public static LocalisableString Source => text("source", "Download source");
        public static LocalisableString Table => text("table", "Difficulty table");
        public static LocalisableString TableLevel => text("table_level", "Table level");
        public static LocalisableString SelectTable => text("select_table", "Choose a table first");
        public static LocalisableString AllLevels => text("all_levels", "All levels");
        public static LocalisableString Ungraded => text("ungraded", "Ungraded");
        public static LocalisableString LevelsLoading => text("levels_loading", "Reading table levels…");
        public static LocalisableString LevelsFailed => text("levels_failed", "Could not read levels. Click Search to retry.");
        public static LocalisableString Download => text("download", "Download");
        public static LocalisableString Cancel => text("cancel", "Cancel");
        public static LocalisableString Retry => text("retry", "Retry");
        public static LocalisableString Open => text("open", "Open in song select");
        public static LocalisableString Expand => text("expand", "Charts");
        public static LocalisableString Queued => text("queued", "Queued");
        public static LocalisableString Downloading => text("downloading", "Downloading");
        public static LocalisableString DownloadProgress(int percent) => text("download_progress", "Downloading {0}%", percent);
        public static LocalisableString ChartsCount(int count) => text("charts_count", "{0} charts", count);
        public static LocalisableString MatchingChartsCount(int count) => text("matching_charts_count", "{0} matching charts", count);
        public static LocalisableString CreatedBy(string creator) => text("created_by", "mapped by {0}", creator);
        public static LocalisableString OriginalIds(int set, int chart) => text("original_ids", "Original set #{0} · chart #{1}", set, chart);
        public static LocalisableString SourceOrder => text("source_order", "Sort order: source default");
        public static LocalisableString AuthorLevel(string level) => text("author_level", "Author level {0}", level);
        public static LocalisableString Importing => text("importing", "Adding to library");
        public static LocalisableString Available => text("available", "Ready to play");
        public static LocalisableString Cancelled => text("cancelled", "Cancelled");

        public static LocalisableString ManiaFailure(BeatmapDownloadFailure reason) => reason == BeatmapDownloadFailure.Source
            ? text("sayobot_failed", "Sayobot could not provide this package. Please retry later.")
            : Failure(reason);

        public static LocalisableString Failure(BeatmapDownloadFailure reason) => reason switch
        {
            BeatmapDownloadFailure.Timeout => text("timeout", "Download timed out. Retry when the connection is stable."),
            BeatmapDownloadFailure.TooLarge => text("too_large", "This package exceeds the size limit. Choose a smaller package."),
            BeatmapDownloadFailure.Incomplete => text("incomplete", "The download was incomplete. Retry the download."),
            BeatmapDownloadFailure.Source => text("source_failed", "The source could not provide this package. Retry later or choose another source."),
            BeatmapDownloadFailure.MissingPackage => text("missing_package", "The source no longer has this package. Choose another package."),
            BeatmapDownloadFailure.Transfer => text("transfer_failed", "Download interrupted. Check the connection and available disk space before retrying."),
            BeatmapDownloadFailure.Access => text("access_failed", "Cannot access the data folder. Check read and write permissions before retrying."),
            BeatmapDownloadFailure.InvalidPackage => text("invalid_package", "Import failed. Choose a valid package containing the selected chart."),
            BeatmapDownloadFailure.ImportStorage => text("import_storage", "Import failed while reading or writing files. Check disk space and file access."),
            _ => Failed,
        };

        public static LocalisableString Failed => text("failed", "Download or import failed. Please retry.");
        public static LocalisableString NoPackage => text("no_package", "No package available from this source");
        public static LocalisableString UnsupportedChart => text("unsupported_chart", "This chart format or key count is not supported yet");
        public static LocalisableString UnknownKeys => text("unknown_keys", "Key count unknown");
        public static LocalisableString NoResults => text("no_results", "No matching charts found.");
        public static LocalisableString NoResultsOnPage => text("no_results_on_page", "No matching charts on this page. Load more to continue.");
        public static LocalisableString SearchFailed => text("search_failed", "Could not load this source. Please retry.");
        public static LocalisableString SearchFailedWithAlternative => text("search_failed_with_alternative", "Could not load this source. Retry or select another source above.");
        public static LocalisableString TableFailed => text("table_failed", "Tables unavailable. Click Search to retry.");
        public static LocalisableString MissingTable => text("missing_table", "Table missing. Click Search to retry.");
        public static LocalisableString MissingLevel => text("missing_level", "Level missing. Click Search to retry.");
        public static LocalisableString ClearMissingFilter => text("clear_missing_filter", "Clear unavailable filter");
        public static LocalisableString BrowseMore => text("browse_more", "Load more");
        public static LocalisableString OutsideGameplay => text("outside_gameplay", "Open this chart after the current play finishes.");
        public static LocalisableString NoLongerAvailable => text("no_longer_available", "This chart is no longer available in your library.");
        public static LocalisableString ExternalPreview => text("external_preview", "View chart on website");
    }
}
