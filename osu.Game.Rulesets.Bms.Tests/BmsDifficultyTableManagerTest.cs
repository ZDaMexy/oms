// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.DifficultyTable;

namespace osu.Game.Rulesets.Bms.Tests
{
    [TestFixture]
    public class BmsDifficultyTableManagerTest
    {
        [TestCase(true)]
        [TestCase(false)]
        public async Task TestCheckOneChartKeepsSourceAndMetadataUnchanged(bool external)
        {
            using var storage = new TemporaryNativeStorage($"bms-diagnose-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);
            string root = storage.GetFullPath(external ? "external" : "chartbms");
            string folder = Path.Combine(root, "sensitive-directory");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "sensitive-name.bms");
            File.WriteAllText(file, "#TITLE Filesystem Test\n#ARTIST OMS\n#BPM 150\n#PLAYLEVEL 12\n#00111:AA00\n#00132:AA00\n#00133:AA00\n#00134:AA00\n#00135:AA00\n");
            byte[] original = File.ReadAllBytes(file);
            string md5 = Convert.ToHexStringLower(System.Security.Cryptography.MD5.HashData(original));
            var importer = new BmsFolderImporter(storage, realm);
            if (external)
                await importer.RegisterExternalDirectory(folder, root).ConfigureAwait(false);
            else
                await importer.RegisterManagedDirectory(folder).ConfigureAwait(false);

            var manager = importer.DifficultyTableManager;
            Guid id = realm.Run(r => r.All<BeatmapInfo>().Single().ID);
            string data() => realm.Run(r => r.Find<BeatmapInfo>(id)!.Metadata.RulesetDataJson);

            string check()
            {
                string before = data();
                string result = BmsDifficultyTableCheck.Check(id, storage, realm, manager.GetSources());
                Assert.That(data(), Is.EqualTo(before));
                Assert.That(result, Does.Not.Contain("sensitive"));
                Assert.That(result, Does.Not.Contain(root));
                return result;
            }

            Assert.That(check(), Does.Contain("没有收录"));
            string stale = data();
            string table = createTableMirror(storage, "diagnose", "Local test table", new TableEntry(md5.ToUpperInvariant(), "7"));
            var source = await manager.ImportFromPath(table).ConfigureAwait(false);
            Assert.That(check(), Does.Contain("与已启用的难度表一致").And.Contain(md5[..12]));
            var diagnosticSources = new[]
            {
                source with { Entries = Array.Empty<BmsDifficultyTableEntry>() },
                source with { DisplayName = file, LocalPath = folder },
                source with { Enabled = false, DisplayName = root },
            };
            string positions = BmsDifficultyTableCheck.Check(id, storage, realm, diagnosticSources);
            Assert.That(positions, Does.Contain("#2、#3（未启用）").And.Not.Contain("#1").And.Not.Contain("sensitive"));
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(original));

            File.AppendAllText(file, "\n");
            Assert.That(check(), Does.Contain("完整 MD5 不一致"));
            File.WriteAllBytes(file, original);
            await manager.SetSourceEnabledAsync(source.ID, false).ConfigureAwait(false);
            Assert.That(check(), Does.Contain("请启用"));
            await manager.SetSourceEnabledAsync(source.ID, true).ConfigureAwait(false);
            realm.Write(r => r.Find<BeatmapInfo>(id)!.Metadata.RulesetDataJson = "{");
            Assert.That(check(), Does.Contain("无法读取谱面保存的难度表资料"));
            realm.Write(r => r.Find<BeatmapInfo>(id)!.Metadata.RulesetDataJson = stale);
            Assert.That(check(), Does.Contain("谱库保存的表级不同"));
            realm.Write(r => r.Find<BeatmapInfo>(id)!.LocalFilePath = "../sensitive-name.bms");
            Assert.That(check(), Does.Contain("未读取文件"));
            realm.Write(r => r.Find<BeatmapInfo>(id)!.LocalFilePath = Path.GetFileName(file));
            File.Move(file, file + ".held");
            Assert.That(check(), Does.Contain("无法读取原谱"));
            Assert.That(File.Exists(file), Is.False);
            Assert.That(realm.Run(r => r.All<BeatmapSetInfo>().Single().FilesystemUnavailable), Is.False);
            Assert.That(File.ReadAllBytes(file + ".held"), Is.EqualTo(original));
        }

