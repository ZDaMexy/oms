// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Localisation;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Screens.Select;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsLibraryRefresh : BmsSongSelectTestScene
    {
        private string folder = null!;
        private ManagedLibraryScanner libraries = null!;

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
        {
            var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));
            string root = LocalStorage.GetFullPath("external-songs");
            folder = Path.Combine(root, "song");
            Directory.CreateDirectory(folder);
            var config = new ExternalLibraryConfig(LocalStorage);
            config.AddRoot(root, ExternalLibraryRootType.BMS);
            var scanner = new ExternalLibraryScanner(config);
            libraries = new ManagedLibraryScanner(scanner, Array.Empty<ExternalLibraryScanner.ScanRootDefinition>());
            var importer = new BmsBeatmapImporter(LocalStorage, Realm, libraries);
            scanner.BmsDirectoryImporter = importer.RegisterExternalDirectory;
            dependencies.Cache(libraries);
            return dependencies;
        }

        [Test]
        public void TestRefreshDirectoryInLoadedSoloSongSelect()
        {
            Task initial = null!;
            AddStep("register first chart", () =>
            {
                File.WriteAllText(Path.Combine(folder, "first.bme"), "#TITLE First\n#BPM 135\n#00119:01\n");
                initial = Task.Run(() => libraries.RefreshDirectory(folder, ExternalLibraryRootType.BMS, true));
            });
            AddUntilStep("initial chart indexed", () => initial.IsCompleted);
            AddStep("select 7K", () =>
            {
                initial.GetAwaiter().GetResult();
                PlayModes.Select(OmsPlayMode.Bms7K);
                File.WriteAllText(Path.Combine(folder, "first.bme"), "#TITLE Revised\n#BPM 180\n#00119:01\n");
            });
            PreselectBeatmap("First");
            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();
            AddAssert("old index cannot play the edited file", () => Beatmap.Value.Beatmap == null);
            AddStep("add a chart and activate the song select action", () =>
            {
                File.WriteAllText(Path.Combine(folder, "second.bme"), "#TITLE Second\n#BPM 135\n#00119:02\n");
                SongSelectScreen.GetForwardActions(Beatmap.Value.BeatmapInfo)
                    .Single(item => item.Text.Value == ExternalLibrarySettingsStrings.RefreshDirectory).Action.Value!();
            });
            AddUntilStep("loaded carousel has two charts", () => GetVisibleCarouselModels().OfType<GroupedBeatmapSet>().Any(row => row.BeatmapSet.Beatmaps.Count == 2)
                                                                 || GetVisibleCarouselModels().OfType<GroupedBeatmap>().Any(row => row.Beatmap.BeatmapSet?.Beatmaps.Count == 2));
            PreselectBeatmap("Revised");
            SelectCurrentBeatmapInCarousel();
            AddAssert("edited chart plays at the new BPM", () =>
                Beatmap.Value.GetPlayableBeatmap(Ruleset.Value).ControlPointInfo.BPMMaximum == 180);
        }
    }
}
