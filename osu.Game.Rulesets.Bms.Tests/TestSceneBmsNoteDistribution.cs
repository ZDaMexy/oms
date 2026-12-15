// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.SongSelect;
using osu.Game.Screens.Select;
using osu.Game.Tests.Beatmaps;
using LookupResult = osu.Game.Screens.Select.SongSelect.BeatmapSetLookupResult;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsNoteDistribution : BmsSongSelectTestScene
    {
        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Aquamarine);

        [Cached(typeof(IBindable<LookupResult?>))]
        private readonly Bindable<LookupResult?> onlineLookup = new Bindable<LookupResult?>();

        [Test]
        public void TestRefreshDetailsAndReplaceChartWithSameId()
        {
            var id = Guid.NewGuid();
            BeatmapMetadataWedge wedge = null!;
            BmsNoteDistributionGraph original = null!;
            TestWorkingBeatmap first = null!;

            SelectBmsRuleset();
            AddStep("select original chart", () =>
            {
                Beatmap.Value = first = chart(1);
                Add(wedge = new BeatmapMetadataWedge { State = { Value = Visibility.Visible } });
            });
            AddUntilStep("one note shown", () => showsNotes(1));
            AddStep("refresh online metadata", () =>
            {
                original = wedge.ChildrenOfType<BmsNoteDistributionGraph>().Single();
                onlineLookup.Value = LookupResult.InProgress();
            });
            AddStep("reload local chart without changing its ID", () => Beatmap.Value = chart(3));
            AddUntilStep("new distribution replaces the old one", () => showsNotes(3));
            AddAssert("the same BMS panel handles both updates", () => wedge.ChildrenOfType<BmsNoteDistributionGraph>().Single() == original);
            AddStep("return to the original chart", () => Beatmap.Value = first);
            AddUntilStep("original distribution is still correct", () => showsNotes(1));
            AddStep("switch to mania", () => Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania"));
            AddUntilStep("BMS details detach", () => !wedge.ChildrenOfType<BmsNoteDistributionGraph>().Any());
            SelectBmsRuleset();
            AddUntilStep("BMS details reattach to the selected chart", () => showsNotes(1));

            TestWorkingBeatmap chart(int count)
            {
                var source = new Beatmap
                {
                    BeatmapInfo = new BeatmapInfo(Ruleset.Value, new BeatmapDifficulty(), new BeatmapMetadata()) { ID = id },
                };
                for (int i = 0; i < count; i++)
                    source.HitObjects.Add(new BmsHitObject { StartTime = 500 * i, Column = 0 });
                return new TestWorkingBeatmap(source, audioManager: Dependencies.Get<AudioManager>());
            }

            bool showsNotes(int count) => wedge.ChildrenOfType<OsuSpriteText>().Any(t => t.Text.ToString() == $"Total notes: {count}");
        }
    }
}