        [Test]
        public async Task TestSetupImportsThroughTheSharedManager()
        {
            using var storage = new TemporaryNativeStorage($"bms-setup-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            string table = createTableMirror(storage, "setup", "Setup table", new TableEntry("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "7"));
            var manager = BmsDifficultyTableManager.GetShared(storage, realm);
            IBmsDifficultyTableImporter importer = new BmsRuleset();

            await importer.ImportDifficultyTableAsync(storage, realm, table).ConfigureAwait(false);
            Assert.That(manager.GetEntriesForMd5("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa").Single().LevelLabel, Is.EqualTo("★7"));
        }

        [Test]
        public void TestBundledPresetsAreSeeded()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-presets-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            var manager = new BmsDifficultyTableManager(storage, realm);

            var sources = manager.GetSources();

            Assert.Multiple(() =>
            {
                Assert.That(sources.Count(source => source.IsPreset), Is.EqualTo(7));
                Assert.That(sources.Any(source => source.IsPreset && source.SourceName == "satellite" && source.DisplayName == "Satellite"), Is.True);
                Assert.That(sources.Any(source => source.IsPreset && source.SourceName == "stella" && source.DisplayName == "Stella"), Is.True);
            });
        }

        [Test]
        public async Task TestImportDirectoryViaHtmlWrapperPersistsCachedEntriesAcrossRestart()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-import-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string tableRoot = createTableMirror(storage, "satellite-local", "Satellite Local",
                new TableEntry("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "1"),
                new TableEntry("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "12"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var imported = await manager.ImportFromPath(tableRoot).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(imported.IsPreset, Is.False);
                Assert.That(imported.Enabled, Is.True);
                Assert.That(imported.DisplayName, Is.EqualTo("Satellite Local"));
                Assert.That(imported.Symbol, Is.EqualTo("★"));
                Assert.That(imported.LocalPath, Is.EqualTo(Path.GetFullPath(tableRoot)));
                Assert.That(imported.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★1", "★12" }));
            });

            var restartedManager = new BmsDifficultyTableManager(storage, realm);
            var restored = restartedManager.GetSources().Single(source => source.ID == imported.ID);

            Assert.Multiple(() =>
            {
                Assert.That(restored.DisplayName, Is.EqualTo(imported.DisplayName));
                Assert.That(restored.Entries.Select(entry => entry.Md5), Is.EqualTo(imported.Entries.Select(entry => entry.Md5)));
                Assert.That(restored.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(imported.Entries.Select(entry => entry.LevelLabel)));
            });
        }

        [Test]
        public async Task TestImportIntoPresetUpdatesExistingPresetSource()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-preset-import-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string tableRoot = createTableMirror(storage, "satellite-preset", "Satellite",
                new TableEntry("cccccccccccccccccccccccccccccccc", "3"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var preset = manager.GetSources().Single(source => source.IsPreset && source.SourceName == "satellite");

            var imported = await manager.ImportFromPath(tableRoot, preset.ID).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(imported.ID, Is.EqualTo(preset.ID));
                Assert.That(imported.IsPreset, Is.True);
                Assert.That(imported.Enabled, Is.True);
                Assert.That(imported.LocalPath, Is.EqualTo(Path.GetFullPath(tableRoot)));
                Assert.That(imported.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★3" }));
                Assert.That(manager.GetSources().Count(source => !source.IsPreset), Is.EqualTo(0));
            });
        }

        [Test]
        public async Task TestImportMatchingBundledPresetUsesSeededSource()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-preset-match-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string tableRoot = createTableMirror(storage, "custom-local-path", "Satellite",
                new TableEntry("ffffffffffffffffffffffffffffffff", "5"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var preset = manager.GetSources().Single(source => source.IsPreset && source.SourceName == "satellite");

            var imported = await manager.ImportFromPath(tableRoot).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(imported.ID, Is.EqualTo(preset.ID));
                Assert.That(imported.IsPreset, Is.True);
                Assert.That(imported.LocalPath, Is.EqualTo(Path.GetFullPath(tableRoot)));
                Assert.That(imported.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★5" }));
                Assert.That(manager.GetSources().Count(source => !source.IsPreset), Is.EqualTo(0));
            });
        }

        [Test]
        public async Task TestRemovingImportedPresetRestoresHiddenPresetPlaceholder()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-preset-remove-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string tableRoot = createTableMirror(storage, "satellite-preset-remove", "Satellite",
                new TableEntry("abababababababababababababababab", "7"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var preset = manager.GetSources().Single(source => source.IsPreset && source.SourceName == "satellite");
            var imported = await manager.ImportFromPath(tableRoot).ConfigureAwait(false);

            Assert.That(imported.ID, Is.EqualTo(preset.ID));

            manager.RemoveSource(imported.ID);

            var restored = manager.GetSources().Single(source => source.ID == imported.ID);

            Assert.Multiple(() =>
            {
                Assert.That(manager.GetSources().Count(source => source.IsPreset), Is.EqualTo(7));
                Assert.That(restored.IsPreset, Is.True);
                Assert.That(restored.LocalPath, Is.Null);
                Assert.That(restored.Enabled, Is.False);
                Assert.That(restored.Entries, Is.Empty);
                Assert.That(manager.GetEntriesForMd5("abababababababababababababababab"), Is.Empty);
            });
        }

        [Test]
        public async Task TestImportRemoteHeaderUrlPersistsCachedEntriesAcrossRestart()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-remote-header-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var server = new TestHttpServer();

            string headerPath = "/normal/normal_header.json";
            string bodyPath = "/normal/normal_body.json";
            string headerUrl = server.GetUrl(headerPath);

            server.SetResponse(headerPath,
                $"{{\n  \"data_url\": \"{server.GetUrl(bodyPath)}\",\n  \"last_update\": \"2026/04/09\",\n  \"name\": \"Online Normal\",\n  \"symbol\": \"☆\"\n}}",
                "application/json; charset=utf-8");
            server.SetResponse(bodyPath, createTableBodyJson(
                new TableEntry("11111111111111111111111111111111", "1"),
                new TableEntry("22222222222222222222222222222222", "4")),
                "application/json; charset=utf-8");

            var manager = new BmsDifficultyTableManager(storage, realm);
            var imported = await manager.ImportFromPath(headerUrl).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(imported.IsPreset, Is.False);
                Assert.That(imported.DisplayName, Is.EqualTo("Online Normal"));
                Assert.That(imported.Symbol, Is.EqualTo("☆"));
                Assert.That(imported.LocalPath, Is.EqualTo(headerUrl));
                Assert.That(imported.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "☆1", "☆4" }));
            });

            var restartedManager = new BmsDifficultyTableManager(storage, realm);
            var restored = restartedManager.GetSources().Single(source => source.ID == imported.ID);

            Assert.Multiple(() =>
            {
                Assert.That(restored.DisplayName, Is.EqualTo(imported.DisplayName));
                Assert.That(restored.LocalPath, Is.EqualTo(headerUrl));
                Assert.That(restored.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "☆1", "☆4" }));
            });
        }

        [Test]
        public async Task TestImportRemoteHtmlWrapperRefreshesRelativeSources()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-remote-html-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var server = new TestHttpServer();

            string indexPath = "/satellite/index.html";
            string headerPath = "/satellite/header.json";
            string bodyPath = "/satellite/body.json";

            server.SetResponse(indexPath,
                "<html><head><meta name=\"bmstable\" content=\"header.json\"></head><body></body></html>",
                "text/html; charset=utf-8");
            server.SetResponse(headerPath,
                "{\n  \"name\": \"Online Satellite\",\n  \"symbol\": \"★\",\n  \"data_url\": \"body.json\"\n}",
                "application/json; charset=utf-8");
            server.SetResponse(bodyPath, createTableBodyJson(
                new TableEntry("33333333333333333333333333333333", "2")),
                "application/json; charset=utf-8");

            var manager = new BmsDifficultyTableManager(storage, realm);
            var imported = await manager.ImportFromPath(server.GetUrl(indexPath)).ConfigureAwait(false);

            int eventCount = 0;
            manager.TableDataChanged += () => eventCount++;

            server.SetResponse(bodyPath, createTableBodyJson(
                new TableEntry("33333333333333333333333333333333", "2"),
                new TableEntry("44444444444444444444444444444444", "9")),
                "application/json; charset=utf-8");

            var refreshed = await manager.RefreshTable(imported.ID).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(eventCount, Is.EqualTo(1));
                Assert.That(refreshed.DisplayName, Is.EqualTo("Online Satellite"));
                Assert.That(refreshed.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★2", "★9" }));
                Assert.That(manager.GetEntriesForMd5("44444444444444444444444444444444").Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★9" }));
            });
        }

        [Test]
        public async Task TestImportRemoteHtmlWrapperWithoutNameKeepsStablePresetIdentity()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-remote-html-fallback-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var server = new TestHttpServer();

            string indexPath = "/satellite/index.html";
            string headerPath = "/satellite/header.json";
            string bodyPath = "/satellite/body.json";

            server.SetResponse(indexPath,
                "<html><head><meta name=\"bmstable\" content=\"header.json\"></head><body></body></html>",
                "text/html; charset=utf-8");
            server.SetResponse(headerPath,
                "{\n  \"symbol\": \"★\",\n  \"data_url\": \"body.json\"\n}",
                "application/json; charset=utf-8");
            server.SetResponse(bodyPath, createTableBodyJson(
                new TableEntry("56565656565656565656565656565656", "6")),
                "application/json; charset=utf-8");

            var manager = new BmsDifficultyTableManager(storage, realm);
            var preset = manager.GetSources().Single(source => source.IsPreset && source.SourceName == "satellite");

            var imported = await manager.ImportFromPath(server.GetUrl(indexPath)).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(imported.ID, Is.EqualTo(preset.ID));
                Assert.That(imported.IsPreset, Is.True);
                Assert.That(imported.DisplayName, Is.EqualTo("Satellite"));
                Assert.That(imported.LocalPath, Is.EqualTo(server.GetUrl(indexPath)));
                Assert.That(imported.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★6" }));
            });
        }

        [Test]
        public async Task TestImportRemoteHeaderRetriesTransientBodyFailure()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-remote-retry-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var server = new TestHttpServer();

            string headerPath = "/retry/header.json";
            string bodyPath = "/retry/body.json";

            server.SetResponse(headerPath,
                $"{{\n  \"data_url\": \"{server.GetUrl(bodyPath)}\",\n  \"name\": \"Retry Table\",\n  \"symbol\": \"★\"\n}}",
                "application/json; charset=utf-8");
            server.SetResponseSequence(bodyPath,
                new TestHttpServer.TestHttpResponse(HttpStatusCode.ServiceUnavailable, "text/plain; charset=utf-8", "try again"),
                new TestHttpServer.TestHttpResponse(HttpStatusCode.OK, "application/json; charset=utf-8", createTableBodyJson(
                    new TableEntry("12121212121212121212121212121212", "6"))));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var imported = await manager.ImportFromPath(server.GetUrl(headerPath)).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(imported.DisplayName, Is.EqualTo("Retry Table"));
                Assert.That(imported.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★6" }));
                Assert.That(imported.LocalPath, Is.EqualTo(server.GetUrl(headerPath)));
            });
        }

        [Test]
        public async Task TestReopenedLibraryReceivesTableChanges()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-reopen-{Guid.NewGuid():N}");
            using (var first = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME))
                BmsDifficultyTableManager.GetShared(storage, first);

            using var reopened = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            var manager = BmsDifficultyTableManager.GetShared(storage, reopened);
            const string md5 = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
            var table = createTableMirror(storage, "restart", "Restart", new TableEntry(md5, "7"));

            await manager.ImportFromPath(table).ConfigureAwait(false);
            Assert.That(manager.GetEntriesForMd5(md5).Single().LevelLabel, Is.EqualTo("★7"));
        }

        [TestCase("ordinary")]
        [TestCase("table; charts")]
        public void TestTableDatabaseIsReleasedAfterReading(string folder)
        {
            using var storage = new TemporaryNativeStorage($"bms-table-close-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            var directory = storage.GetStorageForDirectory(folder);
            var manager = new BmsDifficultyTableManager(directory, realm);

            Assert.That(manager.GetSources(), Is.Not.Empty);
            using var file = File.Open(directory.GetFullPath("bms-difficulty-tables/tables.db"), FileMode.Open, FileAccess.Read, FileShare.None);
        }

        [Test]
        public void TestSharedManagerReturnsSameInstanceForSameStorage()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-shared-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            var first = BmsDifficultyTableManager.GetShared(storage, realm);
            var second = BmsDifficultyTableManager.GetShared(storage, realm);

            Assert.That(second, Is.SameAs(first));
        }

        [Test]
        public async Task TestSharedManagerAsyncReturnsSameInstanceForSameStorage()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-shared-async-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            var managers = await Task.WhenAll(BmsDifficultyTableManager.GetSharedAsync(storage, realm),
                BmsDifficultyTableManager.GetSharedAsync(storage, realm)).ConfigureAwait(false);

            Assert.That(managers[1], Is.SameAs(managers[0]));
            Assert.That(BmsDifficultyTableManager.GetShared(storage.GetStorageForDirectory("other"), realm), Is.Not.SameAs(managers[0]));
        }

        [Test]
        public async Task TestGetSourcesAsyncMatchesSynchronousSnapshot()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-get-sources-async-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            var manager = new BmsDifficultyTableManager(storage, realm);
            var syncSources = manager.GetSources();
            var asyncSources = await manager.GetSourcesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(asyncSources.Select(source => source.ID), Is.EqualTo(syncSources.Select(source => source.ID)));
                Assert.That(asyncSources.Select(source => source.SourceName), Is.EqualTo(syncSources.Select(source => source.SourceName)));
                Assert.That(asyncSources.Select(source => source.DisplayName), Is.EqualTo(syncSources.Select(source => source.DisplayName)));
            });
        }

        [Test]
        public async Task TestRefreshTableUpdatesEntriesAndEnabledLookupRespectsToggle()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-refresh-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string tableRoot = createTableMirror(storage, "stella-local", "Stella Local",
                new TableEntry("dddddddddddddddddddddddddddddddd", "2"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var imported = await manager.ImportFromPath(tableRoot).ConfigureAwait(false);

            int eventCount = 0;
            manager.TableDataChanged += () => eventCount++;

            File.WriteAllText(Path.Combine(tableRoot, "score.json"),
                """
                [
                  { "md5": "dddddddddddddddddddddddddddddddd", "level": "2" },
                  { "md5": "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee", "level": "9" }
                ]
                """);

            var refreshed = await manager.RefreshTable(imported.ID).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(eventCount, Is.EqualTo(1));
                Assert.That(refreshed.Entries.Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★2", "★9" }));
                Assert.That(manager.GetEntriesForMd5("eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee").Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★9" }));
            });

            manager.SetSourceEnabled(imported.ID, false);

            Assert.Multiple(() =>
            {
                Assert.That(manager.GetEntriesForMd5("eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee"), Is.Empty);
                Assert.That(manager.GetEntriesForMd5("eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee", onlyEnabled: false).Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★9" }));
                Assert.That(eventCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task TestManagerMutationsUpdatePersistedBeatmapMetadataWithoutIndexOwner()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-persisted-sync-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);

            const string matchingMd5 = "99999999999999999999999999999999";
            Guid beatmapId = createPersistedBmsBeatmap(realm, matchingMd5);

            var manager = new BmsDifficultyTableManager(storage, realm);
            string tableRoot = createTableMirror(storage, "manager-sync", "Satellite",
                new TableEntry(matchingMd5, "7"));

            Assert.That(readPersistedDifficultyLabels(realm, beatmapId), Is.Empty);

            int refreshCount = 0;
            realm.BeatmapRulesetDataChanged += ids =>
            {
                Assert.That(ids, Is.EquivalentTo(new[] { beatmapId }));
                refreshCount++;
            };

            var imported = await manager.ImportFromPath(tableRoot).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(readPersistedDifficultyLabels(realm, beatmapId), Is.EqualTo(new[] { "★7" }));
                Assert.That(readPersistedChartSubtitle(realm, beatmapId), Is.EqualTo("Persistent Subtitle"));
                Assert.That(refreshCount, Is.EqualTo(1));
            });

            manager.SetSourceEnabled(imported.ID, false);

            Assert.Multiple(() =>
            {
                Assert.That(readPersistedDifficultyLabels(realm, beatmapId), Is.Empty);
                Assert.That(readPersistedChartSubtitle(realm, beatmapId), Is.EqualTo("Persistent Subtitle"));
                Assert.That(refreshCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task TestMixedCaseBeatmapMd5StillMatchesLowercaseTableEntries()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-md5-case-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var rulesets = new RealmRulesetStore(realm, storage);

            // BeatmapInfo may store an upper-case hash; table entry MD5s are always lower-cased on parse.
            // Write-back must still match regardless of casing.
            const string upper_md5 = "ABCDEF0123456789ABCDEF0123456789";
            Guid beatmapId = createPersistedBmsBeatmap(realm, upper_md5);

            var manager = new BmsDifficultyTableManager(storage, realm);
            string tableRoot = createTableMirror(storage, "case-test", "Satellite",
                new TableEntry(upper_md5.ToLowerInvariant(), "7"));

            await manager.ImportFromPath(tableRoot).ConfigureAwait(false);

            Assert.That(readPersistedDifficultyLabels(realm, beatmapId), Is.EqualTo(new[] { "★7" }));
        }

        [Test]
        public void TestDifficultyTableWriteBackPreservesForeignRulesetDataFields()
        {
            // The BeatmapMetadata.RulesetData column is shared with osu.Game's converted-star-rating payload
            // (BmsPersistedMetadataData.converted_star_ratings). Writing difficulty-table entries must NOT drop
            // foreign fields it doesn't model — otherwise a table write wipes the persisted star rating, which
            // then forces a full recompute that wipes the table entries back (the destructive ping-pong we hit).
            var metadata = new BeatmapMetadata
            {
                RulesetDataJson =
                    "{\"converted_star_ratings\":{\"mania\":{\"star_rating\":5.5,\"difficulty_version\":1,\"conversion_version\":20260526,\"failed\":false}}}",
            };

            metadata.SetDifficultyTableEntries(new[]
            {
                new BmsDifficultyTableEntry("Satellite", "★", 5, "★5", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"),
            });

            Assert.Multiple(() =>
            {
                // our own field landed
                Assert.That(metadata.GetDifficultyTableEntries().Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★5" }));
                // the foreign converted_star_ratings field survived the round-trip
                Assert.That(metadata.RulesetDataJson, Does.Contain("converted_star_ratings"));
                Assert.That(metadata.RulesetDataJson, Does.Contain("5.5"));
            });

            // clearing our own field must still preserve the foreign payload (must not null out RulesetData)
            metadata.SetDifficultyTableEntries(Array.Empty<BmsDifficultyTableEntry>());

            Assert.Multiple(() =>
            {
                Assert.That(metadata.GetDifficultyTableEntries(), Is.Empty);
                Assert.That(metadata.RulesetDataJson, Does.Contain("converted_star_ratings"));
            });
        }

        [Test]
        public void TestCircularHtmlReferenceFailsGracefully()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-circular-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);
            using var server = new TestHttpServer();

            string aPath = "/loop/a.html";
            string bPath = "/loop/b.html";

            server.SetResponse(aPath,
                $"<html><head><meta name=\"bmstable\" content=\"{server.GetUrl(bPath)}\"></head><body></body></html>",
                "text/html; charset=utf-8");
            server.SetResponse(bPath,
                $"<html><head><meta name=\"bmstable\" content=\"{server.GetUrl(aPath)}\"></head><body></body></html>",
                "text/html; charset=utf-8");

            var manager = new BmsDifficultyTableManager(storage, realm);

            Assert.ThrowsAsync<InvalidOperationException>(async () => await manager.ImportFromPath(server.GetUrl(aPath)).ConfigureAwait(false));
        }

        [Test]
        public async Task TestRefreshAllReturnsPartialFailuresAndStillAppliesSuccessfulSources()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-refresh-all-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string successfulRoot = createTableMirror(storage, "refresh-all-ok", "Satellite",
                new TableEntry("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "2"));
            string failingRoot = createTableMirror(storage, "refresh-all-fail", "Stella",
                new TableEntry("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "5"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            var successfulSource = await manager.ImportFromPath(successfulRoot).ConfigureAwait(false);
            var failingSource = await manager.ImportFromPath(failingRoot).ConfigureAwait(false);

            int eventCount = 0;
            manager.TableDataChanged += () => eventCount++;

            overwriteTableEntries(successfulRoot,
                new TableEntry("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "2"),
                new TableEntry("cccccccccccccccccccccccccccccccc", "9"));
            File.Delete(Path.Combine(failingRoot, "score.json"));

            var result = await manager.RefreshAllTables().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(result.AttemptedCount, Is.EqualTo(2));
                Assert.That(result.SucceededCount, Is.EqualTo(1));
                Assert.That(result.FailedCount, Is.EqualTo(1));
                Assert.That(result.HasFailures, Is.True);
                Assert.That(result.Failures.Select(failure => failure.SourceId), Is.EqualTo(new[] { failingSource.ID }));
                Assert.That(result.Failures.Select(failure => failure.DisplayName), Is.EqualTo(new[] { failingSource.DisplayName }));
                Assert.That(manager.GetEntriesForMd5("cccccccccccccccccccccccccccccccc").Select(entry => entry.LevelLabel), Is.EqualTo(new[] { "★9" }));
                Assert.That(eventCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task TestRefreshAllReportsProgressPerProcessedSource()
        {
            using var storage = new TemporaryNativeStorage($"bms-table-refresh-all-progress-{Guid.NewGuid():N}");
            using var realm = new RealmAccess(storage, OsuGameBase.CLIENT_DATABASE_FILENAME);

            string successfulRoot = createTableMirror(storage, "refresh-all-progress-ok", "Satellite",
                new TableEntry("dededededededededededededededede", "2"));
            string failingRoot = createTableMirror(storage, "refresh-all-progress-fail", "Stella",
                new TableEntry("efefefefefefefefefefefefefefefef", "5"));

            var manager = new BmsDifficultyTableManager(storage, realm);
            await manager.ImportFromPath(successfulRoot).ConfigureAwait(false);
            await manager.ImportFromPath(failingRoot).ConfigureAwait(false);

            overwriteTableEntries(successfulRoot,
                new TableEntry("dededededededededededededededede", "2"),
                new TableEntry("abababababababababababababababab", "9"));
            File.Delete(Path.Combine(failingRoot, "score.json"));

            List<string> progressSnapshots = new List<string>();

            await manager.RefreshAllTables(new Progress<BmsDifficultyTableManager.BmsDifficultyTableRefreshAllProgress>(progress =>
                progressSnapshots.Add($"{progress.ProcessedCount}/{progress.AttemptedCount}:{progress.SucceededCount}:{progress.FailedCount}"))).ConfigureAwait(false);

            Assert.That(progressSnapshots, Is.EqualTo(new[]
            {
                "0/2:0:0",
                "1/2:1:0",
                "2/2:1:1",
            }));
        }

        private static string createTableMirror(Storage storage, string directoryName, string displayName, params TableEntry[] entries)
        {
            string tableRoot = Path.Combine(storage.GetFullPath("."), directoryName, Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(tableRoot);

            File.WriteAllText(Path.Combine(tableRoot, "index.html"), "<html><head><meta name=\"bmstable\" content=\"header.json\"></head><body></body></html>");
            File.WriteAllText(Path.Combine(tableRoot, "header.json"),
                $"{{\"name\":\"{displayName}\",\"symbol\":\"★\",\"data_url\":\"score.json\"}}");
            File.WriteAllText(Path.Combine(tableRoot, "score.json"), createTableBodyJson(entries));

            return tableRoot;
        }

        private static string createTableBodyJson(params TableEntry[] entries)
            => "[" + string.Join(",", entries.Select(entry => $"{{\"md5\":\"{entry.Md5}\",\"level\":\"{entry.Level}\"}}")) + "]";

        private static void overwriteTableEntries(string tableRoot, params TableEntry[] entries)
            => File.WriteAllText(Path.Combine(tableRoot, "score.json"), createTableBodyJson(entries));

        private static Guid createPersistedBmsBeatmap(RealmAccess realmAccess, string md5)
        {
            Guid beatmapId = Guid.NewGuid();

            realmAccess.Write(realm =>
            {
                var ruleset = realm.All<RulesetInfo>().Single(r => r.ShortName == BmsRuleset.SHORT_NAME);
                var metadata = new BeatmapMetadata
                {
                    Title = "Persistent Table Target",
                    Artist = "OMS",
                };

                metadata.SetChartMetadata(new BmsChartMetadata
                {
                    Subtitle = "Persistent Subtitle",
                    PlayLevel = "12",
                    HeaderDifficulty = 4,
                });

                var beatmap = new BeatmapInfo(ruleset, new BeatmapDifficulty(), metadata)
                {
                    ID = beatmapId,
                    MD5Hash = md5,
                    Hash = Guid.NewGuid().ToString("N"),
                };

                var set = new BeatmapSetInfo
                {
                    Hash = Guid.NewGuid().ToString("N"),
                    DateAdded = DateTimeOffset.UtcNow,
                };

                set.Beatmaps.Add(beatmap);
                beatmap.BeatmapSet = set;

                realm.Add(set);
            });

            return beatmapId;
        }

        private static string[] readPersistedDifficultyLabels(RealmAccess realmAccess, Guid beatmapId)
            => realmAccess.Run(realm => realm.Find<BeatmapInfo>(beatmapId)!
                                            .Metadata
                                            .GetDifficultyTableEntries()
                                            .Select(entry => entry.LevelLabel)
                                            .ToArray());

        private static string? readPersistedChartSubtitle(RealmAccess realmAccess, Guid beatmapId)
            => realmAccess.Run(realm => realm.Find<BeatmapInfo>(beatmapId)!
                                            .Metadata
                                            .GetChartMetadata()?
                                            .Subtitle);

        private sealed class TestHttpServer : IDisposable
        {
            private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
            private readonly Dictionary<string, TestHttpResponse> responses = new Dictionary<string, TestHttpResponse>(StringComparer.Ordinal);
            private readonly Dictionary<string, Queue<TestHttpResponse>> queuedResponses = new Dictionary<string, Queue<TestHttpResponse>>(StringComparer.Ordinal);
            private readonly Task serverTask;

            public string BaseUrl { get; }

            public TestHttpServer()
            {
                listener.Start();
                BaseUrl = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/";
                serverTask = Task.Run(serveAsync);
            }

            public string GetUrl(string path)
                => new Uri(new Uri(BaseUrl), path.TrimStart('/')).AbsoluteUri;

            public void SetResponse(string path, string body, string contentType)
                => responses[path] = new TestHttpResponse(HttpStatusCode.OK, contentType, body);

            public void SetResponseSequence(string path, params TestHttpResponse[] responseSequence)
                => queuedResponses[path] = new Queue<TestHttpResponse>(responseSequence);

            private async Task serveAsync()
            {
                try
                {
                    while (!cancellationTokenSource.Token.IsCancellationRequested)
                    {
                        TcpClient client = await listener.AcceptTcpClientAsync(cancellationTokenSource.Token).ConfigureAwait(false);
                        _ = Task.Run(() => handleClientAsync(client), cancellationTokenSource.Token);
                    }
                }
                catch (OperationCanceledException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
            }

            private async Task handleClientAsync(TcpClient client)
            {
                using (client)
                using (var stream = client.GetStream())
                using (var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true))
                {
                    string? requestLine = await reader.ReadLineAsync().ConfigureAwait(false);

                    if (string.IsNullOrWhiteSpace(requestLine))
                        return;

                    string[] parts = requestLine.Split(' ');
                    string requestPath = parts.Length > 1 ? parts[1] : "/";

                    while (!string.IsNullOrEmpty(await reader.ReadLineAsync().ConfigureAwait(false)))
                    {
                    }

                    TestHttpResponse response;

                    if (queuedResponses.TryGetValue(requestPath, out Queue<TestHttpResponse>? responseQueue) && responseQueue.Count > 0)
                    {
                        response = responseQueue.Dequeue();

                        if (responseQueue.Count == 0)
                            queuedResponses.Remove(requestPath);
                    }
                    else
                    {
                        response = responses.GetValueOrDefault(requestPath)
                                   ?? new TestHttpResponse(HttpStatusCode.NotFound, "text/plain; charset=utf-8", "Not found");
                    }

                    byte[] bodyBytes = Encoding.UTF8.GetBytes(response.Body);
                    string headers = $"HTTP/1.1 {(int)response.StatusCode} {response.StatusCode}\r\nContent-Type: {response.ContentType}\r\nContent-Length: {bodyBytes.Length}\r\nConnection: close\r\n\r\n";

                    await stream.WriteAsync(Encoding.ASCII.GetBytes(headers)).ConfigureAwait(false);
                    await stream.WriteAsync(bodyBytes).ConfigureAwait(false);
                }
            }

            public void Dispose()
            {
                cancellationTokenSource.Cancel();
                listener.Stop();

                try
                {
                    serverTask.GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                }
            }

            public sealed record TestHttpResponse(HttpStatusCode StatusCode, string ContentType, string Body);
        }

        private readonly record struct TableEntry(string Md5, string Level);
    }
}
