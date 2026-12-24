// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Configuration;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables.Cards;
using osu.Game.Configuration;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.API;
using osu.Game.Online.Bms;
using osu.Game.Online.Chat;
using osu.Game.Online.IR;
using osu.Game.Online.Sayobot;
using osu.Game.Overlays;
using osu.Game.Overlays.BeatmapListing;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.FirstRunSetup;
using osu.Game.Overlays.Settings;
using osu.Game.Overlays.Settings.Sections.Input;
using osu.Game.Overlays.Settings.Sections.Maintenance;
using osu.Game.Overlays.Toolbar;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Scoring;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Play;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Tests.Beatmaps.IO;
using osuTK;
using osuTK.Input;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace osu.Game.Tests.Visual.Overlays
{
    public partial class TestSceneManiaDownload : OsuGameTestScene
    {
        private const int set_id = 17;
        private const int normal_bid = 171;
        private const int another_bid = 172;
        private const string native_bms_md5 = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string native_mania_md5 = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private const string native_chart_title = "原谱下载测试";
        private const string native_news_title = "较晚选择的原生新闻";
        private StubHandler metadata = null!;
        private StubHandler packages = null!;
        private StubHandler bmsMetadata = null!;
        private StubHandler covers = null!;
        private StubHandler omsMetadata = null!;
        private readonly ConcurrentQueue<string> omsRequests = new ConcurrentQueue<string>();
        private bool delayNextDownloadLoad;
        private ManualResetEventSlim? downloadLoadStarted;
        private ManualResetEventSlim? allowDownloadLoad;

        [Resolved]
        private GameHost host { get; set; } = null!;

        private ManiaDownloadOverlay overlay => Game.ManiaDownloads;
        private ManiaDownloadHeader header => overlay.Header;
        private ManiaDownloadManager manager => ((DownloadGame)Game).Manager;
        private BeatmapSetOverlay nativeDetails => Game.ChildrenOfType<BeatmapSetOverlay>().Single();
        private NewsOverlay nativeNews => Game.ChildrenOfType<NewsOverlay>().Single();

        [TestCase(OmsPlayMode.Mania)]
        [TestCase(OmsPlayMode.Pms9K)]
        public void TestFindMissingSongFromLocalSelection(OmsPlayMode mode)
        {
            string title = mode == OmsPlayMode.Mania ? "月光 & #%?" : "Re:End of a Dream";
            string search = title + " bpm>250";
            SoloSongSelect select = null!;
            FilterControl filter() => select.ChildrenOfType<FilterControl>().Single();
            NoResultsPlaceholder empty() => select.ChildrenOfType<NoResultsPlaceholder>().Single();
            DrawableLinkCompiler? lookup() => empty().ChildrenOfType<DrawableLinkCompiler>().SingleOrDefault(link => link.TooltipText == title);

            AddStep("choose mode", () => Game.PlayModes.Select(mode));
            if (mode == OmsPlayMode.Mania)
                AddStep("import unrelated songs", () => BeatmapImportHelper.LoadQuickOszIntoOsu(Game).WaitSafely());
            PushAndConfirm(() => select = new SoloSongSelect());
            AddUntilStep("first list ready", () => select.CarouselItemsPresented && !select.IsFiltering);
            AddStep("search for an absent song", () => filter().Search(search));
            AddUntilStep("offer lookup of the title only", () => empty().State.Value == Visibility.Visible && !select.IsFiltering && lookup() != null);
            AddAssert("local search stays offline", () => metadata.Requests == 0 && bmsMetadata.Requests == 0);
            AddStep("click song lookup", () => click(lookup()!.Parts.First()));
            AddUntilStep("current mode opens", () => Game.BeatmapBrowserOverlay.State.Value == Visibility.Visible && Game.BeatmapBrowserMode.Value == mode);
            if (mode == OmsPlayMode.Mania)
            {
                AddUntilStep("only Sayobot receives the title", () => metadata.SearchBodies.Any(body => (string?)JObject.Parse(body)["keyword"] == title));
                AddAssert("BMS untouched", () => bmsMetadata.Requests == 0);
            }
            else
            {
                AddUntilStep("only Ginger receives the title", () => bmsMetadata.SearchBodies.Any(body => (string?)JObject.Parse(body)["fuzzyKeyword"] == title));
                AddAssert("mania untouched", () => metadata.Requests == 0);
            }

            AddStep("return to local selection", () => Game.BeatmapBrowserOverlay.Hide());
            AddUntilStep("local search and filters kept", () => Game.ScreenStack.CurrentScreen == select
                && select.ChildrenOfType<FilterControl.SongSelectSearchTextBox>().Single().Current.Value == search && lookup() != null);
            AddAssert("no package requested", () => packages.Requests == 0);
        }

        [TestCase(ConvertedBeatmapsDisplay.Shown, GroupMode.None)]
        [TestCase(ConvertedBeatmapsDisplay.ConvertedOnly, GroupMode.None)]
        [TestCase(ConvertedBeatmapsDisplay.Shown, GroupMode.DifficultyTable)]
        public void TestOpenDownloadedDifficultyFromEmptySearch(ConvertedBeatmapsDisplay sources, GroupMode group)
        {
            SoloSongSelect select = null!;
            BeatmapCarousel list() => select.ChildrenOfType<BeatmapCarousel>().Single();

            AddStep("select mania and local filters", () =>
            {
                Game.PlayModes.Select(OmsPlayMode.Mania);
                Game.LocalConfig.SetValue(OsuSetting.ConvertedBeatmapsDisplay, sources);
                Game.LocalConfig.SetValue(OsuSetting.SongSelectGroupMode, group);
            });
            PushAndConfirm(() => select = new SoloSongSelect());
            AddUntilStep("empty library ready", () => select.CarouselItemsPresented && !select.IsFiltering);
            string query = sources == ConvertedBeatmapsDisplay.Shown && group == GroupMode.None ? "OMS Mania Download bpm>250" : "OMS Mania Download";
            AddStep("search with local filters", () => ((ISongSelect)select).Search(query));
            AddUntilStep("online search offered", () => !select.IsFiltering && select.ChildrenOfType<NoResultsPlaceholder>()
                .Single().ChildrenOfType<DrawableLinkCompiler>().Any(link => link.TooltipText == "OMS Mania Download"));
            AddStep("look up song", () => click(select.ChildrenOfType<NoResultsPlaceholder>().Single()
                .ChildrenOfType<DrawableLinkCompiler>().Single(link => link.TooltipText == "OMS Mania Download").Parts.First()));
            AddUntilStep("card ready", () => overlay.Cards.Count == 1 && hasCardAction("Download") && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("download second chart", () =>
            {
                overlay.Cards.Single().SelectBeatmap(another_bid);
                click(cardButton(overlay.Cards.Single(), "Download"));
            });
            AddUntilStep("download finished", () => hasCardAction("Open in song select"));
            AddStep("open the chosen chart", () => click(cardButton(overlay.Cards.Single(), "Open in song select")));
            AddUntilStep("downloaded difficulty visible and selected", () => Game.ScreenStack.CurrentScreen == select && !select.IsFiltering
                && list().MatchedBeatmapsCount > 0 && list().CurrentBeatmap?.OnlineID == another_bid && Game.Beatmap.Value.BeatmapInfo.OnlineID == another_bid);
            AddAssert("one package", () => packages.Requests == 1);
            AddStep("leave temporary set view", () => InputManager.Key(Key.Escape));
            AddUntilStep("original local search still applied", () => Game.ScreenStack.CurrentScreen == select && !select.IsFiltering
                && list().MatchedBeatmapsCount == 0 && list().Criteria?.Group == group && list().Criteria?.ConvertedBeatmaps == sources
                && select.ChildrenOfType<FilterControl.SongSelectSearchTextBox>().Single().Current.Value == query);
        }

        [TestCase(OmsPlayMode.Mania)]
        [TestCase(OmsPlayMode.Bms7K)]
        public void TestFirstRunOpensSelectedChartBrowser(OmsPlayMode mode)
        {
            openFirstRunChartStep();
            AddAssert("no catalogue request before choosing a mode", () => metadata.Requests == 0 && bmsMetadata.Requests == 0);
            AddStep("choose a mode in setup", () => Game.FirstRunOverlay.CurrentScreen!.ChildrenOfType<SettingsButtonV2>()
                .Single(button => button.Text.ToString() == mode.DisplayName()).TriggerClick());
            AddUntilStep("only the selected browser opens", () => Game.FirstRunOverlay.State.Value == Visibility.Hidden
                && Game.BeatmapBrowserMode.Value == mode && (mode == OmsPlayMode.Mania
                    ? overlay.State.Value == Visibility.Visible && metadata.Requests > 0 && bmsMetadata.Requests == 0
                    : Game.BmsDownloads.State.Value == Visibility.Visible && bmsMetadata.Requests > 0 && metadata.Requests == 0));
        }

        [Test]
        public void TestFirstRunUsesExistingLocalLibrary()
        {
            openFirstRunChartStep();
            AddStep("use existing library", () => Game.FirstRunOverlay.CurrentScreen!.ChildrenOfType<SettingsButtonV2>()
                .Single(button => button.Text == FirstRunSetupBeatmapOmsStrings.UseLibrary).TriggerClick());
            AddUntilStep("external folder settings are ready", () => Game.FirstRunOverlay.CurrentScreen is ScreenImportFromStable screen
                && screen.ChildrenOfType<ExternalLibrarySettings>().SingleOrDefault()?.IsLoaded == true);
            AddAssert("external library flow stays offline", () => metadata.Requests == 0 && bmsMetadata.Requests == 0);
        }

        [Test]
        public void TestFirstRunKeepsKeyCountButChangesBindingsWithMode()
        {
            openFirstRunChartStep();
            AddStep("continue to folders", () => Game.FirstRunOverlay.NextButton!.TriggerClick());
            AddUntilStep("folders loaded", () => Game.FirstRunOverlay.CurrentScreen is ScreenImportFromStable { IsLoaded: true });
            AddStep("continue to difficulty tables", () => Game.FirstRunOverlay.NextButton!.TriggerClick());
            AddUntilStep("tables ready", () => Game.FirstRunOverlay.CurrentScreen is ScreenBehaviour { IsLoaded: true });
            AddStep("select a table without importing", () => Game.FirstRunOverlay.CurrentScreen!.ChildrenOfType<SettingsCheckbox>().First().Current.Value = true);
            AddUntilStep("import available", () => Game.FirstRunOverlay.CurrentScreen!.ChildrenOfType<SettingsButtonV2>().Single().Enabled.Value);
            AddStep("continue to key bindings", () => Game.FirstRunOverlay.NextButton!.TriggerClick());
            AddUntilStep("bindings loaded", () => Game.FirstRunOverlay.CurrentScreen is ScreenKeyBindings { IsLoaded: true });
            AddStep("choose osu!mania", () => scope().Value = "osu!mania");
            AddStep("choose 7K", () => layout().Value = "7K");
            AddUntilStep("mania bindings shown", () => displayedRuleset() == "mania");
            AddStep("switch to BMS with the same key count", () => scope().Value = "BMS");
            AddUntilStep("BMS 7K bindings replace mania", () => layout().Value == "7K" && displayedRuleset() == "bms");
            AddStep("switch back to osu!mania", () => scope().Value = "osu!mania");
            AddUntilStep("mania 7K bindings restored", () => layout().Value == "7K" && displayedRuleset() == "mania");

            FormDropdown<string> selector(int index) => Game.FirstRunOverlay.CurrentScreen!.ChildrenOfType<FormDropdown<string>>().ElementAt(index);
            osu.Framework.Bindables.Bindable<string> scope() => selector(0).Current;
            osu.Framework.Bindables.Bindable<string> layout() => selector(1).Current;
            string? displayedRuleset() => Game.FirstRunOverlay.CurrentScreen!.ChildrenOfType<VariantBindingsSubsection>().SingleOrDefault()?.Ruleset.ShortName;
        }

        private void openFirstRunChartStep()
        {
            waitForNativePagesAndBrowsers();
            AddStep("open setup from the main menu", () => Game.FirstRunOverlay.Show());
            AddUntilStep("welcome step loaded", () => Game.FirstRunOverlay.CurrentScreen is ScreenWelcome { IsLoaded: true });
            AddStep("continue to interface size", () => Game.FirstRunOverlay.NextButton!.TriggerClick());
            AddUntilStep("interface size loaded", () => Game.FirstRunOverlay.CurrentScreen is ScreenUIScale { IsLoaded: true });
            AddStep("continue to charts", () => Game.FirstRunOverlay.NextButton!.TriggerClick());
            AddUntilStep("chart choices loaded", () => Game.FirstRunOverlay.CurrentScreen is ScreenBeatmaps { IsLoaded: true });
        }

        [Test]
        public void TestLibraryLinksUseTheSelectedBrowserScope()
        {
            waitForNativePagesAndBrowsers();
            AddStep("open the 616 search", () => Game.OpenOmsLink("/beatmapsets?ruleset=bms&source=616&q=first"));
            AddUntilStep("616 alone handles the search", () => Game.BmsDownloads.State.Value == Visibility.Visible
                && Game.BmsDownloads.Header.Source.Value == BmsDownloadSource.Konmai && Game.BmsDownloads.Header.Query.Value == "first");
            AddStep("switch to PMS", () => click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Pms9K)));
            AddUntilStep("616 stays selected without claiming a known key count online", () => Game.BeatmapBrowserMode.Value == OmsPlayMode.Pms9K
                && website().Contains("source=616", StringComparison.Ordinal) && !website().Contains("keys=", StringComparison.Ordinal));
            AddStep("open the filtered Ginger search", () => Game.OpenOmsLink("/beatmapsets?ruleset=bms&source=ginger&keys=bms_14k&q=A%2BB"));
            AddUntilStep("14K and the literal query are shown", () => Game.BeatmapBrowserMode.Value == OmsPlayMode.Bms14K
                && Game.BmsDownloads.Header.Source.Value == BmsDownloadSource.Ginger && Game.BmsDownloads.Header.Query.Value == "A+B");
            AddStep("open the filtered mania search", () => Game.OpenOmsLink("/beatmapsets?ruleset=mania&source=sayobot&keys=mania_4k&q=second&cursor=0"));
            AddUntilStep("the actual Sayobot search uses 4K", () => overlay.State.Value == Visibility.Visible && header.Keys.Value == 4
                && header.Query.Value == "second" && overlay.Cards.SingleOrDefault()?.Set.Beatmaps is { Count: 2 } matches && matches.All(b => b.KeyCount == 4));
            AddStep("go back", () => Game.OmsPages.Back());
            AddUntilStep("the website action follows the restored filters", () => Game.BmsDownloads.State.Value == Visibility.Visible
                && website().Contains("keys=bms_14k", StringComparison.Ordinal) && website().Contains("q=A%2BB", StringComparison.Ordinal));

            string website() => Game.OmsPages.Route.WebsiteUrl(Game.OmsIr.State.ServiceAddress);
        }

        [Test]
        public void TestOneBeatmapBrowserUsesRealSourcesAndRestoresFilters()
        {
            int maniaSearches = 0;
            waitForNativePagesAndBrowsers();
            AddUntilStep("toolbar loaded", () => Game.Toolbar.IsLoaded);
            AddAssert("one approved-source entrance and no startup request", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Count() == 1
                && metadata.Requests == 0 && bmsMetadata.Requests == 0 && omsRequests.IsEmpty
                && !Game.ChildrenOfType<BeatmapListingOverlay>().Any());
            AddStep("open the unified toolbar entry", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!());
            AddUntilStep("first selected source alone finishes", () => Game.BmsDownloads.State.Value == Visibility.Visible
                && !Game.BmsDownloads.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("mode precedes sources and BMS exposes only its two providers", () => Game.BmsDownloads.Header.ChildrenOfType<FilterTabItem<OmsPlayMode>>()
                .Select(tab => tab.Value).ToHashSet().SetEquals(Enum.GetValues<OmsPlayMode>())
                && Game.BmsDownloads.Header.ChildrenOfType<FilterTabItem<BeatmapBrowserSource>>()
                .Select(tab => tab.Value).ToHashSet().SetEquals(new[] { BeatmapBrowserSource.Ginger, BeatmapBrowserSource.Alvorna })
                && Game.BmsDownloads.Header.ChildrenOfType<BeatmapBrowserModeSelector>().Single().Current.Value == OmsPlayMode.Bms7K
                && Game.BmsDownloads.Header.ChildrenOfType<BeatmapBrowserModeSelector>().Single().ScreenSpaceDrawQuad.TopLeft.Y
                    < Game.BmsDownloads.Header.ChildrenOfType<BeatmapBrowserSourceSelector>().Single().ScreenSpaceDrawQuad.TopLeft.Y
                && Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().StateContainer == Game.BmsDownloads && omsRequests.IsEmpty);
            AddStep("choose osu!mania through its mode filter", () => click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Mania)));
            AddUntilStep("same entry shows mania cards", () => overlay.State.Value == Visibility.Visible && overlay.Cards.Count == 1);
            AddAssert("mania exposes only Sayobot with the correct selected mode", () => header.ChildrenOfType<FilterTabItem<BeatmapBrowserSource>>()
                .Select(tab => tab.Value).SequenceEqual(new[] { BeatmapBrowserSource.Sayobot })
                && header.ChildrenOfType<BeatmapBrowserSourceSelector>().Single().Current.Value == BeatmapBrowserSource.Sayobot
                && header.ChildrenOfType<BeatmapBrowserModeSelector>().Single().Current.Value == OmsPlayMode.Mania);
            AddStep("set real mania search", () => header.Query.Value = "合并列表");
            AddStep("choose keys using compact options", () => click(header.ChildrenOfType<FilterTabItem<int>>().Single(tab => tab.Value == 4)));
            AddUntilStep("real key option selected", () => header.Keys.Value == 4);
            AddStep("choose stars using compact options", () => click(header.ChildrenOfType<FilterTabItem<ManiaDownloadHeader.StarRange>>().Single(tab => tab.Value == ManiaDownloadHeader.StarRange.TwoToThree)));
            AddUntilStep("real star option selected", () => header.Stars.Value == ManiaDownloadHeader.StarRange.TwoToThree);
            AddStep("choose category using compact options", () => click(header.ChildrenOfType<FilterTabItem<SayobotCategory>>().Single(tab => tab.Value == SayobotCategory.Ranked)));
            AddUntilStep("exact original difficulty matches", () => header.Category.Value == SayobotCategory.Ranked
                && overlay.Cards.SingleOrDefault()?.Set.Beatmaps.SingleOrDefault()?.Id == another_bid);
            AddStep("visit news from toolbar", () => Game.Toolbar.ChildrenOfType<ToolbarNewsButton>().Single().Action!());
            AddUntilStep("news hides browser", () => nativeNews.State.Value == Visibility.Visible && overlay.State.Value == Visibility.Hidden);
            AddStep("reopen browser from news", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!());
            AddUntilStep("news detour preserves mania filters", () => overlay.State.Value == Visibility.Visible && header.Query.Value == "合并列表"
                && header.Keys.Value == 4 && header.Stars.Value == ManiaDownloadHeader.StarRange.TwoToThree && header.Category.Value == SayobotCategory.Ranked);
            AddStep("remember query and choose extra cards", () => { maniaSearches = metadata.SearchRequests; Game.BeatmapBrowserCardSize.Value = BeatmapCardSize.Extra; });
            AddUntilStep("actual extra body grows with fixed fonts", () => overlay.Cards.Single().Height == BeatmapBrowserCard.EXTRA_HEIGHT
                && overlay.Cards.Single().ChildrenOfType<BeatmapCardContent>().Single().BodyHeight == BeatmapBrowserCard.EXTRA_HEIGHT
                && overlay.Cards.Single().Scale == Vector2.One);
            AddStep("return to normal display", () => Game.BeatmapBrowserCardSize.Value = BeatmapCardSize.Normal);
            AddUntilStep("normal body restored", () => overlay.Cards.Single().Height == BeatmapCardNormal.HEIGHT);
            AddAssert("display changes retain filters and do not read another source", () => metadata.SearchRequests == maniaSearches && omsRequests.All(path => path != "/api/ir/v2/charts"));
            AddStep("return to BMS through its mode filter", () => click(modeTab(header, OmsPlayMode.Bms7K)));
            AddUntilStep("BMS alone is visible again", () => Game.BmsDownloads.State.Value == Visibility.Visible && overlay.State.Value == Visibility.Hidden);
            AddStep("choose 616 inside BMS", () => click(sourceTab(Game.BmsDownloads.Header, BeatmapBrowserSource.Alvorna)));
            AddUntilStep("616 is selected", () => Game.BmsDownloads.State.Value == Visibility.Visible && Game.BmsDownloads.Header.Source.Value == BmsDownloadSource.Konmai
                && !Game.BmsDownloads.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("source changes do not add page history", () => Game.OmsPages.HistoryDepth == 0 && metadata.SearchRequests == maniaSearches);
            AddStep("return to cached mania through its mode filter", () => click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Mania)));
            AddUntilStep("same criteria and selected original restored", () => overlay.State.Value == Visibility.Visible && header.Query.Value == "合并列表"
                && header.Keys.Value == 4 && header.Stars.Value == ManiaDownloadHeader.StarRange.TwoToThree && header.Category.Value == SayobotCategory.Ranked
                && overlay.Cards.SingleOrDefault()?.Set.Beatmaps.SingleOrDefault()?.Id == another_bid);
            AddAssert("restoring read source performs no catalogue read", () => metadata.SearchRequests, () => Is.EqualTo(maniaSearches));
            AddStep("return to remembered BMS provider", () => click(modeTab(header, OmsPlayMode.Bms7K)));
            AddUntilStep("BMS mode retains its previous 616 selection", () => Game.BmsDownloads.State.Value == Visibility.Visible
                && Game.BmsDownloads.Header.Source.Value == BmsDownloadSource.Konmai
                && Game.BmsDownloads.Header.ChildrenOfType<BeatmapBrowserSourceSelector>().Single().Current.Value == BeatmapBrowserSource.Alvorna);
            AddStep("select mania for reopening check", () => click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Mania)));
            AddUntilStep("mania retains its exact previous criteria", () => overlay.State.Value == Visibility.Visible
                && header.Keys.Value == 4 && overlay.Cards.SingleOrDefault()?.Set.Beatmaps.SingleOrDefault()?.Id == another_bid);
            AddStep("close and reopen from the same entrance", () => { Game.OmsPages.Back(); Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!(); });
            AddUntilStep("last source and filters reopen", () => overlay.State.Value == Visibility.Visible && header.Query.Value == "合并列表" && header.Keys.Value == 4);
        }
        [Test]
        public void TestNarrowBrowserKeepsWrappedFilterOptionsClickable()
        {
            Task? screenshot = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open narrow Chinese browser", () =>
            {
                Game.Dependencies.Get<FrameworkConfigManager>().SetValue(FrameworkSetting.Locale, "zh");
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = 420;
                showMania();
            });
            AddUntilStep("source results ready", () => overlay.Cards.Count == 1 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("final options wrap inside their header and visible browser", () =>
            {
                Drawable[] finalOptions =
                {
                    header.ChildrenOfType<FilterTabItem<int>>().Single(tab => tab.Value == 18),
                    header.ChildrenOfType<FilterTabItem<ManiaDownloadHeader.StarRange>>().Single(tab => tab.Value == ManiaDownloadHeader.StarRange.TenAndAbove),
                    header.ChildrenOfType<FilterTabItem<SayobotCategory>>().Single(tab => tab.Value == SayobotCategory.Graveyard),
                };
                var scroll = overlay.ChildrenOfType<OverlayScrollContainer>().Single();
                return finalOptions.All(option => option.ScreenSpaceDrawQuad.GetVertices().ToArray().All(vertex =>
                    header.ScreenSpaceDrawQuad.Contains(vertex) && scroll.ScreenSpaceDrawQuad.Contains(vertex)))
                    && finalOptions[0].ScreenSpaceDrawQuad.TopLeft.Y > header.ChildrenOfType<FilterTabItem<int>>().First().ScreenSpaceDrawQuad.TopLeft.Y;
            });
            AddStep("click wrapped 18K", () => click(header.ChildrenOfType<FilterTabItem<int>>().Single(tab => tab.Value == 18)));
            AddUntilStep("18K is actually selected", () => header.Keys.Value == 18 && overlay.Cards.Count == 0);
            AddStep("click wrapped stars", () => click(header.ChildrenOfType<FilterTabItem<ManiaDownloadHeader.StarRange>>().Single(tab => tab.Value == ManiaDownloadHeader.StarRange.TenAndAbove)));
            AddUntilStep("10+ is actually selected", () => header.Stars.Value == ManiaDownloadHeader.StarRange.TenAndAbove);
            AddStep("click final category", () => click(header.ChildrenOfType<FilterTabItem<SayobotCategory>>().Single(tab => tab.Value == SayobotCategory.Graveyard)));
            AddUntilStep("graveyard reaches the real source query", () => header.Category.Value == SayobotCategory.Graveyard && metadata.SearchBodies.TakeLast(1).Any(body =>
            {
                using var document = JsonDocument.Parse(body);
                return document.RootElement.TryGetProperty("class", out var sourceCategory) && sourceCategory.GetInt32() == (int)SayobotCategory.Graveyard
                    && document.RootElement.GetProperty("cs")[0].GetInt32() == 18
                    && document.RootElement.GetProperty("stars")[0].GetDouble() == 10;
            }));
            AddStep("capture wrapped filter layout if requested", () => screenshot = captureScreenshot("-filters"));
            AddUntilStep("filter screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface filter screenshot failure", () => screenshot!.GetAwaiter().GetResult());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestWaitingForManiaMountHidesThePreviousModeSources(bool closeWhileWaiting)
        {
            AddStep("hold the real mania browser load", () => delayNextDownloadLoad = true);
            CreateNewGame();
            ConfirmAtMainMenu();
            AddUntilStep("BMS ready while mania is held", () => downloadLoadStarted?.IsSet == true
                && Game.OmsPages.IsLoaded && Game.BmsDownloads.IsLoaded && !overlay.IsLoaded);
            AddStep("open BMS from the shared entrance", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!());
            AddUntilStep("BMS source is visible", () => Game.BmsDownloads.State.Value == Visibility.Visible);
            AddStep("choose actual mania mode while loading", () => click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Mania)));
            AddWaitStep("keep waiting for the chosen mode", 2);
            AddAssert("previous mode sources are absent while mania waits", () => Game.BmsDownloads.State.Value == Visibility.Hidden
                && !Game.BmsDownloads.IsPresent && !overlay.IsLoaded && metadata.Requests == 0
                && Game.OmsPages.Route.Ruleset == "mania");
            if (closeWhileWaiting)
                AddStep("close the waiting browser using its actual toolbar", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!());
            AddStep("allow mania to mount", () => allowDownloadLoad!.Set());
            if (closeWhileWaiting)
            {
                AddUntilStep("cancelled target finishes mounting", () => overlay.IsLoaded);
                AddWaitStep("allow stale readiness callbacks", 3);
                AddAssert("closing while waiting prevents a late browser and any query", () => overlay.State.Value == Visibility.Hidden
                    && Game.BmsDownloads.State.Value == Visibility.Hidden && metadata.Requests == 0);
            }
            else
                AddUntilStep("chosen mode exposes only its own source", () => overlay.State.Value == Visibility.Visible && overlay.Cards.Count == 1
                    && header.ChildrenOfType<FilterTabItem<BeatmapBrowserSource>>().Select(tab => tab.Value).SequenceEqual(new[] { BeatmapBrowserSource.Sayobot })
                    && header.ChildrenOfType<BeatmapBrowserModeSelector>().Single().Current.Value == OmsPlayMode.Mania);
        }

        [Test]
        public void TestRapidSourcesBeforeManiaMountDoNotMisidentifySavedPages()
        {
            AddStep("hold the real mania browser load", () => delayNextDownloadLoad = true);
            CreateNewGame();
            ConfirmAtMainMenu();
            AddUntilStep("recorded and BMS sources ready while mania is held", () => downloadLoadStarted?.IsSet == true
                && Game.OmsPages.IsLoaded && Game.BmsDownloads.IsLoaded && !overlay.IsLoaded);
            AddStep("open approved BMS source", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!());
            AddUntilStep("BMS source is visible", () => Game.BmsDownloads.State.Value == Visibility.Visible);
            AddStep("choose mania then BMS before mania mounts", () =>
            {
                Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Sayobot;
                Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Ginger;
            });
            AddUntilStep("later BMS choice is visible", () => Game.BmsDownloads.State.Value == Visibility.Visible);
            AddStep("allow mania to finish mounting", () => allowDownloadLoad!.Set());
            AddUntilStep("mania has loaded without becoming visible", () => overlay.IsLoaded && overlay.State.Value == Visibility.Hidden);
            AddStep("choose mania again", () => Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Sayobot);
            AddUntilStep("mania choice opens actual mania cards", () => overlay.State.Value == Visibility.Visible && overlay.Cards.Count == 1
                && Game.BeatmapBrowserSource.Value == BeatmapBrowserSource.Sayobot && Game.OmsPages.Route.Kind == OmsPageKind.Library);
            AddAssert("late mounting did not query or overwrite an OMS source", () => metadata.SearchRequests == 1
                && omsRequests.All(path => path != "/api/ir/v2/charts"));
        }

        [Test]
        public void TestNewNativeManiaSearchFailureDoesNotRetainPreviousCards()
        {
            waitForNativePagesAndBrowsers();
            AddStep("open the first native mania query", () => Game.OpenOmsPage(new OmsPageRoute { Kind = OmsPageKind.Library, Ruleset = "mania", Query = "first" }));
            AddUntilStep("first query has a real result", () => overlay.Cards.Count == 1);
            AddStep("open a different native query which fails", () =>
            {
                metadata.Response = (request, token) => request.Method == HttpMethod.Post
                    ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)) : catalogue(request, token);
                Game.OpenOmsPage(new OmsPageRoute { Kind = OmsPageKind.Library, Ruleset = "mania", Query = "second" });
            });
            AddUntilStep("new query offers an explicit retry", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Text.ToString() == "Retry");
            AddAssert("failed new query never displays the previous query's cards", () => header.Query.Value == "second" && overlay.Cards.Count == 0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestNativeLibraryDoesNotResumeItselfAcrossModeSwitch(bool bms)
        {
            var route = new OmsPageRoute { Kind = OmsPageKind.Library, Query = "native search", Ruleset = bms ? "bms" : "mania" };
            waitForNativePagesAndBrowsers();
            AddStep("start with the other download mode", () => Game.BeatmapBrowserSource.Value = bms ? BeatmapBrowserSource.Sayobot : BeatmapBrowserSource.Ginger);
            AddStep("open the actual library download browser", () => Game.OpenOmsPage(route));
            AddUntilStep("library opens its real browser and query", () => Game.BeatmapBrowserSource.Value == (bms ? BeatmapBrowserSource.Ginger : BeatmapBrowserSource.Sayobot)
                && (bms ? Game.BmsDownloads.State.Value : overlay.State.Value) == Visibility.Visible
                && (bms ? Game.BmsDownloads.Header.Query.Value : header.Query.Value) == route.Query);
            AddStep("switch through the actual browser mode", () => click(modeTab(bms ? Game.BmsDownloads.Header : header,
                bms ? OmsPlayMode.Mania : OmsPlayMode.Bms7K)));
            AddUntilStep("other real browser retains the library back action", () => (bms ? overlay.State.Value : Game.BmsDownloads.State.Value) == Visibility.Visible
                && (bms ? overlay.ReturnAction : Game.BmsDownloads.ReturnAction) != null);
            AddStep("close the new browser", () => { if (bms) overlay.Hide(); else Game.BmsDownloads.Hide(); });
            AddWaitStep("library does not reopen its own browser", 2);
            AddAssert("closing a top-level library exits both browsers", () => Game.BmsDownloads.State.Value == Visibility.Hidden
                && overlay.State.Value == Visibility.Hidden && nativeDetails.State.Value == Visibility.Hidden
                && Game.OmsPages.HistoryDepth == 0 && omsRequests.IsEmpty);
            AddStep("open a real preceding chart page", () => Game.OpenOmsPage(nativeChartRoute(bms)));
            AddUntilStep("preceding original MD5 ready", () => nativeDetails.State.Value == Visibility.Visible && hasNativeText(nativeDetails, native_chart_title));
            AddStep("follow a library link from the preceding chart", () => Game.OpenRelatedOmsPage(route));
            AddUntilStep("linked library is visible", () => (bms ? Game.BmsDownloads.State.Value : overlay.State.Value) == Visibility.Visible);
            AddStep("close the linked library", () => { if (bms) Game.BmsDownloads.Hide(); else overlay.Hide(); });
            AddUntilStep("library goes back to its preceding native page", () => nativeDetails.State.Value == Visibility.Visible
                && Game.OmsPages.Route == nativeChartRoute(bms) && Game.OmsPages.HistoryDepth == 0);
            AddStep("open library again", () => Game.OpenOmsPage(route));
            AddUntilStep("download browser visible again", () => (bms ? Game.BmsDownloads.State.Value : overlay.State.Value) == Visibility.Visible);
            AddStep("close all overlays as a screen change does", () => Game.CloseAllOverlays());
            AddWaitStep("return callbacks stay suppressed", 2);
            AddAssert("screen change closes both browsers and the native page", () => nativeDetails.State.Value == Visibility.Hidden
                && Game.BmsDownloads.State.Value == Visibility.Hidden && overlay.State.Value == Visibility.Hidden);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestNativeChartDownloadRestoresItsOriginalScopeAcrossModeSwitch(bool bms)
        {
            OmsPageRoute route = nativeChartRoute(bms);
            waitForNativePagesAndBrowsers();
            AddStep("open the real original source page", () => Game.OpenOmsPage(route));
            AddUntilStep("native chart details ready", () => nativeDetails.State.Value == Visibility.Visible && hasNativeText(nativeDetails, route.Md5!)
                && nativeDetails.ChildrenOfType<OsuButton>().Any(button => button.Text.ToString() == (bms ? "查找 BMS 原包" : "按歌名查找 mania 原包")));
            AddStep("start with the other download mode", () => Game.BeatmapBrowserSource.Value = bms ? BeatmapBrowserSource.Sayobot : BeatmapBrowserSource.Ginger);
            AddStep("click the actual native original-package action", () => nativeDetails.ChildrenOfType<OsuButton>()
                .Single(button => button.Text.ToString() == (bms ? "查找 BMS 原包" : "按歌名查找 mania 原包")).TriggerClick());
            AddUntilStep("requested real browser suspends its source page", () => (bms ? Game.BmsDownloads.State.Value : overlay.State.Value) == Visibility.Visible
                && nativeDetails.State.Value == Visibility.Hidden && (bms ? Game.BmsDownloads.Header.Query.Value : header.Query.Value) == (bms ? route.Md5 : native_chart_title));
            AddStep("switch through the real browser mode tab", () => click(modeTab(bms ? Game.BmsDownloads.Header : header,
                bms ? OmsPlayMode.Mania : OmsPlayMode.Bms7K)));
            AddUntilStep("switched browser keeps the source return action", () => (bms ? overlay.State.Value : Game.BmsDownloads.State.Value) == Visibility.Visible
                && (bms ? overlay.ReturnAction : Game.BmsDownloads.ReturnAction) != null && nativeDetails.State.Value == Visibility.Hidden);
            AddStep("close the switched browser", () => { if (bms) overlay.Hide(); else Game.BmsDownloads.Hide(); });
            AddUntilStep("same original native chart is restored", () => nativeDetails.State.Value == Visibility.Visible && Game.OmsPages.Route == route
                && hasNativeText(nativeDetails, route.Md5!) && Game.BmsDownloads.State.Value == Visibility.Hidden && overlay.State.Value == Visibility.Hidden);
            AddAssert("restoring a suspended source performs no duplicate OMS read", () => omsRequests.Count, () => Is.EqualTo(1));
            AddStep("open original-package search again", () => Game.ShowOmsChartDownload(bms ? route.Md5! : native_chart_title, bms));
            AddUntilStep("requested browser visible again", () => (bms ? Game.BmsDownloads.State.Value : overlay.State.Value) == Visibility.Visible);
            AddStep("close all overlays", () => Game.CloseAllOverlays());
            AddWaitStep("close-all does not restore suspended source", 2);
            AddAssert("all source and download pages stay hidden", () => nativeDetails.State.Value == Visibility.Hidden
                && Game.BmsDownloads.State.Value == Visibility.Hidden && overlay.State.Value == Visibility.Hidden);
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void TestShowingAnotherOverlayDoesNotInvokeItsObsoleteReturn(bool fromBoard, bool throughToolbar)
        {
            waitForNativePagesAndBrowsers();
            AddUntilStep("actual board and toolbar loaded", () => Game.Ir.IsLoaded && Game.Toolbar.IsLoaded);
            AddStep("open a real source chart", () => Game.OpenOmsPage(nativeChartRoute(true)));
            AddUntilStep("source chart is displayed", () => nativeDetails.State.Value == Visibility.Visible && hasNativeText(nativeDetails, native_chart_title));
            AddStep("open a board or real download with a return action", () =>
            {
                if (fromBoard) Game.OpenRelatedOmsPage(new OmsPageRoute { Kind = OmsPageKind.Board, Md5 = native_mania_md5, Title = native_chart_title, Ruleset = "mania" });
                else Game.ShowOmsChartDownload("native search", false);
            });
            AddUntilStep("returning component is visible", () => fromBoard
                ? Game.Ir.State.Value == Visibility.Visible && Game.Ir.ReturnAction != null && hasNativeText(Game.Ir, "选择计分条件")
                : overlay.State.Value == Visibility.Visible && overlay.ReturnAction != null && overlay.Cards.Count == 1);
            AddStep("show the later actual destination", () =>
            {
                if (!throughToolbar) nativeNews.ShowOmsPage(new OmsPageRoute { Kind = OmsPageKind.News });
                else if (fromBoard)
                {
                    Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Sayobot;
                    Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!();
                }
                else Game.Toolbar.ChildrenOfType<ToolbarNewsButton>().Single().Action!();
            });
            AddUntilStep("later destination stays visible", () => fromBoard && throughToolbar
                ? overlay.State.Value == Visibility.Visible && overlay.Cards.Count == 1
                : nativeNews.State.Value == Visibility.Visible && hasNativeText(nativeNews, native_news_title));
            AddWaitStep("obsolete return actions do not run afterward", 2);
            AddAssert("hiding for another overlay never restores the source over the destination", () => nativeDetails.State.Value == Visibility.Hidden
                && Game.Ir.State.Value == Visibility.Hidden && Game.Ir.ReturnAction == null
                && (fromBoard && throughToolbar ? overlay.State.Value == Visibility.Visible && Game.OmsPages.HistoryDepth == 0
                    : nativeNews.State.Value == Visibility.Visible && overlay.State.Value == Visibility.Hidden && overlay.ReturnAction == null));
            AddAssert("real catalogue manager was used only for the requested download path", () => metadata.SearchRequests,
                () => Is.EqualTo(fromBoard && !throughToolbar ? 0 : 1));
            if (fromBoard && throughToolbar)
            {
                AddStep("close the toolbar browser", () => overlay.Hide());
                AddAssert("top-level browser closes without restoring the obsolete chart", () => overlay.State.Value == Visibility.Hidden
                    && nativeDetails.State.Value == Visibility.Hidden && Game.Ir.State.Value == Visibility.Hidden);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestLaterNewsWinsOverAnUnloadedDownloadTarget(bool library)
        {
            AddStep("delay the next real download component load", () => delayNextDownloadLoad = true);
            CreateNewGame();
            ConfirmAtMainMenu();
            AddUntilStep("native pages ready while actual download target is held", () => downloadLoadStarted?.IsSet == true
                && Game.OmsPages.IsLoaded && Game.ChildrenOfType<NewsOverlay>().SingleOrDefault()?.IsLoaded == true
                && Game.ChildrenOfType<BeatmapSetOverlay>().SingleOrDefault()?.IsLoaded == true && !overlay.IsLoaded);
            AddStep("open a source chart before requesting downloads", () => Game.OpenOmsPage(nativeChartRoute(false)));
            AddUntilStep("original native chart ready", () => nativeDetails.State.Value == Visibility.Visible && hasNativeText(nativeDetails, native_chart_title));
            AddStep("request the not-yet-loaded real browser", () =>
            {
                if (library) Game.OpenRelatedOmsPage(new OmsPageRoute { Kind = OmsPageKind.Library, Ruleset = "mania", Query = "native search" });
                else Game.ShowOmsChartDownload(native_chart_title, false);
            });
            AddStep("choose the native news page before downloads mount", () => Game.OpenOmsPage(new OmsPageRoute { Kind = OmsPageKind.News }));
            AddUntilStep("later news is actually displayed", () => nativeNews.State.Value == Visibility.Visible && hasNativeText(nativeNews, native_news_title));
            AddStep("allow the old download component to mount", () => allowDownloadLoad!.Set());
            AddUntilStep("old target has loaded", () => overlay.IsLoaded);
            AddWaitStep("allow stale readiness callbacks", 3);
            AddAssert("obsolete downloads cannot cover the newer chosen page", () => nativeNews.State.Value == Visibility.Visible
                && nativeDetails.State.Value == Visibility.Hidden && overlay.State.Value == Visibility.Hidden
                && overlay.ReturnAction == null && Game.OmsPages.Route.Kind == OmsPageKind.News);
            AddAssert("the obsolete browser never queried its actual manager", () => metadata.Requests, () => Is.Zero);
        }

        private void waitForNativePagesAndBrowsers() => AddUntilStep("native pages and real browsers loaded", () => Game.OmsPages.IsLoaded
            && Game.BmsDownloads.IsLoaded && overlay.IsLoaded && Game.ChildrenOfType<BeatmapSetOverlay>().SingleOrDefault()?.IsLoaded == true
            && Game.ChildrenOfType<NewsOverlay>().SingleOrDefault()?.IsLoaded == true);

        private static OmsPageRoute nativeChartRoute(bool bms) => new OmsPageRoute
        { Kind = OmsPageKind.Chart, Md5 = bms ? native_bms_md5 : native_mania_md5, Ruleset = bms ? "bms" : "mania", Title = native_chart_title };

        private static bool hasNativeText(Drawable view, string text) => string.Concat(view.ChildrenOfType<SpriteText>()
            .Select(sprite => sprite.Text.ToString())).Contains(text, StringComparison.Ordinal);

        public override void TearDownSteps()
        {
            AddStep("release any delayed download component", () => allowDownloadLoad?.Set());
            base.TearDownSteps();
        }

        protected override TestOsuGame CreateTestGame()
        {
            metadata = new StubHandler((request, token) => catalogue(request, token));
            packages = new StubHandler((request, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(createPackage(int.Parse(request.RequestUri!.Segments.Last(), CultureInfo.InvariantCulture))),
            }));
            bmsMetadata = new StubHandler((request, _) => Task.FromResult(json(request.RequestUri!.Host == "bms.alvorna.com"
                ? request.RequestUri.AbsolutePath.EndsWith("/tables", StringComparison.Ordinal)
                    ? "{\"result\":\"success\",\"tables\":[]}"
                    : "{\"result\":\"success\",\"page\":1,\"page_size\":20,\"total_pages\":0,\"total\":0,\"data\":[]}"
                : request.RequestUri.AbsolutePath.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal)
                    ? "[]" : "{\"page\":1,\"pageSize\":20,\"pageCount\":0,\"total\":0,\"data\":[]}")));
            covers = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)));
            omsRequests.Clear();
            omsMetadata = new StubHandler(nativeResponse);
            allowDownloadLoad?.Set();
            if (delayNextDownloadLoad)
            {
                downloadLoadStarted = new ManualResetEventSlim();
                allowDownloadLoad = new ManualResetEventSlim();
            }
            else downloadLoadStarted = allowDownloadLoad = null;
            delayNextDownloadLoad = false;
            return new DownloadGame(LocalStorage, API, metadata, packages, bmsMetadata, covers, omsMetadata, downloadLoadStarted, allowDownloadLoad);
        }

        [Test]
        public void TestFilteringDuringASlowCoverKeepsTheNewCardUsable()
        {
            var releaseCover = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            ManiaDownloadCard? original = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold cover response", () => covers.Response = async (_, token) =>
            {
                await releaseCover.Task.WaitAsync(token).ConfigureAwait(false);
                using var image = new Image<Rgba32>(32, 32, new Rgba32(50, 150, 200));
                using var png = new MemoryStream();
                await image.SaveAsPngAsync(png, token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(png.ToArray()) };
            });
            AddStep("open mania", showMania);
            AddUntilStep("first card waits for cover", () => overlay.Cards.Count == 1 && covers.Requests == 1);
            AddStep("filter while old cover is pending", () =>
            {
                original = overlay.Cards.Single();
                header.Keys.Value = 4;
            });
            AddUntilStep("filtered card replaces old card", () => original!.Parent == null && overlay.Cards.Count == 1 && overlay.Cards.Single() != original
                && overlay.Cards.Single().Set.Beatmaps.Count == 2 && overlay.Cards.Single().IsLoaded);
            AddWaitStep("allow new card to await the same image", 3);
            AddAssert("old card cancellation leaves the shared read running", () => covers.Requests, () => Is.EqualTo(1));
            AddStep("finish cover", () => releaseCover.SetResult());
            AddUntilStep("new card shares completed cover between thumbnail and background", () =>
            {
                var images = overlay.Cards.Single().ChildrenOfType<Sprite>().Where(sprite => sprite.RelativeSizeAxes == Axes.Both && sprite.FillMode == FillMode.Fill).ToArray();
                return images.Length == 2 && images[0].Texture != null && ReferenceEquals(images[0].Texture, images[1].Texture);
            });
            AddStep("expand new card", () => click(cardButton(overlay.Cards.Single(), "Charts")));
            AddUntilStep("filtered difficulties remain usable", () => overlay.Cards.Single().ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
        }

        [Test]
        public void TestCoverShutdownCancelsIndependentPendingImages()
        {
            var neverReleased = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            BeatmapDownloadCoverStore? store = null;
            Task<Texture>? first = null;
            Task<Texture>? second = null;
            int cancelledReads = 0;
            AddUntilStep("game and renderer loaded", () => overlay.IsLoaded);
            AddStep("hold independent image reads", () =>
            {
                covers.Response = async (_, token) =>
                {
                    try
                    {
                        await neverReleased.Task.WaitAsync(token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        Interlocked.Increment(ref cancelledReads);
                        throw;
                    }
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                };
                store = new BeatmapDownloadCoverStore(host, new BeatmapDownloadCoverResourceStore(covers));
                first = store.GetAsync("https://a.sayobot.cn/beatmaps/17/covers/cover.jpg", CancellationToken.None);
                second = store.GetAsync("https://a.sayobot.cn/beatmaps/18/covers/cover.jpg", CancellationToken.None);
            });
            AddUntilStep("different covers read concurrently", () => covers.Requests == 2);
            AddStep("release image owner during shutdown", () => store!.Dispose());
            AddUntilStep("shutdown cancels both pending reads", () => first!.IsCanceled && second!.IsCanceled);
            AddAssert("owner cancelled actual image reads", () => Volatile.Read(ref cancelledReads), () => Is.EqualTo(2));
            AddStep("owner release is idempotent", () => store!.Dispose());
        }

        [Test]
        public void TestModeTabsOnlyQueryTheViewedCatalogue()
        {
            int bmsRequests = 0;
            AddUntilStep("download browsers loaded", () => Game.BmsDownloads.IsLoaded && overlay.IsLoaded);
            AddAssert("startup performs no catalogue requests", () => metadata.Requests == 0 && bmsMetadata.Requests == 0);
            AddAssert("official online features remain disabled", () => !Game.OnlineFeaturesEnabled);
            AddStep("open existing browse entrance", () => ((MainMenu)Game.ScreenStack.CurrentScreen).ChildrenOfType<ButtonSystem>().Single().OnBeatmapListing!());
            AddUntilStep("BMS catalogue alone has loaded", () => Game.BmsDownloads.State.Value == Visibility.Visible && bmsMetadata.Requests > 0
                && !Game.BmsDownloads.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("mania was not queried by BMS browsing", () => metadata.Requests, () => Is.Zero);
            AddStep("record BMS requests and click mania tab", () =>
            {
                bmsRequests = bmsMetadata.Requests;
                click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Mania));
            });
            AddUntilStep("mania catalogue loaded", () => overlay.State.Value == Visibility.Visible && overlay.Cards.Count == 1);
            AddAssert("mode switch hides BMS browser", () => Game.BmsDownloads.State.Value, () => Is.EqualTo(Visibility.Hidden));
            AddAssert("mania uses Sayobot on demand", () => metadata.SearchRequests, () => Is.EqualTo(1));
            AddAssert("mode switch does not query BMS again", () => bmsMetadata.Requests, () => Is.EqualTo(bmsRequests));
            AddStep("click BMS tab", () => click(modeTab(header, OmsPlayMode.Bms7K)));
            AddUntilStep("BMS browser returns", () => Game.BmsDownloads.State.Value == Visibility.Visible && overlay.State.Value == Visibility.Hidden);
            AddAssert("switching back issues no mania request", () => metadata.SearchRequests, () => Is.EqualTo(1));
        }

        [Test]
        public void TestKeywordKeysStarsAndCategorySelectTheSameOriginalDifficulty()
        {
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("use loved catalogue", () => metadata.Response = (request, token) => catalogue(request, token, approval: 4));
            AddStep("open mania", showMania);
            AddUntilStep("initial set loaded", () => overlay.Cards.Count == 1);
            AddStep("search with linked filters", () =>
            {
                header.Query.Value = "月光 & #%?";
                header.Keys.Value = 4;
                header.Stars.Value = ManiaDownloadHeader.StarRange.TwoToThree;
                header.Category.Value = SayobotCategory.Loved;
            });
            AddUntilStep("only matching native difficulty remains", () => overlay.Cards.SingleOrDefault()?.Set.Beatmaps.SingleOrDefault()?.Id == another_bid);
            AddAssert("source receives the player's query and combined filters", () =>
            {
                using var body = JsonDocument.Parse(metadata.SearchBodies.Last());
                var query = body.RootElement;
                return query.GetProperty("keyword").GetString() == "月光 & #%?" && query.GetProperty("mode").GetInt32() == 8
                    && query.GetProperty("cs").EnumerateArray().Select(value => value.GetInt32()).SequenceEqual(new[] { 4, 4 })
                    && query.GetProperty("stars").EnumerateArray().Select(value => value.GetDouble()).SequenceEqual(new[] { 2.0, 3.0 })
                    && query.GetProperty("class").GetInt32() == 4;
            });
            AddAssert("selected original bid is retained", () => overlay.Cards.Single().SelectedBeatmapId, () => Is.EqualTo(another_bid));
            AddAssert("key and stars were not matched across separate difficulties", () => overlay.Cards.Single().Set.Beatmaps, () => Has.Count.EqualTo(1));
        }

        [Test]
        public void TestSwitchingModeDiscardsACancelledLateCatalogue()
        {
            TaskCompletionSource<HttpResponseMessage> late = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            AddUntilStep("browsers loaded", () => overlay.IsLoaded && Game.BmsDownloads.IsLoaded);
            AddStep("hold mania search even after cancellation", () => metadata.Response = (request, token) =>
                request.Method == HttpMethod.Post && metadata.SearchRequests == 1 ? late.Task : catalogue(request, token));
            AddStep("open mania", showMania);
            AddUntilStep("mania search started", () => metadata.SearchRequests == 1);
            AddStep("click BMS while mania is loading", () => click(modeTab(header, OmsPlayMode.Bms7K)));
            AddUntilStep("BMS takes over", () => Game.BmsDownloads.State.Value == Visibility.Visible && overlay.State.Value == Visibility.Hidden);
            AddStep("release old mania results", () => late.SetResult(list(0, set_id)));
            AddWaitStep("allow late response callback", 3);
            AddAssert("late results cannot repopulate hidden browser", () => overlay.Cards.Count, () => Is.Zero);
            AddStep("reopen mania through tab", () => click(modeTab(Game.BmsDownloads.Header, OmsPlayMode.Mania)));
            AddUntilStep("fresh mania results loaded", () => overlay.Cards.SingleOrDefault()?.Set.Id == set_id && overlay.State.Value == Visibility.Visible);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestReadFailureRequiresManualSearchRetry(bool keyboard)
        {
            bool fail = true;
            int failedRequests = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("fail source reads", () => metadata.Response = (request, token) => request.Method == HttpMethod.Post && fail
                ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)) : catalogue(request, token));
            AddStep("open mania", showMania);
            AddUntilStep("source failure offers retry", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Text.ToString() == "Retry");
            AddAssert("single-source message asks the player to retry", () => overlay.ChildrenOfType<SpriteText>()
                .Any(sprite => sprite.IsPresent && sprite.Text.ToString() == "Could not load this source. Please retry."));
            AddAssert("query failure stays in the browse page", () => !Game.Notifications.ChildrenOfType<SimpleErrorNotification>().Any(notification =>
                notification.Text.ToString().Contains("Could not search the Sayobot mania catalogue.", StringComparison.Ordinal)));
            AddStep("record failed requests", () => failedRequests = metadata.SearchRequests);
            AddWaitStep("leave failed search untouched", 5);
            AddAssert("source failure is not retried automatically", () => metadata.SearchRequests, () => Is.EqualTo(failedRequests));
            AddStep("prepare retry", () =>
            {
                fail = false;
                header.FocusSearch();
            });
            AddStep(keyboard ? "retry with Enter" : "retry with search icon", () =>
            {
                if (keyboard)
                    InputManager.Key(Key.Enter);
                else
                    click(header.ChildrenOfType<IconButton>().Single(button => button.TooltipText.ToString() == "搜索"));
            });
            AddUntilStep("manual retry loaded original set", () => overlay.Cards.SingleOrDefault()?.Set.Id == set_id);
        }

        [TestCase("0")]
        [TestCase("2147483648")]
        public void TestInvalidNumericQueryCanBeCorrectedWithoutLeavingTheBrowser(string query)
        {
            int requests = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open mania", showMania);
            AddUntilStep("initial results loaded", () => overlay.Cards.Count == 1);
            AddStep("enter invalid numeric ID", () =>
            {
                requests = metadata.Requests;
                header.Query.Value = query;
            });
            AddUntilStep("invalid input offers retry", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Text.ToString() == "Retry");
            AddAssert("invalid input does not raise a source system notification", () => !Game.Notifications.ChildrenOfType<SimpleErrorNotification>().Any(notification =>
                notification.Text.ToString().Contains("Could not search the Sayobot mania catalogue.", StringComparison.Ordinal)));
            AddAssert("old results are cleared", () => overlay.Cards.Count, () => Is.Zero);
            AddAssert("invalid ID makes no source request", () => metadata.Requests, () => Is.EqualTo(requests));
            AddWaitStep("leave input untouched", 3);
            AddAssert("input is not retried automatically", () => metadata.Requests, () => Is.EqualTo(requests));
            AddStep("correct original set ID", () => header.Query.Value = set_id.ToString(CultureInfo.InvariantCulture));
            AddUntilStep("valid original set returns", () => overlay.Cards.SingleOrDefault()?.Set.Id == set_id);
        }

        [Test]
        public void TestPaginationUsesOriginalCursorAndKeepsExistingCardsInteractive()
        {
            TaskCompletionSource<HttpResponseMessage> nextPage = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            bool retry = false;
            int failedRequests = 0;
            ManiaDownloadTask? task = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold second cursor page", () => metadata.Response = async (request, token) =>
            {
                if (request.Method == HttpMethod.Post)
                {
                    using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                    int offset = body.RootElement.GetProperty("offset").GetInt32();
                    return offset == 0 ? list(3903, set_id) : retry ? list(0, 18) : await nextPage.Task.WaitAsync(token).ConfigureAwait(false);
                }
                return await catalogue(request, token).ConfigureAwait(false);
            });
            AddStep("open mania", showMania);
            AddUntilStep("first card loaded", () => overlay.Cards.Count == 1);
            AddStep("browse to next page", () => overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollToEnd(false));
            AddUntilStep("second page request pending", () => metadata.SearchRequests == 2);
            AddAssert("pagination sends returned cursor", () => metadata.SearchBodies.Select(body => JsonSerializer.Deserialize<JsonElement>(body).GetProperty("offset").GetInt32()),
                () => Is.EqualTo(new[] { 0, 3903 }));
            AddAssert("pending page does not block card input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("download existing card while page is pending", () =>
            {
                overlay.Cards.Single().SelectBeatmap(another_bid);
                click(cardButton(overlay.Cards.Single(), "Download"));
            });
            AddUntilStep("existing card imported before pagination finishes", () => (task = manager.GetTask(overlay.Cards.Single().Set.Key))?.Completion.IsCompleted == true);
            AddAssert("existing card remains downloadable", () => task!.Progress.State, () => Is.EqualTo(ManiaDownloadState.Completed));
            AddStep("fail next page", () => nextPage.SetResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
            AddUntilStep("pagination offers retry", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Text.ToString() == "Retry");
            AddStep("record failed pagination requests", () => failedRequests = metadata.SearchRequests);
            AddWaitStep("leave failed page untouched", 5);
            AddAssert("failed pagination does not loop", () => metadata.SearchRequests, () => Is.EqualTo(failedRequests));
            AddStep("show retry at bottom", () => overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollToEnd(false));
            AddWaitStep("allow retry layout", 2);
            AddStep("retry exact cursor", () =>
            {
                retry = true;
                click(overlay.ChildrenOfType<ShowMoreButton>().Single());
            });
            AddUntilStep("nonempty final page appended", () => overlay.Cards.Count == 2 && overlay.Cards.Any(card => card.Set.Id == 18));
            AddAssert("append preserves clicked original difficulty", () => overlay.Cards.Single(card => card.Set.Id == set_id).SelectedBeatmapId, () => Is.EqualTo(another_bid));
            AddAssert("retry preserves the same cursor", () => JsonSerializer.Deserialize<JsonElement>(metadata.SearchBodies.Last()).GetProperty("offset").GetInt32(), () => Is.EqualTo(3903));
        }

        [TestCase(normal_bid, false)]
        [TestCase(another_bid, false)]
        [TestCase(normal_bid, true)]
        public void TestFirstDownloadOffersExactChartBeforeRealmNotification(int requestedId, bool convertsOnly)
        {
            Guid target = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open mania", showMania);
            AddUntilStep("set and original difficulties loaded", () => overlay.Cards.SingleOrDefault()?.Set.Beatmaps.Count == 3);
            AddUntilStep("card loaded", () => overlay.Cards.Single().IsLoaded);
            AddStep("complete first download before realm notifications", () =>
            {
                if (convertsOnly)
                    Game.LocalConfig.SetValue(OsuSetting.ConvertedBeatmapsDisplay, ConvertedBeatmapsDisplay.ConvertedOnly);
                var card = overlay.Cards.Single();
                card.SelectBeatmap(requestedId);
                Game.Realm.Realm.Refresh();
                Assert.That(Game.BeatmapManager.QueryBeatmap("Ruleset.ShortName == $0 AND OnlineID == $1", "mania", requestedId), Is.Null);

                var task = manager.Download(card.Set, requestedId);
                Assert.That(task.Completion.Wait(TimeSpan.FromSeconds(10)), Is.True, "background import must finish without pumping the update thread");
                task.Completion.GetAwaiter().GetResult();
                Assert.That(task.Progress.State, Is.EqualTo(ManiaDownloadState.Completed));
                target = task.Progress.Imported!.Single(chart => chart.OnlineId == requestedId).BeatmapId;
                Assert.That(Game.BeatmapManager.QueryBeatmap("ID == $0", target), Is.Null, "the update realm has not yet observed the completed background write");

                // Run the overlay's actual completion update before the update thread processes Realm's notification.
                overlay.UpdateSubTree();
                Assert.That(hasCardAction("Open in song select"), Is.True);
                Assert.That(packages.Requests, Is.EqualTo(1));
            });
            AddUntilStep("single completion notification", () => Game.Notifications.ChildrenOfType<ProgressCompletionNotification>().Count() == 1);
            AddUntilStep("card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("click first completed download", () => click(cardButton(overlay.Cards.Single(), "Open in song select")));
            AddUntilStep("exact selected chart opens", () => Game.ScreenStack.CurrentScreen is SoloSongSelect && Game.Beatmap.Value.BeatmapInfo.ID == target);
            AddUntilStep("song list settled", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.CarouselItemsPresented && !select.IsFiltering);
            AddWaitStep("allow selection debounce", 5);
            AddAssert("settled selection keeps original chart", () => Game.Beatmap.Value.BeatmapInfo.ID, () => Is.EqualTo(target));
            AddAssert("selected chart is visible in the list", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select
                && select.ChildrenOfType<BeatmapCarousel>().Single().MatchedBeatmapsCount > 0);
            AddAssert("first download was enough", () => packages.Requests, () => Is.EqualTo(1));
            if (requestedId == another_bid)
            {
                AddStep("play the downloaded difficulty with autoplay", () =>
                {
                    DismissAnyNotifications();
                    InputManager.PressKey(Key.ControlLeft);
                    InputManager.Key(Key.Enter);
                    InputManager.ReleaseKey(Key.ControlLeft);
                });
                AddUntilStep("downloaded difficulty enters gameplay", () => Game.ScreenStack.CurrentScreen is Player);
                AddUntilStep("entire selected difficulty finishes at results", () => Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 { Score: ScoreInfo score }
                    && score.BeatmapInfo?.ID == target && score.Combo > 0);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestCompletedUnavailableChartDoesNotOfferPlay(bool unavailable)
        {
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open mania", showMania);
            AddUntilStep("set and original difficulties loaded", () => overlay.Cards.SingleOrDefault()?.Set.Beatmaps.Count == 3);
            AddUntilStep("card loaded", () => overlay.Cards.Single().IsLoaded);
            AddStep("make completed chart unavailable before card refresh", () =>
            {
                var card = overlay.Cards.Single();
                card.SelectBeatmap(another_bid);
                Game.Realm.Realm.Refresh();
                var task = manager.Download(card.Set, another_bid);
                Assert.That(task.Completion.Wait(TimeSpan.FromSeconds(10)), Is.True);
                task.Completion.GetAwaiter().GetResult();
                Assert.That(task.Progress.State, Is.EqualTo(ManiaDownloadState.Completed));
                Guid target = task.Progress.Imported!.Single(chart => chart.OnlineId == another_bid).BeatmapId;
                var remove = Task.Run(() => Game.Realm.Write(realm =>
                {
                    var set = realm.Find<BeatmapInfo>(target)!.BeatmapSet!;
                    if (unavailable)
                        set.FilesystemUnavailable = true;
                    else
                        set.DeletePending = true;
                }));
                Assert.That(remove.Wait(TimeSpan.FromSeconds(10)), Is.True);
                remove.GetAwaiter().GetResult();

                overlay.UpdateSubTree();
                Assert.That(hasCardAction("Open in song select"), Is.False);
                Assert.That(cardButton(card, "Retry").Enabled.Value, Is.True);
                Assert.That(packages.Requests, Is.EqualTo(1));
            });
            AddUntilStep("completion notification arrives", () => Game.Notifications.ChildrenOfType<ProgressCompletionNotification>().Count() == 1);
            AddStep("open removed chart from completion notification", () => Game.Notifications.ChildrenOfType<ProgressCompletionNotification>().Single().Activated!());
            AddUntilStep("unavailable chart explains result", () => Game.Notifications.ChildrenOfType<SimpleNotification>().Any(notification =>
                notification.Text.ToString().Contains("no longer available", StringComparison.OrdinalIgnoreCase)));
            AddAssert("notification leaves menu current", () => Game.ScreenStack.CurrentScreen is MainMenu);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestCancelRetryAndBackgroundDownloadOpensExactOriginalDifficulty(bool notification)
        {
            TaskCompletionSource releasePackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            ManiaDownloadTask? cancelled = null;
            ManiaDownloadTask? failed = null;
            ManiaDownloadTask? completed = null;
            Guid target = Guid.Empty;
            Task? screenshot = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold original package", () => packages.Response = async (_, token) =>
            {
                await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage(set_id)) };
            });
            AddStep("open mania", showMania);
            AddUntilStep("set and original difficulties loaded", () => overlay.Cards.SingleOrDefault()?.Set.Beatmaps.Count == 3);
            AddUntilStep("card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("click difficulty selector", () => click(cardButton(overlay.Cards.Single(), "Charts")));
            AddUntilStep("difficulty list expands", () => overlay.Cards.Single().ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow expansion layout", 3);
            AddStep("click original another difficulty", () => click(overlay.Cards.Single().ChildrenOfType<ManiaDownloadDifficultyRow>().Single(row => row.Beatmap.Id == another_bid)));
            AddAssert("clicked row selects original bid", () => overlay.Cards.Single().SelectedBeatmapId, () => Is.EqualTo(another_bid));
            AddStep("click download icon", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddUntilStep("download offers cancel", () => packages.Requests == 1 && hasCardAction("Cancel"));
            AddAssert("download keeps the selected difficulty visible", () => showsSelectedDifficulty(overlay.Cards.Single(), "Another 4K"));
            WeakReference<ProgressNotification>? dismissed = null;
            if (notification)
                AddUntilStep("download progress is visible", () => Game.Notifications.AllNotifications.OfType<ProgressNotification>().Any(n => n.Ongoing));

            AddStep(notification ? "cancel and immediately dismiss progress" : "click cancel icon", () =>
            {
                cancelled = manager.GetTask(overlay.Cards.Single().Set.Key);
                if (notification)
                {
                    var active = Game.Notifications.AllNotifications.OfType<ProgressNotification>().Single(n => n.Ongoing);
                    dismissed = new WeakReference<ProgressNotification>(active);
                    active.Close(false);
                    active.Close(false);
                }
                else
                    click(cardButton(overlay.Cards.Single(), "Cancel"));
            });
            AddUntilStep("task is cancelled", () => cancelled!.Completion.IsCompleted);
            AddAssert("cancel did not install package", () => cancelled!.Progress.State, () => Is.EqualTo(ManiaDownloadState.Cancelled));
            AddUntilStep("cancelled card can retry", () => hasCardAction("Retry"));
            if (notification)
            {
                AddUntilStep("dismissed progress is released before retry", () =>
                {
                    GC.Collect();
                    return !dismissed!.TryGetTarget(out _);
                });
                AddAssert("late cancellation did not repost dismissed progress", () => !Game.Notifications.AllNotifications.OfType<ProgressNotification>().Any());
            }

            AddStep("retry with service failure", () =>
            {
                packages.Response = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                click(cardButton(overlay.Cards.Single(), "Retry"));
            });
            AddUntilStep("retry creates new task", () => (failed = manager.GetTask(overlay.Cards.Single().Set.Key)) != cancelled);
            AddUntilStep("failed retry settles", () => failed!.Completion.IsCompleted);
            AddAssert("failed retry retains selected bid", () => failed!.RequestedBeatmapId == another_bid && failed.Progress.State == ManiaDownloadState.Failed);
            AddUntilStep("failed card can retry", () => hasCardAction("Retry"));
            const string source_failure = "Sayobot could not provide this package. Please retry later.";
            AddAssert("the card only offers the available source", () => overlay.Cards.Single().ChildrenOfType<SpriteText>()
                .Any(sprite => sprite.IsPresent && sprite.Text.ToString() == source_failure));
            AddUntilStep("player-facing download failure explains retry", () => Game.Notifications.ChildrenOfType<SimpleErrorNotification>().Any(notification =>
                notification.Text.ToString().Contains("OMS Mania Download", StringComparison.Ordinal)
                && notification.Text.ToString().Contains(source_failure, StringComparison.Ordinal)));
            AddAssert("download failure has no duplicate source diagnostic", () => !Game.Notifications.ChildrenOfType<SimpleErrorNotification>().Any(notification =>
                notification.Text.ToString().Contains("Sayobot mania package download or import failed.", StringComparison.Ordinal)));
            AddStep("retry original package again", () =>
            {
                packages.Response = async (_, token) =>
                {
                    await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage(set_id)) };
                };
                click(cardButton(overlay.Cards.Single(), "Retry"));
            });
            AddUntilStep("retried package is downloading", () => (completed = manager.GetTask(overlay.Cards.Single().Set.Key)) != failed && completed!.Progress.State == ManiaDownloadState.Downloading);
            AddStep("capture downloading card if requested", () => screenshot = captureScreenshot("-downloading"));
            AddUntilStep("downloading screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface screenshot failure", () => screenshot!.GetAwaiter().GetResult());
            AddStep("close page during retry", () => overlay.Hide());
            AddStep("finish retry in background", () => releasePackage.SetResult());
            AddUntilStep("background import completed", () => completed!.Completion.IsCompleted);
            AddAssert("completed without leaving menu", () => completed!.Progress.State == ManiaDownloadState.Completed && Game.ScreenStack.CurrentScreen is MainMenu);
            AddStep("record original selected chart", () => target = completed!.Progress.Imported!.Single(chart => chart.OnlineId == another_bid).BeatmapId);
            AddAssert("native mania package is in direct-read library", () =>
            {
                var beatmap = Game.BeatmapManager.QueryBeatmap("ID == $0", target)!;
                return beatmap.OnlineID == another_bid && beatmap.Ruleset.ShortName == "mania"
                    && beatmap.BeatmapSet!.FilesystemStoragePath!.StartsWith("chartmania", StringComparison.Ordinal);
            });
            AddStep("reopen mania", () => overlay.Show());
            AddUntilStep("downloaded card can open", () => hasCardAction("Open in song select"));
            AddAssert("library state keeps the actual category and matching count", () => overlay.Cards.Single().ChildrenOfType<SpriteText>().Any(text => text.IsPresent
                && text.Text.ToString().Contains("Ranked", StringComparison.Ordinal) && text.Text.ToString().Contains("matching charts", StringComparison.Ordinal)));
            AddAssert("installed chart stays between mapper and footer", () => showsSelectedDifficulty(overlay.Cards.Single(), "Another 4K"));
            AddStep("capture completed card if requested", () => screenshot = captureScreenshot("-completed"));
            AddUntilStep("completed screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface completed screenshot failure", () => screenshot!.GetAwaiter().GetResult());
            AddStep(notification ? "activate completed notification" : "click exact chart open icon", () =>
            {
                if (notification)
                    Game.Notifications.ChildrenOfType<ProgressCompletionNotification>().Single().Activated!();
                else
                    click(cardButton(overlay.Cards.Single(), "Open in song select"));
            });
            AddUntilStep("song select presents exact original difficulty", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select
                && select.CarouselItemsPresented && !select.IsFiltering && Game.Beatmap.Value.BeatmapInfo.ID == target
                && select.ChildrenOfType<BeatmapCarousel>().Single().CurrentBeatmap?.ID == target);
            AddWaitStep("allow selection debounce", 5);
            AddAssert("settled list keeps exact bid and mania mode", () => Game.Beatmap.Value.BeatmapInfo.ID == target && Game.Beatmap.Value.BeatmapInfo.OnlineID == another_bid && Game.Ruleset.Value.ShortName == "mania");
        }

        [Test]
        public void TestBackgroundCompletionAndOpenDoNotInterruptGameplay()
        {
            TaskCompletionSource releasePackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<SayobotBeatmapSet>? nextSet = null;
            ManiaDownloadTask? playing = null;
            ManiaDownloadTask? background = null;
            Guid selected = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open mania", showMania);
            AddUntilStep("original set loaded", () => overlay.Cards.Count == 1);
            AddStep("install chart to play", () => playing = manager.Download(overlay.Cards.Single().Set, normal_bid));
            AddUntilStep("playable chart imported", () => playing!.Completion.IsCompleted);
            AddStep("read next native set", () => nextSet = manager.Client.GetBeatmapSetAsync(18, CancellationToken.None));
            AddUntilStep("next set metadata loaded", () => nextSet!.IsCompleted);
            AddStep("select current chart and start held background package", () =>
            {
                selected = playing!.Progress.Imported!.Single(chart => chart.OnlineId == normal_bid).BeatmapId;
                var beatmap = Game.BeatmapManager.QueryBeatmap("ID == $0", selected)!;
                Game.Ruleset.Value = beatmap.Ruleset;
                Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(beatmap);
                overlay.Hide();
                DismissAnyNotifications();
                packages.Response = async (_, token) =>
                {
                    await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage(18)) };
                };
                background = manager.Download(nextSet!.GetAwaiter().GetResult(), 182);
            });
            PushAndConfirm(() => new TestPlayer(false, false));
            AddStep("finish download while playing", () => releasePackage.SetResult());
            AddUntilStep("background import completed", () => background!.Completion.IsCompleted);
            AddAssert("completed package leaves gameplay current", () => background!.Progress.State == ManiaDownloadState.Completed && Game.ScreenStack.CurrentScreen is Player);
            AddAssert("completion keeps current difficulty", () => Game.Beatmap.Value.BeatmapInfo.ID, () => Is.EqualTo(selected));
            AddAssert("open refuses to interrupt current song", () => !Game.PresentDownloadedManiaBeatmap(background!.Progress.Imported!.Single(chart => chart.OnlineId == 182).BeatmapId));
            AddAssert("refused open keeps gameplay and original selection", () => Game.ScreenStack.CurrentScreen is Player && Game.Beatmap.Value.BeatmapInfo.ID == selected);
        }

        [Test]
        public void TestFilterExpandedManiaPackWithoutChangingSearch()
        {
            ManiaDownloadCard card() => overlay.Cards.Single();
            SearchTextBox search() => card().ChildrenOfType<SearchTextBox>().Single();
            int requests = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("show a long 4K set", () =>
            {
                metadata.Response = (request, _) => Task.FromResult(request.Method == HttpMethod.Post ? list(0, set_id) : json(JsonSerializer.Serialize(new
                {
                    status = 0,
                    data = new
                    {
                        sid = set_id, approved = 1, title = "Stream practice", artist = "Various Artists", creator = "Mapper",
                        bid_data = Enumerable.Range(1, 32).Select(i => new { bid = 5800 + i, version = i == 30 ? "Night of Nights" : $"Stream {i}", CS = 4, star = 2.5, mode = 3 }),
                    },
                })));
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = 420;
                showMania();
            });
            AddUntilStep("set ready", () => overlay.Cards.SingleOrDefault()?.Set.Beatmaps.Count == 32 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("show difficulties", () => click(cardButton(card(), "Charts")));
            AddUntilStep("pack search visible", () => search().IsPresent);
            AddStep("search in this card only", () =>
            {
                requests = metadata.Requests;
                click(search());
                search().Text = "nights";
            });
            AddUntilStep("one match in the pack", () => search().HasFocus && card().ChildrenOfType<ManiaDownloadDifficultyRow>().Count(row => row.IsPresent) == 1);
            AddStep("select original", () => click(card().ChildrenOfType<ManiaDownloadDifficultyRow>().Single(row => row.IsPresent)));
            AddUntilStep("selected matching BID", () => card().SelectedBeatmapId == 5830);
            AddStep("close", () => card().ToggleCharts());
            AddUntilStep("search cleared", () => search().Text.Length == 0);
            AddAssert("same-key and same-star charts stay distinguishable when collapsed", () => showsSelectedDifficulty(card(), "Night of Nights"));
            AddStep("reopen", () => card().ToggleCharts());
            AddUntilStep("all rows return", () => card().ChildrenOfType<ManiaDownloadDifficultyRow>().Count(row => row.IsPresent) == 32);
            AddUntilStep("chosen row fully visible after reopening", () =>
            {
                var area = card().ChildrenOfType<ExpandedContentScrollContainer>().Single().ScreenSpaceDrawQuad;
                var row = card().ChildrenOfType<ManiaDownloadDifficultyRow>().Single(row => row.Selected).ScreenSpaceDrawQuad;
                return row.TopLeft.Y >= area.TopLeft.Y - 0.5f && row.BottomLeft.Y <= area.BottomLeft.Y + 0.5f;
            });
            AddAssert("selection kept and no source request", () => card().SelectedBeatmapId == 5830 && requests == metadata.Requests && packages.Requests == 0);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestLongTitlesAndExpandedFinalCardsRemainOperable(bool narrow)
        {
            ManiaDownloadCard? first = null;
            ManiaDownloadCard? last = null;
            Task? screenshot = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide several rows of long original titles", () =>
            {
                metadata.Response = (request, token) => request.Method == HttpMethod.Post ? Task.FromResult(list(0, Enumerable.Range(1, 12).ToArray()))
                    : catalogue(request, token, longTitles: true);
                Game.Dependencies.Get<FrameworkConfigManager>().SetValue(FrameworkSetting.Locale, "zh");
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = narrow ? 420 : 800;
                showMania();
            });
            AddUntilStep("multiple result rows loaded", () => overlay.Cards.Count == 12);
            AddUntilStep("results accept input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("browse past filters to first card", () =>
            {
                first = overlay.Cards.First();
                last = overlay.Cards.Last();
                overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollTo(header.DrawHeight, false);
            });
            AddWaitStep("allow first card layout", 2);
            AddStep("click first difficulty selector", () => click(cardButton(first!, "Charts")));
            AddUntilStep("first difficulty list expands", () => first!.ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow first expansion layout", 3);
            AddAssert("expanded choice overlaps a later result row", () => overlay.Cards.Skip(1).Any(card => card.ScreenSpaceDrawQuad.Contains(
                first!.ChildrenOfType<ManiaDownloadDifficultyRow>().ElementAt(1).ScreenSpaceDrawQuad.Centre)));
            AddStep("click difficulty over later card", () => click(first!.ChildrenOfType<ManiaDownloadDifficultyRow>().ElementAt(1)));
            AddAssert("overlap selects original difficulty on first card", () => first!.SelectedBeatmapId, () => Is.EqualTo(first!.Set.Id * 10 + 2));
            AddAssert("other cards did not receive expanded-row click", () => overlay.Cards.Skip(1).All(card => card.SelectedBeatmapId == card.Set.Beatmaps[0].Id));
            AddStep("scroll to last card", () => overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollToEnd(false));
            AddWaitStep("allow last card layout", 2);
            AddStep("click final difficulty selector", () => click(cardButton(last!, "Charts")));
            AddUntilStep("final difficulty list expands", () => last!.ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow final expansion layout", 3);
            AddAssert("final expanded choice remains inside browser", () =>
            {
                var row = last!.ChildrenOfType<ManiaDownloadDifficultyRow>().ElementAt(1);
                var scroll = overlay.ChildrenOfType<OverlayScrollContainer>().Single();
                return row.ScreenSpaceDrawQuad.GetVertices().ToArray().All(vertex => scroll.ScreenSpaceDrawQuad.Contains(vertex));
            });
            AddStep("click final original difficulty", () => click(last!.ChildrenOfType<ManiaDownloadDifficultyRow>().ElementAt(1)));
            AddAssert("final row selects exact original bid", () => last!.SelectedBeatmapId, () => Is.EqualTo(last!.Set.Id * 10 + 2));
            AddStep("download beside long title", () => click(cardButton(last!, "Download")));
            AddUntilStep("last native package imported", () => manager.GetTask(last!.Set.Key)?.Completion.IsCompleted == true);
            AddAssert("last package retains clicked bid", () => manager.GetTask(last!.Set.Key)!.Progress.State == ManiaDownloadState.Completed
                && manager.GetTask(last.Set.Key)!.RequestedBeatmapId == last.SelectedBeatmapId);
            AddStep("capture Chinese long-title layout if requested", () => screenshot = captureScreenshot(narrow ? "-narrow" : "-multi-row"));
            AddUntilStep("layout screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface layout screenshot failure", () => screenshot!.GetAwaiter().GetResult());
        }

        private static bool showsSelectedDifficulty(ManiaDownloadCard card, string name)
        {
            var labels = card.ChildrenOfType<SpriteText>().Where(text => text.IsPresent).ToArray();
            float top = labels.Single(text => text.Text.ToString().StartsWith("mapped by ", StringComparison.Ordinal)).ScreenSpaceDrawQuad.BottomRight.Y;
            float bottom = labels.Single(text => text.Text.ToString().Contains("matching charts", StringComparison.Ordinal)).ScreenSpaceDrawQuad.TopLeft.Y;
            return labels.Any(text => text.Text.ToString().StartsWith(name, StringComparison.Ordinal)
                                      && text.ScreenSpaceDrawQuad.TopLeft.Y >= top - 0.5f && text.ScreenSpaceDrawQuad.BottomRight.Y <= bottom + 0.5f);
        }

        private void showMania()
        {
            Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Sayobot;
            ((MainMenu)Game.ScreenStack.CurrentScreen).ChildrenOfType<ButtonSystem>().Single().OnBeatmapListing!();
        }


        private static FilterTabItem<BeatmapBrowserSource> sourceTab(Drawable parent, BeatmapBrowserSource source) =>
            parent.ChildrenOfType<FilterTabItem<BeatmapBrowserSource>>().Single(tab => tab.Value == source);

        private static FilterTabItem<OmsPlayMode> modeTab(Drawable parent, OmsPlayMode mode) =>
            parent.ChildrenOfType<FilterTabItem<OmsPlayMode>>().Single(tab => tab.Value == mode);

        private static BeatmapDownloadCardButton cardButton(ManiaDownloadCard card, string tooltip) =>
            card.ChildrenOfType<BeatmapDownloadCardButton>().Single(button => button.TooltipText.ToString() == tooltip);

        private bool hasCardAction(string tooltip) => overlay.Cards.Single().ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == tooltip);

        private void click(Drawable drawable)
        {
            InputManager.MoveMouseTo(drawable);
            InputManager.Click(MouseButton.Left);
        }

        private async Task captureScreenshot(string suffix = "")
        {
            string? path = Environment.GetEnvironmentVariable("OMS_MANIA_DOWNLOAD_SCREENSHOT");
            if (string.IsNullOrEmpty(path) || host is HeadlessGameHost)
                return;
            if (suffix.Length != 0)
                path = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + suffix + Path.GetExtension(path));
            using Image<Rgba32>? pixels = await host.TakeScreenshotAsync().ConfigureAwait(false);
            Assert.That(pixels, Is.Not.Null);
            await pixels!.SaveAsPngAsync(path).ConfigureAwait(false);
        }

        private static Task<HttpResponseMessage> catalogue(HttpRequestMessage request, CancellationToken token, int approval = 1, bool longTitles = false)
        {
            token.ThrowIfCancellationRequested();
            if (request.Method == HttpMethod.Post)
                return Task.FromResult(list(0, set_id));
            int id = int.Parse(request.RequestUri!.Query[3..], CultureInfo.InvariantCulture);
            string title = longTitles ? "很长的歌曲标题 Original mania song title with additional author information " + id : "OMS Mania Download";
            return Task.FromResult(json(JsonSerializer.Serialize(new
            {
                status = 0,
                data = new
                {
                    sid = id,
                    approved = approval,
                    title,
                    artist = longTitles ? "很长的作者名字 Original artist name with extra information" : "OMS",
                    creator = "OMS Test Mapper",
                    bid_data = new[]
                    {
                        new { bid = id * 10 + 1, version = "Normal 7K", CS = 7, star = 1.5, mode = 3 },
                        new { bid = id * 10 + 2, version = "Another 4K with original difficulty name", CS = 4, star = 2.5, mode = 3 },
                        new { bid = id * 10 + 3, version = "Hard 4K", CS = 4, star = 4.5, mode = 3 },
                    },
                },
            })));
        }

        private static HttpResponseMessage list(int nextOffset, params int[] ids) => json(JsonSerializer.Serialize(new
        {
            status = 0,
            endid = nextOffset,
            data = ids.Select(id => new { sid = id }).ToArray(),
        }));

        private static HttpResponseMessage json(string body) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };

        private Task<HttpResponseMessage> nativeResponse(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string path = request.RequestUri!.AbsolutePath;
            omsRequests.Enqueue(path);
            JObject response;
            if (path == "/client-content")
                response = new JObject
                {
                    ["version"] = 1,
                    ["news"] = new JArray(new JObject
                    {
                        ["slug"] = "download-navigation",
                        ["title"] = native_news_title,
                        ["published_at"] = "2026-10-12",
                        ["excerpt"] = "合成导航验收公告",
                        ["image"] = JValue.CreateNull(),
                        ["body"] = new JArray(new JObject { ["heading"] = "原生页面导航", ["text"] = "保留玩家最后选择的页面。" }),
                    }),
                    ["help"] = new JArray(),
                };
            else if (path == "/api/ir/v2/charts/" + native_bms_md5 || path == "/api/ir/v2/charts/" + native_mania_md5)
            {
                bool mania = path.EndsWith(native_mania_md5, StringComparison.Ordinal);
                response = new JObject
                {
                    ["chart"] = new JObject
                    {
                        ["md5"] = mania ? native_mania_md5 : native_bms_md5,
                        ["title"] = native_chart_title,
                        ["artist"] = "OMS synthetic",
                        ["difficulty"] = mania ? "4K Another" : "☆12",
                    },
                    ["ruleset"] = mania ? "mania" : "bms",
                    ["groups"] = mania ? new JArray(new JObject { ["id"] = new string('c', 64), ["label"] = "mania 原计分条件" }) : new JArray(),
                    ["available_sources"] = new JArray("oms"),
                };
            }
            else throw new AssertionException("Unexpected isolated download-navigation OMS request: " + path);
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.Headers.Authorization, Is.Null);
            return Task.FromResult(json(response.ToString()));
        }

        private static byte[] createPackage(int setId)
        {
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                write("Song/normal.osu", Encoding.UTF8.GetBytes(createChart(setId, setId * 10 + 1, 7, "Normal 7K")));
                write("Song/another.osu", Encoding.UTF8.GetBytes(createChart(setId, setId * 10 + 2, 4, "Another 4K")));
                write("Song/hard.osu", Encoding.UTF8.GetBytes(createChart(setId, setId * 10 + 3, 4, "Hard 4K")));
                write("Song/audio.wav", createAudio());
                void write(string name, byte[] content)
                {
                    using var output = zip.CreateEntry(name).Open();
                    output.Write(content);
                }
            }
            return stream.ToArray();
        }

        private static string createChart(int setId, int bid, int keys, string difficulty) => $@"osu file format v14

