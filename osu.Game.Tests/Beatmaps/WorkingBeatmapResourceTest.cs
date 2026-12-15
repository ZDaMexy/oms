// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using osu.Framework.Audio;
using osu.Framework.Audio.Track;
using osu.Framework.Graphics.Rendering.Dummy;
using osu.Framework.Graphics.Textures;
using osu.Framework.IO.Stores;
using osu.Framework.Testing;
using osu.Framework.Threading;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Rulesets.Mania;

namespace osu.Game.Tests.Beatmaps
{
    [TestFixture]
    public class WorkingBeatmapResourceTest
    {
        [TestCase(false, false)]
        [TestCase(true, true)]
        [TestCase(true, false)]
        public void TestFilesystemChartValidationWithoutPlaybackOrRealm(bool changeSource, bool previouslySelected)
        {
            using var storage = new TemporaryNativeStorage($"filesystem-chart-resources-{Guid.NewGuid():N}");
            const string chart = "#TITLE Resource Test\n#BPM 150\n#00111:0100\n#00212:0001\n";
            byte[] source = Encoding.UTF8.GetBytes(chart);
            using (var stream = storage.GetStream("chart.bme", FileAccess.Write, FileMode.CreateNew))
                stream.Write(changeSource ? Encoding.UTF8.GetBytes(chart + "#00313:0101\n") : source);

            var info = new BeatmapInfo(new BmsRuleset().RulesetInfo)
            {
                LocalFilePath = "chart.bme",
                MD5Hash = Convert.ToHexString(MD5.HashData(source)).ToLowerInvariant(),
                BeatmapSet = new BeatmapSetInfo { FilesystemStoragePath = storage.GetFullPath("."), IsExternalFilesystemStorage = true },
            };
            using var empty = new ResourceStore<byte[]>();
            var cache = new WorkingBeatmapCache(null, null, empty, storage, empty, defaultBeatmap: new FlatWorkingBeatmap(new Beatmap()),
                customBeatmapLoaders: new[] { new BmsBeatmapLoader() });
            var working = cache.GetWorkingBeatmap(info);

            if (changeSource)
            {
                Assert.That(working.Beatmap, Is.Null, "Modified source bytes must still fail the MD5 check.");
                Assert.That(working.BeatmapLoaded, Is.False);
                var calculator = new ManiaRuleset().CreateDifficultyCalculator(working);
                Assert.Throws<InvalidDataException>(() => calculator.Calculate(), "Changed bytes must not produce a zero-star chart.");

                // A prefetch can fail before this chart has ever been selected.
                if (previouslySelected)
                    working.CancelAsyncLoad();

                File.WriteAllBytes(storage.GetFullPath("chart.bme"), source);
                working.BeginAsyncLoad();
            }

            Assert.That(working.Beatmap, Is.TypeOf<BmsDecodedBeatmap>());
            Assert.That(working.BeatmapLoaded, Is.True);
            Assert.That(new ManiaRuleset().CreateDifficultyCalculator(working).Calculate().StarRating, Is.GreaterThan(0));
            using var reopened = File.Open(storage.GetFullPath("chart.bme"), FileMode.Open, FileAccess.Read, FileShare.None);
            Assert.That(reopened.Length, Is.GreaterThan(0));
        }

        [Test]
        public void TestReadingRetiredChartDoesNotRecreateManagedDirectory()
        {
            using var storage = new TemporaryNativeStorage($"filesystem-missing-{Guid.NewGuid():N}");
            using var empty = new ResourceStore<byte[]>();
            var cache = new WorkingBeatmapCache(null, null, empty, storage, empty, defaultBeatmap: new FlatWorkingBeatmap(new Beatmap()));
            var info = new BeatmapInfo(new BmsRuleset().RulesetInfo)
            {
                LocalFilePath = "chart.bme",
                BeatmapSet = new BeatmapSetInfo { FilesystemStoragePath = "chartbms/removed", FilesystemUnavailable = true },
            };

            var offline = cache.GetWorkingBeatmap(info);
            Assert.Catch<IOException>(() => offline.GetPlayableBeatmap(info.Ruleset));
            Assert.That(offline.BeatmapLoaded, Is.False);
            Assert.That(storage.ExistsDirectory("chartbms/removed"), Is.False);

            var restored = new BeatmapInfo(info.Ruleset)
            {
                ID = info.ID,
                LocalFilePath = info.LocalFilePath,
                BeatmapSet = new BeatmapSetInfo { ID = info.BeatmapSet.ID, FilesystemStoragePath = info.BeatmapSet.FilesystemStoragePath },
            };
            var active = cache.GetWorkingBeatmap(restored);
            Assert.That(active, Is.Not.SameAs(offline));
            Assert.That(active.BeatmapSetInfo.FilesystemUnavailable, Is.False);
        }

