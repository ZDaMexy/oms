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
using osu.Game.Database;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Beatmaps;

namespace osu.Game.Tests.Beatmaps
{
    [TestFixture]
    public class ExternalLibraryScannerTest
    {
        [Test]
        public async Task TestRootRegistrationNormalisesSeparatorsAndRejectsOverlap()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestRootRegistrationNormalisesSeparatorsAndRejectsOverlap));
            string root = createBmsRoot(storage, "library", "set");
            var config = new ExternalLibraryConfig(storage);
            Assert.That(config.AddRoot(root + Path.DirectorySeparatorChar, ExternalLibraryRootType.BMS), Is.True);
            Assert.That(config.AddRoot(root.ToUpperInvariant(), ExternalLibraryRootType.BMS), Is.False);
            Assert.That(config.AddRoot(Path.Combine(root, "set"), ExternalLibraryRootType.BMS), Is.False);
            Assert.That(config.AddRoot(Path.GetDirectoryName(root)!, ExternalLibraryRootType.BMS), Is.False);
            await new ExternalLibraryScanner(config).RemoveRoot(config.Roots.Single()).ConfigureAwait(false);
            Assert.That(config.Roots, Is.Empty);
        }

        [Test]
        public async Task TestLockedConfigurationKeepsRootsAndScanTimesUntilRetry()
        {
            using var storage = new TemporaryNativeStorage($"{nameof(TestLockedConfigurationKeepsRootsAndScanTimesUntilRetry)}-{Guid.NewGuid():N}");
            string first = createBmsRoot(storage, "first", "one");
            string second = createBmsRoot(storage, "second", "two");
            string other = createBmsRoot(storage, "other", "three");
            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(first, ExternalLibraryRootType.BMS);
            config.AddRoot(second, ExternalLibraryRootType.BMS);
            var scanner = new ExternalLibraryScanner(config) { BmsDirectoryImporter = (_, _, _) => Task.CompletedTask };
            var root = config.Roots.First();
            string filename = storage.GetFullPath("library-roots.json");
            byte[] original = File.ReadAllBytes(filename);

            using (File.Open(filename, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Assert.That(() => config.AddRoot(other, ExternalLibraryRootType.Mania), Throws.InstanceOf<IOException>());
                Assert.That(config.Roots.Select(r => r.Path), Is.EqualTo(new[] { first, second }));
                Assert.CatchAsync<IOException>(() => scanner.RemoveRoot(root));
                Assert.That(config.Roots.First(), Is.SameAs(root));

                var result = await scanner.ScanAllRoots().ConfigureAwait(false);
                Assert.That(result.Imported, Is.EqualTo(2));
                Assert.That(result.Errors, Is.EqualTo(2));
                Assert.That(result.FirstErrorPath, Is.EqualTo(first));
                Assert.That(config.Roots.All(r => r.LastScanTime == null), Is.True);
                Assert.That(File.ReadAllBytes(filename), Is.EqualTo(original));
                Assert.That(new ExternalLibraryConfig(storage).Roots.Select(r => r.Path), Is.EqualTo(new[] { first, second }));
            }

            Assert.That(config.AddRoot(other, ExternalLibraryRootType.Mania), Is.True);
            await scanner.RemoveRoot(root).ConfigureAwait(false);
            await scanner.RescanRegisteredRoot(config.Roots.First(), null, CancellationToken.None).ConfigureAwait(false);
            var reopened = new ExternalLibraryConfig(storage);
            Assert.That(reopened.Roots.Select(r => r.Path), Is.EqualTo(new[] { second, other }));
            Assert.That(reopened.Roots.First().LastScanTime, Is.Not.Null);
            Assert.That(reopened.Roots.Last().LastScanTime, Is.Null);
            Assert.That(reopened.Roots.Last().Type, Is.EqualTo(ExternalLibraryRootType.Mania));
        }

        [TestCase("[{\"Path\":")]
        [TestCase("null")]
        [TestCase("[null]")]
        [TestCase("[{\"Path\":null}]")]
        [TestCase("[{\"Path\":\"relative\"}]")]
        public void TestInvalidConfigurationIsPreserved(string json)
        {
            using var storage = new TemporaryNativeStorage($"{nameof(TestInvalidConfigurationIsPreserved)}-{Guid.NewGuid():N}");
            string path = createBmsRoot(storage, "available", "song");
            string filename = storage.GetFullPath("library-roots.json");
            File.WriteAllText(filename, json);
            var config = new ExternalLibraryConfig(storage);
            Assert.That(config.Roots, Is.Empty);
            Assert.That(() => config.AddRoot(path, ExternalLibraryRootType.Mania), Throws.InstanceOf<InvalidDataException>());
            Assert.That(File.ReadAllText(filename), Is.EqualTo(json));

            File.WriteAllText(filename, "[]");
            Assert.That(new ExternalLibraryConfig(storage).AddRoot(path, ExternalLibraryRootType.Mania), Is.True);
        }

        [Test]
        public async Task TestOldRowCannotChangeANewRegistrationAtTheSamePath()
        {
            using var storage = new TemporaryNativeStorage($"{nameof(TestOldRowCannotChangeANewRegistrationAtTheSamePath)}-{Guid.NewGuid():N}");
            string path = createBmsRoot(storage, "library", "song");
            var config = new ExternalLibraryConfig(storage);
            var scanner = new ExternalLibraryScanner(config) { BmsDirectoryImporter = (_, _, _) => Task.CompletedTask };
            config.AddRoot(path, ExternalLibraryRootType.BMS);
            var old = config.Roots.Single();
            await scanner.RemoveRoot(old).ConfigureAwait(false);
            config.AddRoot(path, ExternalLibraryRootType.BMS);
            var current = config.Roots.Single();

            var result = await scanner.RescanRegisteredRoot(old, null, CancellationToken.None).ConfigureAwait(false);
            Assert.That(result.Imported, Is.Zero);
            await scanner.RemoveRoot(old).ConfigureAwait(false);
            Assert.That(config.Roots.Single(), Is.SameAs(current));
            Assert.That(new ExternalLibraryConfig(storage).Roots.Single().Path, Is.EqualTo(path));
            Assert.That(current.LastScanTime, Is.Null);
        }

        [Test]
        public async Task TestRemovingOneLegacyRegistrationAtTheSamePathKeepsTheOtherRuleset()
        {
            using var storage = new TemporaryNativeStorage($"{nameof(TestRemovingOneLegacyRegistrationAtTheSamePathKeepsTheOtherRuleset)}-{Guid.NewGuid():N}");
            string path = createBmsRoot(storage, "shared", "song");
            var roots = new[] { ExternalLibraryRootType.BMS, ExternalLibraryRootType.Mania }.Select(type => new ExternalLibraryRoot { Path = path, Type = type });
            File.WriteAllText(storage.GetFullPath("library-roots.json"), JsonConvert.SerializeObject(roots));
            var config = new ExternalLibraryConfig(storage);

            await new ExternalLibraryScanner(config).RemoveRoot(config.Roots.First()).ConfigureAwait(false);
            Assert.That(config.Roots.Single().Type, Is.EqualTo(ExternalLibraryRootType.Mania));
            Assert.That(new ExternalLibraryConfig(storage).Roots.Single().Type, Is.EqualTo(ExternalLibraryRootType.Mania));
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
            await scanner.RemoveRoot(config.Roots.First()).ConfigureAwait(false);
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
            Assert.That(progressEvents.Where(p => p.RootIndex == 1 && p.CurrentDirectory != null)
                                      .Select(p => (Path.GetFileName(p.CurrentDirectory), p.CurrentDirectoryIndex)).Distinct(),
                Is.EqualTo(new[] { ("root-b", 1), ("set-b1", 2), ("set-b2", 3) }));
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

            Assert.That(result.FirstErrorPath, Is.EqualTo(Path.Combine(root, "error-me")));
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
        public async Task TestIncrementalSkipsOnlyRegisteredDirectoriesAndRebuildImportsBoth()
        {
            using var storage = new TemporaryNativeStorage(nameof(TestIncrementalSkipsOnlyRegisteredDirectoriesAndRebuildImportsBoth));
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);

            string root = createBmsRoot(storage, "incremental-root", "existing-set", "new-set");
            string existing = Path.Combine(root, "existing-set");
            string added = Path.Combine(root, "new-set");
            const string notes = "#00111:0100\n#00112:0100\n#00113:0100\n#00114:0100\n#00115:0100\n";
            File.WriteAllText(Path.Combine(existing, "chart.bms"), "#TITLE Existing\n#ARTIST OMS\n#BPM 150\n" + notes);
            File.WriteAllText(Path.Combine(added, "chart.bms"), "#TITLE New\n#ARTIST OMS\n#BPM 160\n" + notes);

            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);
            var importer = new BmsFolderImporter(storage, realm);
            await importer.RegisterExternalDirectory(existing, root).ConfigureAwait(false);
            var imports = new List<string>();
            var scanner = new ExternalLibraryScanner(config, new FilesystemBeatmapIndex(storage, realm))
            {
                BmsDirectoryImporter = (dir, registeredRoot, token) =>
                {
                    imports.Add(dir);
                    return importer.RegisterExternalDirectory(dir, registeredRoot, token);
                },
            };

            var result = await scanner.ScanAllRoots(ExternalLibraryScanner.ScanMode.Incremental).ConfigureAwait(false);
            Assert.That((result.Imported, result.Skipped, result.Errors), Is.EqualTo((1, 1, 0)));
            Assert.That(imports, Is.EqualTo(new[] { added }));

            imports.Clear();
            result = await scanner.ScanAllRoots(ExternalLibraryScanner.ScanMode.Incremental).ConfigureAwait(false);
            Assert.That((result.Imported, result.Skipped, result.Errors), Is.EqualTo((0, 2, 0)));
            Assert.That(imports, Is.Empty);

            result = await scanner.ScanAllRoots(ExternalLibraryScanner.ScanMode.Rebuild).ConfigureAwait(false);
            Assert.That((result.Imported, result.Skipped, result.Errors), Is.EqualTo((2, 0, 0)));
            Assert.That(imports, Is.EquivalentTo(new[] { existing, added }));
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