[General]
AudioFilename: audio.wav
Mode: 3

[Metadata]
Title: OMS Mania Download
Artist: OMS
Creator: OMS Test Mapper
Version: {difficulty}
BeatmapID: {bid}
BeatmapSetID: {setId}

[Difficulty]
HPDrainRate: 5
CircleSize: {keys}
OverallDifficulty: 5
ApproachRate: 5
SliderMultiplier: 1.4
SliderTickRate: 1

[TimingPoints]
0,500,4,1,0,100,1,0

[HitObjects]
64,192,1000,1,0,0:0:0:0:
192,192,2000,1,0,0:0:0:0:
";

        private static byte[] createAudio()
        {
            const int dataBytes = 44100 * 2 * 5;
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.ASCII, true);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(dataBytes + 36);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(44100);
            writer.Write(88200);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);
            writer.Write(new byte[dataBytes]);
            return stream.ToArray();
        }

        private partial class DownloadGame : TestOsuGame
        {
            private readonly StubHandler metadata;
            private readonly StubHandler packages;
            private readonly StubHandler bmsMetadata;
            private readonly StubHandler covers;
            private readonly HttpClient omsHttp;
            private readonly ManualResetEventSlim? downloadLoadStarted;
            private readonly ManualResetEventSlim? allowDownloadLoad;
            public ManiaDownloadManager Manager { get; private set; } = null!;
            public override bool BmsDownloadsEnabled => true;
            public override bool ManiaDownloadsEnabled => true;

            public DownloadGame(Storage storage, IAPIProvider api, StubHandler metadata, StubHandler packages, StubHandler bmsMetadata, StubHandler covers,
                                StubHandler omsMetadata, ManualResetEventSlim? downloadLoadStarted, ManualResetEventSlim? allowDownloadLoad)
                : base(storage, api)
            {
                this.metadata = metadata;
                this.packages = packages;
                this.bmsMetadata = bmsMetadata;
                this.covers = covers;
                omsHttp = new HttpClient(omsMetadata);
                this.downloadLoadStarted = downloadLoadStarted;
                this.allowDownloadLoad = allowDownloadLoad;
            }

            protected override OmsIrService CreateOmsIrService(Storage storage) => new OmsIrService(storage, omsHttp, new AnonymousCredentials());

            protected override ManiaDownloadManager CreateManiaDownloadManager() => Manager = new ManiaDownloadManager(Storage,
                new ManiaDownloadImporter(Storage, ClientRealm), new SayobotClient(new HttpClient(metadata)), new HttpClient(packages));

            protected override BmsDownloadManager CreateBmsDownloadManager() => new BmsDownloadManager(Storage,
                new BmsDownloadImporter(Storage, ClientRealm), new BmsDownloadClient(new HttpClient(bmsMetadata)), new HttpClient(new StubHandler((_, _) =>
                    Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)))));

            protected override ManiaDownloadOverlay CreateManiaDownloadOverlay() => allowDownloadLoad == null
                ? new ManiaDownloadOverlay(new BeatmapDownloadCoverResourceStore(covers))
                : new DelayedManiaDownloadOverlay(new BeatmapDownloadCoverResourceStore(covers), downloadLoadStarted!, allowDownloadLoad);

            protected override void Dispose(bool isDisposing)
            {
                allowDownloadLoad?.Set();
                base.Dispose(isDisposing);
                omsHttp.Dispose();
            }
        }

        private partial class DelayedManiaDownloadOverlay : ManiaDownloadOverlay
        {
            private readonly ManualResetEventSlim loadStarted;
            private readonly ManualResetEventSlim allowLoad;

            public DelayedManiaDownloadOverlay(BeatmapDownloadCoverResourceStore covers, ManualResetEventSlim loadStarted, ManualResetEventSlim allowLoad)
                : base(covers)
            {
                this.loadStarted = loadStarted;
                this.allowLoad = allowLoad;
            }

            [BackgroundDependencyLoader]
            private void delayBackgroundLoad()
            {
                loadStarted.Set();
                if (!allowLoad.Wait(TimeSpan.FromSeconds(20)))
                    throw new TimeoutException("Synthetic download load gate was not released.");
            }
        }

        private sealed class AnonymousCredentials : IOmsIrCredentialStore
        {
            public OmsIrSession? Read(string target) => null;
            public void Write(string target, OmsIrSession value) => throw new AssertionException("Download navigation must stay anonymous.");
            public void Delete(string target) { }
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private int requests;
            private int searchRequests;
            public int Requests => Volatile.Read(ref requests);
            public int SearchRequests => Volatile.Read(ref searchRequests);
            public readonly ConcurrentQueue<string> SearchBodies = new ConcurrentQueue<string>();
            public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Response { get; set; }

            public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> response) => Response = response;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref requests);
                if (request.Method == HttpMethod.Post)
                {
                    SearchBodies.Enqueue(await request.Content!.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
                    Interlocked.Increment(ref searchRequests);
                }
                return await Response(request, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
