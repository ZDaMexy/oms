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
using osu.Game.Beatmaps.Formats;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.IO;
using osu.Game.IO.Archives;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;

namespace osu.Game.Rulesets.Mania.Beatmaps
{
    /// <summary>
    /// Imports mania beatmap directories into filesystem-backed storage under <c>chartmania/</c>,
    /// analogous to <c>BmsFolderImporter</c> which uses <c>chartbms/</c>.
    /// </summary>
    public class ManiaFolderImporter
    {
        public const string MANIA_STORAGE_PATH = "chartmania";

        private readonly Storage maniaStorage;
        private readonly FilesystemBeatmapIndex index;

        public ManiaFolderImporter(Storage storage, RealmAccess realm)
        {
            maniaStorage = storage.GetStorageForDirectory(MANIA_STORAGE_PATH);
            index = new FilesystemBeatmapIndex(storage, realm);
        }

        public Task<FolderImportResult> Import(ImportTask task, ImportParameters parameters = default, CancellationToken cancellationToken = default)
            => Task.Run(() => import(task, cancellationToken), cancellationToken);

        public Task<FolderImportResult> RegisterExternalDirectory(string path, CancellationToken cancellationToken = default)
            => Task.Run(() => registerDirectory(path, true, cancellationToken), cancellationToken);

        public Task<FolderImportResult> RegisterManagedDirectory(string path, CancellationToken cancellationToken = default)
            => Task.Run(() => registerDirectory(path, false, cancellationToken), cancellationToken);

        public bool ShouldImportExternalDirectory(string path)
            => !index.HasActiveDirectory(FilesystemBeatmapIndex.NormalisePath(path), true, ManiaRuleset.SHORT_NAME);

        public bool ShouldImportManagedDirectory(string path)
            => !index.HasActiveDirectory(index.GetManagedRelativePath(path, maniaStorage), false, ManiaRuleset.SHORT_NAME);

        private FolderImportResult import(ImportTask task, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using ArchiveReader reader = task.GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("Mania folder import requires a directory source.");

            var prepared = createBeatmapSet(directoryReader, getChartFiles(directoryReader), cancellationToken);

            if (prepared.BeatmapSet == null)
                return new FolderImportResult(null, prepared.SkippedBeatmapFiles);

            var existing = index.TryReuseImportedCopy(prepared.BeatmapSet, cancellationToken);

            if (existing != null)
                return new FolderImportResult(existing, prepared.SkippedBeatmapFiles);

            var imported = index.CopyAndRegister(directoryReader, prepared.BeatmapSet, maniaStorage, MANIA_STORAGE_PATH, cancellationToken);
            return new FolderImportResult(imported, prepared.SkippedBeatmapFiles);
        }

        private FolderImportResult registerDirectory(string path, bool external, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var reader = new ImportTask(path).GetReader();

            if (reader is not DirectoryArchiveReader directoryReader)
                throw new InvalidOperationException("Mania registration requires a directory source.");

            string directory = directoryReader.GetFullPath(string.Empty);
            string storedPath = external ? FilesystemBeatmapIndex.NormalisePath(directory) : index.GetManagedRelativePath(directory, maniaStorage);
            string[] files = getChartFiles(directoryReader);

            // Mania metadata only depends on the chart bytes. A different path, order or digest requires decoding.
            var unchanged = index.MatchActiveDirectory(storedPath, external, ManiaRuleset.SHORT_NAME, files, name =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var input = directoryReader.GetStream(name);
                return input.ComputeSHA2Hash();
            });

            if (unchanged != null)
                return new FolderImportResult(unchanged, Array.Empty<string>());

            var prepared = createBeatmapSet(directoryReader, files, cancellationToken);

            if (prepared.BeatmapSet == null)
                throw new InvalidDataException("The mania directory contains no valid mania charts.");

            prepared.BeatmapSet.FilesystemStoragePath = storedPath;
            prepared.BeatmapSet.IsExternalFilesystemStorage = external;
            return new FolderImportResult(index.Register(prepared.BeatmapSet, cancellationToken), prepared.SkippedBeatmapFiles);
        }

        private static string[] getChartFiles(DirectoryArchiveReader reader) =>
            Directory.EnumerateFiles(reader.GetFullPath(string.Empty), "*.osu")
                     .Select(path => Path.GetFileName(path))
                     .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                     .ToArray();

