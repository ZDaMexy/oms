// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneFilesystemBackedStoryboardFallback : OsuTestScene
    {
        private BeatmapManager beatmaps = null!;

        [BackgroundDependencyLoader]
        private void load(GameHost host, AudioManager audio, RulesetStore rulesets)
        {
            Dependencies.Cache(beatmaps = new BeatmapManager(LocalStorage, Realm, null, audio, Resources, host, Beatmap.Default));
        }

        [Test]
        public void TestMissingStandaloneStoryboardDoesNotLogErrorForFilesystemBackedBeatmap()
        {
            BeatmapSetInfo filesystemBackedSet = null!;
            WorkingBeatmap working = null!;
            LogEntry? storyboardError = null;

            void handleLog(LogEntry entry)
            {
                if (entry.Message.StartsWith("Storyboard failed to load (file ", StringComparison.Ordinal))
                    storyboardError = entry;
            }

            AddStep("create filesystem-backed beatmap", () =>
            {
                filesystemBackedSet = createFilesystemBackedBeatmapSetWithoutStoryboard();
                working = beatmaps.GetWorkingBeatmap(filesystemBackedSet.Beatmaps.Single());
            });
            AddStep("subscribe logger", () => Logger.NewEntry += handleLog);
            AddStep("load storyboard", () => _ = working.Storyboard);
            AddAssert("storyboard loaded", () => working.Storyboard != null);
            AddAssert("no missing storyboard error logged", () => storyboardError == null);
            AddStep("unsubscribe logger", () => Logger.NewEntry -= handleLog);
        }

        [Test]
        public void TestProductionWorkingBeatmapSkinIsNotC4AuthoringAuthority()
        {
            WorkingBeatmap working = null!;

            AddStep("create filesystem-backed BMS working beatmap", () =>
            {
                BeatmapSetInfo filesystemBackedSet = createFilesystemBackedBeatmapSetWithoutStoryboard();
                working = beatmaps.GetWorkingBeatmap(filesystemBackedSet.Beatmaps.Single());
            });
            AddStep("resolve skin through production working beatmap", () =>
            {
                ISkin skin = working.Skin;

                Assert.Multiple(() =>
                {
                    Assert.That(skin, Is.TypeOf<LegacyBeatmapSkin>());
                    Assert.That(working.Skin, Is.SameAs(skin), "The working beatmap must retain ownership of its lazily-created skin.");
                    Assert.That(skin, Is.AssignableTo<IGameplaySkinDocumentSource>());
                    Assert.That(((IGameplaySkinDocumentSource)skin).AllowsGameplaySkinDocumentAuthoring, Is.False);
                    Assert.That(((IGameplaySkinDocumentSource)skin).GameplaySkinDocument.Sections, Is.Empty);
                });
            });
        }

        [Test]
        public void TestAbsoluteExternalFilesystemBackedBeatmapLoadsFromSourceDirectory()
        {
            BeatmapSetInfo filesystemBackedSet = null!;
            WorkingBeatmap working = null!;

            AddStep("create external filesystem-backed beatmap", () =>
            {
                filesystemBackedSet = createFilesystemBackedBeatmapSetWithoutStoryboard(externalStorage: true);
                working = beatmaps.GetWorkingBeatmap(filesystemBackedSet.Beatmaps.Single());
            });
            AddAssert("beatmap loaded", () => working.Beatmap != null);
            AddAssert("no internal files created", () => Realm.Run(r => r.Find<BeatmapSetInfo>(filesystemBackedSet.ID)!.Files.Count == 0));
        }

        [Test]
        public void TestSaveRejectsExternalFilesystemBeatmap()
        {
            BeatmapSetInfo externalSet = null!;
            string beatmapPath = null!;
            string originalContents = string.Empty;

            AddStep("create managed external beatmap", () =>
            {
                (externalSet, beatmapPath, _) = createManagedExternalBmsBeatmapSet();
                originalContents = File.ReadAllText(beatmapPath);
            });
            AddStep("attempt save external beatmap", () =>
            {
                var working = beatmaps.GetWorkingBeatmap(externalSet.Beatmaps.Single());

                Assert.That(working.Beatmap, Is.Not.Null);

                var exception = Assert.Throws<InvalidOperationException>(() => beatmaps.Save(working.BeatmapInfo, working.Beatmap!));

                Assert.That(exception!.Message, Does.Contain("externally-managed beatmaps"));
            });
            AddAssert("external beatmap file unchanged", () => File.ReadAllText(beatmapPath) == originalContents);
            AddAssert("no internal files created", () => Realm.Run(r => r.Find<BeatmapSetInfo>(externalSet.ID)!.Files.Count == 0));
        }

        [Test]
        public void TestDeleteDifficultyRejectsExternalFilesystemBeatmap()
        {
            BeatmapSetInfo externalSet = null!;
            string beatmapPath = null!;

            AddStep("create managed external beatmap", () =>
            {
                (externalSet, beatmapPath, _) = createManagedExternalBmsBeatmapSet();
            });
            AddStep("attempt delete external difficulty", () =>
            {
                var exception = Assert.Throws<InvalidOperationException>(() => beatmaps.DeleteDifficultyImmediately(externalSet.Beatmaps.Single()));

                Assert.That(exception!.Message, Does.Contain("externally-managed beatmaps"));
            });
            AddAssert("external beatmap file still exists", () => File.Exists(beatmapPath));
            AddAssert("difficulty still exists in realm", () => Realm.Run(r => r.Find<BeatmapSetInfo>(externalSet.ID)!.Beatmaps.Count == 1));
        }

        [Test]
        public void TestDeleteVideosIgnoresExternalFilesystemBeatmap()
        {
            BeatmapSetInfo externalSet = null!;
            string? videoPath = null;

            AddStep("create managed external beatmap with video", () =>
            {
                (externalSet, _, videoPath) = createManagedExternalBmsBeatmapSet(includeVideo: true);
            });
            AddAssert("external video initially exists", () => File.Exists(videoPath));
            AddStep("delete videos", () => beatmaps.DeleteVideos(new[] { externalSet }.ToList(), silent: true));
            AddAssert("external video still exists", () => File.Exists(videoPath));
            AddAssert("no internal files created", () => Realm.Run(r => r.Find<BeatmapSetInfo>(externalSet.ID)!.Files.Count == 0));
        }

        [Test]
        public void TestDeleteAllInternalRemovesManagedDirectoryOnly()
        {
            BeatmapSetInfo internalSet = null!;
            Guid internalSetId = Guid.Empty;
            string internalDirectory = null!;
            string internalBeatmapPath = null!;
            BeatmapSetInfo externalSet = null!;
            Guid externalSetId = Guid.Empty;
            string externalBeatmapPath = null!;

            AddStep("create managed internal beatmap", () =>
            {
                (internalSet, internalDirectory, internalBeatmapPath) = createManagedInternalBmsBeatmapSet();
                internalSetId = internalSet.ID;
            });
            AddStep("create external beatmap", () =>
            {
                (externalSet, externalBeatmapPath, _) = createManagedExternalBmsBeatmapSet();
                externalSetId = externalSet.ID;
            });
            AddStep("delete all internal beatmaps", () => beatmaps.DeleteAllInternal(silent: true));
            AddAssert("internal beatmap file removed", () => !File.Exists(internalBeatmapPath));
            AddAssert("internal directory removed", () => !Directory.Exists(internalDirectory));
            AddAssert("internal set removed from realm", () => Realm.Run(r => r.Find<BeatmapSetInfo>(internalSetId)) == null);
            AddAssert("external beatmap file still exists", () => File.Exists(externalBeatmapPath));
            AddAssert("external set still in realm", () => Realm.Run(r => r.Find<BeatmapSetInfo>(externalSetId)) != null);
        }

        private BeatmapSetInfo createFilesystemBackedBeatmapSetWithoutStoryboard(bool externalStorage = false)
        {
            string relativePath = $"filesystem-storyboard-test/{Guid.NewGuid()}";
            string fullPath = LocalStorage.GetFullPath(relativePath, true);

            Directory.CreateDirectory(fullPath);

            // .bme supplies explicit parser-owned 7K authority; this fixture only exercises filesystem/storyboard behaviour.
            const string beatmap_filename = "filesystem-storyboard-test.bme";
            string beatmapPath = Path.Combine(fullPath, beatmap_filename);

            File.WriteAllText(beatmapPath, @"
    #TITLE Filesystem Storyboard
    #ARTIST OMS
    #BPM 150
    #PLAYLEVEL 12
    #00111:AA00
    ");
            var importer = new BmsFolderImporter(LocalStorage, Realm);
            var result = importer.RegisterExternalDirectory(fullPath).GetAwaiter().GetResult();

            Assert.That(result.ImportedBeatmapSet, Is.Not.Null);

            Guid setId = result.ImportedBeatmapSet!.PerformRead(set => set.ID);
            var beatmapSet = Realm.Run(r => r.Find<BeatmapSetInfo>(setId)!);

            return beatmapSet;
        }

        private (BeatmapSetInfo BeatmapSet, string DirectoryPath, string BeatmapPath) createManagedInternalBmsBeatmapSet()
        {
            string fullPath = Path.Combine(LocalStorage.GetFullPath(BmsFolderImporter.SONGS_STORAGE_PATH), "internal-bms-delete-test", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(fullPath);

            // .bme supplies explicit parser-owned 7K authority; this fixture only exercises managed-filesystem deletion.
            string beatmapPath = Path.Combine(fullPath, "chart.bme");

            File.WriteAllText(beatmapPath, @"
#TITLE Internal Delete Test
#ARTIST OMS
#BPM 150
#PLAYLEVEL 12
#STAGEFILE stage.png
#00111:AA00
");

            File.WriteAllText(Path.Combine(fullPath, "stage.png"), "placeholder");

            var importer = new BmsFolderImporter(LocalStorage, Realm);
            var result = importer.RegisterManagedDirectory(fullPath).GetAwaiter().GetResult();

            Assert.That(result.ImportedBeatmapSet, Is.Not.Null);

            Guid setId = result.ImportedBeatmapSet!.PerformRead(set => set.ID);

            return (Realm.Run(r => r.Find<BeatmapSetInfo>(setId)!), fullPath, beatmapPath);
        }

        private (BeatmapSetInfo BeatmapSet, string BeatmapPath, string? VideoPath) createManagedExternalBmsBeatmapSet(bool includeVideo = false)
        {
            string fullPath = Path.Combine(LocalStorage.GetFullPath("."), "external-bms-write-test", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(fullPath);

            // .bme supplies explicit parser-owned 7K authority; this fixture only exercises external-filesystem mutation guards.
            string beatmapPath = Path.Combine(fullPath, "chart.bme");

            File.WriteAllText(beatmapPath, @"
#TITLE Filesystem Test
#ARTIST OMS
#BPM 150
#PLAYLEVEL 12
#STAGEFILE stage.png
#00111:AA00
");

            File.WriteAllText(Path.Combine(fullPath, "stage.png"), "placeholder");

            string? videoPath = null;

            if (includeVideo)
            {
                videoPath = Path.Combine(fullPath, "video.mp4");
                File.WriteAllBytes(videoPath, new byte[] { 0 });
            }

            var importer = new BmsFolderImporter(LocalStorage, Realm);
            var result = importer.RegisterExternalDirectory(fullPath).GetAwaiter().GetResult();

            Assert.That(result.ImportedBeatmapSet, Is.Not.Null);

            Guid setId = result.ImportedBeatmapSet!.PerformRead(set => set.ID);

            return (Realm.Run(r => r.Find<BeatmapSetInfo>(setId)!), beatmapPath, videoPath);
        }
    }
}

