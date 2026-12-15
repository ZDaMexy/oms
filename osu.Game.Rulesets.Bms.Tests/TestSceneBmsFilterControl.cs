// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Framework.Graphics;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Online.Chat;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osuTK;
using osuTK.Input;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsFilterControl : BmsSongSelectTestScene
    {
        private FilterControl filter => SongSelectScreen.ChildrenOfType<FilterControl>().Single();
        private ShearedDropdown<GroupMode> groupDropdown => filter.ChildrenOfType<ShearedDropdown<GroupMode>>().Single();

        [TestCase(GroupMode.None)]
        [TestCase(GroupMode.DifficultyTable)]
        public void TestInitialManiaWithHiddenConvertsExcludesDifficultyTables(GroupMode savedGrouping)
        {
            AddStep("configure mania without converts", () =>
            {
                Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania");
                Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Hidden);
                Config.SetValue(OsuSetting.SongSelectGroupMode, savedGrouping);
            });
            LoadSongSelect();

            AddAssert("difficulty tables are unavailable", () => !groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddAssert("selection uses no grouping", () => groupDropdown.Current.Value == GroupMode.None);
            AddAssert("criteria use no grouping", () => filter.CreateCriteria().Group == GroupMode.None);
            AddAssert("saved grouping corrected", () => Config.Get<GroupMode>(OsuSetting.SongSelectGroupMode) == GroupMode.None);
        }

        [TestCase(GroupMode.None)]
        [TestCase(GroupMode.Keys)]
        [TestCase(GroupMode.DifficultyTable)]
        public void TestManiaGroupingAfterBmsVisit(GroupMode previous)
        {
            AddStep("choose mania grouping", () =>
            {
                Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania");
                Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Shown);
                Config.SetValue(OsuSetting.SongSelectGroupMode, previous);
            });
            LoadSongSelect();
            SelectBmsRuleset();
            AddAssert("BMS starts with its table", () => filter.CreateCriteria().Group == GroupMode.DifficultyTable);
            AddStep("back to mania", () => Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania"));
            AddAssert("mania grouping restored", () => filter.CreateCriteria().Group, () => Is.EqualTo(previous));
            AddAssert("saved grouping agrees", () => Config.Get<GroupMode>(OsuSetting.SongSelectGroupMode), () => Is.EqualTo(previous));
        }

        [Test]
        public void TestBmsDifficultyTableSelectionIsClearedWhenSwitchingToManiaWithoutConverts()
        {
            SelectBmsRuleset();
            AddStep("hide converts", () => Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Hidden));
            SetDifficultyTableGrouping();
            LoadSongSelect();

            AddAssert("BMS difficulty tables remain available", () => groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddAssert("BMS keeps its grouping", () => filter.CreateCriteria().Group == GroupMode.DifficultyTable);
            AddStep("switch to mania", () => Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania"));
            AddAssert("mania does not offer difficulty tables", () => !groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddAssert("mania leaves difficulty table grouping", () => filter.CreateCriteria().Group == GroupMode.None);
            AddAssert("saved grouping corrected", () => Config.Get<GroupMode>(OsuSetting.SongSelectGroupMode) == GroupMode.None);

            SelectBmsRuleset();
            AddAssert("BMS offers difficulty tables again", () => groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddStep("select difficulty tables in BMS", () => groupDropdown.Current.Value = GroupMode.DifficultyTable);
            AddAssert("BMS grouping still works", () => filter.CreateCriteria().Group == GroupMode.DifficultyTable);
        }

        [TestCase(ConvertedBeatmapsDisplay.Shown)]
        [TestCase(ConvertedBeatmapsDisplay.ConvertedOnly)]
        public void TestManiaConvertsVisibilityRefreshesDifficultyTableGrouping(ConvertedBeatmapsDisplay converts)
        {
            AddStep("configure mania difficulty tables", () =>
            {
                Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania");
                Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, converts);
                Config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.DifficultyTable);
            });
            LoadSongSelect();

            AddAssert("difficulty tables available", () => groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddAssert("difficulty table selection retained", () => filter.CreateCriteria().Group == GroupMode.DifficultyTable);
            AddStep("hide converts while grouped", () => Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Hidden));
            AddAssert("difficulty tables removed", () => !groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddAssert("selection and criteria reset", () => groupDropdown.Current.Value == GroupMode.None && filter.CreateCriteria().Group == GroupMode.None);
            AddAssert("converts stay hidden", () => filter.CreateCriteria().ConvertedBeatmaps == ConvertedBeatmapsDisplay.Hidden);
            AddStep("show converts again", () => Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, converts));
            AddAssert("difficulty tables available again", () => groupDropdown.Items.Contains(GroupMode.DifficultyTable));
            AddAssert("does not reselect difficulty tables", () => groupDropdown.Current.Value == GroupMode.None);
            AddStep("select title grouping", () => groupDropdown.Current.Value = GroupMode.Title);
            AddStep("hide converts with another grouping", () => Config.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.Hidden));
            AddAssert("valid grouping preserved", () => filter.CreateCriteria().Group == GroupMode.Title);
        }

        [Test]
        public void TestBmsRulesetSwapsOutSharedStarSlider()
        {
            SelectBmsRuleset();
            LoadSongSelect();

            AddStep("set hidden star filter", () => Config.SetValue(OsuSetting.DisplayStarsMinimum, 10.0));

            AddAssert("BMS composition control visible", () => filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Count(control => control.IsPresent), () => Is.EqualTo(1));
            AddAssert("composition rows disabled by default", () => filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single().Rows.All(row => !row.Enabled.Value));

            FilterCriteria criteria = null!;
            AddStep("create criteria", () => criteria = filter.CreateCriteria());
            AddAssert("uses BMS criteria", () => criteria.RulesetCriteria, () => Is.TypeOf<BmsFilterCriteria>());
            AddAssert("hidden star filter ignored", () => criteria.UserStarDifficulty.HasFilter, () => Is.False);
            AddAssert("default composition does not filter", () => BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 6, 2, 2), criteria));
        }

        [TestCase("bpm>250", false)]
        [TestCase("", true)]
        [TestCase("Sunrise", true)]
        public void TestEmptyListOffersToRemoveTheActiveFilter(string search, bool useComposition)
        {
            FilterControl.BmsCompositionFilterControl control = null!;
            NoResultsPlaceholder empty() => SongSelectScreen.ChildrenOfType<NoResultsPlaceholder>().Single();

            SelectBmsRuleset();
            AddStep("import 150 BPM chart with 60% RC", () =>
            {
                var chart = createBeatmap(5, 6, 2, 2);
                chart.Metadata.Title = "Sunrise";
                chart.MD5Hash = chart.Hash = Guid.NewGuid().ToString("N");
                chart.BPM = 150;
                chart.BeatmapSet = new BeatmapSetInfo { Hash = Guid.NewGuid().ToString("N") };
                chart.BeatmapSet.Beatmaps.Add(chart);
                Beatmaps.Import(chart.BeatmapSet);
            });
            AddUntilStep("chart imported", () => Beatmaps.GetAllUsableBeatmapSets().Count == 1);
            LoadSongSelect();
            AddUntilStep("one chart visible", () => Carousel.MatchedBeatmapsCount == 1);
            AddStep("exclude the chart", () =>
            {
                control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single();
                filter.Search(search);
                if (useComposition)
                    control.SetUpperBound(control.RegularRow, 20);
            });
            AddUntilStep("nothing matches", () => Carousel.MatchedBeatmapsCount == 0 && empty().IsPresent && !SongSelectScreen.IsFiltering);
            AddAssert("offer actions for active filters only", () => empty().ChildrenOfType<DrawableLinkCompiler>().Count(), () => Is.EqualTo(useComposition && search.Length > 0 ? 2 : 1));
            AddStep("click the action", () =>
            {
                InputManager.MoveMouseTo(empty().ChildrenOfType<DrawableLinkCompiler>().First().Parts.First());
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("chart returns", () => Carousel.MatchedBeatmapsCount == 1 && !SongSelectScreen.IsFiltering);
            if (useComposition)
            {
                AddAssert("cap is disabled but retained", () => !control.RegularRow.Enabled.Value && control.RegularRow.UpperBound.Value == 20);
                AddAssert("search was kept", () => filter.CreateCriteria().SearchText, () => Is.EqualTo(search));
            }
        }

        [Test]
        public void TestBmsVisualFiltersWriteIntoRulesetCriteria()
        {
            SelectBmsRuleset();
            LoadSongSelect();

            FilterControl.BmsCompositionFilterControl compositionControl = null!;
            AddStep("get composition control", () => compositionControl = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single());

            AddStep("search for 5K", () => filter.Search("keys=5"));
            AddStep("enable RC filter", () => compositionControl.RegularRow.Enabled.Value = true);
            AddStep("set RC maximum", () => { compositionControl.LongNoteRow.UpperBound.Value = 0; compositionControl.RegularRow.UpperBound.Value = 50; });

            FilterCriteria criteria = null!;
            AddStep("create criteria", () => criteria = filter.CreateCriteria());

            AddAssert("5K RC20 matches", () => BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 2, 3, 5), criteria));
            AddAssert("9K RC20 filtered", () => !BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(9, 2, 3, 5), criteria));
            AddAssert("5K RC60 filtered", () => !BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 6, 2, 2), criteria));
        }

        [Test]
        public void TestTextRangeRemainsAvailable()
        {
            SelectBmsRuleset();
            LoadSongSelect();
            AddStep("search RC range", () => filter.Search("rc>=30 rc<=70"));
            AddAssert("below range excluded", () => !BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 2, 5, 3), filter.CreateCriteria()));
            AddAssert("in range matches", () => BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 5, 3, 2), filter.CreateCriteria()));
            AddAssert("above range excluded", () => !BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 8, 1, 1), filter.CreateCriteria()));
        }

        [Test]
        public void TestSharedBudgetAndZeroWidthRecovery()
        {
            SelectBmsRuleset();
            LoadSongSelect();
            FilterControl.BmsCompositionFilterControl control = null!;
            AddStep("get control", () => control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single());
            AddStep("consume tail", () => control.SetUpperBound(control.RegularRow, 100));
            AddAssert("other segments preserved", () => control.RegularRow.UpperBound.Value == 40 && control.LongNoteRow.UpperBound.Value == 30 && control.ScratchRow.UpperBound.Value == 30);
            AddStep("collapse RC", () => control.SetUpperBound(control.RegularRow, -10));
            AddAssert("RC clamped to zero", () => control.RegularRow.UpperBound.Value == 0);
            AddStep("restore RC", () => control.SetUpperBound(control.RegularRow, 20));
            AddAssert("restored without changing neighbours", () => control.RegularRow.UpperBound.Value == 20 && control.LongNoteRow.UpperBound.Value == 30);
            AddStep("disable RC", () => control.RegularRow.Enabled.Value = false);
            AddAssert("disabled cap does not filter", () => BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 8, 1, 1), filter.CreateCriteria()));
            AddStep("enable RC again", () => control.RegularRow.Enabled.Value = true);
            AddAssert("same cap restored", () => !BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 8, 1, 1), filter.CreateCriteria()));
        }

        [Test]
        public void TestRulesetRoundTripKeepsFiltersSeparate()
        {
            SelectBmsRuleset();
            LoadSongSelect();
            AddStep("set BMS cap and hidden stars", () =>
            {
                var control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single();
                control.SetUpperBound(control.RegularRow, 20);
                Config.SetValue(OsuSetting.DisplayStarsMinimum, 10.0);
            });
            AddAssert("BMS ignores stars", () => !filter.CreateCriteria().UserStarDifficulty.HasFilter);
            AddStep("switch to mania", () => Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == "mania"));
            AddAssert("mania restores stars", () => filter.CreateCriteria().UserStarDifficulty.Min == 10);
            AddUntilStep("BMS controls hidden", () => !compositionSurfacePresent());
            SelectBmsRuleset();
            AddUntilStep("BMS controls restored", compositionSurfacePresent);
            AddAssert("BMS cap preserved", () => !BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 8, 1, 1), filter.CreateCriteria()));
            AddAssert("stars still ignored", () => !filter.CreateCriteria().UserStarDifficulty.HasFilter);
        }

        [Test]
        public void TestDisabledRowDoesNotEmitConstraint()
        {
            SelectBmsRuleset();
            LoadSongSelect();

            FilterControl.BmsCompositionFilterControl compositionControl = null!;
            AddStep("get composition control", () => compositionControl = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single());
            AddStep("enable RC filter", () => compositionControl.RegularRow.Enabled.Value = true);
            AddStep("set RC maximum", () => compositionControl.RegularRow.UpperBound.Value = 40);
            AddStep("disable RC constraint", () => compositionControl.RegularRow.Enabled.Value = false);

            FilterCriteria criteria = null!;
            AddStep("create criteria", () => criteria = filter.CreateCriteria());

            AddAssert("RC60 still matches", () => BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 6, 2, 2), criteria));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TestDraggingBesideAShortSegmentChangesOnlyTheGrabbedLimit(int following)
        {
            SelectBmsRuleset();
            LoadSongSelect();

            FilterControl.BmsCompositionFilterControl control = null!;
            AddStep("narrow the track and shorten LN", () =>
            {
                control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single();
                control.Width = 0.5f;
                control.LongNoteRow.UpperBound.Value = following;
            });
            AddAssert("only the fixed LN label fits", () => control.ChildrenOfType<OsuSpriteText>().Count(t => t.IsPresent && t.Text.ToString() == "LN") == 1);
            AddStep("grab the visible RC boundary", () =>
            {
                InputManager.MoveMouseTo(control.GetMaxHandleDrawable(control.RegularRow));
                InputManager.PressButton(MouseButton.Left);
            });
            AddStep("reduce RC to 15%", () => InputManager.MoveMouseTo(control.GetTrackScreenSpacePosition(0.15f)));
            AddStep("release", () => InputManager.ReleaseButton(MouseButton.Left));
            AddAssert("only RC is active", () => control.RegularRow.Enabled.Value && !control.LongNoteRow.Enabled.Value && !control.ScratchRow.Enabled.Value);
            AddAssert("neighbours are unchanged", () => control.RegularRow.UpperBound.Value == 15
                && control.LongNoteRow.UpperBound.Value == following && control.ScratchRow.UpperBound.Value == 30);
        }

        [Test]
        public void TestDraggingShortSegmentThroughZeroKeepsGrabOffset()
        {
            SelectBmsRuleset();
            LoadSongSelect();

            FilterControl.BmsCompositionFilterControl control = null!;
            Vector2 grab = default;
            AddStep("narrow the track and set LN to 1%", () =>
            {
                control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single();
                control.Width = 0.5f;
                control.LongNoteRow.UpperBound.Value = 1;
            });
            AddStep("grab the right side of the LN handle", () =>
            {
                var handle = control.GetMaxHandleDrawable(control.LongNoteRow);
                grab = handle.ToScreenSpace(handle.DrawSize / 2 + new Vector2(4, 0));
                InputManager.MoveMouseTo(grab);
                InputManager.PressButton(MouseButton.Left);
            });
            AddStep("drag past RC", () => InputManager.MoveMouseTo(control.GetTrackScreenSpacePosition(0.10f)));
            AddAssert("LN collapses", () => control.LongNoteRow.Enabled.Value && control.LongNoteRow.UpperBound.Value == 0);
            AddStep("return to the original grab point", () => InputManager.MoveMouseTo(grab));
            AddAssert("LN returns to 1%", () => control.LongNoteRow.UpperBound.Value == 1);
            AddStep("drag to the far end", () => InputManager.MoveMouseTo(control.GetTrackScreenSpacePosition(1)));
            AddStep("release", () => InputManager.ReleaseButton(MouseButton.Left));
            AddAssert("LN uses the remaining budget", () => control.LongNoteRow.UpperBound.Value == 40);
            AddAssert("RC and SCR are untouched", () => !control.RegularRow.Enabled.Value && !control.ScratchRow.Enabled.Value
                && control.RegularRow.UpperBound.Value == 30 && control.ScratchRow.UpperBound.Value == 30);
        }

        [Test]
        public void TestMaxHandleDragUpdatesUpperBound()
        {
            SelectBmsRuleset();
            LoadSongSelect();

            FilterControl.BmsCompositionFilterControl compositionControl = null!;
            double initialUpperBound = 0;

            AddStep("get composition control", () => compositionControl = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single());
            AddStep("record initial SCR upper bound", () => initialUpperBound = compositionControl.ScratchRow.UpperBound.Value);
            AddStep("move mouse to SCR max handle", () => InputManager.MoveMouseTo(compositionControl.GetMaxHandleDrawable(compositionControl.ScratchRow)));
            AddStep("drag max handle left", () =>
            {
                InputManager.PressButton(MouseButton.Left);
                InputManager.MoveMouseTo(compositionControl.GetTrackScreenSpacePosition(0.75f) + new Vector2(0, 1));
            });
            AddStep("release mouse", () => InputManager.ReleaseButton(MouseButton.Left));

            AddAssert("SCR upper bound decreased", () => compositionControl.ScratchRow.UpperBound.Value < initialUpperBound - 1);
            AddAssert("SCR row enabled by drag", () => compositionControl.ScratchRow.Enabled.Value);
        }

        [Test]
        public void TestClickSegmentEditsMaximum()
        {
            SelectBmsRuleset();
            LoadSongSelect();
            FilterControl.BmsCompositionFilterControl control = null!;
            AddStep("get control", () => control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single());
            AddStep("collapse RC segment", () => control.SetUpperBound(control.RegularRow, 0));
            AddStep("click zero-width RC entry", () =>
            {
                InputManager.MoveMouseTo(control.GetSegmentButton(control.RegularRow));
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("editor visible", () => this.ChildrenOfType<OsuTextBox>().Any(t => t.IsPresent && t.Text == "0"));
            AddStep("enter cap", () =>
            {
                var input = this.ChildrenOfType<OsuTextBox>().Single(t => t.IsPresent && t.Text == "0");
                InputManager.MoveMouseTo(input);
                InputManager.Click(MouseButton.Left);
                input.Text = "15";
                InputManager.Key(Key.Enter);
            });
            AddAssert("numeric cap applied", () => control.RegularRow.UpperBound.Value == 15 && control.RegularRow.Enabled.Value);
        }

        [TestCase("12", Key.Escape, 30, false)]
        [TestCase("", Key.Enter, 30, false)]
        [TestCase("NaN", Key.Enter, 30, false)]
        [TestCase("-5", Key.Enter, 0, true)]
        [TestCase("28", Key.Enter, 28, true)]
        [TestCase("150", Key.Enter, 40, true)]
        public void TestCompositionEditorKeepsDisplayedAndAppliedCapTogether(string edit, Key key, int cap, bool enabled)
        {
            SelectBmsRuleset();
            LoadSongSelect();

            FilterControl.BmsCompositionFilterControl control = null!;
            OsuTextBox input = null!;
            AddStep("narrow the composition filter", () =>
            {
                control = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single();
                control.Width = 0.5f;
            });
            AddStep("open RC editor", () =>
            {
                InputManager.MoveMouseTo(control.GetSegmentButton(control.RegularRow));
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("editor visible", () => this.ChildrenOfType<OsuTextBox>().Any(t => t.IsPresent && t.Text == "30"));
            AddStep("edit the upper bound", () =>
            {
                input = this.ChildrenOfType<OsuTextBox>().Single(t => t.IsPresent && t.Text == "30");
                InputManager.MoveMouseTo(input);
                InputManager.Click(MouseButton.Left);
                input.Text = edit;
                InputManager.Key(key);
            });

            AddAssert("editor shows the stored limit", () => !input.HasFocus && input.Text == cap.ToString() && control.RegularRow.UpperBound.Value == cap);
            AddAssert("only a valid commit enables the filter", () => control.RegularRow.Enabled.Value == enabled);
            AddStep("start another edit", () =>
            {
                InputManager.MoveMouseTo(input);
                InputManager.Click(MouseButton.Left);
                input.Text = "17";
            });
            AddStep("toggle without submitting", () =>
            {
                InputManager.MoveMouseTo(input.Parent!.ChildrenOfType<ShearedToggleButton>().Single());
                InputManager.Click(MouseButton.Left);
            });
            AddAssert("toggle preserves the displayed limit", () => input.Text == cap.ToString() && control.RegularRow.UpperBound.Value == cap);
            AddAssert("toggle works independently", () => control.RegularRow.Enabled.Value != enabled);
            AddAssert("40 percent chart follows the active cap", () =>
                BeatmapCarouselFilterMatching.CheckCriteriaMatch(createBeatmap(5, 4, 5, 1), filter.CreateCriteria())
                == (!control.RegularRow.Enabled.Value || cap >= 40));
        }

        [Test]
        public void TestLateCacheSubscriberStillReceivesRefresh()
        {
            SelectBmsRuleset();
            // Loading song select wires the FilterControl, which starts the stats backfill (and registers its own
            // cache-updated callback). This claims the one-time bootstrap.
            LoadSongSelect();

            bool lateCallbackInvoked = false;

            // Simulates the beatmap-details graph (or any later caller) re-entering Initialise. The old static guard
            // returned early and silently dropped this callback; the backfill must now still register and immediately
            // refresh the late subscriber so its composition filter picks up the already-populated cache.
            AddStep("register late cache subscriber", () =>
                BmsChartFilterStatsBackfill.Initialise(Beatmaps, Realm, storage: null, notifications: null, onCacheUpdated: () => lateCallbackInvoked = true));

            AddAssert("late subscriber refreshed immediately", () => lateCallbackInvoked);
        }

        private bool compositionSurfacePresent()
        {
            // IsPresent describes each drawable itself, not visibility inherited from its ruleset container.
            // Stop at FilterControl: its overall expanded/collapsed state is unrelated to ruleset branching.
            for (Drawable drawable = filter.ChildrenOfType<FilterControl.BmsCompositionFilterControl>().Single(); drawable != filter; drawable = drawable.Parent!)
            {
                if (!drawable.IsPresent)
                    return false;
            }

            return true;
        }

        private static BeatmapInfo createBeatmap(int keyCount, int regular, int longNote, int scratch)
        {
            var metadata = new BeatmapMetadata();

            metadata.SetChartFilterStats(new BmsChartFilterStats
            {
                TotalPlayableObjectCount = regular + longNote + scratch,
                RegularNoteCount = regular,
                LongNoteCount = longNote,
                ScratchNoteCount = scratch,
            });

            return new BeatmapInfo(new BmsRuleset().RulesetInfo.Clone(), new BeatmapDifficulty { CircleSize = keyCount }, metadata);
        }
    }

    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsPlayModeFiltering : BmsSongSelectTestScene
    {
        [Test]
        public void TestSameBmsEngineChangesActiveScope()
        {
            SelectBmsRuleset();
            LoadSongSelect();

            RulesetInfo engineRuleset = null!;
            AddUntilStep("initial BMS 5K criteria reach carousel", () => Carousel.Criteria?.BmsPlayMode, () => Is.EqualTo(OmsPlayMode.Bms5K));
            AddStep("switch to PMS 9K", () =>
            {
                engineRuleset = Ruleset.Value;
                PlayModes.Select(OmsPlayMode.Pms9K);
            });
            AddUntilStep("PMS 9K criteria reach carousel", () => Carousel.Criteria?.BmsPlayMode, () => Is.EqualTo(OmsPlayMode.Pms9K));
            AddAssert("BMS engine ruleset retained", () => Ruleset.Value, () => Is.EqualTo(engineRuleset));
        }
    }
}
