// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics.Carousel;
using osu.Game.Online.Leaderboards;
using osu.Game.Overlays;
using osu.Game.Overlays.Toolbar;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.DifficultyTable;
using osu.Game.Rulesets.Mania;
using osu.Game.Scoring;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsSongSelectDifficultyTable : BmsSongSelectTestScene
    {
        private static int nextSetId;

        [Test]
        public void TestInitialLoadWithPreselectedBeatmapStaysAtRootLevel()
        {
            importDifficultyTableBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("Satellite Song");
            SetDifficultyTableGrouping();

            LoadSongSelect();

            assertRootLevelVisible("Satellite");
        }

        [Test]
        public void TestSwitchingToDifficultyTableClearsExpandedBeatmapSelection()
        {
            importDifficultyTableBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("Satellite Song");
            SetTitleGrouping();

            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();

            SetDifficultyTableGrouping();

            assertRootLevelVisible("Satellite");
        }

        [Test]
        public void TestSwitchingGroupingKeepsTitleGroupsAtRootLevel()
        {
            importTitleGroupingBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("Zeta Song");

            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();

            SetTitleGrouping();

            assertRootLevelVisible("Z");
        }

        [Test]
        public void TestCollapseExpandedGroupWalksUpHierarchy()
        {
            importDifficultyTableBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("Satellite Song");
            SetDifficultyTableGrouping();

            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();

            AddUntilStep("expanded group is leaf level", () => Carousel.CurrentExpandedGroup.Value?.Title.ToString(), () => Is.EqualTo("★1"));

            AddStep("collapse one level", () => Carousel.CollapseExpandedGroupOneLevel());
            AddUntilStep("expanded group is table root", () => Carousel.CurrentExpandedGroup.Value?.Title.ToString(), () => Is.EqualTo("Satellite"));
            AddAssert("table root depth is 0", () => Carousel.CurrentExpandedGroup.Value?.Depth, () => Is.EqualTo(0));
            AddUntilStep("cursor stays on the collapsed level group", GetKeyboardSelectedVisibleGroupTitle, () => Is.EqualTo("★1"));
            AddAssert("collapsed level hides its charts", () => GetVisibleCarouselModels().All(model => model is GroupDefinition));

            AddStep("collapse to root", () => Carousel.CollapseExpandedGroupOneLevel());
            AddUntilStep("no expanded group remains", () => Carousel.CurrentExpandedGroup.Value, () => Is.Null);
            AddUntilStep("cursor stays on the collapsed table group", GetKeyboardSelectedVisibleGroupTitle, () => Is.EqualTo("Satellite"));
            AddAssert("collapsed table hides its child groups", () => GetVisibleCarouselModels().All(model => model is GroupDefinition { Depth: 0 }));
        }

        [Test]
        public void TestExpandedTableHeaderSharesExpandedStateWithLevel()
        {
            importDifficultyTableBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("Satellite Song");
            SetDifficultyTableGrouping();

            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();

            // Expanding down to a level (★1) must also mark the ancestor table header (Satellite, depth 0)
            // as expanded, so it shows its chevron and protrudes together with the level rather than the
            // child sticking out past its parent.
            AddUntilStep("level group is expanded", () => groupPanelExpanded("★1"), () => Is.True);
            AddUntilStep("parent table header is expanded too", () => groupPanelExpanded("Satellite"), () => Is.True);

            AddStep("collapse to root", () =>
            {
                Carousel.CollapseExpandedGroupOneLevel();
                Carousel.CollapseExpandedGroupOneLevel();
            });
            AddUntilStep("collapsed table header is no longer expanded", () => groupPanelExpanded("Satellite"), () => Is.False);
        }

        [Test]
        public void TestNonBmsPlayingBeatmapDoesNotExpandGroupOnEntry()
        {
            // Reproduces the startup case where the auto-played track is a non-BMS (mania) beatmap.
            importDifficultyTableBeatmaps();
            importUnratedBmsBeatmap();
            importManiaBeatmap("Mania Song");

            SelectBmsRuleset();
            // Simulate the currently-playing global beatmap being the mania track when entering BMS.
            PreselectBeatmap("Mania Song");
            SetDifficultyTableGrouping();

            LoadSongSelect();

            WaitForFiltering();
            AddUntilStep("wait for visible carousel items", () => GetVisibleCarouselModels().Length, () => Is.GreaterThan(0));

            // The invalid (mania) current beatmap must not trigger fallback auto-selection that expands a group.
            AddAssert("no group is auto-expanded", () => Carousel.CurrentExpandedGroup.Value, () => Is.Null);
            AddAssert("only root groups visible", () => GetVisibleCarouselModels().All(model => model is GroupDefinition group && group.Depth == 0), () => Is.True);
            AddAssert("no beatmap is auto-selected", () => Carousel.CurrentGroupedBeatmap, () => Is.Null);
        }

        [Test]
        public void TestSelectingChartWhileNonBmsPlayingDoesNotJumpToRootGroup()
        {
            // Reproduces the bug where a non-BMS (mania) track is the global beatmap when entering the BMS
            // difficulty-table grouping. The fresh-entry root-group focus can never resolve against the invalid
            // mania beatmap, so it must be abandoned; otherwise it lingers and hijacks the first chart the user
            // selects, snapping the carousel up to that chart's table root instead of leaving it on the selection.
            importDifficultyTableBeatmaps();
            importManiaBeatmap("Mania Song");

            SelectBmsRuleset();
            // Simulate the currently-playing global beatmap being the mania track when entering BMS.
            PreselectBeatmap("Mania Song");
            SetDifficultyTableGrouping();

            LoadSongSelect();

            WaitForFiltering();
            AddUntilStep("wait for visible carousel items", () => GetVisibleCarouselModels().Length, () => Is.GreaterThan(0));
            AddAssert("no beatmap auto-selected", () => Carousel.CurrentGroupedBeatmap, () => Is.Null);

            AddStep("user selects Satellite chart", () =>
            {
                var bms = Beatmaps.GetAllUsableBeatmapSets().SelectMany(set => set.Beatmaps).Single(b => b.Metadata.Title == "Satellite Song");

                // Mirror the carousel-driven user-selection flow: the carousel selection is set immediately, then
                // the global beatmap follows (which fires the Beatmap-changed handler that previously triggered the
                // late root-group focus).
                Carousel.CurrentBeatmap = bms;
                Beatmap.Value = Beatmaps.GetWorkingBeatmap(bms);
            });

            AddUntilStep("selection settled on Satellite chart", () => Carousel.CurrentGroupedBeatmap?.Beatmap.Metadata.Title, () => Is.EqualTo("Satellite Song"));
            // The carousel must stay on the selected chart's level (★1), not jump up to the table root (Satellite).
            AddAssert("expanded group is the chart's level", () => Carousel.CurrentExpandedGroup.Value?.Title.ToString(), () => Is.EqualTo("★1"));
            AddUntilStep("keyboard cursor not on a root table group", GetKeyboardSelectedVisibleGroupTitle, () => Is.Null);
        }

        private bool groupPanelExpanded(string title) =>
            SongSelectScreen.ChildrenOfType<ICarouselPanel>()
                            .Any(panel => panel.Item?.Model is GroupDefinition group && group.Title.ToString() == title && panel.Expanded.Value);

        private void importUnratedBmsBeatmap()
        {
            AddStep("import unrated BMS beatmap", () =>
            {
                int setId = Interlocked.Increment(ref nextSetId);

                var beatmap = new BeatmapInfo(new BmsRuleset().RulesetInfo, new BeatmapDifficulty(), new BeatmapMetadata
                {
                    Title = "Unrated BMS Song",
                    Artist = "Unrated BMS Song",
                })
                {
                    OnlineID = setId * 1000,
                    DifficultyName = "Unrated BMS Song",
                    StarRating = 1.0,
                    Length = 120000,
                    BPM = 150,
                    Hash = Guid.NewGuid().ToString("N"),
                    MD5Hash = $"unrated-{Guid.NewGuid():N}".ToLowerInvariant(),
                };

                // No difficulty table entries => lands in the Unrated group.
                var beatmapSet = new BeatmapSetInfo { OnlineID = setId, Hash = Guid.NewGuid().ToString("N") };
                beatmapSet.Beatmaps.Add(beatmap);
                beatmap.BeatmapSet = beatmapSet;

                Beatmaps.Import(beatmapSet);
            });

            AddUntilStep("wait for unrated imported", () => Beatmaps.GetAllUsableBeatmapSets().SelectMany(s => s.Beatmaps).Any(b => b.Metadata.Title == "Unrated BMS Song"), () => Is.True);
        }

        private void importManiaBeatmap(string title)
        {
            AddStep($"import mania beatmap {title}", () =>
            {
                int setId = Interlocked.Increment(ref nextSetId);

                var beatmap = new BeatmapInfo(new ManiaRuleset().RulesetInfo, new BeatmapDifficulty(), new BeatmapMetadata
                {
                    Title = title,
                    Artist = title,
                })
                {
                    OnlineID = setId * 1000,
                    DifficultyName = title,
                    StarRating = 3.0,
                    Length = 120000,
                    BPM = 150,
                    Hash = Guid.NewGuid().ToString("N"),
                    MD5Hash = $"{title}-{Guid.NewGuid():N}".ToLowerInvariant(),
                };

                var beatmapSet = new BeatmapSetInfo { OnlineID = setId, Hash = Guid.NewGuid().ToString("N") };
                beatmapSet.Beatmaps.Add(beatmap);
                beatmap.BeatmapSet = beatmapSet;

                Beatmaps.Import(beatmapSet);
            });

            AddUntilStep($"wait for {title} imported", () => Beatmaps.GetAllUsableBeatmapSets().SelectMany(s => s.Beatmaps).Any(b => b.Metadata.Title == title), () => Is.True);
        }

        private void importDifficultyTableBeatmaps()
        {
            AddStep("import difficulty table beatmaps", () =>
            {
                Beatmaps.Import(createBeatmapSet(
                    "Satellite Song",
                    1.4,
                    new BmsDifficultyTableEntry("Satellite", "★", 1, "★1", "satellite-1", 0)));

                Beatmaps.Import(createBeatmapSet(
                    "Stella Song",
                    2.1,
                    new BmsDifficultyTableEntry("Stella", "☆", 1, "☆1", "stella-1", 1)));
            });

            AddUntilStep("wait for beatmaps imported", () => Beatmaps.GetAllUsableBeatmapSets().Count, () => Is.EqualTo(2));
        }

        private void importTitleGroupingBeatmaps()
        {
            AddStep("import title grouping beatmaps", () =>
            {
                Beatmaps.Import(createBeatmapSet(
                    "Alpha Song",
                    1.4,
                    new BmsDifficultyTableEntry("Alpha", "A", 1, "A1", "alpha-1", 0)));

                Beatmaps.Import(createBeatmapSet(
                    "Zeta Song",
                    2.1,
                    new BmsDifficultyTableEntry("Zeta", "Z", 1, "Z1", "zeta-1", 1)));
            });

            AddUntilStep("wait for title grouping beatmaps imported", () => Beatmaps.GetAllUsableBeatmapSets().Count, () => Is.EqualTo(2));
        }

        private void assertRootLevelVisible(string expectedSelectedGroupTitle)
        {
            WaitForFiltering();
            AddUntilStep("wait for visible carousel items", () => GetVisibleCarouselModels().Length, () => Is.GreaterThan(0));
            AddAssert("no beatmap is auto-selected", () => Carousel.CurrentGroupedBeatmap, () => Is.Null);
            AddAssert("only root groups are visible", () => GetVisibleCarouselModels().All(model => model is GroupDefinition group && group.Depth == 0));
            AddUntilStep("wait for keyboard-selected root group", GetKeyboardSelectedVisibleGroupTitle, () => Is.EqualTo(expectedSelectedGroupTitle));
        }

        private static BeatmapSetInfo createBeatmapSet(string title, double starRating, BmsDifficultyTableEntry tableEntry)
        {
            int setId = Interlocked.Increment(ref nextSetId);

            var beatmap = new BeatmapInfo(new BmsRuleset().RulesetInfo, new BeatmapDifficulty(), new BeatmapMetadata
            {
                Title = title,
                Artist = title,
            })
            {
                OnlineID = setId * 1000,
                DifficultyName = $"{title} [{tableEntry.LevelLabel}]",
                StarRating = starRating,
                Length = 120000,
                BPM = 150,
                Hash = Guid.NewGuid().ToString("N"),
                MD5Hash = $"{title}-{tableEntry.LevelLabel}-{Guid.NewGuid():N}".ToLowerInvariant(),
            };

            beatmap.Metadata.SetDifficultyTableEntries(new[] { tableEntry });

            var beatmapSet = new BeatmapSetInfo
            {
                OnlineID = setId,
                Hash = Guid.NewGuid().ToString("N"),
            };

            beatmapSet.Beatmaps.Add(beatmap);
            beatmap.BeatmapSet = beatmapSet;

            return beatmapSet;
        }
    }

    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsSongSelectLibraryGrouping : BmsSongSelectTestScene
    {
        private static int nextSetId;

        [Test]
        public void TestInitialLoadWithPreselectedBeatmapStaysAtInternalLibraryRootLevel()
        {
            importInternalLibraryBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("Nested Internal Song");
            SetInternalLibraryGrouping();

            LoadSongSelect();

            assertRootLevelVisible("packs");
        }

        [Test]
        public void TestSwitchingToExternalLibraryClearsExpandedBeatmapSelection()
        {
            importExternalLibraryBeatmaps();
            SelectBmsRuleset();
            PreselectBeatmap("External Alpha Song");
            SetTitleGrouping();

            LoadSongSelect();
            SelectCurrentBeatmapInCarousel();

            SetExternalLibraryGrouping();

            assertRootLevelVisible("ExternalAlpha");
        }

        private void importInternalLibraryBeatmaps()
        {
            AddStep("import internal library beatmaps", () =>
            {
                Beatmaps.Import(createBeatmapSet(
                    "Nested Internal Song",
                    1.4,
                    "chartbms/packs/internal-a",
                    false,
                    null));

                Beatmaps.Import(createBeatmapSet(
                    "Root Internal Song",
                    2.1,
                    "chartbms/root-internal",
                    false,
                    null));
            });

            AddUntilStep("wait for internal beatmaps imported", () => Beatmaps.GetAllUsableBeatmapSets().Count, () => Is.EqualTo(2));
        }

        private void importExternalLibraryBeatmaps()
        {
            AddStep("import external library beatmaps", () =>
            {
                string alphaRoot = Path.Combine(Path.GetTempPath(), "ExternalAlpha");
                string betaRoot = Path.Combine(Path.GetTempPath(), "ExternalBeta");

                Beatmaps.Import(createBeatmapSet(
                    "External Alpha Song",
                    1.4,
                    Path.Combine(alphaRoot, "packs", "set-a"),
                    true,
                    alphaRoot));

                Beatmaps.Import(createBeatmapSet(
                    "External Beta Song",
                    2.1,
                    Path.Combine(betaRoot, "set-b"),
                    true,
                    betaRoot));
            });

            AddUntilStep("wait for external beatmaps imported", () => Beatmaps.GetAllUsableBeatmapSets().Count, () => Is.EqualTo(2));
        }

        private void assertRootLevelVisible(string expectedSelectedGroupTitle)
        {
            WaitForFiltering();
            AddUntilStep("wait for visible carousel items", () => GetVisibleCarouselModels().Length, () => Is.GreaterThan(0));
            AddAssert("no beatmap is auto-selected", () => Carousel.CurrentGroupedBeatmap, () => Is.Null);
            AddAssert("only root groups are visible", () => GetVisibleCarouselModels().All(model => model is GroupDefinition group && group.Depth == 0));
            AddUntilStep("wait for keyboard-selected root group", GetKeyboardSelectedVisibleGroupTitle, () => Is.EqualTo(expectedSelectedGroupTitle));
        }

        private static BeatmapSetInfo createBeatmapSet(string title, double starRating, string filesystemStoragePath, bool isExternal, string? externalRootPath)
        {
            int setId = Interlocked.Increment(ref nextSetId);

            var beatmap = new BeatmapInfo(new BmsRuleset().RulesetInfo, new BeatmapDifficulty(), new BeatmapMetadata
            {
                Title = title,
                Artist = title,
            })
            {
                OnlineID = setId * 1000,
                DifficultyName = title,
                StarRating = starRating,
                Length = 120000,
                BPM = 150,
                Hash = Guid.NewGuid().ToString("N"),
                MD5Hash = $"{title}-{Guid.NewGuid():N}".ToLowerInvariant(),
            };

            var beatmapSet = new BeatmapSetInfo
            {
                OnlineID = setId,
                Hash = Guid.NewGuid().ToString("N"),
                FilesystemStoragePath = filesystemStoragePath,
                IsExternalFilesystemStorage = isExternal,
                ExternalLibraryRootPath = externalRootPath,
            };

            beatmapSet.Beatmaps.Add(beatmap);
            beatmap.BeatmapSet = beatmapSet;

            return beatmapSet;
        }
    }

    public abstract partial class BmsSongSelectTestScene : ScreenTestScene
    {
        protected BeatmapManager Beatmaps { get; private set; } = null!;
        protected RealmRulesetStore Rulesets { get; private set; } = null!;
        protected OsuConfigManager Config { get; private set; } = null!;
        protected ScoreManager ScoreManager { get; private set; } = null!;
        internal OmsPlayModeSelection PlayModes { get; private set; } = null!;

        protected osu.Game.Screens.Select.SongSelect SongSelectScreen { get; private set; } = null!;
        protected BeatmapCarousel Carousel => SongSelectScreen.ChildrenOfType<BeatmapCarousel>().Single();

        private RealmDetachedBeatmapStore beatmapStore = null!;

        [Cached]
        private readonly OsuLogo logo;

        [Cached]
        private readonly VolumeOverlay volume;

        [Cached(typeof(INotificationOverlay))]
        private readonly INotificationOverlay notificationOverlay = new NotificationOverlay();

        [Cached]
        protected readonly LeaderboardManager LeaderboardManager = new LeaderboardManager();

        protected override bool UseFreshStoragePerRun => true;

        protected BmsSongSelectTestScene()
        {
            Children = new Drawable[]
            {
                new PopoverContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        LeaderboardManager,
                        new Toolbar
                        {
                            State = { Value = Visibility.Visible },
                        },
                        logo = new OsuLogo
                        {
                            Alpha = 0f,
                        },
                        volume = new VolumeOverlay(),
                    },
                },
            };

            Stack.Padding = new MarginPadding { Top = Toolbar.HEIGHT };
        }

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
        {
            var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

            dependencies.Cache(Rulesets = new RealmRulesetStore(Realm));
            dependencies.Cache(Realm);
            dependencies.Cache(Beatmaps = new BeatmapManager(LocalStorage, Realm, null, Dependencies.Get<AudioManager>(), Resources, Dependencies.Get<GameHost>(),
                Beatmap.Default, customBeatmapLoaders: [new BmsBeatmapLoader()]));
            dependencies.Cache(Config = new OsuConfigManager(LocalStorage));
            dependencies.Cache(ScoreManager = new ScoreManager(Rulesets, () => Beatmaps, LocalStorage, Realm, API, Config));
            dependencies.CacheAs<BeatmapStore>(beatmapStore = new RealmDetachedBeatmapStore());
            dependencies.Cache(PlayModes = new OmsPlayModeSelection(Ruleset, Rulesets, new Bindable<OmsPlayMode>(OmsPlayMode.Bms5K)));

            return dependencies;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Add(beatmapStore);
        }

        public override void SetUpSteps()
        {
            base.SetUpSteps();

            AddStep("reset defaults", () =>
            {
                // The imported BMS fixtures in these scenes use a base key count of 5.
                PlayModes.Select(OmsPlayMode.Bms5K);
                Ruleset.Value = Rulesets.AvailableRulesets.First();

                Beatmap.SetDefault();
                SelectedMods.SetDefault();

                Config.SetValue(OsuSetting.SongSelectSortingMode, SortMode.Title);
                Config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.None);

                SongSelectScreen = null!;
            });

            AddStep("delete all beatmaps", () => Beatmaps.Delete());
        }

        protected void LoadSongSelect()
        {
            AddStep("load screen", () => Stack.Push(SongSelectScreen = new SoloSongSelect()));
            AddUntilStep("wait for load", () => Stack.CurrentScreen == SongSelectScreen && SongSelectScreen.IsLoaded);
            WaitForFiltering();
        }

        protected void WaitForFiltering() => AddUntilStep("wait for filtering", () => !SongSelectScreen.IsFiltering);

        protected void SelectBmsRuleset()
            => AddStep("select BMS ruleset", () => Ruleset.Value = Rulesets.AvailableRulesets.Single(r => r.ShortName == BmsRuleset.SHORT_NAME));

        protected void PreselectBeatmap(string title)
        {
            AddStep($"preselect {title}", () =>
            {
                var beatmap = Beatmaps.GetAllUsableBeatmapSets()
                                     .SelectMany(set => set.Beatmaps)
                                     .Single(b => b.Metadata.Title == title);

                Beatmap.Value = Beatmaps.GetWorkingBeatmap(beatmap, true);
            });
        }

        protected void SetDifficultyTableGrouping()
        {
            AddStep("enable difficulty table grouping", () =>
            {
                Config.SetValue(OsuSetting.SongSelectSortingMode, SortMode.Difficulty);
                Config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.DifficultyTable);
            });
        }

        protected void SetTitleGrouping()
        {
            AddStep("enable title grouping", () =>
            {
                Config.SetValue(OsuSetting.SongSelectSortingMode, SortMode.Title);
                Config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.Title);
            });
        }

        protected void SetInternalLibraryGrouping()
        {
            AddStep("enable internal library grouping", () =>
            {
                Config.SetValue(OsuSetting.SongSelectSortingMode, SortMode.Title);
                Config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.InternalLibrary);
            });
        }

        protected void SetExternalLibraryGrouping()
        {
            AddStep("enable external library grouping", () =>
            {
                Config.SetValue(OsuSetting.SongSelectSortingMode, SortMode.Title);
                Config.SetValue(OsuSetting.SongSelectGroupMode, GroupMode.ExternalLibrary);
            });
        }

        protected void SelectCurrentBeatmapInCarousel()
        {
            AddStep("select current beatmap in carousel", () => Carousel.CurrentBeatmap = Beatmap.Value.BeatmapInfo);
            AddUntilStep("wait for preselected beatmap selection", () => Carousel.CurrentGroupedBeatmap != null);
        }

        protected object[] GetVisibleCarouselModels()
        {
            return SongSelectScreen.ChildrenOfType<ICarouselPanel>()
                             .Where(panel => panel.Item?.IsVisible == true)
                             .OrderBy(panel => panel.DrawYPosition)
                             .Select(panel => panel.Item!.Model)
                             .ToArray();
        }

        protected string? GetKeyboardSelectedVisibleGroupTitle()
        {
            return SongSelectScreen.ChildrenOfType<ICarouselPanel>()
                             .Where(panel => panel.Item?.IsVisible == true && panel.KeyboardSelected.Value)
                             .Select(panel => panel.Item!.Model)
                             .OfType<GroupDefinition>()
                             .Select(group => group.Title.ToString())
                             .SingleOrDefault();
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (Rulesets != null)
                Rulesets.Dispose();
        }
    }
}