        [Test]
        public void TestRenamedChartReplacesTheLiveWorkingCopy()
        {
            using var storage = new TemporaryNativeStorage($"filesystem-rename-{Guid.NewGuid():N}");
            using var empty = new ResourceStore<byte[]>();
            var cache = new WorkingBeatmapCache(null, null, empty, storage, empty, defaultBeatmap: new FlatWorkingBeatmap(new Beatmap()),
                customBeatmapLoaders: new[] { new BmsBeatmapLoader() });
            byte[] chart = Encoding.UTF8.GetBytes("#TITLE Restored\n#BPM 150\n#00111:0100\n");
            File.WriteAllBytes(storage.GetFullPath("old.bme"), chart);
            var set = new BeatmapSetInfo { FilesystemStoragePath = storage.GetFullPath("."), IsExternalFilesystemStorage = true };
            var info = new BeatmapInfo(new BmsRuleset().RulesetInfo)
            {
                LocalFilePath = "old.bme",
                MD5Hash = Convert.ToHexStringLower(MD5.HashData(chart)),
                BeatmapSet = set,
            };
            var old = cache.GetWorkingBeatmap(info);
            File.Move(storage.GetFullPath("old.bme"), storage.GetFullPath("new.bme"));
            var renamed = new BeatmapInfo(info.Ruleset) { ID = info.ID, LocalFilePath = "new.bme", MD5Hash = info.MD5Hash, BeatmapSet = set };
            var current = cache.GetWorkingBeatmap(renamed);
            Assert.That(current, Is.Not.SameAs(old));
            Assert.That(current.Beatmap, Is.TypeOf<BmsDecodedBeatmap>());
            Assert.That(cache.GetWorkingBeatmap(renamed), Is.SameAs(current));
        }

        [Test]
        public void TestConfirmedKeymodeReplacesCachedChartEvenWithSameKeyCount()
        {
            using var storage = new TemporaryNativeStorage($"filesystem-mode-{Guid.NewGuid():N}");
            using var empty = new ResourceStore<byte[]>();
            var cache = new WorkingBeatmapCache(null, null, empty, storage, empty, defaultBeatmap: new FlatWorkingBeatmap(new Beatmap()),
                customBeatmapLoaders: new[] { new BmsBeatmapLoader() });
            byte[] chart = Encoding.UTF8.GetBytes("#TITLE Sparse\n#BPM 135\n#00111:01\n");
            File.WriteAllBytes(storage.GetFullPath("sparse.bms"), chart);
            var id = Guid.NewGuid();
            var ruleset = new BmsRuleset().RulesetInfo;
            var set = new BeatmapSetInfo { FilesystemStoragePath = storage.GetFullPath("."), IsExternalFilesystemStorage = true };
            BeatmapInfo snapshot() => new BeatmapInfo(ruleset)
            {
                ID = id,
                LocalFilePath = "sparse.bms",
                MD5Hash = Convert.ToHexStringLower(MD5.HashData(chart)),
                Hash = Convert.ToHexStringLower(SHA256.HashData(chart)),
                BeatmapSet = set,
                Difficulty = { CircleSize = 7 },
            };

            var mania = new ManiaRuleset().RulesetInfo;
            var info = snapshot();
            var old = cache.GetWorkingBeatmap(info);
            var oldLookup = new BeatmapDifficultyCache.DifficultyCacheLookup(info, mania, null);
            var confirmed = snapshot();
            confirmed.Metadata.SetChartMetadata(new BmsChartMetadata { ExplicitKeymode = BmsKeymode.Key7K });
            var current = cache.GetWorkingBeatmap(confirmed);
            var lookup = new BeatmapDifficultyCache.DifficultyCacheLookup(confirmed, mania, null);
            Assert.Multiple(() =>
            {
                Assert.That(current, Is.Not.SameAs(old));
                Assert.That(lookup, Is.Not.EqualTo(oldLookup));
            });
            Assert.That(((BmsDecodedBeatmap)current.Beatmap).DecodedChart.BeatmapInfo.KeymodeResolution.Source, Is.EqualTo(BmsKeymodeResolutionSource.ExplicitOverride));

            var rated = snapshot();
            rated.Metadata = confirmed.Metadata.DeepClone();
            BmsPersistedMetadataResolver.ApplyConvertedStarRating(rated, lookup.ExplicitKeymode, mania, 3, mania.LastAppliedDifficultyVersion);
            BmsPersistedMetadataResolver.ApplyConvertedStarRating(rated, oldLookup.ExplicitKeymode, mania, 2, mania.LastAppliedDifficultyVersion);
            BmsPersistedMetadataResolver.ApplyConvertedStarRating(rated, oldLookup.ExplicitKeymode, mania, null, mania.LastAppliedDifficultyVersion);
            Assert.That(BmsPersistedMetadataResolver.TryGetConvertedStarRatingState(rated.Metadata, mania, out var stars), Is.True);
            Assert.That(stars, Is.EqualTo(3));
            Assert.That(cache.GetWorkingBeatmap(rated), Is.SameAs(current));
            Assert.That(new BeatmapDifficultyCache.DifficultyCacheLookup(rated, mania, null), Is.EqualTo(lookup));
        }

