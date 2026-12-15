// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class ExternalLibrarySettingsStrings
    {
        private const string prefix = @"osu.Game.Localisation.ExternalLibrarySettings";

        /// <summary>
        /// "External Library"
        /// </summary>
        public static LocalisableString ExternalLibraryHeader => new TranslatableString(getKey(@"external_library_header"), @"External Library");

        /// <summary>
        /// "Internal Library"
        /// </summary>
        public static LocalisableString InternalLibraryHeader => new TranslatableString(getKey(@"internal_library_header"), @"Internal Library");

        /// <summary>
        /// "Select an external beatmap library folder"
        /// </summary>
        public static LocalisableString SelectExternalLibraryFolder => new TranslatableString(getKey(@"select_external_library_folder"), @"Select an external beatmap library folder");

        /// <summary>
        /// "Add BMS Library Folder"
        /// </summary>
        public static LocalisableString AddBmsLibraryFolder => new TranslatableString(getKey(@"add_bms_library_folder"), @"Add BMS Library Folder");

        /// <summary>
        /// "Add Mania Library Folder"
        /// </summary>
        public static LocalisableString AddManiaLibraryFolder => new TranslatableString(getKey(@"add_mania_library_folder"), @"Add Mania Library Folder");

        /// <summary>
        /// "Scan All Libraries"
        /// </summary>
        public static LocalisableString ScanAllLibraries => new TranslatableString(getKey(@"scan_all_libraries"), @"Scan All Libraries");

        /// <summary>
        /// "Scan External Libraries"
        /// </summary>
        public static LocalisableString ScanExternalLibraries => new TranslatableString(getKey(@"scan_external_libraries"), @"Scan External Libraries");

        /// <summary>
        /// "Scan External Libraries (Rebuild)"
        /// </summary>
        public static LocalisableString ScanExternalLibrariesRebuild => new TranslatableString(getKey(@"scan_external_libraries_rebuild"), @"Scan External Libraries (Rebuild)");

        /// <summary>
        /// "Scan External Libraries (Incremental)"
        /// </summary>
        public static LocalisableString ScanExternalLibrariesIncremental => new TranslatableString(getKey(@"scan_external_libraries_incremental"), @"Scan External Libraries (Incremental)");

        /// <summary>
        /// "Scan Internal Libraries"
        /// </summary>
        public static LocalisableString ScanInternalLibraries => new TranslatableString(getKey(@"scan_internal_libraries"), @"Scan Internal Libraries");

        /// <summary>
        /// "Scan Internal Libraries (Rebuild)"
        /// </summary>
        public static LocalisableString ScanInternalLibrariesRebuild => new TranslatableString(getKey(@"scan_internal_libraries_rebuild"), @"Scan Internal Libraries (Rebuild)");

        /// <summary>
        /// "Scan Internal Libraries (Incremental)"
        /// </summary>
        public static LocalisableString ScanInternalLibrariesIncremental => new TranslatableString(getKey(@"scan_internal_libraries_incremental"), @"Scan Internal Libraries (Incremental)");

        /// <summary>
        /// "Added {0} library: {1}"
        /// </summary>
        public static LocalisableString AddedLibrary(string type, string path) => new TranslatableString(getKey(@"added_library"), @"Added {0} library: {1}", type, path);

        /// <summary>
        /// "This folder is already registered or overlaps a registered parent or subfolder."
        /// </summary>
        public static LocalisableString FolderAlreadyRegistered => new TranslatableString(getKey(@"folder_already_registered"), @"This folder is already registered or overlaps a registered parent or subfolder.");

        /// <summary>
        /// "Directory not found: {0}"
        /// </summary>
        public static LocalisableString DirectoryNotFound(string path) => new TranslatableString(getKey(@"directory_not_found"), @"Directory not found: {0}", path);

        /// <summary>
        /// "Could not read library-roots.json. Restore the file or its read permissions, then restart OMS."
        /// </summary>
        public static LocalisableString LibraryConfigUnreadable => new TranslatableString(getKey(@"library_config_unreadable"), @"Could not read library-roots.json. Restore the file or its read permissions, then restart OMS.");

        /// <summary>
        /// "The library list was not changed. Check write access to library-roots.json and free disk space, then try again."
        /// </summary>
        public static LocalisableString LibraryConfigWriteFailed => new TranslatableString(getKey(@"library_config_write_failed"), @"The library list was not changed. Check write access to library-roots.json and free disk space, then try again.");

        /// <summary>
        /// "Cannot read this library. Check permissions and choose a folder without directory links."
        /// </summary>
        public static LocalisableString LibraryFolderUnreadable => new TranslatableString(getKey(@"library_folder_unreadable"), @"Cannot read this library. Check permissions and choose a folder without directory links.");

        /// <summary>
        /// "Scanning external libraries..."
        /// </summary>
        public static LocalisableString ScanningExternalLibraries => new TranslatableString(getKey(@"scanning_external_libraries"), @"Scanning external libraries...");

        /// <summary>
        /// "Scanning external libraries (rebuild)..."
        /// </summary>
        public static LocalisableString ScanningExternalLibrariesRebuild => new TranslatableString(getKey(@"scanning_external_libraries_rebuild"), @"Scanning external libraries (rebuild)...");

        /// <summary>
        /// "Scanning external libraries (incremental)..."
        /// </summary>
        public static LocalisableString ScanningExternalLibrariesIncremental => new TranslatableString(getKey(@"scanning_external_libraries_incremental"), @"Scanning external libraries (incremental)...");

        /// <summary>
        /// "Scanning internal libraries..."
        /// </summary>
        public static LocalisableString ScanningInternalLibraries => new TranslatableString(getKey(@"scanning_internal_libraries"), @"Scanning internal libraries...");

        /// <summary>
        /// "Scanning internal libraries (rebuild)..."
        /// </summary>
        public static LocalisableString ScanningInternalLibrariesRebuild => new TranslatableString(getKey(@"scanning_internal_libraries_rebuild"), @"Scanning internal libraries (rebuild)...");

        /// <summary>
        /// "Scanning internal libraries (incremental)..."
        /// </summary>
        public static LocalisableString ScanningInternalLibrariesIncremental => new TranslatableString(getKey(@"scanning_internal_libraries_incremental"), @"Scanning internal libraries (incremental)...");

        /// <summary>
        /// "Scanning: {0} ({1}/{2})"
        /// </summary>
        public static LocalisableString ScanningProgress(string name, int index, int total) => new TranslatableString(getKey(@"scanning_progress"), @"Scanning: {0} ({1}/{2})", name, index, total);

        /// <summary>
        /// "Scanning {0} ({1}/{2}) · {3} folders · {4} indexed, {5} skipped, {6} errors"
        /// </summary>
        public static LocalisableString ScanningRootProgress(string name, int index, int total, int directories, int imported, int skipped, int errors)
            => new TranslatableString(getKey(@"scanning_root_progress"), @"Scanning {0} ({1}/{2}) · {3} folders · {4} indexed, {5} skipped, {6} errors", name, index, total, directories, imported, skipped, errors);

        /// <summary>
        /// "Scanning {0} ({1}/{2}) · {3} ({4}/{5}) · {6} indexed, {7} skipped, {8} errors"
        /// </summary>
        public static LocalisableString ScanningDirectoryProgress(string rootName, int rootIndex, int totalRoots, string directoryName, int directoryIndex, int totalDirectories,
                                                                  int imported, int skipped, int errors)
            => new TranslatableString(getKey(@"scanning_directory_progress"), @"Scanning {0} ({1}/{2}) · {3} ({4}/{5}) · {6} indexed, {7} skipped, {8} errors",
                rootName, rootIndex, totalRoots, directoryName, directoryIndex, totalDirectories, imported, skipped, errors);

        /// <summary>
        /// "Scan complete: {0} indexed, {1} skipped, {2} errors"
        /// </summary>
        public static LocalisableString ScanComplete(int imported, int skipped, int errors) => new TranslatableString(getKey(@"scan_complete"), @"Scan complete: {0} indexed, {1} skipped, {2} errors", imported, skipped, errors);

        /// <summary>
        /// "First error in “{0}”. Click to locate the scan log."
        /// </summary>
        public static LocalisableString LocateScanLog(string folder) => new TranslatableString(getKey(@"locate_scan_log"), @"First error in “{0}”. Click to locate the scan log.", folder);

        /// <summary>
        /// "Remove"
        /// </summary>
        public static LocalisableString Remove => new TranslatableString(getKey(@"remove"), @"Remove");

        /// <summary>
        /// "(disabled)"
        /// </summary>
        public static LocalisableString DisabledLabel => new TranslatableString(getKey(@"disabled_label"), @"(disabled)");

        /// <summary>
        /// "— path not found"
        /// </summary>
        public static LocalisableString PathNotFound => new TranslatableString(getKey(@"path_not_found"), @"— path not found");

        /// <summary>
        /// "— last scan: {0}"
        /// </summary>
        public static LocalisableString LastScan(string time) => new TranslatableString(getKey(@"last_scan"), @"— last scan: {0}", time);

        /// <summary>
        /// "— never scanned"
        /// </summary>
        public static LocalisableString NeverScanned => new TranslatableString(getKey(@"never_scanned"), @"— never scanned");

        /// <summary>
        /// "Scan this library"
        /// </summary>
        public static LocalisableString ScanRoot => new TranslatableString(getKey(@"scan_root"), @"Scan this library");

        /// <summary>
        /// "Refresh this song folder"
        /// </summary>
        public static LocalisableString RefreshDirectory => new TranslatableString(getKey(@"refresh_directory"), @"Refresh this song folder");

        /// <summary>
        /// "{0} BMS charts need a key mode. Open the import report to review them."
        /// </summary>
        public static LocalisableString PendingKeymodes(int count) => new TranslatableString(getKey(@"pending_keymodes"), @"{0} BMS charts need a key mode. Open the import report to review them.", count);

        /// <summary>
        /// "Previous page"
        /// </summary>
        public static LocalisableString PreviousPage => new TranslatableString(getKey(@"previous_page"), @"Previous page");

        /// <summary>
        /// "Next page"
        /// </summary>
        public static LocalisableString NextPage => new TranslatableString(getKey(@"next_page"), @"Next page");

        /// <summary>
        /// "Close report"
        /// </summary>
        public static LocalisableString CloseReport => new TranslatableString(getKey(@"close_report"), @"Close report");

        /// <summary>
        /// "BMS import report ({0}/{1})"
        /// </summary>
        public static LocalisableString KeymodeReportPage(int page, int total) => new TranslatableString(getKey(@"keymode_report_page"), @"BMS import report ({0}/{1})", page, total);

        /// <summary>
        /// "Choose a chart to confirm its key mode. Other supported charts import automatically."
        /// </summary>
        public static LocalisableString KeymodeReportHelp => new TranslatableString(getKey(@"keymode_report_help"), @"Choose a chart to confirm its key mode. Other supported charts import automatically.");

        /// <summary>
        /// "The lanes used in this chart allow several key modes. Choose the mode specified by the chart author."
        /// </summary>
        public static LocalisableString KeymodeHelp => new TranslatableString(getKey(@"keymode_help"), @"The lanes used in this chart allow several key modes. Choose the mode specified by the chart author.");

        /// <summary>
        /// "Return to notifications"
        /// </summary>
        public static LocalisableString ReturnToNotifications => new TranslatableString(getKey(@"return_to_notifications"), @"Return to notifications");

        /// <summary>
        /// "A chart is being imported. Wait for it to finish before choosing another."
        /// </summary>
        public static LocalisableString RetryInProgress => new TranslatableString(getKey(@"retry_in_progress"), @"A chart is being imported. Wait for it to finish before choosing another.");

        /// <summary>
        /// "Imported {0}"
        /// </summary>
        public static LocalisableString ImportedChart(string filename) => new TranslatableString(getKey(@"imported_chart"), @"Imported {0}", filename);

        /// <summary>
        /// "Could not import {0}: {1}"
        /// </summary>
        public static LocalisableString ChartImportFailed(string filename, string error) => new TranslatableString(getKey(@"chart_import_failed"), @"Could not import {0}: {1}", filename, error);

        /// <summary>
        /// "Archive read. {0} charts need a key mode."
        /// </summary>
        public static LocalisableString ArchivePendingKeymodes(int count) => new TranslatableString(getKey(@"archive_pending_keymodes"), @"Archive read. {0} charts need a key mode.", count);

        /// <summary>
        /// "Refreshed {0}"
        /// </summary>
        public static LocalisableString RefreshedDirectory(string folder) => new TranslatableString(getKey(@"refreshed_directory"), @"Refreshed {0}", folder);

        /// <summary>
        /// "Could not refresh {0}: {1}"
        /// </summary>
        public static LocalisableString RefreshDirectoryFailed(string folder, string error) => new TranslatableString(getKey(@"refresh_directory_failed"), @"Could not refresh {0}: {1}", folder, error);

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
