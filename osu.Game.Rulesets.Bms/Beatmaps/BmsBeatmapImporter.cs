// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Localisation;
using osu.Game.Overlays.Notifications;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    public class BmsBeatmapImporter : ICanAcceptFiles, IPostNotifications
    {
        private readonly BmsArchiveReader archiveReader = new BmsArchiveReader();
        private readonly BmsFolderImporter folderImporter;
        private readonly Storage storage;
        private readonly ManagedLibraryScanner? libraries;

        public Action<IReadOnlyList<BmsKeymodeReportEntry>, IDisposable?>? ReportKeymodes { get; init; }
        private Action<Notification>? postNotification;

        public IEnumerable<string> HandledExtensions => BmsImportExtensions.SupportedImportExtensions;

        public Action<Notification>? PostNotification
        {
            set => postNotification = value;
        }

        public BmsBeatmapImporter(Storage storage, RealmAccess realm, ManagedLibraryScanner? libraries = null)
        {
            this.storage = storage;
            this.libraries = libraries;
            folderImporter = new BmsFolderImporter(storage, realm);
        }

        public Task Import(params string[] paths)
            => Import(paths.Select(path => new ImportTask(path)).ToArray());

        public Task RegisterExternalDirectory(string path, CancellationToken cancellationToken = default)
            => RegisterExternalDirectory(path, path, cancellationToken);

        public Task RegisterExternalDirectory(string path, string rootPath, CancellationToken cancellationToken = default)
            => registerDirectory(path, rootPath, true, cancellationToken);

        public Task RegisterManagedDirectory(string path, CancellationToken cancellationToken = default)
            => registerDirectory(path, path, false, cancellationToken);

        private async Task registerDirectory(string path, string root, bool external, CancellationToken token)
        {
            var review = ReportKeymodes == null ? null : new BmsKeymodeImportReview();
            try
            {
                if (external)
                    await folderImporter.RegisterExternalDirectory(path, root, token, review).ConfigureAwait(false);
                else
                    await folderImporter.RegisterManagedDirectory(path, token, review).ConfigureAwait(false);
            }
            finally
            {
                if (!token.IsCancellationRequested && review?.Issues.Count > 0)
                    ReportKeymodes?.Invoke(review.Issues.Select(issue => new BmsKeymodeReportEntry(path, issue,
                        (mode, ct) => retryRegistered(path, external, new BmsKeymodeImportReview(issue, mode), ct, root))).ToArray(), null);
            }
        }

        private Task retryRegistered(string path, bool external, BmsKeymodeImportReview selection, CancellationToken token, string? registeredRoot = null)
        {
            if (libraries == null)
                throw new InvalidOperationException("The library scanner is unavailable.");

            return libraries.RefreshDirectory(path, ExternalLibraryRootType.BMS, external, token,
                (directory, root, ct) => external ? folderImporter.RegisterExternalDirectory(directory, root, ct, selection)
                                                  : folderImporter.RegisterManagedDirectory(directory, ct, selection), registeredRoot);
        }

        public bool ShouldImportExternalDirectory(string path)
            => folderImporter.ShouldImportExternalDirectory(path);

        public bool ShouldImportExternalDirectory(string path, string rootPath)
            => folderImporter.ShouldImportExternalDirectory(path, rootPath);

        public bool ShouldImportManagedDirectory(string path)
            => folderImporter.ShouldImportManagedDirectory(path);

        public async Task Import(ImportTask[] tasks, ImportParameters parameters = default)
        {
            foreach (var task in tasks)
            {
                var notification = new ProgressNotification
                {
                    Text = "Preparing BMS import...",
                    State = ProgressNotificationState.Active,
                };

                postNotification?.Invoke(notification);

                BmsArchiveReader.PreparedImport? preparedImport = null;
                try
                {
                    preparedImport = await Task.Run(() => archiveReader.Prepare(task, notification.CancellationToken), notification.CancellationToken).ConfigureAwait(false);

                    var imported = new List<Live<BeatmapSetInfo>>();
                    var reported = new List<BmsKeymodeReportEntry>();
                    bool keepStreamExtraction = false;
                    int folderCount = preparedImport.FolderTasks.Count;
                    var skippedBeatmapFiles = new List<string>();
                    var importWarnings = new List<BmsFolderImporter.ImportWarningSummary>();

                    for (int i = 0; i < preparedImport.FolderTasks.Count; i++)
                    {
                        notification.CancellationToken.ThrowIfCancellationRequested();
                        notification.Text = preparedImport.FolderTasks.Count == 1
                            ? "Importing BMS set..."
                            : $"Importing BMS sets ({i + 1} of {preparedImport.FolderTasks.Count})";
                        notification.Progress = (float)i / preparedImport.FolderTasks.Count;

                        try
                        {
                            var review = ReportKeymodes == null ? null : new BmsKeymodeImportReview();
                            var folder = preparedImport.FolderTasks[i];
                            var result = await folderImporter.Import(folder, parameters, notification.CancellationToken, review).ConfigureAwait(false);
                            if (review?.Issues.Count > 0)
                            {
                                keepStreamExtraction |= reportFolderIssues(reported, review, result, preparedImport, folder, task.Path, task.Stream != null, parameters);
                            }

                            if (result.ImportedBeatmapSet != null)
                                imported.Add(result.ImportedBeatmapSet);

                            skippedBeatmapFiles.AddRange(result.SkippedBeatmapFiles);
                            importWarnings.AddRange(result.ImportWarnings);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            Logger.Error(ex, $"Failed to import BMS folder {preparedImport.FolderTasks[i]}", LoggingTarget.Database);
                            skippedBeatmapFiles.AddRange(getBeatmapFilenames(preparedImport.FolderTasks[i]));
                        }

                        notification.Progress = (float)(i + 1) / preparedImport.FolderTasks.Count;
                    }

                    notification.CancellationToken.ThrowIfCancellationRequested();

                    if (reported.Count > 0)
                    {
                        ReportKeymodes!.Invoke(reported, keepStreamExtraction ? preparedImport : null);
                        if (keepStreamExtraction)
                            preparedImport = null; // The report owns this stream-only source until resolved or dismissed.
                    }

                    if (imported.Any() && reported.Count == 0 && preparedImport!.DeleteSourceOnSuccess)
                        task.DeleteFile();

                    if (imported.Count == 0 && reported.Count > 0)
                    {
                        notification.CompletionText = ExternalLibrarySettingsStrings.ArchivePendingKeymodes(reported.Count);
                        notification.State = ProgressNotificationState.Completed;
                        postSkippedFilesWarning(skippedBeatmapFiles);
                        continue;
                    }

                    if (imported.Count == 0)
                    {
                        notification.Text = "BMS import failed! Check logs for more information.";
                        notification.State = ProgressNotificationState.Cancelled;

                        postNotification?.Invoke(new SimpleErrorNotification
                        {
                            Text = "Import failed: no valid BMS files found in archive."
                        });

                        continue;
                    }

                    notification.CompletionText = imported.Count < folderCount
                        ? $"Imported {imported.Count} of {folderCount} BMS sets."
                        : imported.Count == 1
                            ? "Imported 1 BMS set!"
                            : $"Imported {imported.Count} BMS sets!";
                    notification.State = ProgressNotificationState.Completed;

                    postSkippedFilesWarning(skippedBeatmapFiles);
                    postImportWarnings(importWarnings);
                }
                catch (OperationCanceledException)
                {
                    notification.State = ProgressNotificationState.Cancelled;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Failed to import BMS source {task}.", LoggingTarget.Database);
                    notification.State = ProgressNotificationState.Cancelled;
                    postNotification?.Invoke(new SimpleErrorNotification
                    {
                        Text = "Import failed: no valid BMS files found in archive."
                    });
                }
                finally
                {
                    preparedImport?.Dispose();
                }
            }
        }

        private bool reportFolderIssues(List<BmsKeymodeReportEntry> reported, BmsKeymodeImportReview review, BmsFolderImporter.FolderImportResult result,
                                        BmsArchiveReader.PreparedImport preparedImport, ImportTask folder, string sourcePath, bool streamInput, ImportParameters parameters)
        {
            string? managedPath = result.ReusedCopy ? null : result.ImportedBeatmapSet?.PerformRead(set => storage.GetFullPath(set.FilesystemStoragePath!));
            bool usePrepared = preparedImport.CleanupPath == null || streamInput;
            bool keepStreamExtraction = managedPath == null && streamInput;
            string relativeFolder = preparedImport.CleanupPath == null ? "." : Path.GetRelativePath(preparedImport.CleanupPath, folder.Path);
            string reportFolder = preparedImport.CleanupPath == null ? folder.Path
                : relativeFolder == "." ? sourcePath : Path.Combine(sourcePath, relativeFolder);

            foreach (var issue in review.Issues)
            {
                // All entries for this source folder share the first recovered managed copy.
                reported.Add(new BmsKeymodeReportEntry(reportFolder, issue, async (mode, ct) =>
                {
                    var selection = new BmsKeymodeImportReview(issue, mode);
                    if (managedPath != null)
                    {
                        await retryRegistered(managedPath, false, selection, ct).ConfigureAwait(false);
                        return;
                    }

                    using var reopened = usePrepared ? null : await Task.Run(() => archiveReader.Prepare(new ImportTask(sourcePath), ct), ct).ConfigureAwait(false);
                    var source = reopened == null ? folder : reopened.FolderTasks.FirstOrDefault(candidate =>
                        string.Equals(Path.GetRelativePath(reopened.CleanupPath!, candidate.Path), relativeFolder, StringComparison.OrdinalIgnoreCase));
                    if (source == null)
                        throw new InvalidDataException("The song folder in the archive has changed. Import the archive again.");

                    var recovered = await folderImporter.Import(source, parameters, ct, selection).ConfigureAwait(false);
                    managedPath = recovered.ImportedBeatmapSet!.PerformRead(set => storage.GetFullPath(set.FilesystemStoragePath!));
                }));
            }

            return keepStreamExtraction;
        }

        private void postSkippedFilesWarning(IReadOnlyCollection<string> skippedBeatmapFiles)
        {
            if (skippedBeatmapFiles.Count == 0)
                return;

            string[] uniqueFiles = skippedBeatmapFiles.Where(path => !string.IsNullOrWhiteSpace(path))
                                                     .Select(path => Path.GetFileName(path))
                                                     .Distinct(StringComparer.OrdinalIgnoreCase)
                                                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                                                     .ToArray();

            string preview = string.Join(", ", uniqueFiles.Take(5));

            if (uniqueFiles.Length > 5)
                preview += $", and {uniqueFiles.Length - 5} more";

            postNotification?.Invoke(new SimpleNotification
            {
                Icon = FontAwesome.Solid.ExclamationTriangle,
                Text = $"Imported with warnings. Skipped BMS files: {preview}"
            });
        }

        private void postImportWarnings(IReadOnlyCollection<BmsFolderImporter.ImportWarningSummary> importWarnings)
        {
            if (importWarnings.Count == 0)
                return;

            string[] entries = importWarnings.Where(summary => !string.IsNullOrWhiteSpace(summary.BeatmapFile))
                                             .Select(summary => $"{Path.GetFileName(summary.BeatmapFile)} ({summary.WarningCount})")
                                             .Distinct(StringComparer.OrdinalIgnoreCase)
                                             .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                                             .ToArray();

            if (entries.Length == 0)
                return;

            string preview = string.Join(", ", entries.Take(5));

            if (entries.Length > 5)
                preview += $", and {entries.Length - 5} more";

            postNotification?.Invoke(new SimpleNotification
            {
                Icon = FontAwesome.Solid.ExclamationTriangle,
                Text = $"Imported with parser warnings. Charts affected: {preview}"
            });
        }

        private static IEnumerable<string> getBeatmapFilenames(ImportTask task)
        {
            try
            {
                using var reader = task.GetReader();
                return reader.Filenames.Where(BmsImportExtensions.IsBeatmapFile).ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }
    }
}
