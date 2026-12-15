// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Logging;
using osu.Game.Beatmaps.Formats;
using osu.Game.Database;

namespace osu.Game.Beatmaps
{
    /// <summary>
    /// Walks registered <see cref="ExternalLibraryRoot"/>s and delegates discovered beatmap directories
    /// to the appropriate ruleset-specific importer.
    /// </summary>
    /// <remarks>
    /// The scanner itself is import-format agnostic; actual import logic is injected as delegates
    /// so that osu.Game does not depend on ruleset assemblies.
    /// </remarks>
    public class ExternalLibraryScanner
    {
        public enum ScanMode
        {
            Rebuild,
            Incremental,
        }

        public readonly struct ScanRootDefinition
        {
            public string Path { get; }

            public ExternalLibraryRootType Type { get; }

            public bool External { get; }

            public ScanRootDefinition(string path, ExternalLibraryRootType type, bool external = true)
            {
                Path = path;
                Type = type;
                External = external;
            }
        }

        private readonly ExternalLibraryConfig config;
        private readonly FilesystemBeatmapIndex? index;
        private readonly SemaphoreSlim scanLock = new SemaphoreSlim(1);

        private enum DirectoryScanClassification
        {
            NotRelevant,
            Candidate,
            Rejected,
        }

        /// <summary>
        /// Registers a BMS folder in place with its library root and cancellation token.
        /// </summary>
        public Func<string, string, CancellationToken, Task>? BmsDirectoryImporter { get; set; }

        /// <summary>
        /// Registers a mania folder in place with its cancellation token.
        /// </summary>
        public Func<string, CancellationToken, Task>? ManiaDirectoryImporter { get; set; }

        public ExternalLibraryScanner(ExternalLibraryConfig config, FilesystemBeatmapIndex? index = null)
        {
            this.config = config;
            this.index = index;
        }

        public async Task RemoveRoot(ExternalLibraryRoot root)
        {
            await scanLock.WaitAsync().ConfigureAwait(false);
            try
            {
                // A queued request belongs to the selected row, even if the same path was added again.
                if (!config.Roots.Contains(root))
                    return;

                if (index == null)
                {
                    config.RemoveRoot(root);
                    return;
                }

                var remainingRoots = config.Roots.Where(r => r != root && r.Type == root.Type).Select(r => r.Path).ToArray();
                index.Unregister(root.Path, root.Type, remainingRoots, () => config.RemoveRoot(root));
            }
            finally
            {
                scanLock.Release();
            }
        }

