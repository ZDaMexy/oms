// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Rulesets.Mania.Beatmaps;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class ManiaFilesystemLibraryTest
    {
        [TestCase(true)]
        [TestCase(false)]
        public async Task TestIncrementalChecksSkipOnlyAvailableDirectory(bool external)
        {
            using var storage = new TemporaryNativeStorage($"mania-incremental-{Guid.NewGuid():N}");
            string directory = storage.GetFullPath(external ? "external/set" : "chartmania/set");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "chart.osu"), chart);
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            var registered = external
                ? await importer.RegisterExternalDirectory(directory).ConfigureAwait(false)
                : await importer.RegisterManagedDirectory(directory).ConfigureAwait(false);
            var index = new FilesystemBeatmapIndex(storage, realm);
            string root = Path.GetDirectoryName(directory)!;
            bool indexed() => index.ActiveDirectories(root, ExternalLibraryRootType.Mania, external, default).Contains(directory.ToUpperInvariant());
            Assert.That(indexed(), Is.True);
            registered.ImportedBeatmapSet!.PerformWrite(set => set.FilesystemUnavailable = true);
            Assert.That(indexed(), Is.False);
            registered.ImportedBeatmapSet.PerformWrite(set =>
            {
                set.FilesystemUnavailable = false;
                set.DeletePending = true;
            });
            Assert.That(indexed(), Is.False);
            Assert.That(File.Exists(Path.Combine(directory, "chart.osu")), Is.True);
        }

        [Test]
        public async Task TestScanKeepsDeletionUntilExplicitUndo()
        {
            using var storage = new TemporaryNativeStorage($"mania-delete-{Guid.NewGuid():N}");
            string root = storage.GetFullPath("chartmania");
            string directory = Path.Combine(root, "set");
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "chart.osu");
            File.WriteAllText(file, chart);
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            var scanner = new ManagedLibraryScanner(new ExternalLibraryScanner(new ExternalLibraryConfig(storage), new FilesystemBeatmapIndex(storage, realm)),
                new[] { new ExternalLibraryScanner.ScanRootDefinition(root, ExternalLibraryRootType.Mania, false) })
            {
                ManiaDirectoryImporter = (path, ct) => importer.RegisterManagedDirectory(path, ct),
            };
            var manager = new ModelManager<BeatmapSetInfo>(storage, realm);
            var original = (await importer.RegisterManagedDirectory(directory).ConfigureAwait(false)).ImportedBeatmapSet!;
            var snapshot = original.PerformRead(set => set.Detach());
            Assert.That(manager.Delete(snapshot), Is.True);

            foreach (var mode in new[] { ExternalLibraryScanner.ScanMode.Incremental, ExternalLibraryScanner.ScanMode.Rebuild })
            {
                var scan = await scanner.ScanAllRoots(mode).ConfigureAwait(false);
                Assert.That((scan.Imported, scan.Skipped, scan.Errors), Is.EqualTo((0, 1, 0)));
                Assert.That(original.PerformRead(set => set.DeletePending), Is.True);
                Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count()), Is.EqualTo(1));
                File.AppendAllText(file, "\n");
            }

            File.WriteAllText(file, chart);
            manager.Undelete(snapshot);
            Assert.That((await scanner.ScanAllRoots().ConfigureAwait(false)).Imported, Is.EqualTo(1));
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Single().ID), Is.EqualTo(snapshot.ID));
            Assert.That(original.PerformRead(set => set.DeletePending), Is.False);
        }

        [Test]
        public async Task TestPendingHistoryCannotDeleteCurrentDirectoryOnRestart()
        {
            using var storage = new TemporaryNativeStorage($"mania-history-{Guid.NewGuid():N}");
            string directory = storage.GetFullPath("chartmania/set");
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "chart.osu");
            File.WriteAllText(file, chart);
            Guid current;
            using (var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME))
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var importer = new ManiaFolderImporter(storage, realm);
                var first = await importer.RegisterManagedDirectory(directory).ConfigureAwait(false);
                File.AppendAllText(file, "\n");
                current = (await importer.RegisterManagedDirectory(directory).ConfigureAwait(false)).ImportedBeatmapSet!.ID;
                first.ImportedBeatmapSet!.PerformWrite(set => set.DeletePending = true);
            }

            using var reopened = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            Assert.That(reopened.Run(r => r.All<BeatmapSetInfo>().Single().ID), Is.EqualTo(current));
            Assert.That(File.Exists(file), Is.True);
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        [TestCase(true, false, true)]
        public async Task TestDeletingParentKeepsNestedFilesButRemovesIndependentFolder(bool externalChild, bool unregister, bool deleteReference)
        {
            using var storage = new TemporaryNativeStorage($"mania-child-{Guid.NewGuid():N}");
            string parent = storage.GetFullPath("chartmania/parent");
            string child = Path.Combine(parent, "child");
            string standalone = storage.GetFullPath("chartmania/other");
            Directory.CreateDirectory(child);
            Directory.CreateDirectory(standalone);
            using (var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME))
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var importer = new ManiaFolderImporter(storage, realm);
                foreach (string directory in new[] { parent, child, standalone })
                {
                    File.WriteAllText(Path.Combine(directory, "chart.osu"), chart);
                    var imported = externalChild && directory == child
                        ? await importer.RegisterExternalDirectory(directory).ConfigureAwait(false)
                        : await importer.RegisterManagedDirectory(directory).ConfigureAwait(false);
                    if (directory != child || deleteReference)
                        imported.ImportedBeatmapSet!.PerformWrite(set => set.DeletePending = true);
                }

                if (unregister)
                    new FilesystemBeatmapIndex(storage, realm).Unregister(child, ExternalLibraryRootType.Mania, Array.Empty<string>(), () => { });
            }

            using var reopened = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            Assert.That(reopened.Run(r => r.All<BeatmapSetInfo>().Count()), Is.EqualTo(deleteReference ? 0 : 1));
            Assert.That(Directory.Exists(standalone), Is.False);
            Assert.That(File.Exists(Path.Combine(child, "chart.osu")), Is.True);
        }

        [Test]
        public async Task TestCopyFailureKeepsExistingFolderAndOriginalFiles()
        {
            using var storage = new TemporaryNativeStorage($"mania-copy-failure-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            string source = storage.GetFullPath("source");
            Directory.CreateDirectory(Path.Combine(source, "audio"));
            string file = Path.Combine(source, "chart.osu");
            string asset = Path.Combine(source, "audio", "sample.wav");
            File.WriteAllText(file, chart);
            File.WriteAllText(asset, "sample");
            string hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
            string occupied = storage.GetFullPath($"chartmania/source-{hash[..8]}");
            Directory.CreateDirectory(occupied);
            File.WriteAllText(Path.Combine(occupied, "keep.txt"), "keep");

            using (File.Open(asset, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.ThrowsAsync<IOException>(async () => await importer.Import(new ImportTask(source)).ConfigureAwait(false));

            Assert.That(Directory.GetDirectories(storage.GetFullPath("chartmania")), Is.EquivalentTo(new[] { occupied }));
            Assert.That(File.ReadAllText(file), Is.EqualTo(chart));
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count()), Is.Zero);

            var imported = await importer.Import(new ImportTask(source)).ConfigureAwait(false);
            Assert.That(imported.ImportedBeatmapSet, Is.Not.Null);
            Assert.That(File.ReadAllText(Path.Combine(occupied, "keep.txt")), Is.EqualTo("keep"));
            Assert.That(File.ReadAllText(Path.Combine(occupied + "-2", "audio", "sample.wav")), Is.EqualTo("sample"));
        }

        [Test]
        public async Task TestImportReusesPresentCopyAfterAnotherCopyWentMissing()
        {
            using var storage = new TemporaryNativeStorage($"mania-copy-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            string first = storage.GetFullPath("chartmania/a");
            string second = storage.GetFullPath("chartmania/b");
            foreach (string path in new[] { first, second })
            {
                Directory.CreateDirectory(path);
                File.WriteAllText(Path.Combine(path, "chart.osu"), chart);
            }

            await importer.RegisterManagedDirectory(first).ConfigureAwait(false);
            var present = await importer.RegisterManagedDirectory(second).ConfigureAwait(false);
            Directory.Move(first, storage.GetFullPath("outside"));
            var imported = await importer.Import(new ImportTask(storage.GetFullPath("outside"))).ConfigureAwait(false);
            Assert.That(imported.ImportedBeatmapSet!.ID, Is.EqualTo(present.ImportedBeatmapSet!.ID));
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count()), Is.EqualTo(2));
        }

        [Test]
        public async Task TestDuplicateSourcesAndUnavailableRecoveryPreserveManagedFiles()
        {
            using var storage = new TemporaryNativeStorage($"mania-library-{Guid.NewGuid():N}");
            string managed = storage.GetFullPath("chartmania/set");
            string external = storage.GetFullPath("external/set");
            Directory.CreateDirectory(managed);
            Directory.CreateDirectory(external);
            File.WriteAllText(Path.Combine(managed, "chart.osu"), chart);
            File.WriteAllText(Path.Combine(external, "chart.osu"), chart);
            Guid id;
            using (var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME))
            {
                using var rulesets = new RealmRulesetStore(realm, storage);
                var importer = new ManiaFolderImporter(storage, realm);
                var first = await importer.RegisterManagedDirectory(managed).ConfigureAwait(false);
                id = first.ImportedBeatmapSet!.PerformRead(s => s.ID);
                var second = await importer.RegisterExternalDirectory(external).ConfigureAwait(false);
                Assert.That(second.ImportedBeatmapSet!.PerformRead(s => s.ID), Is.Not.EqualTo(id));
                Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count(s => !s.DeletePending && !s.FilesystemUnavailable)), Is.EqualTo(2));
                var index = new FilesystemBeatmapIndex(storage, realm);
                index.Reconcile(storage.GetFullPath("chartmania"), ExternalLibraryRootType.Mania, false, Array.Empty<string>());
                Assert.That(index.ActiveDirectories(storage.GetFullPath("chartmania"), ExternalLibraryRootType.Mania, false, default), Is.Empty);
                File.Move(Path.Combine(managed, "chart.osu"), Path.Combine(managed, "renamed.osu"));
                var recovered = await importer.RegisterManagedDirectory(managed).ConfigureAwait(false);
                Assert.That(recovered.ImportedBeatmapSet!.PerformRead(s => s.ID), Is.EqualTo(id));
                Assert.That(recovered.ImportedBeatmapSet.PerformRead(s => s.Beatmaps[0].LocalFilePath), Is.EqualTo("renamed.osu"));
            }

            using (var reopened = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME))
            {
                Assert.That(reopened.Run(r => r.Find<BeatmapSetInfo>(id)!.FilesystemUnavailable), Is.False);
                Assert.That(File.Exists(Path.Combine(managed, "renamed.osu")), Is.True);
                Assert.That(File.Exists(Path.Combine(external, "chart.osu")), Is.True);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestRegistrationRejectsDirectoryWithoutValidManiaCharts(bool external)
        {
            using var storage = new TemporaryNativeStorage($"mania-invalid-{Guid.NewGuid():N}");
            string directory = storage.GetFullPath(external ? "external" : "chartmania/set");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "broken.osu"), "not a valid osu file");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            Assert.ThrowsAsync<InvalidDataException>(async () =>
            {
                if (external)
                    await importer.RegisterExternalDirectory(directory).ConfigureAwait(false);
                else
                    await importer.RegisterManagedDirectory(directory).ConfigureAwait(false);
            });
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count()), Is.Zero);
            Assert.That(File.Exists(Path.Combine(directory, "broken.osu")), Is.True);
        }

        [Test]
        public async Task TestOnlyDecodedManiaChartsEnterTheLibrary()
        {
            using var storage = new TemporaryNativeStorage($"mania-mode-{Guid.NewGuid():N}");
            string directory = storage.GetFullPath("chartmania/set");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "a.osu"), chart.Replace("Mode: 3", "mode: 3"));
            File.WriteAllText(Path.Combine(directory, "b.osu"), chart);
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);

            var result = await new ManiaFolderImporter(storage, realm).RegisterManagedDirectory(directory).ConfigureAwait(false);
            Assert.That(result.SkippedBeatmapFiles, Is.EquivalentTo(new[] { "a.osu" }));
            var stored = result.ImportedBeatmapSet!.PerformRead(set => set.Beatmaps.Single().Detach());
            Assert.That(stored.LocalFilePath, Is.EqualTo("b.osu"));
            Assert.That(stored.Ruleset.ShortName, Is.EqualTo(ManiaRuleset.SHORT_NAME));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task TestRebuildComparesContentWithUnchangedSizeAndTimestamp(bool external)
        {
            using var storage = new TemporaryNativeStorage($"mania-content-{Guid.NewGuid():N}");
            string directory = storage.GetFullPath(external ? "external/set" : "chartmania/set");
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "chart.osu");
            File.WriteAllText(file, chart);
            var timestamp = File.GetLastWriteTimeUtc(file);
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            Task<ManiaFolderImporter.FolderImportResult> rebuild()
                => external ? importer.RegisterExternalDirectory(directory) : importer.RegisterManagedDirectory(directory);

            var original = (await rebuild().ConfigureAwait(false)).ImportedBeatmapSet!;
            var same = (await rebuild().ConfigureAwait(false)).ImportedBeatmapSet!;
            Assert.That(same.ID, Is.EqualTo(original.ID));

            File.WriteAllText(file, chart.Replace("Library test", "Library edit"));
            File.SetLastWriteTimeUtc(file, timestamp);
            var edited = (await rebuild().ConfigureAwait(false)).ImportedBeatmapSet!;
            Assert.That(edited.ID, Is.Not.EqualTo(original.ID));
            Assert.That(edited.PerformRead(s => s.Beatmaps.Single().Metadata.Title), Is.EqualTo("Library edit"));
            Assert.That(original.PerformRead(s => s.FilesystemUnavailable), Is.True);

            File.WriteAllText(file, chart);
            File.SetLastWriteTimeUtc(file, timestamp);
            Assert.That((await rebuild().ConfigureAwait(false)).ImportedBeatmapSet!.ID, Is.EqualTo(original.ID));
            File.Copy(file, Path.Combine(directory, "duplicate.osu"));
            var duplicate = await rebuild().ConfigureAwait(false);
            Assert.That(duplicate.ImportedBeatmapSet!.ID, Is.EqualTo(original.ID));
            Assert.That(duplicate.SkippedBeatmapFiles, Is.EquivalentTo(new[] { "duplicate.osu" }));
        }

        [Test]
        public async Task TestLockedManiaFileReportsFailureAndPreservesMissingSourceIndex()
        {
            using var storage = new TemporaryNativeStorage($"mania-locked-scan-{Guid.NewGuid():N}");
            string root = storage.GetFullPath("external");
            string first = Path.Combine(root, "first");
            string second = Path.Combine(root, "second");
            Directory.CreateDirectory(first);
            Directory.CreateDirectory(second);
            string lockedChart = Path.Combine(first, "chart.osu");
            string missingChart = Path.Combine(second, "chart.osu");
            File.WriteAllText(lockedChart, chart);
            File.WriteAllText(missingChart, chart);
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            var importer = new ManiaFolderImporter(storage, realm);
            var config = new ExternalLibraryConfig(storage);
            config.AddRoot(root, ExternalLibraryRootType.Mania);
            var scanner = new ExternalLibraryScanner(config, new FilesystemBeatmapIndex(storage, realm))
            {
                ManiaDirectoryImporter = (path, ct) => importer.RegisterExternalDirectory(path, ct),
            };
            await scanner.ScanAllRoots().ConfigureAwait(false);
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count(s => !s.FilesystemUnavailable)), Is.EqualTo(2));
            File.Delete(missingChart);
            using (File.Open(lockedChart, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var failed = await scanner.ScanAllRoots().ConfigureAwait(false);
                Assert.That(failed.Errors, Is.EqualTo(1));
                Assert.That(failed.Imported, Is.Zero);
                Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count(s => !s.FilesystemUnavailable)), Is.EqualTo(2));
            }

            var recovered = await scanner.ScanAllRoots().ConfigureAwait(false);
            Assert.That(recovered.Errors, Is.Zero);
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Count(s => !s.FilesystemUnavailable)), Is.EqualTo(1));
            Assert.That(File.Exists(lockedChart), Is.True);
        }

        private const string chart = @"osu file format v14

[General]
Mode: 3

[Metadata]
Title: Library test
Artist: OMS
Creator: OMS
Version: 4K

[Difficulty]
CircleSize: 4
OverallDifficulty: 5
HPDrainRate: 5
SliderMultiplier: 1.4
SliderTickRate: 1

[TimingPoints]
0,500,4,2,1,100,1,0

[HitObjects]
64,192,1000,1,0,0:0:0:0:
";
    }
}
