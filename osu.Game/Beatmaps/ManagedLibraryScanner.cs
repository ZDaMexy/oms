// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace osu.Game.Beatmaps
{
    public class ManagedLibraryScanner
    {
        private readonly ExternalLibraryScanner scanner;
        private readonly ExternalLibraryScanner.ScanRootDefinition[] roots;

        public Func<string, string, CancellationToken, Task>? BmsDirectoryImporter { get; set; }

        public Func<string, string, bool>? BmsDirectoryShouldImport { get; set; }

        public Func<string, CancellationToken, Task>? ManiaDirectoryImporter { get; set; }

        public Func<string, bool>? ManiaDirectoryShouldImport { get; set; }

        public ManagedLibraryScanner(ExternalLibraryScanner scanner, IEnumerable<ExternalLibraryScanner.ScanRootDefinition> roots)
        {
            this.scanner = scanner;
            this.roots = roots.ToArray();
        }

        public Task RefreshDirectory(string path, ExternalLibraryRootType type, bool external, CancellationToken token = default,
                                     Func<string, string, CancellationToken, Task>? bmsImport = null, string? registeredRoot = null)
            => scanner.RefreshDirectory(path, type, external, roots, BmsDirectoryImporter, ManiaDirectoryImporter, token, bmsImport, registeredRoot);

        public Task<ExternalLibraryScanner.ScanResult> ScanAllRoots(IProgress<ExternalLibraryScanner.ScanProgress>? progress = null, CancellationToken cancellationToken = default)
            => ScanAllRoots(ExternalLibraryScanner.ScanMode.Rebuild, progress, cancellationToken);

        public Task<ExternalLibraryScanner.ScanResult> ScanAllRoots(ExternalLibraryScanner.ScanMode mode, IProgress<ExternalLibraryScanner.ScanProgress>? progress = null,
                                                                    CancellationToken cancellationToken = default)
            => scanner.ScanRoots(roots, mode, progress, cancellationToken, BmsDirectoryImporter, ManiaDirectoryImporter, BmsDirectoryShouldImport, ManiaDirectoryShouldImport);
    }
}
