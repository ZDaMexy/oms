// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;

namespace osu.Game.Tests.Beatmaps
{
    [TestFixture]
    public class ExternalLibraryScannerTest
    {
        [Test]
        public void TestRootRegistrationNormalisesSeparatorsAndRejectsOverlap()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestRootRegistrationNormalisesSeparatorsAndRejectsOverlap));
            string root = createBmsRoot(storage, "library", "set");
            var config = new ExternalLibraryConfig(storage);
            Assert.That(config.AddRoot(root + Path.DirectorySeparatorChar, ExternalLibraryRootType.BMS), Is.True);
            Assert.That(config.AddRoot(root.ToUpperInvariant(), ExternalLibraryRootType.BMS), Is.False);
            Assert.That(config.AddRoot(Path.Combine(root, "set"), ExternalLibraryRootType.BMS), Is.False);
            Assert.That(config.AddRoot(Path.GetDirectoryName(root)!, ExternalLibraryRootType.BMS), Is.False);
            Assert.That(config.RemoveRoot(root), Is.True);
            Assert.That(config.Roots, Is.Empty);
        }

        [Test]
        public async Task TestUnregisterWaitsForScanAndPreventsLaterReimport()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestUnregisterWaitsForScanAndPreventsLaterReimport));
            string rootPath = createBmsRoot(storage, "library", "set");
            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(rootPath, ExternalLibraryRootType.BMS);
            var started = new TaskCompletionSource<bool>();
            var release = new TaskCompletionSource<bool>();
            int imports = 0;
            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = async (_, _, _) =>
                {
                    imports++;
                    started.SetResult(true);
                    await release.Task.ConfigureAwait(false);
                },
            };
            var root = config.Roots.Single();
            var scan = scanner.ScanAllRoots();
            await started.Task.ConfigureAwait(false);
            var removal = scanner.RemoveRoot(root);
            Assert.That(removal.IsCompleted, Is.False);
            release.SetResult(true);
            await scan.ConfigureAwait(false);
            await removal.ConfigureAwait(false);
            await scanner.ScanAllRoots().ConfigureAwait(false);
            Assert.That(imports, Is.EqualTo(1));
            Assert.That(config.Roots, Is.Empty);
            Assert.That(Directory.Exists(rootPath), Is.True);
        }

        [Test]
        public async Task TestSingleRefreshHonoursRecordedRootInLegacyOverlappingConfig()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestSingleRefreshHonoursRecordedRootInLegacyOverlappingConfig));
            string parent = createBmsRoot(storage, "outer", "inner");
            string nested = Path.Combine(parent, "inner");
            var legacy = new[] { parent, nested }.Select(path => new ExternalLibraryRoot { Path = path, Type = ExternalLibraryRootType.BMS, Enabled = true });
            File.WriteAllText(storage.GetFullPath("library-roots.json"), JsonConvert.SerializeObject(legacy));
            var config = new ExternalLibraryConfig(storage);
            string? seen = null;
            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (_, root, _) =>
                {
                    seen = root;
                    return Task.CompletedTask;
                },
            };
            var libraries = new ManagedLibraryScanner(scanner, Array.Empty<ExternalLibraryScanner.ScanRootDefinition>());
            await libraries.RefreshDirectory(nested, ExternalLibraryRootType.BMS, true, registeredRoot: parent).ConfigureAwait(false);
            Assert.That(seen, Is.EqualTo(parent));
            config.RemoveRoot(parent);
            await libraries.RefreshDirectory(nested, ExternalLibraryRootType.BMS, true, registeredRoot: parent).ConfigureAwait(false);
            Assert.That(seen, Is.EqualTo(nested));
        }

        [Test]
        public async Task TestRefreshSelectedFolderAndRegisteredRoot()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestRefreshSelectedFolderAndRegisteredRoot));
            string root = createBmsRoot(storage, "first", "a", "b");
            string other = createBmsRoot(storage, "second", "c");
            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);
            config.AddRoot(other, ExternalLibraryRootType.BMS);
            var seen = new List<(string Directory, string Root)>();
            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (path, registered, _) =>
                {
                    seen.Add((path, registered));
                    return Task.CompletedTask;
                },
            };
            var libraries = new ManagedLibraryScanner(scanner, Array.Empty<ExternalLibraryScanner.ScanRootDefinition>());
            string song = Path.Combine(root, "a");
            await libraries.RefreshDirectory(song, ExternalLibraryRootType.BMS, true).ConfigureAwait(false);
            Assert.That(seen, Is.EqualTo(new[] { (song, root) }));
            seen.Clear();
            var selected = config.Roots[0];
            var result = await scanner.RescanRegisteredRoot(selected, null, CancellationToken.None).ConfigureAwait(false);
            Assert.That(result.Imported, Is.EqualTo(2));
            Assert.That(seen, Is.EquivalentTo(new[] { (song, root), (Path.Combine(root, "b"), root) }));
            Assert.That(selected.LastScanTime, Is.Not.Null);
            await scanner.RemoveRoot(selected).ConfigureAwait(false);
            Assert.ThrowsAsync<IOException>(() => libraries.RefreshDirectory(song, ExternalLibraryRootType.BMS, true));
            Assert.That((await scanner.RescanRegisteredRoot(selected, null, CancellationToken.None).ConfigureAwait(false)).Imported, Is.Zero);
        }

        [Test]
        public async Task TestProgressStaysBelowCompleteUntilLastRootFinishes()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestProgressStaysBelowCompleteUntilLastRootFinishes));

            string firstRoot = createBmsRoot(storage, "root-a", "set-a");
            string secondRoot = createBmsRoot(storage, "root-b", "set-b1", "set-b2");

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(firstRoot, ExternalLibraryRootType.BMS);
            config.AddRoot(secondRoot, ExternalLibraryRootType.BMS);

            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (_, _, _) => Task.CompletedTask,
            };

            var progressEvents = new List<ExternalLibraryScanner.ScanProgress>();

            var result = await scanner.ScanAllRoots(new ImmediateProgress<ExternalLibraryScanner.ScanProgress>(p => progressEvents.Add(p)));

            Assert.That(result.Imported, Is.EqualTo(3));
            Assert.That(result.Skipped, Is.EqualTo(0));
            Assert.That(result.Errors, Is.EqualTo(0));

            var secondRootStart = progressEvents.Single(p => p.RootIndex == 1 && p.CurrentDirectory == null && p.ProcessedDirectories == 0);

            Assert.That(secondRootStart.TotalDirectories, Is.EqualTo(3));
            Assert.That(secondRootStart.OverallProgress, Is.EqualTo(0.5f).Within(0.0001f));

            var secondRootActiveDirectory = progressEvents.First(p => p.RootIndex == 1 && p.CurrentDirectory != null && p.ProcessedDirectories == 1);

            Assert.That(secondRootActiveDirectory.OverallProgress, Is.LessThan(1f));
            Assert.That(progressEvents.Last().OverallProgress, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public async Task TestProgressReportsImportedSkippedAndErroredCounts()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestProgressReportsImportedSkippedAndErroredCounts));

            string root = storage.GetFullPath("root");
            Directory.CreateDirectory(root);

            createOsuDirectory(root, "valid-a", mania_osu_file);
            createOsuDirectory(root, "skip-me", standard_osu_file);
            createOsuDirectory(root, "error-me", mania_osu_file);

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.Mania);

            var scanner = new ExternalLibraryScanner(config)
            {
                ManiaDirectoryImporter = (directory, _) => Path.GetFileName(directory) == "error-me"
                    ? Task.FromException(new IOException("boom"))
                    : Task.CompletedTask,
            };

            var progressEvents = new List<ExternalLibraryScanner.ScanProgress>();

            var result = await scanner.ScanAllRoots(new ImmediateProgress<ExternalLibraryScanner.ScanProgress>(p => progressEvents.Add(p)), CancellationToken.None);

            Assert.That(result.Imported, Is.EqualTo(1));
            Assert.That(result.Skipped, Is.EqualTo(1));
            Assert.That(result.Errors, Is.EqualTo(1));

            Assert.That(progressEvents.Any(p => p.ImportedSoFar == 1), Is.True);
            Assert.That(progressEvents.Any(p => p.SkippedSoFar == 1), Is.True);
            Assert.That(progressEvents.Any(p => p.ErrorsSoFar == 1), Is.True);
            Assert.That(progressEvents.Last().ProcessedDirectories, Is.EqualTo(4));
        }

        [Test]
        public async Task TestManiaScanSkipsDirectoriesWithoutModeThreeBeatmaps()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestManiaScanSkipsDirectoriesWithoutModeThreeBeatmaps));

            string root = storage.GetFullPath("mania-root");
            Directory.CreateDirectory(root);

            createOsuDirectory(root, "standard-set", standard_osu_file);
            createOsuDirectory(root, "mania-set", mania_osu_file);

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.Mania);

            var scanner = new ExternalLibraryScanner(config)
            {
                ManiaDirectoryImporter = (_, _) => Task.CompletedTask,
            };

            var result = await scanner.ScanAllRoots(cancellationToken: CancellationToken.None).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.Imported, Is.EqualTo(1));
                Assert.That(result.Skipped, Is.EqualTo(1));
                Assert.That(result.Errors, Is.EqualTo(0));
            });
        }

        [Test]
        public async Task TestRecursiveScanIncludesRootAndNestedBeatmapDirectories()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestRecursiveScanIncludesRootAndNestedBeatmapDirectories));

            string root = storage.GetFullPath("recursive-root");
            Directory.CreateDirectory(root);
            File.WriteAllText(Path.Combine(root, "root-chart.bms"), string.Empty);

            string nestedCategory = Path.Combine(root, "packs");
            Directory.CreateDirectory(nestedCategory);
            createBeatmapDirectory(nestedCategory, "nested-set", ".bms");

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);

            var importedDirectories = new List<string>();
            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (directory, _, _) =>
                {
                    importedDirectories.Add(directory);
                    return Task.CompletedTask;
                },
            };

            var result = await scanner.ScanAllRoots(cancellationToken: CancellationToken.None).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.Imported, Is.EqualTo(2));
                Assert.That(result.Skipped, Is.Zero);
                Assert.That(result.Errors, Is.Zero);
                Assert.That(importedDirectories, Is.EquivalentTo(new[]
                {
                    root,
                    Path.Combine(nestedCategory, "nested-set"),
                }));
            });
        }

        [Test]
        public async Task TestIncrementalScanSkipsDirectoriesReportedAsAlreadyIndexed()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestIncrementalScanSkipsDirectoriesReportedAsAlreadyIndexed));

            string root = createBmsRoot(storage, "incremental-root", "existing-set", "new-set");

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);

            var importedDirectories = new List<string>();
            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (directory, _, _) =>
                {
                    importedDirectories.Add(directory);
                    return Task.CompletedTask;
                },
                BmsDirectoryShouldImport = (directory, _) => Path.GetFileName(directory) != "existing-set",
            };

            var result = await scanner.ScanAllRoots(ExternalLibraryScanner.ScanMode.Incremental, cancellationToken: CancellationToken.None).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.Imported, Is.EqualTo(1));
                Assert.That(result.Skipped, Is.EqualTo(1));
                Assert.That(result.Errors, Is.Zero);
                Assert.That(importedDirectories, Is.EquivalentTo(new[]
                {
                    Path.Combine(root, "new-set"),
                }));
            });
        }

        [Test]
        public async Task TestRebuildScanReimportsDirectoriesEvenWhenIncrementalFilterWouldSkipThem()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestRebuildScanReimportsDirectoriesEvenWhenIncrementalFilterWouldSkipThem));

            string root = createBmsRoot(storage, "rebuild-root", "existing-set", "new-set");

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);

            var importedDirectories = new List<string>();
            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (directory, _, _) =>
                {
                    importedDirectories.Add(directory);
                    return Task.CompletedTask;
                },
                BmsDirectoryShouldImport = (directory, _) => Path.GetFileName(directory) != "existing-set",
            };

            var result = await scanner.ScanAllRoots(ExternalLibraryScanner.ScanMode.Rebuild, cancellationToken: CancellationToken.None).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.Imported, Is.EqualTo(2));
                Assert.That(result.Skipped, Is.Zero);
                Assert.That(result.Errors, Is.Zero);
                Assert.That(importedDirectories, Is.EquivalentTo(new[]
                {
                    Path.Combine(root, "existing-set"),
                    Path.Combine(root, "new-set"),
                }));
            });
        }

        [Test]
        public async Task TestBmsScanPassesRegisteredRootToImporter()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestBmsScanPassesRegisteredRootToImporter));

            string root = createBmsRoot(storage, "root-with-nested", "set-a", "set-b");

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);

            var importedPairs = new List<(string Directory, string Root)>();

            var scanner = new ExternalLibraryScanner(config)
            {
                BmsDirectoryImporter = (directory, rootPath, _) =>
                {
                    importedPairs.Add((directory, rootPath));
                    return Task.CompletedTask;
                },
            };

            var result = await scanner.ScanAllRoots(cancellationToken: CancellationToken.None).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.Imported, Is.EqualTo(2));
                Assert.That(importedPairs.Select(pair => pair.Root).Distinct(), Is.EqualTo(new[] { root }));
                Assert.That(importedPairs.Select(pair => pair.Directory), Is.EquivalentTo(new[]
                {
                    Path.Combine(root, "set-a"),
                    Path.Combine(root, "set-b"),
                }));
            });
        }

        private static string createBmsRoot(TemporaryNativeStorage storage, string rootName, params string[] setNames)
        {
            string root = storage.GetFullPath(rootName);
            Directory.CreateDirectory(root);

            foreach (string setName in setNames)
                createBeatmapDirectory(root, setName, ".bms");

            return root;
        }

        private static void createBeatmapDirectory(string root, string directoryName, string extension)
        {
            string directory = Path.Combine(root, directoryName);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, $"chart{extension}"), string.Empty);
        }

        private static void createOsuDirectory(string root, string directoryName, string contents)
        {
            string directory = Path.Combine(root, directoryName);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "chart.osu"), contents);
        }

        private const string standard_osu_file = @"osu file format v14

[General]
Mode: 0
";

        private const string mania_osu_file = @"osu file format v14

[General]
Mode: 3
";

        private sealed class ImmediateProgress<T> : IProgress<T>
        {
            private readonly Action<T> report;

            public ImmediateProgress(Action<T> report)
            {
                this.report = report;
            }

            public void Report(T value) => report(value);
        }
    }
}
