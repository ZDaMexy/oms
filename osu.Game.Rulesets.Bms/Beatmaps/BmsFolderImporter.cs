// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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

        private readonly Storage songsStorage;
        private readonly RealmAccess realmAccess;
        private readonly FilesystemBeatmapIndex index;
        private readonly Lazy<BmsTableMd5Index> tableMd5Index;

        public BmsDifficultyTableManager DifficultyTableManager => TableMd5Index.TableManager;

        public BmsTableMd5Index TableMd5Index => tableMd5Index.Value;

        public BmsFolderImporter(Storage storage, RealmAccess realm, BmsTableMd5Index? tableMd5Index = null)
        {
            songsStorage = storage.GetStorageForDirectory(SONGS_STORAGE_PATH);
            realmAccess = realm;
            index = new FilesystemBeatmapIndex(storage, realm);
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
            => !index.HasActiveDirectory(FilesystemBeatmapIndex.NormalisePath(path), true, BmsRuleset.SHORT_NAME, FilesystemBeatmapIndex.NormalisePath(rootPath));

        public bool ShouldImportManagedDirectory(string path)
            => !index.HasActiveDirectory(index.GetManagedRelativePath(path, songsStorage), false, BmsRuleset.SHORT_NAME);

        private FolderImportResult import(ImportTask task, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using ArchiveReader reader = task.GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("BMS folder import requires a directory source.");

            var preparedBeatmapSet = createBeatmapSet(directoryReader, null, false, cancellationToken, review);

            if (preparedBeatmapSet.BeatmapSet == null)
                return new FolderImportResult(null, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);

            var existing = index.TryReuseImportedCopy(preparedBeatmapSet.BeatmapSet, cancellationToken,
                set => set.Beatmaps.Select(chart => chart.Metadata.GetChartMetadata()?.ExplicitKeymode)
                          .SequenceEqual(preparedBeatmapSet.BeatmapSet.Beatmaps.Select(chart => chart.Metadata.GetChartMetadata()?.ExplicitKeymode)), refreshChart);

            if (existing != null)
                return new FolderImportResult(existing, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings, reusedCopy: true);

            var imported = index.CopyAndRegister(directoryReader, preparedBeatmapSet.BeatmapSet, songsStorage, "bms", cancellationToken, refreshChart);
            return new FolderImportResult(imported, preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
        }

        private FolderImportResult registerExternalDirectory(string path, string rootPath, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var reader = new ImportTask(path).GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("BMS external registration requires a directory source.");

            string sourcePath = FilesystemBeatmapIndex.NormalisePath(directoryReader.GetFullPath(string.Empty));
            string rootSnapshotPath = FilesystemBeatmapIndex.NormalisePath(rootPath);

            if (!string.Equals(sourcePath, rootSnapshotPath, StringComparison.OrdinalIgnoreCase)
                && !FilesystemSanityCheckHelpers.IsSubDirectory(rootSnapshotPath, sourcePath))
                throw new InvalidOperationException($"BMS external registration requires '{sourcePath}' to be under root '{rootSnapshotPath}'.");

            var preparedBeatmapSet = createBeatmapSet(directoryReader, sourcePath, true, cancellationToken, review);
            if (preparedBeatmapSet.BeatmapSet == null)
                throw new InvalidDataException("The BMS directory contains no valid playable charts.");

            preparedBeatmapSet.BeatmapSet.FilesystemStoragePath = sourcePath;
            preparedBeatmapSet.BeatmapSet.IsExternalFilesystemStorage = true;
            preparedBeatmapSet.BeatmapSet.ExternalLibraryRootPath = rootSnapshotPath;
            return new FolderImportResult(index.Register(preparedBeatmapSet.BeatmapSet, cancellationToken, refreshChart), preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
        }

        private FolderImportResult registerManagedDirectory(string path, CancellationToken cancellationToken, BmsKeymodeImportReview? review)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var reader = new ImportTask(path).GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("BMS managed registration requires a directory source.");

            string relativePath = index.GetManagedRelativePath(directoryReader.GetFullPath(string.Empty), songsStorage);
            var preparedBeatmapSet = createBeatmapSet(directoryReader, relativePath, false, cancellationToken, review);
            if (preparedBeatmapSet.BeatmapSet == null)
                throw new InvalidDataException("The BMS directory contains no valid playable charts.");

            preparedBeatmapSet.BeatmapSet.FilesystemStoragePath = relativePath;
            return new FolderImportResult(index.Register(preparedBeatmapSet.BeatmapSet, cancellationToken, refreshChart), preparedBeatmapSet.SkippedBeatmapFiles, preparedBeatmapSet.ImportWarnings);
        }

        private void refreshChart(BeatmapInfo existing, BeatmapInfo prepared)
        {
            // Rebuilding can restore the same file and chart ID with a newly confirmed layout.
            var data = prepared.Metadata.GetRulesetData<BmsBeatmapMetadataData>();
            if (data?.ChartMetadata?.ExplicitKeymode != null)
            {
                existing.Difficulty.CircleSize = prepared.Difficulty.CircleSize;
                existing.Metadata.SetChartMetadata(data.ChartMetadata);
            }

            TableMd5Index.ApplyTo(existing);
            existing.Metadata.ResolveChartFilterStats(data?.ChartFilterStats);
        }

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

            var beatmapSet = FilesystemBeatmapIndex.CreateSet(reader, beatmapFiles);
            using var setHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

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
                            if (review == null)
                                throw;

                            review.Issues.Add(new BmsKeymodeIssue(beatmapFile, chartHash, error.CompatibleKeymodes));
                            continue;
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
                    setHash.AppendData(memoryStream.GetBuffer(), 0, (int)memoryStream.Length);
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

            beatmapSet.Hash = Convert.ToHexStringLower(setHash.GetHashAndReset());

            foreach (var beatmap in beatmaps)
            {
                beatmap.BeatmapSet = beatmapSet;
                beatmapSet.Beatmaps.Add(beatmap);
            }

            return new PreparedBeatmapSet(beatmapSet, skippedBeatmapFiles, importWarnings);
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
