// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Extensions;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.IO.Archives;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Utils;
using Realms;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    public class BmsFolderImporter
    {
        public const string SONGS_STORAGE_PATH = "chartbms";
        private static readonly string[] image_extensions = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" };

        private readonly Storage storage;
        private readonly Storage songsStorage;
        private readonly RealmAccess realmAccess;
        private readonly Lazy<BmsTableMd5Index> tableMd5Index;

        public BmsDifficultyTableManager DifficultyTableManager => TableMd5Index.TableManager;

        public BmsTableMd5Index TableMd5Index => tableMd5Index.Value;

        public BmsFolderImporter(Storage storage, RealmAccess realm, BmsTableMd5Index? tableMd5Index = null)
        {
            this.storage = storage;
            songsStorage = storage.GetStorageForDirectory(SONGS_STORAGE_PATH);
            realmAccess = realm;
            this.tableMd5Index = new Lazy<BmsTableMd5Index>(() => tableMd5Index ?? new BmsTableMd5Index(BmsDifficultyTableManager.GetShared(storage, realm)));
        }

        public Task<FolderImportResult> Import(ImportTask task, ImportParameters parameters = default, CancellationToken cancellationToken = default, BmsKeymodeImportReview? review = null)
            => Task.Run(() => import(task, cancellationToken, review), cancellationToken);

        public Task<FolderImportResult> RegisterExternalDirectory(string path, CancellationToken cancellationToken = default)
            => RegisterExternalDirectory(path, path, cancellationToken);

        public Task<FolderImportResult> RegisterExternalDirectory(string path, string rootPath, CancellationToken cancellationToken = default, BmsKeymodeImportReview? review = null)
            => Task.Run(() => registerExternalDirectory(path, rootPath, cancellationToken, review), cancellationToken);

        public Task<FolderImportResult> RegisterManagedDirectory(string path, CancellationToken cancellationToken = default, BmsKeymodeImportReview? review = null)
            => Task.Run(() => registerManagedDirectory(path, cancellationToken, review), cancellationToken);

        public bool ShouldImportExternalDirectory(string path)
            => ShouldImportExternalDirectory(path, path);

        public bool ShouldImportExternalDirectory(string path, string rootPath)
            => !hasActiveExternalDirectory(normaliseExternalPath(path), normaliseExternalPath(rootPath));

        public bool ShouldImportManagedDirectory(string path)
            => !hasActiveManagedDirectory(getManagedRelativePath(path));

        private FolderImportResult import(ImportTask task, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using ArchiveReader reader = task.GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("BMS folder import requires a directory source.");

            var preparedBeatmapSet = createBeatmapSet(directoryReader, null, false, cancellationToken, review);

            if (preparedBeatmapSet.BeatmapSet == null)
                return new FolderImportResult(null, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);

            var existing = tryReuseImportedCopy(preparedBeatmapSet.BeatmapSet);

            if (existing != null)
                return new FolderImportResult(existing, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings, reusedCopy: true);

            string destinationPath = allocateDestinationPath(directoryReader.Name, preparedBeatmapSet.BeatmapSet.Hash);
            preparedBeatmapSet.BeatmapSet.FilesystemStoragePath = destinationPath;

            try
            {
                copyDirectory(directoryReader, destinationPath, cancellationToken);
                return new FolderImportResult(importIntoRealm(preparedBeatmapSet.BeatmapSet, cancellationToken), preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
            }
            catch
            {
                if (storage.ExistsDirectory(destinationPath))
                    storage.DeleteDirectory(destinationPath);

                throw;
            }
        }

        private FolderImportResult registerExternalDirectory(string path, string rootPath, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var reader = new ImportTask(path).GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("BMS external registration requires a directory source.");

            string sourcePath = normaliseExternalPath(directoryReader.GetFullPath(string.Empty));
            string rootSnapshotPath = normaliseExternalPath(rootPath);

            if (!string.Equals(sourcePath, rootSnapshotPath, StringComparison.OrdinalIgnoreCase)
                && !FilesystemSanityCheckHelpers.IsSubDirectory(rootSnapshotPath, sourcePath))
                throw new InvalidOperationException($"BMS external registration requires '{sourcePath}' to be under root '{rootSnapshotPath}'.");

            var preparedBeatmapSet = createBeatmapSet(directoryReader, sourcePath, true, cancellationToken, review);
            if (preparedBeatmapSet.BeatmapSet == null)
                throw new InvalidDataException("The BMS directory contains no valid playable charts.");

            var existing = tryReuseExternal(preparedBeatmapSet.BeatmapSet, sourcePath);

            if (existing != null)
            {
                existing.PerformWrite(set => set.ExternalLibraryRootPath = rootSnapshotPath);
                return new FolderImportResult(existing, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
            }

            preparedBeatmapSet.BeatmapSet.FilesystemStoragePath = sourcePath;
            preparedBeatmapSet.BeatmapSet.IsExternalFilesystemStorage = true;
            preparedBeatmapSet.BeatmapSet.ExternalLibraryRootPath = rootSnapshotPath;

            return new FolderImportResult(importIntoRealm(preparedBeatmapSet.BeatmapSet, cancellationToken), preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
        }

        private FolderImportResult registerManagedDirectory(string path, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var reader = new ImportTask(path).GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("BMS managed registration requires a directory source.");

            string relativePath = getManagedRelativePath(directoryReader.GetFullPath(string.Empty));
            var preparedBeatmapSet = createBeatmapSet(directoryReader, relativePath, false, cancellationToken, review);
            if (preparedBeatmapSet.BeatmapSet == null)
                throw new InvalidDataException("The BMS directory contains no valid playable charts.");

            var existing = tryReuseManaged(preparedBeatmapSet.BeatmapSet, relativePath);

            if (existing != null)
                return new FolderImportResult(existing, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);

            preparedBeatmapSet.BeatmapSet.FilesystemStoragePath = relativePath;
            preparedBeatmapSet.BeatmapSet.IsExternalFilesystemStorage = false;

            return new FolderImportResult(importIntoRealm(preparedBeatmapSet.BeatmapSet, cancellationToken), preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
        }

        private Live<BeatmapSetInfo>? tryReuseImportedCopy(BeatmapSetInfo preparedBeatmapSet)
            => tryReuseExisting(preparedBeatmapSet, existing => !existing.IsExternalFilesystemStorage && !existing.FilesystemUnavailable
                                       && existing.Beatmaps.Select(chart => chart.Metadata.GetChartMetadata()?.ExplicitKeymode)
                                                  .SequenceEqual(preparedBeatmapSet.Beatmaps.Select(chart => chart.Metadata.GetChartMetadata()?.ExplicitKeymode)), refreshPaths: false);

        private bool hasActiveExternalDirectory(string externalPath, string externalRootPath)
            => realmAccess.Run(realm => realm.All<BeatmapSetInfo>()
                                          .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == true AND DeletePending == false AND FilesystemUnavailable == false", externalPath)
                                          .ToList()
                                          .Any(set => string.Equals(getEffectiveExternalLibraryRootPath(set), externalRootPath, StringComparison.OrdinalIgnoreCase)
                                                   && set.Beatmaps.Any(beatmap => beatmap.Ruleset.ShortName == BmsRuleset.SHORT_NAME)));

        private bool hasActiveManagedDirectory(string managedPath)
            => realmAccess.Run(realm => realm.All<BeatmapSetInfo>()
                                          .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == false AND DeletePending == false AND FilesystemUnavailable == false", managedPath)
                                          .ToList()
                                          .Any(set => set.Beatmaps.Any(beatmap => beatmap.Ruleset.ShortName == BmsRuleset.SHORT_NAME)));

        private Live<BeatmapSetInfo>? tryReuseExternal(BeatmapSetInfo preparedBeatmapSet, string externalPath)
            => tryReuseExisting(preparedBeatmapSet, existing => existing.IsExternalFilesystemStorage
                                                               && existing.FilesystemStoragePath is string storagePath
                                                               && string.Equals(normaliseExternalPath(storagePath), externalPath, StringComparison.OrdinalIgnoreCase));

        private Live<BeatmapSetInfo>? tryReuseManaged(BeatmapSetInfo preparedBeatmapSet, string managedPath)
            => tryReuseExisting(preparedBeatmapSet, existing => !existing.IsExternalFilesystemStorage
                                                               && string.Equals(existing.FilesystemStoragePath?.ToStandardisedPath(), managedPath, StringComparison.OrdinalIgnoreCase));

        private Live<BeatmapSetInfo>? tryReuseExisting(BeatmapSetInfo preparedBeatmapSet, Func<BeatmapSetInfo, bool> canReuse, bool refreshPaths = true)
        {
            BeatmapSetInfo? existing = realmAccess.Run(realm => realm.All<BeatmapSetInfo>()
                                                                  .OrderBy(set => set.DeletePending)
                                                                  .Where(set => set.Hash == preparedBeatmapSet.Hash).ToList().FirstOrDefault(canReuse)
                                                                  ?.Detach());

            if (existing == null || string.IsNullOrEmpty(existing.FilesystemStoragePath))
                return null;

            bool pathExists = existing.IsExternalFilesystemStorage
                ? Directory.Exists(existing.FilesystemStoragePath)
                : storage.ExistsDirectory(existing.FilesystemStoragePath);

            if (!pathExists || !canReuse(existing))
                return null;

            return realmAccess.Run(realm =>
            {
                var managedExisting = realm.Find<BeatmapSetInfo>(existing.ID);

                if (managedExisting == null)
                    return null;

                using var transaction = realm.BeginWrite();
                managedExisting.DeletePending = false;
                managedExisting.FilesystemUnavailable = false;
                FilesystemBeatmapIndex.SupersedeDirectory(realm, managedExisting);
                TableMd5Index.ApplyTo(managedExisting.Beatmaps);
                syncChartFilterStats(managedExisting, preparedBeatmapSet);
                if (refreshPaths)
                {
                    foreach (var beatmap in managedExisting.Beatmaps)
                        beatmap.LocalFilePath = preparedBeatmapSet.Beatmaps.First(b => b.Hash == beatmap.Hash).LocalFilePath;

                    FilesystemBeatmapIndex.RelinkUnchangedScores(realm, managedExisting);
                }
                transaction.Commit();

                return managedExisting.ToLive(realmAccess);
            });
        }

        private static void syncChartFilterStats(BeatmapSetInfo existingBeatmapSet, BeatmapSetInfo preparedBeatmapSet)
        {
            var preparedBeatmapsByMd5 = preparedBeatmapSet.Beatmaps.Where(beatmap => !string.IsNullOrEmpty(beatmap.MD5Hash))
                                                                   .GroupBy(beatmap => beatmap.MD5Hash, StringComparer.OrdinalIgnoreCase)
                                                                   .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var beatmap in existingBeatmapSet.Beatmaps)
            {
                if (!preparedBeatmapsByMd5.TryGetValue(beatmap.MD5Hash, out var preparedBeatmap))
                    continue;

                beatmap.Metadata.ResolveChartFilterStats(preparedBeatmap.Metadata.GetChartFilterStats());
            }
        }

        private static string normaliseExternalPath(string path) => FilesystemBeatmapIndex.NormalisePath(path);

        private static string getEffectiveExternalLibraryRootPath(BeatmapSetInfo beatmapSet)
            => normaliseExternalPath(beatmapSet.ExternalLibraryRootPath ?? beatmapSet.FilesystemStoragePath ?? string.Empty);

        private string getManagedRelativePath(string path)
        {
            string fullPath = FilesystemBeatmapIndex.NormalisePath(path);
            string managedRoot = songsStorage.GetFullPath(string.Empty);

            if (!FilesystemSanityCheckHelpers.IsSubDirectory(managedRoot, fullPath))
                throw new InvalidOperationException($"BMS managed registration requires a directory under '{managedRoot}'.");

            string relativePath = Path.GetRelativePath(storage.GetFullPath(string.Empty), fullPath).ToStandardisedPath();

            if (FilesystemSanityCheckHelpers.IncursPathTraversalRisk(relativePath))
                throw new InvalidOperationException($"Managed storage path '{relativePath}' is not allowed.");

            return relativePath;
        }

        private Live<BeatmapSetInfo> importIntoRealm(BeatmapSetInfo beatmapSet, CancellationToken cancellationToken)
            => realmAccess.Run(realm =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                using var transaction = realm.BeginWrite();

                var ruleset = realm.All<RulesetInfo>().FirstOrDefault(r => r.ShortName == BmsRuleset.SHORT_NAME);

                if (ruleset?.Available != true)
                    throw new InvalidOperationException($"Unable to import BMS beatmaps because ruleset '{BmsRuleset.SHORT_NAME}' is not available locally.");

                foreach (var beatmap in beatmapSet.Beatmaps)
                {
                    beatmap.BeatmapSet = beatmapSet;
                    beatmap.Ruleset = ruleset;
                }

                FilesystemBeatmapIndex.SupersedeDirectory(realm, beatmapSet);
                realm.Add(beatmapSet);
                FilesystemBeatmapIndex.RelinkUnchangedScores(realm, beatmapSet);
                transaction.Commit();

                return beatmapSet.ToLive(realmAccess);
            });

        private PreparedBeatmapSet createBeatmapSet(DirectoryArchiveReader reader, string? storedPath, bool external, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            var beatmaps = new List<BeatmapInfo>();
            bool selectedChartLoaded = false;
            var skippedBeatmapFiles = new List<string>();
            var importWarnings = new List<ImportWarningSummary>();
            string? firstPreviewFile = null;
            // DirectoryArchiveReader enumerates the filesystem on every Filenames access.
            // Keep one import-local snapshot for charts and all referenced assets.
            string[] filenames = reader.Filenames.ToArray();
            ImportFileLookup fileLookup = new ImportFileLookup(filenames);
            string[] beatmapFiles = filenames.Where(isTopLevelBeatmapFile)
                                            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                                            .ToArray();

            if (beatmapFiles.Length == 0)
            {
                Logger.Log($"No BMS beatmap files found in the import source ({reader.Name}).", LoggingTarget.Database);
                review?.CheckApplied(false);
                return new PreparedBeatmapSet(null, Array.Empty<string>(), Array.Empty<ImportWarningSummary>());
            }

            var beatmapSet = new BeatmapSetInfo
            {
                OnlineID = -1,
                DateAdded = getDateAdded(reader, beatmapFiles),
            };

            using var hashableBeatmaps = new MemoryStream();

            foreach (string beatmapFile in beatmapFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                using var memoryStream = new MemoryStream();
                using (var sourceStream = reader.GetStream(beatmapFile))
                    sourceStream.CopyTo(memoryStream);

                try
                {
                    memoryStream.Position = 0;
                    BmsDecodedBeatmap loadedBeatmap;
                    try
                    {
                        loadedBeatmap = BmsImportedBeatmapFactory.Create(memoryStream, beatmapFile);
                    }
                    catch (BmsKeymodeResolutionException error) when (error.DiagnosticCode == BmsKeymodeDiagnosticCode.SparseBmsRequiresExplicitOverride)
                    {
                        memoryStream.Position = 0;
                        string chartHash = memoryStream.ComputeSHA2Hash();
                        BmsKeymode? mode = storedPath == null ? null : realmAccess.Run(realm => realm.All<BeatmapSetInfo>()
                            .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == $1 AND DeletePending == false", storedPath, external)
                            .OrderBy(set => set.FilesystemUnavailable).AsEnumerable().SelectMany(set => set.Beatmaps)
                            .Where(chart => chart.Ruleset.ShortName == BmsRuleset.SHORT_NAME && chart.Hash == chartHash)
                            .Select(chart => chart.Metadata.GetChartMetadata()?.ExplicitKeymode).FirstOrDefault(previous => previous.HasValue));
                        if (review?.Matches(beatmapFile, chartHash) == true)
                        {
                            if (mode.HasValue && mode != review.Mode)
                                throw new InvalidDataException("A different key mode was already confirmed for this chart. Reopen the import report.");
                            mode = review.Mode;
                        }
                        if (!mode.HasValue)
                        {
                            review?.Issues.Add(new BmsKeymodeIssue(beatmapFile, chartHash, error.CompatibleKeymodes));
                            throw;
                        }

                        cancellationToken.ThrowIfCancellationRequested();
                        memoryStream.Position = 0;
                        loadedBeatmap = BmsImportedBeatmapFactory.Create(memoryStream, beatmapFile, new BmsBeatmapDecoderOptions(mode));
                    }
                    normaliseBackgroundMetadata(fileLookup, loadedBeatmap);
                    var loadedInfo = loadedBeatmap.BeatmapInfo;

                    if (loadedBeatmap.DecodedChart.Warnings.Count > 0)
                    {
                        importWarnings.Add(new ImportWarningSummary(beatmapFile, loadedBeatmap.DecodedChart.Warnings.Count));

                        foreach (string warning in loadedBeatmap.DecodedChart.Warnings)
                            Logger.Log($"BMS parser warning in {beatmapFile}: {warning}", LoggingTarget.Database);
                    }

                    if (firstPreviewFile == null
                        && !string.IsNullOrWhiteSpace(loadedBeatmap.DecodedChart.BeatmapInfo.PreviewFile)
                        && Audio.BmsKeysoundSampleInfo.TryNormaliseFilename(loadedBeatmap.DecodedChart.BeatmapInfo.PreviewFile, out string? normalisedPreview))
                    {
                        firstPreviewFile = normalisedPreview;
                    }

                    memoryStream.Position = 0;
                    string hash = memoryStream.ComputeSHA2Hash();

                    if (beatmaps.Any(b => b.Hash == hash))
                    {
                        Logger.Log($"Skipping import of {beatmapFile} due to duplicate file content.", LoggingTarget.Database);
                        skippedBeatmapFiles.Add(beatmapFile);
                        continue;
                    }

                    memoryStream.Position = 0;
                    string md5Hash = memoryStream.ComputeMD5Hash();

                    memoryStream.Position = 0;
                    memoryStream.CopyTo(hashableBeatmaps);

                    var beatmapInfo = new BeatmapInfo(loadedInfo.Ruleset, new BeatmapDifficulty(loadedInfo.Difficulty), loadedInfo.Metadata.DeepClone())
                    {
                        Hash = hash,
                        LocalFilePath = beatmapFile.ToStandardisedPath(),
                        StarRating = loadedInfo.StarRating,
                        DifficultyName = loadedInfo.DifficultyName,
                        BeatDivisor = loadedInfo.BeatDivisor,
                        MD5Hash = md5Hash,
                        Length = loadedInfo.Length,
                        BPM = loadedInfo.BPM,
                        EndTimeObjectCount = loadedInfo.EndTimeObjectCount,
                        TotalObjectCount = loadedInfo.TotalObjectCount,
                    };

                    TableMd5Index.ApplyTo(beatmapInfo);
                    beatmaps.Add(beatmapInfo);
                    selectedChartLoaded |= review?.Matches(beatmapFile, hash) == true;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Logger.Log($"Skipping invalid BMS file {beatmapFile}: {ex.Message}", LoggingTarget.Database, LogLevel.Verbose);
                    skippedBeatmapFiles.Add(beatmapFile);
                }
            }

            review?.CheckApplied(selectedChartLoaded);
            if (!beatmaps.Any())
                return new PreparedBeatmapSet(null, skippedBeatmapFiles, importWarnings);

            // Song-select preview is provided ONLY by an explicit #PREVIEW header, and is played from the start
            // (PreviewTime = 0). Charts without a #PREVIEW get no preview audio at all: BMS gameplay audio is entirely
            // keysound-driven (the converter never uses Metadata.AudioFile), so no other audio file in the folder is
            // treated as a playable track.
            string? previewFile = resolvePreviewFile(fileLookup, firstPreviewFile);

            if (previewFile != null)
            {
                foreach (var beatmap in beatmaps)
                {
                    beatmap.Metadata.AudioFile = previewFile;
                    beatmap.Metadata.PreviewTime = 0;
                }
            }

            hashableBeatmaps.Position = 0;
            beatmapSet.Hash = hashableBeatmaps.Length > 0 ? hashableBeatmaps.ComputeSHA2Hash() : reader.Name.ComputeSHA2Hash();

            foreach (var beatmap in beatmaps)
            {
                beatmap.BeatmapSet = beatmapSet;
                beatmapSet.Beatmaps.Add(beatmap);
            }

            return new PreparedBeatmapSet(beatmapSet, skippedBeatmapFiles, importWarnings);
        }

        private void copyDirectory(DirectoryArchiveReader reader, string destinationPath, CancellationToken cancellationToken)
        {
            string sourceRoot = reader.GetFullPath(string.Empty);
            Storage destinationStorage = storage.GetStorageForDirectory(destinationPath);

            foreach (string sourceFile in Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();

                string relativePath = Path.GetRelativePath(sourceRoot, sourceFile).ToStandardisedPath();

                if (FilesystemSanityCheckHelpers.IncursPathTraversalRisk(relativePath))
                    throw new InvalidOperationException($"Filename '{relativePath}' is not allowed.");

                using var inputStream = File.OpenRead(sourceFile);
                using var outputStream = destinationStorage.CreateFileSafely(relativePath);
                inputStream.CopyTo(outputStream);
            }
        }

        private string allocateDestinationPath(string sourceName, string hash)
        {
            string safeName = sourceName.GetValidFilename();

            if (string.IsNullOrWhiteSpace(safeName))
                safeName = "bms";

            string baseDirectoryName = $"{safeName}-{hash[..8]}";
            string directoryName = baseDirectoryName;
            int suffix = 2;

            while (songsStorage.ExistsDirectory(directoryName))
                directoryName = $"{baseDirectoryName}-{suffix++}";

            return Path.Combine(SONGS_STORAGE_PATH, directoryName).ToStandardisedPath();
        }

        private static DateTimeOffset getDateAdded(DirectoryArchiveReader reader, IEnumerable<string> beatmapFiles)
        {
            var dateAdded = DateTimeOffset.UtcNow;

            foreach (string beatmapFile in beatmapFiles)
            {
                var currentDateAdded = File.GetLastWriteTimeUtc(reader.GetFullPath(beatmapFile));

                if (currentDateAdded < dateAdded)
                    dateAdded = currentDateAdded;
            }

            return dateAdded;
        }

        private static bool isTopLevelBeatmapFile(string filename)
            => !filename.ToStandardisedPath().Contains('/') && BmsImportExtensions.IsBeatmapFile(filename);

        /// <summary>
        /// Resolves a #PREVIEW filename from a BMS header against the actual files in the archive.
        /// Returns the standardised path if an audio file matching the preview filename (with or without extension
        /// substitution) exists in the archive, or null otherwise.
        /// </summary>
        private static string? resolvePreviewFile(ImportFileLookup fileLookup, string? previewFilename)
        {
            string[] audioExtensions = { ".mp3", ".ogg", ".flac", ".wav" };
            return fileLookup.Resolve(previewFilename, audioExtensions);
        }

        private static void normaliseBackgroundMetadata(ImportFileLookup fileLookup, BmsDecodedBeatmap loadedBeatmap)
        {
            var decodedInfo = loadedBeatmap.DecodedChart.BeatmapInfo;

            decodedInfo.StageFile = fileLookup.Resolve(decodedInfo.StageFile, image_extensions);
            decodedInfo.BackgroundFile = fileLookup.Resolve(decodedInfo.BackgroundFile, image_extensions);
            decodedInfo.BannerFile = fileLookup.Resolve(decodedInfo.BannerFile, image_extensions);

            foreach (int bitmapIndex in decodedInfo.BitmapTable.Keys.ToArray())
                decodedInfo.BitmapTable[bitmapIndex] = fileLookup.Resolve(decodedInfo.BitmapTable[bitmapIndex], image_extensions) ?? decodedInfo.BitmapTable[bitmapIndex];

            loadedBeatmap.BeatmapInfo.Metadata.BackgroundFile = fileLookup.Resolve(decodedInfo.GetPreferredBackgroundAssetReference(), image_extensions) ?? string.Empty;
        }

        private sealed class ImportFileLookup
        {
            private readonly Dictionary<string, (string Filename, int Order)> files = new Dictionary<string, (string, int)>(StringComparer.OrdinalIgnoreCase);

            public ImportFileLookup(IReadOnlyList<string> filenames)
            {
                for (int i = 0; i < filenames.Count; i++)
                {
                    string filename = filenames[i].ToStandardisedPath();
                    files.TryAdd(filename, (filename, i));
                }
            }

            public string? Resolve(string? referencedFilename, IEnumerable<string> alternateExtensions)
            {
                if (!Audio.BmsKeysoundSampleInfo.TryNormaliseFilename(referencedFilename, out string? normalisedFilename))
                    return null;

                string baseName = Path.ChangeExtension(normalisedFilename, null)?.ToStandardisedPath() ?? normalisedFilename;
                (string Filename, int Order)? match = null;

                foreach (string candidate in alternateExtensions.Select(ext => baseName + ext).Prepend(normalisedFilename))
                {
                    if (files.TryGetValue(candidate, out var file) && (match == null || file.Order < match.Value.Order))
                        match = file;
                }

                // Preserve the old first-file-in-directory preference when multiple extensions match.
                return match?.Filename;
            }
        }

        public sealed class FolderImportResult
        {
            public Live<BeatmapSetInfo>? ImportedBeatmapSet { get; }
            internal bool ReusedCopy { get; }

            public IReadOnlyList<string> SkippedBeatmapFiles { get; }

            public IReadOnlyList<ImportWarningSummary> ImportWarnings { get; }

            public FolderImportResult(Live<BeatmapSetInfo>? importedBeatmapSet, IReadOnlyList<string> skippedBeatmapFiles, IReadOnlyList<ImportWarningSummary> importWarnings, bool reusedCopy = false)
            {
                ImportedBeatmapSet = importedBeatmapSet;
                ReusedCopy = reusedCopy;
                SkippedBeatmapFiles = skippedBeatmapFiles;
                ImportWarnings = importWarnings;
            }
        }

        public sealed class ImportWarningSummary
        {
            public string BeatmapFile { get; }

            public int WarningCount { get; }

            public ImportWarningSummary(string beatmapFile, int warningCount)
            {
                BeatmapFile = beatmapFile;
                WarningCount = warningCount;
            }
        }

        private sealed class PreparedBeatmapSet
        {
            public BeatmapSetInfo? BeatmapSet { get; }

            public IReadOnlyList<string> SkippedBeatmapFiles { get; }

            public IReadOnlyList<ImportWarningSummary> ImportWarnings { get; }

            public PreparedBeatmapSet(BeatmapSetInfo? beatmapSet, IReadOnlyList<string> skippedBeatmapFiles, IReadOnlyList<ImportWarningSummary> importWarnings)
            {
                BeatmapSet = beatmapSet;
                SkippedBeatmapFiles = skippedBeatmapFiles;
                ImportWarnings = importWarnings;
            }
        }
    }
}