        private static PreparedBeatmapSet createBeatmapSet(DirectoryArchiveReader reader, string[] osuFiles, CancellationToken cancellationToken)
        {
            var beatmaps = new List<BeatmapInfo>();
            var skippedFiles = new List<string>();

            if (osuFiles.Length == 0)
            {
                Logger.Log($"No .osu files found in mania import source ({reader.Name}).", LoggingTarget.Database);
                return new PreparedBeatmapSet(null, Array.Empty<string>());
            }

            var beatmapSet = FilesystemBeatmapIndex.CreateSet(reader, osuFiles);
            using var setHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            foreach (string osuFile in osuFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                using var memoryStream = new MemoryStream();

                using (var sourceStream = reader.GetStream(osuFile))
                    sourceStream.CopyTo(memoryStream);

                try
                {
                    memoryStream.Position = 0;

                    if (!OsuFileModeDetector.IsMania(memoryStream))
                    {
                        skippedFiles.Add(osuFile);
                        continue;
                    }

                    memoryStream.Position = 0;

                    IBeatmap decoded;

                    using (var lineReader = new LineBufferedReader(memoryStream, true))
                        decoded = Decoder.GetDecoder<Beatmap>(lineReader).Decode(lineReader);

                    if (decoded.BeatmapInfo.Ruleset.ShortName != ManiaRuleset.SHORT_NAME)
                    {
                        skippedFiles.Add(osuFile);
                        continue;
                    }

                    string hash = memoryStream.ComputeSHA2Hash();

                    if (beatmaps.Any(b => b.Hash == hash))
                    {
                        Logger.Log($"Skipping import of {osuFile} due to duplicate file content.", LoggingTarget.Database);
                        skippedFiles.Add(osuFile);
                        continue;
                    }

                    string md5 = memoryStream.ComputeMD5Hash();

                    var decodedInfo = decoded.BeatmapInfo;
                    var beatmapInfo = new BeatmapInfo(decodedInfo.Ruleset, new BeatmapDifficulty(decodedInfo.Difficulty), decoded.Metadata.DeepClone())
                    {
                        Hash = hash,
                        LocalFilePath = osuFile.ToStandardisedPath(),
                        DifficultyName = decodedInfo.DifficultyName,
                        OnlineID = decodedInfo.OnlineID,
                        BeatDivisor = decodedInfo.BeatDivisor,
                        MD5Hash = md5,
                        Length = decoded.HitObjects.LastOrDefault()?.GetEndTime() ?? 0,
                        BPM = decoded.ControlPointInfo.BPMMinimum,
                        EndTimeObjectCount = decoded.HitObjects.Count(h => h is IHasDuration),
                        TotalObjectCount = decoded.HitObjects.Count,
                    };

                    setHash.AppendData(memoryStream.GetBuffer(), 0, (int)memoryStream.Length);
                    beatmaps.Add(beatmapInfo);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Skipping invalid .osu file {osuFile}.", LoggingTarget.Database);
                    skippedFiles.Add(osuFile);
                }
            }

            if (!beatmaps.Any())
                return new PreparedBeatmapSet(null, skippedFiles);

            beatmapSet.Hash = Convert.ToHexStringLower(setHash.GetHashAndReset());

            foreach (var beatmap in beatmaps)
            {
                beatmap.BeatmapSet = beatmapSet;
                beatmapSet.Beatmaps.Add(beatmap);
            }

            return new PreparedBeatmapSet(beatmapSet, skippedFiles);
        }

        public sealed class FolderImportResult
        {
            public Live<BeatmapSetInfo>? ImportedBeatmapSet { get; }
            public IReadOnlyList<string> SkippedBeatmapFiles { get; }

            public FolderImportResult(Live<BeatmapSetInfo>? importedBeatmapSet, IReadOnlyList<string> skippedBeatmapFiles)
            {
                ImportedBeatmapSet = importedBeatmapSet;
                SkippedBeatmapFiles = skippedBeatmapFiles;
            }
        }

        private sealed class PreparedBeatmapSet
        {
            public BeatmapSetInfo? BeatmapSet { get; }
            public IReadOnlyList<string> SkippedBeatmapFiles { get; }

            public PreparedBeatmapSet(BeatmapSetInfo? beatmapSet, IReadOnlyList<string> skippedBeatmapFiles)
            {
                BeatmapSet = beatmapSet;
                SkippedBeatmapFiles = skippedBeatmapFiles;
            }
        }
    }
}
