// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using osu.Framework.Platform;
using osu.Game.Database;
using Realms;

namespace osu.Game.Beatmaps
{
    /// <summary>
    /// Index availability only: never deletes files or historical beatmap identities.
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

        private void setUnavailable(string root, ExternalLibraryRootType type, bool external, Func<BeatmapSetInfo, bool> missing, bool includeChildren = true, Action? beforeCommit = null)
        {
            string ruleset = type == ExternalLibraryRootType.BMS ? "bms" : "mania";
            string storedRoot = external ? NormalisePath(root) : Path.GetRelativePath(storage.GetFullPath(string.Empty), NormalisePath(root)).Replace(Path.DirectorySeparatorChar, '/');
            string prefix = Path.TrimEndingDirectorySeparator(storedRoot).TrimEnd('/', '\\');
            string windowsPrefix = prefix.Replace('/', '\\') + '\\';
            string standardPrefix = prefix.Replace('\\', '/') + '/';
            realm.Write(r =>
            {
                // External import stores a full Windows path; managed import stores a standardised relative path.
                // Include the root itself and use a separator boundary so e.g. "pack2" is never claimed by "pack".
                const string active = "DeletePending == false AND FilesystemUnavailable == false AND IsExternalFilesystemStorage == $0 AND ";
                var sets = r.All<BeatmapSetInfo>();
                var candidates = includeChildren
                    ? sets.Filter(active + "(FilesystemStoragePath ==[c] $1 OR FilesystemStoragePath BEGINSWITH[c] $2 OR FilesystemStoragePath BEGINSWITH[c] $3)",
                        external, storedRoot, windowsPrefix, standardPrefix)
                    : sets.Filter(active + "FilesystemStoragePath ==[c] $1", external, storedRoot);
                foreach (var set in candidates.ToArray())
                {
                    if (set.Beatmaps.Any(b => b.Ruleset.ShortName == ruleset) && missing(set))
                        set.FilesystemUnavailable = true;
                }

                // A failed configuration write must leave the indexed songs visible.
                beforeCommit?.Invoke();
            });
        }

        private string resolvePath(BeatmapSetInfo set)
            => NormalisePath(set.IsExternalFilesystemStorage ? set.FilesystemStoragePath! : storage.GetFullPath(set.FilesystemStoragePath!));

        public static void RelinkUnchangedScores(Realm realm, BeatmapSetInfo current)
        {
            // A rebuild can change which difficulties make up a set, including after a decoder upgrade.
            // Scores for unchanged chart bytes still belong to the same playable chart in this directory.
            var retired = realm.All<BeatmapSetInfo>()
                               .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == $1 AND DeletePending == false AND FilesystemUnavailable == true",
                                   current.FilesystemStoragePath, current.IsExternalFilesystemStorage)
                               .ToArray();

            if (retired.Length == 0)
                return;

            string ruleset = current.Beatmaps.First().Ruleset.ShortName;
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

        public static void SupersedeDirectory(Realm realm, BeatmapSetInfo replacement)
        {
            string ruleset = replacement.Beatmaps.First().Ruleset.ShortName;
            foreach (var set in realm.All<BeatmapSetInfo>()
                                     .Filter("FilesystemStoragePath ==[c] $0 AND IsExternalFilesystemStorage == $1 AND DeletePending == false AND FilesystemUnavailable == false",
                                         replacement.FilesystemStoragePath, replacement.IsExternalFilesystemStorage)
                                     .ToList())
            {
                if (set.ID != replacement.ID && set.Beatmaps.Any(b => b.Ruleset.ShortName == ruleset))
                    set.FilesystemUnavailable = true;
            }
        }
    }
}
