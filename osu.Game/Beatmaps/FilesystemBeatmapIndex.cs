// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using osu.Framework.Extensions;
using osu.Framework.Platform;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.IO.Archives;
using osu.Game.Rulesets;
using osu.Game.Utils;
using Realms;

namespace osu.Game.Beatmaps
{
    /// <summary>
    /// Publishes and retires folder-backed songs without deleting files or historical beatmap identities.
    /// </summary>
    public class FilesystemBeatmapIndex
    {
        private readonly Storage storage;
        private readonly RealmAccess realm;

        public FilesystemBeatmapIndex(Storage storage, RealmAccess realm)
        {
            this.storage = storage;
            this.realm = realm;
        }

        public static string NormalisePath(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

        public string GetManagedRelativePath(string path, Storage managedStorage)
        {
            string fullPath = NormalisePath(path);
            string managedRoot = managedStorage.GetFullPath(string.Empty);

            if (!FilesystemSanityCheckHelpers.IsSubDirectory(managedRoot, fullPath))
                throw new InvalidOperationException($"Managed registration requires a directory under '{managedRoot}'.");

            string relativePath = Path.GetRelativePath(storage.GetFullPath(string.Empty), fullPath).ToStandardisedPath();

            if (FilesystemSanityCheckHelpers.IncursPathTraversalRisk(relativePath))
                throw new InvalidOperationException($"Managed storage path '{relativePath}' is not allowed.");

            return relativePath;
        }

        public static bool ContainsPath(string root, string path)
        {
            root = NormalisePath(root);
            path = NormalisePath(path);
            return string.Equals(root, path, StringComparison.OrdinalIgnoreCase)
                   || path.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        public void Reconcile(string root, ExternalLibraryRootType type, bool external, IReadOnlyCollection<string> presentDirectories)
        {
            var present = new HashSet<string>(presentDirectories.Select(NormalisePath), StringComparer.OrdinalIgnoreCase);
            setUnavailable(root, type, external, set => !present.Contains(resolvePath(set)));
        }

        public void Unregister(string root, ExternalLibraryRootType type, IReadOnlyCollection<string> remainingRoots, Action saveRemoval)
            => setUnavailable(root, type, true, set => !remainingRoots.Any(remaining => ContainsPath(remaining, resolvePath(set))), beforeCommit: saveRemoval);

        public void SetDirectoryUnavailable(string directory, ExternalLibraryRootType type, bool external)
            => setUnavailable(directory, type, external, _ => true, includeChildren: false);

        // Incremental scans take one snapshot under the scanner's root lock. Keep only paths,
        // never managed objects or an open Realm across the asynchronous imports.
        internal IReadOnlySet<string> ActiveDirectories(string root, ExternalLibraryRootType type, bool external, CancellationToken token)
            => realm.Run(r =>
            {
                var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string registeredRoot = NormalisePath(root);
                foreach (var set in activeSets(r, registeredRoot, type, external))
                {
                    token.ThrowIfCancellationRequested();
                    string path = resolvePath(set);
                    if (external && type == ExternalLibraryRootType.BMS
                        && !string.Equals(NormalisePath(set.ExternalLibraryRootPath ?? path), registeredRoot, StringComparison.OrdinalIgnoreCase))
                        continue;

                    paths.Add(path);
                }

                return paths;
            });

        private IEnumerable<BeatmapSetInfo> activeSets(Realm r, string root, ExternalLibraryRootType type, bool external, bool includeChildren = true)
        {
            string ruleset = type == ExternalLibraryRootType.BMS ? "bms" : "mania";
            string storedRoot = external ? NormalisePath(root) : Path.GetRelativePath(storage.GetFullPath(string.Empty), NormalisePath(root)).Replace(Path.DirectorySeparatorChar, '/');
            string prefix = Path.TrimEndingDirectorySeparator(storedRoot).TrimEnd('/', '\\');
            string windowsPrefix = prefix.Replace('/', '\\') + '\\';
            string standardPrefix = prefix.Replace('\\', '/') + '/';

            // External import stores a full Windows path; managed import stores a standardised relative path.
            // Include the root itself and use a separator boundary so e.g. "pack2" is never claimed by "pack".
            const string active = "DeletePending == false AND FilesystemUnavailable == false AND IsExternalFilesystemStorage == $0 AND ";
            var sets = r.All<BeatmapSetInfo>();
            var candidates = includeChildren
                ? sets.Filter(active + "(FilesystemStoragePath ==[c] $1 OR FilesystemStoragePath BEGINSWITH[c] $2 OR FilesystemStoragePath BEGINSWITH[c] $3)",
                    external, storedRoot, windowsPrefix, standardPrefix)
                : sets.Filter(active + "FilesystemStoragePath ==[c] $1", external, storedRoot);
            return candidates.AsEnumerable().Where(set => set.Beatmaps.Any(b => b.Ruleset.ShortName == ruleset));
        }

        private void setUnavailable(string root, ExternalLibraryRootType type, bool external, Func<BeatmapSetInfo, bool> missing, bool includeChildren = true, Action? beforeCommit = null)
        {
            realm.Write(r =>
            {
                foreach (var set in activeSets(r, root, type, external, includeChildren).ToArray())
                {
                    if (missing(set))
                        set.FilesystemUnavailable = true;
                }

                // A failed configuration write must leave the indexed songs visible.
                beforeCommit?.Invoke();
            });
        }

        private string resolvePath(BeatmapSetInfo set)
            => NormalisePath(set.IsExternalFilesystemStorage ? set.FilesystemStoragePath! : storage.GetFullPath(set.FilesystemStoragePath!));

        private static IEnumerable<BeatmapSetInfo> activeSetsAtPath(Realm r, string path, bool external, string ruleset)
            => r.All<BeatmapSetInfo>()
                .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == $1 AND DeletePending == false AND FilesystemUnavailable == false", path, external)
                .AsEnumerable().Where(set => set.Beatmaps.Any(b => b.Ruleset.ShortName == ruleset));

        public Live<BeatmapSetInfo>? MatchActiveDirectory(string path, bool external, string ruleset, IReadOnlyList<string> files, Func<string, string> computeHash)
            => realm.Run(r =>
            {
                var matches = activeSetsAtPath(r, path, external, ruleset).Take(2).ToArray();
                if (matches.Length != 1 || matches[0].Beatmaps.Count != files.Count)
                    return null;

                var set = matches[0];
                for (int i = 0; i < files.Count; i++)
                {
                    var chart = set.Beatmaps[i];
                    if (chart.LocalFilePath != files[i] || chart.Hash != computeHash(files[i]))
                        return null;
                }

                return set.ToLive(realm);
            });

        public Live<BeatmapSetInfo>? TryReuseImportedCopy(BeatmapSetInfo prepared, CancellationToken token, Func<BeatmapSetInfo, bool>? canReuse = null,
                                                          Action<BeatmapInfo, BeatmapInfo>? refreshChart = null)
            => realm.Run(r =>
            {
                string hash = prepared.Hash;
                var copies = r.All<BeatmapSetInfo>().Where(s => s.Hash == hash && !s.IsExternalFilesystemStorage && !s.DeletePending
                                                                && !s.FilesystemUnavailable && s.FilesystemStoragePath != null && s.FilesystemStoragePath != "");
                // Check disk outside the write lock. The live query is reevaluated after acquiring it.
                var present = copies.AsEnumerable().Select(s => s.FilesystemStoragePath!).Where(storage.ExistsDirectory).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (present.Count == 0)
                    return null;

                return r.Write(() =>
                {
                    token.ThrowIfCancellationRequested();
                    var copy = copies.AsEnumerable().FirstOrDefault(s => present.Contains(s.FilesystemStoragePath!) && sameCharts(s, prepared) && (canReuse == null || canReuse(s)));
                    if (copy == null)
                        return null;

                    if (refreshChart != null)
                    {
                        for (int i = 0; i < copy.Beatmaps.Count; i++)
                            refreshChart(copy.Beatmaps[i], prepared.Beatmaps[i]);
                    }

                    return copy.ToLive(realm);
                });
            });

        public static BeatmapSetInfo CreateSet(DirectoryArchiveReader source, IEnumerable<string> chartFiles)
        {
            var dateAdded = DateTimeOffset.UtcNow;
            foreach (string file in chartFiles)
            {
                var modified = File.GetLastWriteTimeUtc(source.GetFullPath(file));
                if (modified < dateAdded)
                    dateAdded = modified;
            }

            return new BeatmapSetInfo { OnlineID = -1, DateAdded = dateAdded };
        }

        public Live<BeatmapSetInfo> CopyAndRegister(DirectoryArchiveReader source, BeatmapSetInfo prepared, Storage managedStorage, string fallbackName,
                                                    CancellationToken token, Action<BeatmapInfo, BeatmapInfo>? refreshChart = null)
        {
            string name = source.Name.GetValidFilename();
            string stem = $"{(string.IsNullOrWhiteSpace(name) ? fallbackName : name)}-{prepared.Hash[..8]}";
            string folder = stem;
            int suffix = 2;
            while (managedStorage.ExistsDirectory(folder))
                folder = $"{stem}-{suffix++}";

            string destination = GetManagedRelativePath(managedStorage.GetFullPath(folder), managedStorage);
            prepared.FilesystemStoragePath = destination;

            try
            {
                copyDirectory(source, destination, token);
                return Register(prepared, token, refreshChart);
            }
            catch
            {
                if (storage.ExistsDirectory(destination))
                    storage.DeleteDirectory(destination);

                throw;
            }
        }

        private void copyDirectory(DirectoryArchiveReader source, string destinationPath, CancellationToken cancellationToken)
        {
            string sourceRoot = source.GetFullPath(string.Empty);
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

        public Live<BeatmapSetInfo> Register(BeatmapSetInfo prepared, CancellationToken token, Action<BeatmapInfo, BeatmapInfo>? refreshChart = null)
        {
            string path = resolvePath(prepared);
            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException(path);

            return realm.Write(r =>
            {
                token.ThrowIfCancellationRequested();
                string ruleset = prepared.Beatmaps[0].Ruleset.ShortName;
                var versions = r.All<BeatmapSetInfo>()
                                .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == $1", prepared.FilesystemStoragePath, prepared.IsExternalFilesystemStorage)
                                .OrderBy(s => s.FilesystemUnavailable)
                                .AsEnumerable().Where(set => set.Beatmaps.Any(b => b.Ruleset.ShortName == ruleset)).ToArray();

                // Only an explicit undo can cancel deletion. Old pending records may coexist with a newer active set.
                if (versions.Any(s => s.DeletePending) && !versions.Any(s => !s.DeletePending && !s.FilesystemUnavailable))
                    throw new PendingDeletionException();

                var current = versions.FirstOrDefault(s => !s.DeletePending && sameCharts(s, prepared));
                if (current == null)
                {
                    var storedRuleset = r.All<RulesetInfo>().FirstOrDefault(info => info.ShortName == ruleset);
                    if (storedRuleset?.Available != true)
                        throw new InvalidOperationException($"Unable to import beatmaps because ruleset '{ruleset}' is not available locally.");

                    foreach (var beatmap in prepared.Beatmaps)
                        beatmap.Ruleset = storedRuleset;

                    current = r.Add(prepared);
                }
                else
                {
                    current.FilesystemUnavailable = false;
                    current.ExternalLibraryRootPath = prepared.ExternalLibraryRootPath;
                    for (int i = 0; i < current.Beatmaps.Count; i++)
                    {
                        var beatmap = current.Beatmaps[i];
                        beatmap.LocalFilePath = prepared.Beatmaps[i].LocalFilePath;
                        refreshChart?.Invoke(beatmap, prepared.Beatmaps[i]);
                    }
                }

                var previous = versions.Where(s => s.ID != current.ID && !s.DeletePending).ToArray();
                foreach (var set in previous)
                    set.FilesystemUnavailable = true;

                if (previous.Length > 0)
                    relinkUnchangedScores(previous, current);

                return current.ToLive(realm);
            });
        }

        // The set hash covers concatenated chart bytes, without file boundaries.
        private static bool sameCharts(BeatmapSetInfo set, BeatmapSetInfo prepared)
            => set.Hash == prepared.Hash && set.Beatmaps.Count == prepared.Beatmaps.Count
                                        && set.Beatmaps[0].Ruleset.ShortName == prepared.Beatmaps[0].Ruleset.ShortName
                                        && set.Beatmaps.Select(b => b.Hash).SequenceEqual(prepared.Beatmaps.Select(b => b.Hash));

        private static void relinkUnchangedScores(IEnumerable<BeatmapSetInfo> retired, BeatmapSetInfo current)
        {
            string ruleset = current.Beatmaps[0].Ruleset.ShortName;
            var currentCharts = current.Beatmaps.ToDictionary(beatmap => beatmap.Hash, StringComparer.Ordinal);

            foreach (var previous in retired.SelectMany(set => set.Beatmaps))
            {
                string hash = previous.Hash;
                if (previous.Ruleset.ShortName != ruleset || string.IsNullOrEmpty(hash)
                    || !currentCharts.TryGetValue(hash, out var replacement))
                    continue;

                foreach (var score in previous.Scores.Where(score => !score.DeletePending && score.BeatmapHash == hash).ToArray())
                    score.BeatmapInfo = replacement;
            }
        }

        internal sealed class PendingDeletionException : InvalidOperationException
        {
            public PendingDeletionException()
                : base("This song is pending deletion. Undo the deletion before refreshing the folder.")
            {
            }
        }
    }
}