        [Test]
        public void TestChartReadDoesNotCreatePlaybackOrImageStores()
        {
            using var storage = new TemporaryNativeStorage($"chart-only-resources-{Guid.NewGuid():N}");
            byte[] chart = Encoding.UTF8.GetBytes("#TITLE Resource Test\n#BPM 150\n#00111:0100\n");
            using (var stream = storage.GetStream("chart.bms", FileAccess.Write, FileMode.CreateNew))
                stream.Write(chart);

            var fallback = new Mock<IBeatmapResourceProvider>(MockBehavior.Strict);
            IBeatmapResourceProvider resources = new WorkingBeatmapCache.FilesystemBackedBeatmapResourceProvider(fallback.Object, storage);

            Assert.That(resources.Files.Get("chart.bms"), Is.EqualTo(chart));
            fallback.VerifyNoOtherCalls();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestImageStoreIsCreatedOnceOnFirstUse(bool panel)
        {
            using var storage = new TemporaryNativeStorage($"image-resources-{Guid.NewGuid():N}");
            var fallback = new Mock<IBeatmapResourceProvider>(MockBehavior.Strict);
            fallback.SetupGet(r => r.Renderer).Returns(new DummyRenderer());
            fallback.Setup(r => r.CreateTextureLoaderStore(It.IsAny<IResourceStore<byte[]>>())).Returns(new ResourceStore<TextureUpload>());
            IBeatmapResourceProvider resources = new WorkingBeatmapCache.FilesystemBackedBeatmapResourceProvider(fallback.Object, storage);

            fallback.VerifyNoOtherCalls();
            var stores = new TextureStore[32];
            Parallel.For(0, stores.Length, i => stores[i] = panel ? resources.BeatmapPanelTextureStore : resources.LargeTextureStore);

            Assert.That(stores, Is.All.SameAs(stores[0]));
            fallback.VerifyGet(r => r.Renderer, Times.Once);
            fallback.Verify(r => r.CreateTextureLoaderStore(It.IsAny<IResourceStore<byte[]>>()), Times.Once);
            fallback.VerifyNoOtherCalls();
            stores[0].Dispose();
        }

        [Test]
        public void TestTrackStoreIsCreatedOnceOnFirstUse()
        {
            using var storage = new TemporaryNativeStorage($"track-resources-{Guid.NewGuid():N}");
            using var empty = new ResourceStore<byte[]>();
            var audio = new AudioManager(new AudioThread(), empty, empty, null);
            var fallback = new Mock<IBeatmapResourceProvider>(MockBehavior.Strict);
            fallback.SetupGet(r => r.AudioManager).Returns(audio);
            IBeatmapResourceProvider resources = new WorkingBeatmapCache.FilesystemBackedBeatmapResourceProvider(fallback.Object, storage);

            fallback.VerifyNoOtherCalls();
            var stores = new ITrackStore[32];
            Parallel.For(0, stores.Length, i => stores[i] = resources.Tracks);

            Assert.That(stores, Is.All.SameAs(stores[0]));
            fallback.VerifyGet(r => r.AudioManager, Times.Once);
            fallback.VerifyNoOtherCalls();
            audio.Dispose();
        }
    }
}