        /// <summary>
        /// Scan all enabled roots and import discovered beatmap directories.
        /// Returns the total number of directories successfully passed to importers.
        /// </summary>
        public async Task<ScanResult> ScanAllRoots(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
            => await ScanAllRoots(ScanMode.Rebuild, progress, cancellationToken).ConfigureAwait(false);

        /// <summary>
        /// Scan all enabled roots and import discovered beatmap directories using the specified scan mode.
        /// </summary>
        public async Task<ScanResult> ScanAllRoots(ScanMode mode, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default)
        {
            var roots = config.GetEnabledRoots().ToList();
            var total = new ScanResult();

            if (roots.Count == 0)
                progress?.Report(new ScanProgress(string.Empty, 0, 0, null, 0, 0, 0, 0, 0));

            for (int i = 0; i < roots.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = await ScanRoot(new ScanRootDefinition(roots[i].Path, roots[i].Type), i, roots.Count, total,
                    progress, cancellationToken, mode, BmsDirectoryImporter, ManiaDirectoryImporter, registration: roots[i]).ConfigureAwait(false);
                total = total.Include(result);
            }

            return total;
        }

        /// <summary>
        /// Scan a single root and import discovered beatmap directories.
        /// </summary>
        public async Task<ScanResult> ScanRoot(ExternalLibraryRoot root, CancellationToken cancellationToken = default)
            => await ScanRoot(root, ScanMode.Rebuild, cancellationToken).ConfigureAwait(false);

        public async Task<ScanResult> ScanRoot(ExternalLibraryRoot root, ScanMode mode, CancellationToken cancellationToken = default)
            => await ScanRoot(new ScanRootDefinition(root.Path, root.Type), 0, 1, default, null, cancellationToken, mode,
                BmsDirectoryImporter, ManiaDirectoryImporter).ConfigureAwait(false);

        public Task<ScanResult> RescanRegisteredRoot(ExternalLibraryRoot root, IProgress<ScanProgress>? progress, CancellationToken token)
            => ScanRoot(new ScanRootDefinition(root.Path, root.Type), 0, 1, default, progress, token, ScanMode.Rebuild,
                BmsDirectoryImporter, ManiaDirectoryImporter, registration: root);

        internal async Task RefreshDirectory(string path, ExternalLibraryRootType type, bool external, IReadOnlyList<ScanRootDefinition> managedRoots,
                                             Func<string, string, CancellationToken, Task>? managedBmsImporter, Func<string, CancellationToken, Task>? managedManiaImporter,
                                             CancellationToken token, Func<string, string, CancellationToken, Task>? bmsImport, string? registeredRoot)
        {
            await scanLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                // Recheck membership after taking the same lock as unregister. Older configurations can have overlapping roots.
                var roots = external ? config.GetEnabledRoots(type).Select(r => r.Path) : managedRoots.Where(r => r.Type == type).Select(r => r.Path);
                string? original = registeredRoot == null ? null : FilesystemBeatmapIndex.NormalisePath(registeredRoot);
                string? root = roots.Where(r => FilesystemBeatmapIndex.ContainsPath(r, path))
                                    .OrderByDescending(r => string.Equals(FilesystemBeatmapIndex.NormalisePath(r), original, StringComparison.OrdinalIgnoreCase))
                                    .ThenByDescending(r => r.Length)
                                    .FirstOrDefault();
                if (root == null)
                    throw new IOException("The folder is no longer in an enabled library for this ruleset.");

                bool available = checkDirectoryUnderRoot(path, root);
                if (!available || (type == ExternalLibraryRootType.BMS ? classifyBmsDirectory(path) : classifyManiaDirectory(path)) != DirectoryScanClassification.Candidate)
                {
                    token.ThrowIfCancellationRequested();
                    index?.SetDirectoryUnavailable(path, type, external);
                    if (bmsImport != null)
                        throw new InvalidDataException("The BMS song folder no longer contains the chart to import.");
                    return;
                }

                if (type == ExternalLibraryRootType.BMS)
                {
                    var import = bmsImport ?? (external ? BmsDirectoryImporter : managedBmsImporter) ?? throw new InvalidOperationException("The BMS importer is unavailable.");
                    await import(path, root, token).ConfigureAwait(false);
                }
                else
                {
                    var import = (external ? ManiaDirectoryImporter : managedManiaImporter) ?? throw new InvalidOperationException("The osu!mania importer is unavailable.");
                    await import(path, token).ConfigureAwait(false);
                }
            }
            finally
            {
                scanLock.Release();
            }
        }

