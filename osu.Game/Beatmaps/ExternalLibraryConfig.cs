// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using osu.Framework.Logging;
using osu.Framework.Platform;

namespace osu.Game.Beatmaps
{
    /// <summary>
    /// Manages a JSON-based configuration file for registered external beatmap library roots.
    /// File: <c>library-roots.json</c> in the OMS data root.
    /// </summary>
    public class ExternalLibraryConfig
    {
        private const string config_filename = "library-roots.json";

        private readonly Storage storage;
        private readonly object writeLock = new object();
        private volatile List<ExternalLibraryRoot> roots = new List<ExternalLibraryRoot>();

        public IReadOnlyList<ExternalLibraryRoot> Roots => roots;
        public bool LoadFailed { get; private set; }

        public ExternalLibraryConfig(Storage storage)
        {
            this.storage = storage;
            load();
        }

        /// <summary>
        /// Add a new library root. No-op if the path is already registered.
        /// </summary>
        public bool AddRoot(string path, ExternalLibraryRootType type)
        {
            string normalised = FilesystemBeatmapIndex.NormalisePath(path);

            lock (writeLock)
            {
                if (roots.Any(r => FilesystemBeatmapIndex.ContainsPath(r.Path, normalised) || FilesystemBeatmapIndex.ContainsPath(normalised, r.Path)))
                    return false;

                if (!Directory.Exists(normalised))
                    throw new DirectoryNotFoundException($"External library root not found: {normalised}");

                for (DirectoryInfo? directory = new DirectoryInfo(normalised); directory != null; directory = directory.Parent)
                {
                    if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("External library roots cannot use directory links.");
                }

                var next = new List<ExternalLibraryRoot>(roots)
                {
                    new ExternalLibraryRoot { Path = normalised, Type = type, Enabled = true },
                };

                save(next);
                roots = next;
                return true;
            }
        }

        /// <summary>
        /// Called only by the scanner while it owns the registration being removed.
        /// </summary>
        internal void RemoveRoot(ExternalLibraryRoot root)
        {
            lock (writeLock)
            {
                var next = new List<ExternalLibraryRoot>(roots);
                if (!next.Remove(root))
                    throw new InvalidOperationException("The external library registration has changed.");

                save(next);
                roots = next;
            }
        }

        internal bool MarkScanned(ExternalLibraryRoot root)
        {
            lock (writeLock)
            {
                var previous = root.LastScanTime;
                root.LastScanTime = DateTimeOffset.UtcNow;

                try
                {
                    save(roots);
                    return true;
                }
                catch (SaveException ex)
                {
                    root.LastScanTime = previous;
                    Logger.Error(ex, $"Could not record the last external library scan: {root.Path}", LoggingTarget.Database);
                    return false;
                }
            }
        }

        /// <summary>
        /// Get all enabled roots of the specified type.
        /// </summary>
        public IEnumerable<ExternalLibraryRoot> GetEnabledRoots(ExternalLibraryRootType? type = null)
            => roots.Where(r => r.Enabled && (type == null || r.Type == type));

        private void load()
        {
            try
            {
                if (!storage.Exists(config_filename))
                    return;

                using var stream = storage.GetStream(config_filename);
                using var reader = new StreamReader(stream);
                var loaded = JsonConvert.DeserializeObject<List<ExternalLibraryRoot>>(reader.ReadToEnd());

                // Offline roots are valid. Reject entries that cannot safely identify a library.
                if (loaded == null || loaded.Any(r => r == null || string.IsNullOrEmpty(r.Path) || !Path.IsPathFullyQualified(r.Path) || r.Path.Contains('\0') || !Enum.IsDefined(r.Type)))
                    throw new InvalidDataException("Invalid external library registration.");

                roots = loaded;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            {
                LoadFailed = true;
                Logger.Error(ex, "Failed to load external library configuration.");
            }
        }

        private void save(List<ExternalLibraryRoot> next)
        {
            if (LoadFailed)
                throw new InvalidDataException("Restore the external library configuration and restart OMS before editing it.");

            string target = storage.GetFullPath(config_filename);
            string temporary = $"{target}.{Guid.NewGuid():N}.tmp";

            try
            {
                // Only replace the old list once writing AND closing the new file have succeeded.
                File.WriteAllText(temporary, JsonConvert.SerializeObject(next, Formatting.Indented));
                File.Move(temporary, target, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
                {
                    Logger.Error(cleanup, "Failed to remove an unfinished library configuration.");
                }

                throw new SaveException(ex);
            }
        }

        internal sealed class SaveException : IOException
        {
            public SaveException(Exception cause)
                : base("Failed to save external library configuration.", cause)
            {
            }
        }
    }
}
