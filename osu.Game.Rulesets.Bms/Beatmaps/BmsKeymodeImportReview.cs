// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Game.Rulesets.Bms.Difficulty;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    public sealed record BmsKeymodeIssue(string Filename, string Hash, IReadOnlyList<BmsKeymode> Compatible);

    public sealed class BmsKeymodeImportReview
    {
        private readonly BmsKeymodeIssue? target;
        internal BmsKeymode? Mode { get; }
        public List<BmsKeymodeIssue> Issues { get; } = new List<BmsKeymodeIssue>();

        public BmsKeymodeImportReview()
        {
        }

        public BmsKeymodeImportReview(BmsKeymodeIssue target, BmsKeymode mode)
        {
            if (!target.Compatible.Contains(mode))
                throw new InvalidDataException("The chosen key mode cannot represent the lanes in this chart.");

            this.target = target;
            Mode = mode;
        }

        internal bool Matches(string filename, string hash)
            => target != null && target.Hash == hash && string.Equals(target.Filename, filename, StringComparison.OrdinalIgnoreCase);

        internal void CheckApplied(bool applied)
        {
            if (target != null && !applied)
                throw new InvalidDataException("The original chart has changed or cannot be read with the selected key mode. Scan it again.");
        }
    }

    public sealed record BmsKeymodeReportEntry(string Folder, BmsKeymodeIssue Issue, Func<BmsKeymode, CancellationToken, Task> Retry);
}
