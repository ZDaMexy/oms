// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using Newtonsoft.Json;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Models;
using Realms;

namespace osu.Game.Beatmaps
{
    /// <summary>
    /// A realm model containing metadata for a beatmap set (containing multiple <see cref="BeatmapInfo"/>s).
    /// </summary>
    [MapTo("BeatmapSet")]
    public class BeatmapSetInfo : RealmObject, IHasGuidPrimaryKey, IHasRealmFiles, ISoftDelete, IEquatable<BeatmapSetInfo>, IBeatmapSetInfo
    {
        [PrimaryKey]
        public Guid ID { get; set; }

        [Indexed]
        public int OnlineID { get; set; } = -1;

        public DateTimeOffset DateAdded { get; set; }

        /// <summary>
        /// The date this beatmap set was first submitted.
        /// </summary>
        public DateTimeOffset? DateSubmitted { get; set; }

        /// <summary>
        /// The date this beatmap set was ranked.
        /// </summary>
        public DateTimeOffset? DateRanked { get; set; }

        [JsonIgnore]
        public IBeatmapMetadataInfo Metadata => Beatmaps.FirstOrDefault()?.Metadata ?? new BeatmapMetadata();

        public IList<BeatmapInfo> Beatmaps { get; } = null!;

        public IList<RealmNamedFileUsage> Files { get; } = null!;

        public string? FilesystemStoragePath { get; set; }

        /// <summary>
        /// Whether <see cref="FilesystemStoragePath"/> points to a user-managed external directory.
        /// External directories must only ever be read from and must never be renamed, deleted, or otherwise mutated by OMS.
        /// </summary>
        public bool IsExternalFilesystemStorage { get; set; }

        /// <summary>
        /// The filesystem source is no longer indexed. Keep its identity and score/collection links for recovery.
        /// This is not a request to delete the source directory.
        /// </summary>
        public bool FilesystemUnavailable { get; set; }

        /// <summary>
        /// Normalised external library root path captured when this set was imported or registered.
        /// This stays separate from <see cref="FilesystemStoragePath"/> so nested external-library groupings
        /// can remain stable even when the set directory is not the root itself.
        /// </summary>
        public string? ExternalLibraryRootPath { get; set; }

        /// <summary>
        /// Reserved scalar for forcing a carousel re-detach of this set after BMS difficulty-table metadata writes.
        /// </summary>
        /// <remarks>
        /// Currently unused. The original per-write bump was removed because, at large library scale, a single
        /// difficulty-table toggle matches thousands of sets and bumping each one produced a multi-minute carousel
        /// refresh storm (thousands of per-set re-detaches on the update thread). Difficulty-table changes now
        /// publish one metadata batch notification after persistence, without incrementing this column.
        /// The column is retained for database compatibility.
        /// </remarks>
        public long DifficultyTableRevision { get; set; }

        [Ignored]
        public BeatmapOnlineStatus Status
        {
            get => (BeatmapOnlineStatus)StatusInt;
            set => StatusInt = (int)value;
        }

        [MapTo(nameof(Status))]
        public int StatusInt { get; set; } = (int)BeatmapOnlineStatus.None;

        public bool DeletePending { get; set; }

        public string Hash { get; set; } = string.Empty;

        /// <summary>
        /// Whether deleting this beatmap set should be prohibited (due to it being a system requirement to be present).
        /// </summary>
        public bool Protected { get; set; }

        /// <summary>
        /// The offset in milliseconds applied to all beatmaps in the set via the website.
        /// </summary>
        [Ignored] // OMS does not persist official offsets in the local beatmap library.
        public short OnlineOffset { get; set; }

        public double MaxStarDifficulty => Beatmaps.Count == 0 ? 0 : Beatmaps.Max(b => b.StarRating);

        public double MaxLength => Beatmaps.Count == 0 ? 0 : Beatmaps.Max(b => b.Length);

        public double MaxBPM => Beatmaps.Count == 0 ? 0 : Beatmaps.Max(b => b.BPM);

        public BeatmapSetInfo(IEnumerable<BeatmapInfo>? beatmaps = null)
            : this()
        {
            ID = Guid.NewGuid();
            if (beatmaps != null)
                Beatmaps.AddRange(beatmaps);
        }

        [UsedImplicitly] // Realm
        private BeatmapSetInfo()
        {
        }

        public bool Equals(BeatmapSetInfo? other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other == null) return false;

            return ID == other.ID;
        }

        public override int GetHashCode()
        {
            // ReSharper disable once NonReadonlyMemberInGetHashCode
            return ID.GetHashCode();
        }

        public override string ToString() => Metadata.GetDisplayString();

        public bool Equals(IBeatmapSetInfo? other) => other is BeatmapSetInfo b && Equals(b);

        IEnumerable<IBeatmapInfo> IBeatmapSetInfo.Beatmaps => Beatmaps;

        IEnumerable<INamedFileUsage> IHasNamedFiles.Files => Files;

        public bool AllBeatmapsUpToDate => Beatmaps.All(b => b.MatchesOnlineVersion);
    }
}
