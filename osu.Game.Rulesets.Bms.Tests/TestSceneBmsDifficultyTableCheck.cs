// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Screens.Select;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsDifficultyTableCheck : BmsSongSelectTestScene
    {
        [Test]
        public void TestCheckSelectedChartFromSettings()
        {
            string folder = null!;
            Task initial = null!;
            BmsDifficultyTableSettingsSection settings = null!;
            SettingsButtonV2 checkButton() => settings.ChildrenOfType<SettingsButtonV2>().Single(b => b.Text.ToString() == "核对当前 BMS 谱面");
            string? bpm() => SongSelectScreen.ChildrenOfType<BeatmapTitleWedge.Statistic>().Single(s => s.TooltipText == BeatmapsetsStrings.ShowStatsBpm).Text?.ToString();
            bool shows(string value) => settings.ChildrenOfType<OsuTextFlowContainer>().Any(flow => flow.IsPresent
                && string.Concat(flow.ChildrenOfType<OsuSpriteText>().Select(t => t.Text.ToString())).Contains(value, StringComparison.Ordinal));

            AddStep("register two difficulties", () =>
            {
                folder = LocalStorage.GetFullPath("chartbms/diagnose");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "first.bme"), "#TITLE First\n#BPM 135\n#00119:01\n");
                File.WriteAllText(Path.Combine(folder, "second.bme"), "#TITLE Second\n#BPM 135\n#00119:02\n");
                initial = new BmsFolderImporter(LocalStorage, Realm).RegisterManagedDirectory(folder);
            });
            AddUntilStep("registered", () => initial.IsCompleted);
            AddStep("select first chart", () =>
            {
                initial.GetAwaiter().GetResult();
                PlayModes.Select(OmsPlayMode.Bms7K);
                Beatmap.Value = Beatmaps.GetWorkingBeatmap(Beatmaps.GetAllUsableBeatmapSets().Single().Beatmaps.Single(b => b.LocalFilePath == "first.bme"), true);
            });
            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();
            AddUntilStep("first chart shows its BPM", () => bpm() == "135");
            AddStep("open settings", () =>
            {
                Add(new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[]
                    {
                        (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Purple)),
                        (typeof(Storage), LocalStorage),
                    },
                    Child = settings = new BmsDifficultyTableSettingsSection(),
                });
            });
            AddUntilStep("check ready", () => settings.IsLoaded && checkButton().Enabled.Value);
            AddStep("check selected chart", () => checkButton().TriggerClick());
            AddUntilStep("no imported table matches", () => shows("没有收录"));
            Guid selectedId = default;
            AddStep("import a table while the chart is selected", () =>
            {
                selectedId = Beatmap.Value.BeatmapInfo.ID;
                string root = LocalStorage.GetFullPath("table");
                Directory.CreateDirectory(root);
                string header = Path.Combine(root, "header.json");
                File.WriteAllText(header, """{"name":"Test table","symbol":"★","data_url":"score.json"}""");
                File.WriteAllText(Path.Combine(root, "score.json"), $$"""[{"md5":"{{Beatmap.Value.BeatmapInfo.MD5Hash}}","level":"9"}]""");
                initial = BmsDifficultyTableManager.GetShared(LocalStorage, Realm).ImportFromPath(header);
            });
            AddUntilStep("import completed", () => initial.IsCompleted);
            AddStep("verify import", () => initial.GetAwaiter().GetResult());
            AddUntilStep("table change hides previous result", () => !shows("没有收录") && checkButton().Enabled.Value);
            AddUntilStep("selected row reflects imported table", () => Carousel.CurrentGroupedBeatmap?.Beatmap.Metadata.GetDifficultyTableEntries().Count == 1);
            AddAssert("same chart selected", () => Beatmap.Value.BeatmapInfo.ID == selectedId && Carousel.CurrentGroupedBeatmap?.Beatmap.ID == selectedId);
            AddStep("check with the original preview still selected", () => checkButton().TriggerClick());
            AddUntilStep("saved entries match", () => shows("与已启用的难度表一致") && shows("#1"));
            AddStep("disable table", () => settings.ChildrenOfType<SettingsButtonV2>().Single(b => b.Text.ToString() == "禁用").TriggerClick());
            AddUntilStep("disabled table no longer on selected row", () => Carousel.CurrentGroupedBeatmap?.Beatmap.Metadata.GetDifficultyTableEntries().Count == 0
                                                                         && !shows("与已启用的难度表一致") && checkButton().Enabled.Value);
            AddStep("check disabled source", () => checkButton().TriggerClick());
            AddUntilStep("disabled source identified", () => shows("#1（未启用）") && shows("请启用"));
            AddStep("change the second chart before selecting it", () =>
            {
                // Selection starts loading the file immediately. Finish the external edit before opening it.
                File.AppendAllText(Path.Combine(folder, "second.bme"), "\n");
                checkButton().TriggerClick();
                Beatmap.Value = Beatmaps.GetWorkingBeatmap(Beatmaps.GetAllUsableBeatmapSets().Single().Beatmaps.Single(b => b.LocalFilePath == "second.bme"), true);
            });
            AddUntilStep("previous result hidden", () => checkButton().Enabled.Value && !shows("请启用"));
            AddStep("check changed source", () => checkButton().TriggerClick());
            AddUntilStep("file difference visible", () => shows("不一致"));
            AddUntilStep("changed file has no stale BPM", () => bpm() == "—");
            AddStep("return to the unchanged chart", () =>
                Beatmap.Value = Beatmaps.GetWorkingBeatmap(Beatmaps.GetAllUsableBeatmapSets().Single().Beatmaps.Single(b => b.ID == selectedId), true));
            AddUntilStep("original BPM returns", () => bpm() == "135");
        }
    }
}