        private static bool checkDirectoryUnderRoot(string path, string root)
        {
            bool exists = true;
            for (DirectoryInfo? directory = new DirectoryInfo(path); directory != null; directory = directory.Parent)
            {
                try
                {
                    if ((File.GetAttributes(directory.FullName) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException($"Cannot scan the directory link {directory.Name}.");
                }
                catch (IOException e) when (e is DirectoryNotFoundException or FileNotFoundException
                                            && FilesystemBeatmapIndex.ContainsPath(root, directory.FullName)
                                            && !string.Equals(FilesystemBeatmapIndex.NormalisePath(root), directory.FullName, StringComparison.OrdinalIgnoreCase))
                {
                    // Missing children of an online root can be retired. A missing or inaccessible root must retain its history and index.
                    exists = false;
                }
            }
            return exists;
        }

        public async Task<ScanResult> ScanRoots(IEnumerable<ScanRootDefinition> roots, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default,
                                                Func<string, string, CancellationToken, Task>? bmsDirectoryImporter = null, Func<string, CancellationToken, Task>? maniaDirectoryImporter = null)
            => await ScanRoots(roots, ScanMode.Rebuild, progress, cancellationToken, bmsDirectoryImporter, maniaDirectoryImporter).ConfigureAwait(false);

        public async Task<ScanResult> ScanRoots(IEnumerable<ScanRootDefinition> roots, ScanMode mode, IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default,
                                                Func<string, string, CancellationToken, Task>? bmsDirectoryImporter = null, Func<string, CancellationToken, Task>? maniaDirectoryImporter = null)
        {
            var rootList = roots.ToList();
            var total = new ScanResult();

            if (rootList.Count == 0)
                progress?.Report(new ScanProgress(string.Empty, 0, 0, null, 0, 0, 0, 0, 0));

            for (int i = 0; i < rootList.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = await ScanRoot(rootList[i], i, rootList.Count, total,
                    progress, cancellationToken, mode, bmsDirectoryImporter ?? BmsDirectoryImporter, maniaDirectoryImporter ?? ManiaDirectoryImporter).ConfigureAwait(false);
                total = total.Include(result);
            }

            return total;
        }

        private async Task<ScanResult> ScanRoot(ScanRootDefinition root, int rootIndex, int totalRoots, ScanResult previous,
                                                IProgress<ScanProgress>? progress, CancellationToken cancellationToken, ScanMode mode,
                                                Func<string, string, CancellationToken, Task>? bmsDirectoryImporter, Func<string, CancellationToken, Task>? maniaDirectoryImporter,
                                                ExternalLibraryRoot? registration = null)
        {
            await scanLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (registration != null && (!registration.Enabled || !config.Roots.Contains(registration)))
                    return default;

                var result = await scanRootCore(root, rootIndex, totalRoots, previous,
                    progress, cancellationToken, mode, bmsDirectoryImporter, maniaDirectoryImporter).ConfigureAwait(false);

                if (registration != null && !config.MarkScanned(registration))
                    return result.Include(new ScanResult(0, 0, 1, root.Path));

                return result;
            }
            finally
            {
                scanLock.Release();
            }
        }

        private async Task<ScanResult> scanRootCore(ScanRootDefinition root, int rootIndex, int totalRoots, ScanResult previous,
                                                  IProgress<ScanProgress>? progress, CancellationToken cancellationToken, ScanMode mode,
                                                  Func<string, string, CancellationToken, Task>? bmsDirectoryImporter, Func<string, CancellationToken, Task>? maniaDirectoryImporter)
        {
            if (!Directory.Exists(root.Path))
            {
                Logger.Log($"External library root not found, skipping: {root.Path}", LoggingTarget.Database, LogLevel.Important);
                progress?.Report(new ScanProgress(root.Path, rootIndex, totalRoots, null, 0, 0, previous.Imported, previous.Skipped, previous.Errors + 1));
                return new ScanResult(0, 0, 1, root.Path);
            }

            try
            {
                // Existing configuration and direct scan calls must obey the same no-directory-links boundary as new roots.
                checkDirectoryUnderRoot(root.Path, root.Path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Logger.Error(ex, $"Failed to inspect library root: {root.Path}", LoggingTarget.Database);
                return new ScanResult(0, 0, 1, root.Path);
            }

            Func<string, CancellationToken, Task>? import = root.Type switch
            {
                ExternalLibraryRootType.BMS when bmsDirectoryImporter != null => (dir, ct) => bmsDirectoryImporter(dir, root.Path, ct),
                ExternalLibraryRootType.Mania => maniaDirectoryImporter,
                _ => null,
            };
            if (import == null)
            {
                Logger.Log($"{root.Type} directory importer not registered; skipping root scan.", LoggingTarget.Database, LogLevel.Important);
                return default;
            }

            return await scanRootDirectories(root, import, rootIndex, totalRoots, previous,
                progress, cancellationToken, mode).ConfigureAwait(false);
        }

        private async Task<ScanResult> scanRootDirectories(ScanRootDefinition root, Func<string, CancellationToken, Task> importer,
                                                           int rootIndex, int totalRoots, ScanResult previous,
                                                           IProgress<ScanProgress>? progress, CancellationToken cancellationToken, ScanMode mode)
        {
            bool bms = root.Type == ExternalLibraryRootType.BMS;
            string rootPath = root.Path;
            string rulesetName = bms ? "BMS" : "mania";
            int imported = 0;
            int skipped = 0;
            int errors;
            string? firstErrorPath;
            string[] directories;
            var timer = Stopwatch.StartNew();

            Logger.Log($"Starting {rulesetName} library {mode} scan: {rootPath}", LoggingTarget.Database);

            try
            {
                (directories, errors, firstErrorPath) = enumerateDirectories(rootPath, rulesetName, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"Failed to enumerate {rulesetName} root: {rootPath}", LoggingTarget.Database);
                progress?.Report(new ScanProgress(rootPath, rootIndex, totalRoots, null, 0, 0, previous.Imported, previous.Skipped, previous.Errors + 1));
                return new ScanResult(0, 0, 1, root.Path);
            }

            long discoveryMilliseconds = timer.ElapsedMilliseconds;

            var existing = mode == ScanMode.Incremental ? index?.ActiveDirectories(rootPath, root.Type, root.External, cancellationToken) : null;
            var present = mode == ScanMode.Rebuild && index != null ? new List<string>() : null;

            progress?.Report(new ScanProgress(rootPath, rootIndex, totalRoots, null, 0, directories.Length,
                previous.Imported, previous.Skipped, previous.Errors + errors));

            for (int i = 0; i < directories.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string dir = directories[i];
                progress?.Report(new ScanProgress(rootPath, rootIndex, totalRoots, dir, i, directories.Length,
                                                  previous.Imported + imported, previous.Skipped + skipped, previous.Errors + errors));

                try
                {
                    switch (bms ? classifyBmsDirectory(dir) : classifyManiaDirectory(dir))
                    {
                        case DirectoryScanClassification.NotRelevant:
                            continue;

                        case DirectoryScanClassification.Rejected:
                            skipped++;
                            continue;
                    }

                    if (existing?.Contains(FilesystemBeatmapIndex.NormalisePath(dir)) == true)
                    {
                        skipped++;
                        continue;
                    }

                    await importer(dir, cancellationToken).ConfigureAwait(false);
                    present?.Add(dir);
                    imported++;
                }
                catch (FilesystemBeatmapIndex.PendingDeletionException)
                {
                    skipped++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Failed to import {rulesetName} directory: {dir}", LoggingTarget.Database);
                    firstErrorPath ??= dir;
                    errors++;
                }
            }

            progress?.Report(new ScanProgress(rootPath, rootIndex, totalRoots, null, directories.Length, directories.Length,
                                              previous.Imported + imported, previous.Skipped + skipped, previous.Errors + errors));

            Logger.Log($"Finished {rulesetName} library {mode} scan: {directories.Length} directories, {imported} imported, {skipped} skipped, {errors} errors; "
                       + $"discovery {discoveryMilliseconds} ms, processing {timer.ElapsedMilliseconds - discoveryMilliseconds} ms. Root: {rootPath}", LoggingTarget.Database);
            cancellationToken.ThrowIfCancellationRequested();
            if (errors == 0 && present != null)
                index!.Reconcile(rootPath, root.Type, root.External, present);

            return new ScanResult(imported, skipped, errors, firstErrorPath);
        }

        private static readonly string[] bms_extensions = { ".bms", ".bme", ".bml", ".pms" };

        private static bool isBmsFile(string path)
        {
            string ext = Path.GetExtension(path);
            return bms_extensions.Any(e => ext.Equals(e, StringComparison.OrdinalIgnoreCase));
        }

        private static bool isManiaOsuFile(string path)
        {
            using var stream = File.OpenRead(path);
            return OsuFileModeDetector.IsMania(stream);
        }

        private static DirectoryScanClassification classifyBmsDirectory(string dir)
            => Directory.EnumerateFiles(dir, "*", SearchOption.TopDirectoryOnly).Any(isBmsFile)
                ? DirectoryScanClassification.Candidate
                : DirectoryScanClassification.NotRelevant;

        private static DirectoryScanClassification classifyManiaDirectory(string dir)
        {
            bool sawOsuFile = false;

            foreach (string file in Directory.EnumerateFiles(dir, "*.osu", SearchOption.TopDirectoryOnly))
            {
                sawOsuFile = true;

                if (isManiaOsuFile(file))
                    return DirectoryScanClassification.Candidate;
            }

            return sawOsuFile ? DirectoryScanClassification.Rejected : DirectoryScanClassification.NotRelevant;
        }

        private static (string[] Directories, int Errors, string? FirstErrorPath) enumerateDirectories(string rootPath, string rulesetName, CancellationToken cancellationToken)
        {
            var directories = new List<string> { rootPath };
            var queue = new Queue<string>();
            int errors = 0;
            string? firstErrorPath = null;

            queue.Enqueue(rootPath);

            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string current = queue.Dequeue();
                string[] children;

                try
                {
                    children = Directory.GetDirectories(current);
                    Array.Sort(children, StringComparer.OrdinalIgnoreCase);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Failed to enumerate {rulesetName} directory: {current}", LoggingTarget.Database);
                    firstErrorPath ??= current;
                    errors++;
                    continue;
                }

                foreach (string child in children)
                {
                    try
                    {
                        if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0)
                        {
                            Logger.Log($"Skipping linked library directory: {child}", LoggingTarget.Database, LogLevel.Important);
                            firstErrorPath ??= child;
                            errors++;
                            continue;
                        }
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                    {
                        Logger.Error(ex, $"Failed to inspect library directory: {child}", LoggingTarget.Database);
                        firstErrorPath ??= child;
                        errors++;
                        continue;
                    }
                    directories.Add(child);
                    queue.Enqueue(child);
                }
            }

            return (directories.ToArray(), errors, firstErrorPath);
        }

        public readonly struct ScanProgress
        {
            public string CurrentRoot { get; }
            public int RootIndex { get; }
            public int TotalRoots { get; }
            public string? CurrentDirectory { get; }
            public int ProcessedDirectories { get; }
            public int TotalDirectories { get; }
            public int ImportedSoFar { get; }
            public int SkippedSoFar { get; }
            public int ErrorsSoFar { get; }

            public int CurrentDirectoryIndex => string.IsNullOrEmpty(CurrentDirectory) ? ProcessedDirectories : Math.Min(ProcessedDirectories + 1, TotalDirectories);

            public float RootProgress => TotalDirectories <= 0 ? 1 : (float)ProcessedDirectories / TotalDirectories;

            public float OverallProgress => TotalRoots <= 0 ? 1 : (RootIndex + RootProgress) / TotalRoots;

            public ScanProgress(string currentRoot, int rootIndex, int totalRoots, string? currentDirectory, int processedDirectories, int totalDirectories,
                                int importedSoFar, int skippedSoFar, int errorsSoFar)
            {
                CurrentRoot = currentRoot;
                RootIndex = rootIndex;
                TotalRoots = totalRoots;
                CurrentDirectory = currentDirectory;
                ProcessedDirectories = processedDirectories;
                TotalDirectories = totalDirectories;
                ImportedSoFar = importedSoFar;
                SkippedSoFar = skippedSoFar;
                ErrorsSoFar = errorsSoFar;
            }
        }

        public readonly record struct ScanResult(int Imported, int Skipped, int Errors, string? FirstErrorPath = null)
        {
            internal ScanResult Include(ScanResult other)
                => new ScanResult(Imported + other.Imported, Skipped + other.Skipped, Errors + other.Errors, FirstErrorPath ?? other.FirstErrorPath);
        }
    }
}
