// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Configuration;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables.Cards;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Input.Bindings;
using osu.Game.Online.API;
using osu.Game.Online.Bms;
using osu.Game.Overlays;
using osu.Game.Overlays.BeatmapListing;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.Toolbar;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Scoring;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Play;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.Select;
using osu.Game.Tests.Resources;
using osuTK;
using osuTK.Input;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace osu.Game.Tests.Visual.Overlays
{
    public partial class TestSceneBmsDownload : OsuGameTestScene
    {
        private const string normal_chart = "#TITLE OMS Download Test\n#ARTIST OMS\n#BPM 150\n#00119:0100\n";
        private const string another_chart = "#TITLE OMS Download Test Another\n#ARTIST OMS\n#BPM 150\n#00119:01000100\n";
        private static readonly string normal_md5 = hash(normal_chart);
        private static readonly string another_md5 = hash(another_chart);
        private StubHandler metadata = null!;
        private StubHandler packages = null!;
        private TaskCompletionSource<HttpResponseMessage>? pendingResolve;
        private readonly ConcurrentQueue<LogEntry> logEntries = new ConcurrentQueue<LogEntry>();

        [Resolved]
        private GameHost host { get; set; } = null!;
        private BmsDownloadOverlay overlay => Game.BmsDownloads;
        private BmsDownloadHeader header => overlay.ChildrenOfType<BmsDownloadHeader>().Single();
        private BmsDownloadManager manager => ((DownloadGame)Game).Manager;
        private OsuDropdown<string> tableDropdown => header.ChildrenOfType<OsuDropdown<string>>().Single();
        private OsuDropdown<BmsDownloadHeader.TableLevel> levelDropdown => header.ChildrenOfType<OsuDropdown<BmsDownloadHeader.TableLevel>>().Single();

        protected override TestOsuGame CreateTestGame()
        {
            metadata = new StubHandler(defaultMetadata);
            packages = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage()) }));
            return new DownloadGame(LocalStorage, API, metadata, packages);
        }

        [SetUp]
        public void SetUpLogReceipt() => logEntries.Clear();

        [TearDown]
        public void TearDownLogReceipt()
        {
            Logger.NewEntry -= captureLog;
            pendingResolve?.TrySetCanceled();
            pendingResolve = null;
        }

        private void captureLog(LogEntry entry) => logEntries.Enqueue(entry);

        [Test]
        public void TestEntrancesAreAvailableWithoutOfficialOnlineFeatures()
        {
            AddUntilStep("browser and toolbar loaded", () => overlay.IsLoaded && Game.Toolbar.IsLoaded);
            AddAssert("official online features stay disabled", () => !Game.OnlineFeaturesEnabled);
            AddAssert("startup made no source request", () => metadata.Requests, () => Is.Zero);
            AddStep("show toolbar", () => Game.Toolbar.Show());
            AddWaitStep("allow toolbar layout", 2);
            AddAssert("browse entrance is before music and notifications", () =>
                Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().ScreenSpaceDrawQuad.Centre.X
                < Game.Toolbar.ChildrenOfType<ToolbarMusicButton>().Single().ScreenSpaceDrawQuad.Centre.X
                && Game.Toolbar.ChildrenOfType<ToolbarMusicButton>().Single().ScreenSpaceDrawQuad.Centre.X
                < Game.Toolbar.ChildrenOfType<ToolbarClock>().Single().ScreenSpaceDrawQuad.Centre.X
                && Game.Toolbar.ChildrenOfType<ToolbarClock>().Single().ScreenSpaceDrawQuad.Centre.X
                < Game.Toolbar.ChildrenOfType<ToolbarNotificationButton>().Single().ScreenSpaceDrawQuad.Centre.X);
            AddStep("open from menu browse", () => ((MainMenu)Game.ScreenStack.CurrentScreen).ChildrenOfType<ButtonSystem>().Single().OnBeatmapListing!());
            AddUntilStep("browser shows a result", () => overlay.State.Value == Visibility.Visible && overlay.Cards.Count == 1);
            AddStep("close browser", () => overlay.Hide());
            AddStep("open from toolbar", () => Game.Toolbar.ChildrenOfType<ToolbarBeatmapListingButton>().Single().Action!());
            AddUntilStep("toolbar opens browser", () => overlay.State.Value == Visibility.Visible);
            AddStep("close browser again", () => overlay.Hide());
            AddStep("use existing browse shortcut", () => Game.ChildrenOfType<GlobalActionContainer>().Single().TriggerPressed(GlobalAction.ToggleBeatmapListing));
            AddUntilStep("shortcut opens browser", () => overlay.State.Value == Visibility.Visible);
        }

        [Test]
        public void TestUnifiedSourceFilterRestoresBmsTableAndGrade()
        {
            AddUntilStep("browser and navigation loaded", () => overlay.IsLoaded && Game.OmsPages.IsLoaded);
            AddStep("use actual table metadata and open unified source", () =>
            {
                metadata.Response = tableMetadata;
                Game.OpenOmsPage(new osu.Game.Online.IR.OmsPageRoute { Kind = osu.Game.Online.IR.OmsPageKind.Library, Ruleset = "bms", BmsSource = BmsDownloadSource.Ginger });
            });
            AddUntilStep("Ginger table is available", () => tableDropdown.Items.Contains(tableId(BmsDownloadSource.Ginger)));
            AddStep("choose table and its real grade", () => header.Table.Value = tableId(BmsDownloadSource.Ginger));
            AddUntilStep("Ginger grade list loaded", () => !header.Level.Disabled);
            AddStep("choose grade two", () => header.Level.Value = new BmsDownloadHeader.TableLevel("2"));
            AddUntilStep("only the matching original chart is present", () => overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5
                && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("choose 616 via shared filter", () => header.ChildrenOfType<BeatmapBrowserSourceSelector>().Single().Current.Value = BeatmapBrowserSource.Alvorna);
            AddUntilStep("616 catalogue is available", () => header.Source.Value == BmsDownloadSource.Konmai && tableDropdown.Items.Contains(tableId(BmsDownloadSource.Konmai))
                && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("return to Ginger via shared filter", () => header.ChildrenOfType<BeatmapBrowserSourceSelector>().Single().Current.Value = BeatmapBrowserSource.Ginger);
            AddUntilStep("source, table, level and precise chart are restored", () => header.Source.Value == BmsDownloadSource.Ginger
                && header.Table.Value == tableId(BmsDownloadSource.Ginger) && header.Level.Value.Value == "2"
                && overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
            AddAssert("source selection stays in the same browser history", () => Game.OmsPages.HistoryDepth, () => Is.Zero);
            bool restoringDirectory = false;
            var late = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            AddStep("choose 616 before holding Ginger directory restore", () => Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Alvorna);
            AddUntilStep("616 is ready again", () => header.Source.Value == BmsDownloadSource.Konmai && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("hold the next Ginger directory even after cancellation", () => metadata.Response = (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal))
                {
                    Volatile.Write(ref restoringDirectory, true);
                    return late.Task;
                }
                return tableMetadata(request, token);
            });
            AddStep("begin restoring Ginger grade two", () => Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Ginger);
            AddUntilStep("saved grade is waiting for its real directory", () => Volatile.Read(ref restoringDirectory) && header.Table.Value.Length == 0);
            AddStep("leave the source before restoration finishes", () => Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Alvorna);
            AddStep("release the obsolete directory and restore normal responses", () =>
            {
                late.SetResult(json("[{\"id\":1,\"name\":\"Test Table\",\"originalURL\":\"\"}]"));
                metadata.Response = tableMetadata;
            });
            AddStep("choose Ginger again", () => Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Ginger);
            AddUntilStep("interrupted restore retains the original table and grade", () => header.Source.Value == BmsDownloadSource.Ginger
                && header.Table.Value == tableId(BmsDownloadSource.Ginger) && header.Level.Value.Value == "2"
                && overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void TestSavedFilterReturnsAfterDirectoryChange(bool missingLevel, bool sameSource)
        {
            bool changed = false;
            int directoryReads = 0;
            int levelReads = 0;
            int searches = 0;
            BeatmapBrowserModeSelector mode() => header.ChildrenOfType<BeatmapBrowserModeSelector>().Single();

            AddUntilStep("browser loaded", () => overlay.IsLoaded && Game.OmsPages.IsLoaded);
            AddStep("open a BMS 7K table and grade", () =>
            {
                Game.Dependencies.Get<FrameworkConfigManager>().SetValue(FrameworkSetting.Locale, sameSource ? "zh" : "en");
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = 420;
                metadata.Response = (request, token) =>
                {
                    string path = request.RequestUri!.AbsolutePath;
                    if (path.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal))
                    {
                        Interlocked.Increment(ref directoryReads);
                        if (Volatile.Read(ref changed) && !missingLevel)
                            return Task.FromResult(json("[{\"id\":2,\"name\":\"Other Table\",\"originalURL\":\"\"}]"));
                    }
                    if (path.Contains("selectOneHeader/", StringComparison.Ordinal))
                    {
                        Interlocked.Increment(ref levelReads);
                        if (Volatile.Read(ref changed) && missingLevel)
                            return Task.FromResult(json("{\"id\":1,\"symbol\":\"★\",\"levelOrders\":\"1\"}"));
                    }
                    if (path.EndsWith("selectDataList", StringComparison.Ordinal) && Volatile.Read(ref changed) && missingLevel)
                        return Task.FromResult(json(JsonSerializer.Serialize(new { page = 1, pageSize = 100, pageCount = 1, total = 1, data = tableEntries(1).Take(1) })));
                    return tableMetadata(request, token);
                };
                Game.OpenOmsPage(new osu.Game.Online.IR.OmsPageRoute
                {
                    Kind = osu.Game.Online.IR.OmsPageKind.Library, Ruleset = "bms", BmsSource = BmsDownloadSource.Ginger,
                    BrowserKeys = 7, BrowserTable = "1", BrowserLevel = "2", Query = "OMS",
                });
            });
            AddUntilStep("grade two chart is visible", () => overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
            if (sameSource)
            {
                AddStep("change to 14K", () => mode().Current.Value = OmsPlayMode.Bms14K);
                AddUntilStep("14K has no saved filters", () => overlay.CurrentOmsRoute.BrowserKeys == 14 && header.Table.Value.Length == 0);
            }
            AddStep("switch to 616", () => Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Alvorna);
            AddUntilStep("616 is loaded", () => header.Source.Value == BmsDownloadSource.Konmai
                && tableDropdown.Items.Contains(tableId(BmsDownloadSource.Konmai)) && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("return to a changed Ginger directory", () =>
            {
                Volatile.Write(ref changed, true);
                searches = metadata.SearchRequests;
                Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Ginger;
            });
            if (sameSource)
            {
                AddUntilStep("14K sees the changed directory", () => tableDropdown.Items.Contains("2") && tableDropdown.Items.Contains("1") == missingLevel
                    && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
                AddStep("return to 7K on the same source", () =>
                {
                    searches = metadata.SearchRequests;
                    mode().Current.Value = OmsPlayMode.Bms7K;
                });
            }
            string warningText = missingLevel ? "Level missing" : "Table missing";
            AddUntilStep("unavailable saved filter is explained", () => hasVisibleFallbackText(warningText));
            AddAssert("explanation fits the browser", () =>
            {
                var warning = overlay.ChildrenOfType<OsuSpriteText>().Single(sprite => sprite.IsPresent && sprite.Text.ToString().StartsWith(warningText, StringComparison.Ordinal));
                return warning.DrawWidth <= warning.Parent!.ChildSize.X;
            });
            AddAssert("the filter is retained without a broad search", () => overlay.CurrentOmsRoute is { BrowserLevel: "2", BrowserTable: "1" }
                && metadata.SearchRequests == searches && overlay.Cards.Count == 0 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            if (sameSource)
            {
                var queries = new ConcurrentQueue<(string? Keyword, int? Table)>();
                AddStep("clear only the unavailable filter", () =>
                {
                    metadata.Response = async (request, token) =>
                    {
                        if (!request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                            return await tableMetadata(request, token).ConfigureAwait(false);
                        using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                        queries.Enqueue((body.RootElement.GetProperty("fuzzyKeyword").GetString(), body.RootElement.GetProperty("tableID").Deserialize<int?>()));
                        return multiPackageResponse();
                    };
                    click(overlay.ChildrenOfType<ShowMoreButton>().Single());
                });
                AddUntilStep("selection is no longer pending", () => overlay.CurrentOmsRoute.BrowserLevel == null);
                AddUntilStep("explicit search returns songs", () => overlay.Cards.Count > 0 && metadata.SearchRequests == searches + 1);
                AddAssert("sent the exact remaining filters", () => queries.Single() == ("OMS", missingLevel ? 1 : (int?)null));
                AddAssert("kept the query and any available table", () => overlay.CurrentOmsRoute is { BrowserLevel: null, Query: "OMS", BrowserKeys: 7 }
                    && overlay.CurrentOmsRoute.BrowserTable == (missingLevel ? "1" : null));
                return;
            }

            int reads = 0;
            AddStep("restore the requested grade at the source", () =>
            {
                Volatile.Write(ref changed, false);
                reads = missingLevel ? Volatile.Read(ref levelReads) : Volatile.Read(ref directoryReads);
                if (missingLevel) header.FocusSearch();
            });
            AddStep("retry the original filter", () =>
            {
                if (missingLevel) InputManager.Key(Key.Enter);
                else click(header.ChildrenOfType<IconButton>().Single(button => button.TooltipText.ToString() == "搜索"));
            });
            AddUntilStep("saved grade and exact chart return", () => header.Table.Value == "1" && header.Level.Value.Value == "2"
                && overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
            AddAssert("retry read the relevant resource once", () => (missingLevel ? Volatile.Read(ref levelReads) : Volatile.Read(ref directoryReads)) == reads + 1);
        }

        [Test]
        public void TestUnifiedSourceFailureDoesNotRetainPreviousSourceCards()
        {
            AddUntilStep("browser and navigation ready", () => overlay.IsLoaded && Game.OmsPages.IsLoaded);
            AddStep("open Ginger in the unified browser", () => Game.OpenOmsPage(new osu.Game.Online.IR.OmsPageRoute
            { Kind = osu.Game.Online.IR.OmsPageKind.Library, Ruleset = "bms", BmsSource = BmsDownloadSource.Ginger }));
            AddUntilStep("Ginger cards are ready", () => overlay.Cards.Count > 0 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("choose 616 with an unavailable source", () =>
            {
                metadata.Response = (request, token) => request.RequestUri!.Host == "bms.alvorna.com"
                    ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway)) : defaultMetadata(request, token);
                Game.BeatmapBrowserSource.Value = BeatmapBrowserSource.Alvorna;
            });
            AddUntilStep("616 failure offers retry", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Text.ToString() == "Retry");
            AddAssert("616 failure never presents Ginger cards", () => header.Source.Value == BmsDownloadSource.Konmai && overlay.Cards.Count == 0);
            AddAssert("failure points to the source selector", () => hasVisibleFallbackText("Retry or select another source above."));
            AddStep("select the Ginger source tab", () => click(header.ChildrenOfType<FilterTabItem<BeatmapBrowserSource>>().Single(tab => tab.Value == BeatmapBrowserSource.Ginger)));
            AddUntilStep("Ginger cards return after the player's choice", () => header.Source.Value == BmsDownloadSource.Ginger && overlay.Cards.Count > 0);
        }

        [TestCase(OmsPlayMode.Bms5K, "BEAT_5K", ".bms", 5)]
        [TestCase(OmsPlayMode.Bms14K, "BEAT_14K", ".bme", 14)]
        [TestCase(OmsPlayMode.Pms9K, "POPN_9K", ".pms", 9)]
        [TestCase(OmsPlayMode.Pms9K, "POPN_5K", ".PMS", 5)]
        [TestCase(OmsPlayMode.Pms9K, "BEAT_7K", ".pms", 7)]
        [TestCase(OmsPlayMode.Pms9K, "", ".pms", null)]
        public void TestModeFilteringPreservesPaginationAndExactMd5(OmsPlayMode mode, string sourceMode, string extension, int? reportedKeys)
        {
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide the other mode on the first source page and 7K on the next", () => metadata.Response = async (request, token) =>
            {
                string path = request.RequestUri!.AbsolutePath;
                if (path.Contains("files/package/", StringComparison.Ordinal))
                    return gingerResolvedPackage(extension, sourceMode);
                if (!path.EndsWith("selectList", StringComparison.Ordinal))
                    return await defaultMetadata(request, token).ConfigureAwait(false);
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                return gingerResponse(body.RootElement.GetProperty("pageRequest").GetProperty("page").GetInt32(), extension, sourceMode);
            });
            AddStep("open in the default 7K mode", () => overlay.Show());
            AddUntilStep("the first page contains no matching keys", () => overlay.Cards.Count == 0 && hasVisibleFallbackText("No matching charts on this page"));
            AddStep("load the next source page", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Action!());
            AddUntilStep("only the 7K chart appears", () => overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
            AddStep("switch to the other mode from the mode selector", () => click(header.ChildrenOfType<FilterTabItem<OmsPlayMode>>().Single(tab => tab.Value == mode)));
            AddUntilStep("the same source now displays the matching chart", () => overlay.CurrentOmsRoute.BrowserKeys == mode.GetKeyCount()
                && header.Source.Value == BmsDownloadSource.Ginger && overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == normal_md5);
            AddAssert("source key count is still available on the chart", () => overlay.Cards.Single().Package.Charts.Single().KeyCount == reportedKeys);
            if (reportedKeys != mode.GetKeyCount())
            {
                string details = reportedKeys is int reported ? $"{reported}K · PMS (9K)" : "PMS (9K)";
                AddAssert("PMS layout is shown alongside the advertised keys", () =>
                    BmsDownloadCard.GetChartDetails(overlay.Cards.Single().Package.Charts.Single()).ToString().Contains(details, StringComparison.Ordinal));
            }
            AddStep("search for the exact 7K MD5 from the other mode", () => overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = another_md5 }));
            AddUntilStep("exact original difficulty remains reachable", () => overlay.Cards.SingleOrDefault()?.SelectedMd5 == another_md5);
            AddAssert("exact search retains the active browsing mode", () => overlay.CurrentOmsRoute.BrowserKeys == mode.GetKeyCount());

            if (mode == OmsPlayMode.Pms9K && reportedKeys == 5)
            {
                AddStep("open BMS 5K for the same source", () => click(header.ChildrenOfType<FilterTabItem<OmsPlayMode>>().Single(tab => tab.Value == OmsPlayMode.Bms5K)));
                AddUntilStep("the five-active-key PMS chart is absent from BMS 5K", () =>
                    overlay.CurrentOmsRoute.BrowserKeys == 5 && overlay.Cards.Count == 0 && hasVisibleFallbackText("No matching charts on this page"));
            }
        }

        [TestCase(BmsDownloadSource.Ginger)]
        [TestCase(BmsDownloadSource.Konmai)]
        public void TestNativeMd5SearchResolvesOnceAndSelectsOriginalDifficulty(BmsDownloadSource source)
        {
            var resolved = new ConcurrentQueue<(HttpMethod Method, Uri Uri)>();
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide the existing MD5 resolver", () =>
            {
                metadata.Response = async (request, token) =>
                {
                    if (request.RequestUri!.AbsolutePath.Contains("files/package/", StringComparison.Ordinal) || request.RequestUri.AbsolutePath.EndsWith("/hash", StringComparison.Ordinal))
                    {
                        resolved.Enqueue((request.Method, request.RequestUri));
                        return await tableMetadata(request, token).ConfigureAwait(false);
                    }
                    return await defaultMetadata(request, token).ConfigureAwait(false);
                };
                header.Source.Value = source;
                overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = another_md5.ToUpperInvariant() });
            });
            AddUntilStep("resolved card is ready", () => overlay.Cards.Count == 1 && overlay.Cards.Single().IsLoaded && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("only one GET uses the source's MD5 endpoint", () => resolved.Count == 1 && resolved.Single().Method == HttpMethod.Get
                && resolved.Single().Uri.AbsoluteUri == (source == BmsDownloadSource.Ginger
                    ? "https://gingerrush.com/api/v1/files/package/" + another_md5 : "https://bms.alvorna.com/api/hash?md5=" + another_md5));
            AddAssert("MD5 was not sent to a name search", () => metadata.SearchRequests, () => Is.Zero);
            AddAssert("source and selected original difficulty are retained", () => overlay.Cards.Single().Package.Source == source && overlay.Cards.Single().SelectedMd5 == another_md5);
            if (source == BmsDownloadSource.Ginger)
                AddAssert("the requested difficulty is not the package's first chart", () => overlay.Cards.Single().Package.Charts[0].Md5, () => Is.EqualTo(normal_md5));
            AddStep("attempt another page and move to the bottom", () =>
            {
                overlay.ChildrenOfType<ShowMoreButton>().Single().Action!();
                overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollToEnd(false);
            });
            AddWaitStep("allow automatic pagination", 5);
            AddAssert("the single resolved package creates no second metadata query", () => resolved.Count == 1 && metadata.SearchRequests == 0);
            AddAssert("exact lookup does not fetch the source package", () => packages.Requests, () => Is.Zero);
        }

        [Test]
        public void TestOpenSelectedDifficultyInLongPackage()
        {
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("find the final difficulty by MD5", () =>
            {
                metadata.Response = (request, token) =>
                {
                    if (!request.RequestUri!.AbsolutePath.Contains("files/package/", StringComparison.Ordinal))
                        return defaultMetadata(request, token);

                    var songs = Enumerable.Range(1, 18).Select(i => new
                    {
                        md5 = i == 18 ? another_md5 : i.ToString("x32"), fileName = $"{i}.bme",
                        title = $"Song {i}", artist = $"Artist {i}", mode = "BEAT_7K", playLevel = i.ToString(),
                    });
                    return Task.FromResult(json(JsonSerializer.Serialize(new { id = 17, fileName = "Song.7z", downloadURL = "https://gingerrush.com/packages/song.7z", songs })));
                };
                overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = another_md5 });
            });
            AddUntilStep("last chart selected", () => overlay.Cards.SingleOrDefault()?.SelectedMd5 == another_md5 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("unopened package has no difficulty rows", () => !overlay.Cards.Single().ChildrenOfType<BmsDownloadChartRow>().Any());
            AddStep("show charts", () => click(cardButton(overlay.Cards.Single(), "Charts")));
            bool inView(string md5)
            {
                var area = card().ChildrenOfType<ExpandedContentScrollContainer>().Single().ScreenSpaceDrawQuad;
                var row = card().ChildrenOfType<BmsDownloadChartRow>().Single(r => r.Chart.Md5 == md5);
                var chart = row.ScreenSpaceDrawQuad;
                return row.IsPresent && chart.TopLeft.Y >= area.TopLeft.Y - 0.5f && chart.BottomLeft.Y <= area.BottomLeft.Y + 0.5f;
            }

            AddUntilStep("selected difficulty is fully visible", () => inView(another_md5) && card().ChildrenOfType<BmsDownloadChartRow>().Last().Selected);
            AddAssert("hover text credits the previous difficulty", () => overlay.Cards.Single().ChildrenOfType<BmsDownloadChartRow>().ElementAt(16)
                .TooltipText.ToString().Contains("Artist 17", StringComparison.Ordinal));
            AddStep("choose the difficulty above it", () => click(overlay.Cards.Single().ChildrenOfType<BmsDownloadChartRow>().ElementAt(16)));
            AddUntilStep("selection changed", () => overlay.Cards.Single().SelectedMd5 == 17.ToString("x32"));

            BmsDownloadCard card() => overlay.Cards.Single();
            SearchTextBox search() => card().ChildrenOfType<SearchTextBox>().Single();
            int requests = 0;
            AddStep("filter from the bottom of the list", () =>
            {
                requests = metadata.Requests;
                click(search());
                search().Text = "Artist 1";
            });
            AddUntilStep("show first result", () => inView(1.ToString("x32")));
            AddStep("narrow to another chart", () => search().Text = "Artist 11");
            AddUntilStep("only that chart remains", () => search().HasFocus
                && card().ChildrenOfType<BmsDownloadChartRow>().Where(r => r.IsPresent).Select(r => r.Chart.Title).SequenceEqual(new[] { "Song 11" }));
            AddAssert("one matching difficulty", () => search().ChildrenOfType<OsuSpriteText>().Any(text => text.Text.ToString() == "1 / 18"));
            AddAssert("typing keeps the selected chart", () => card().SelectedMd5, () => Is.EqualTo(17.ToString("x32")));
            AddStep("choose the matching difficulty", () => click(card().ChildrenOfType<BmsDownloadChartRow>().Single(r => r.IsPresent)));
            AddUntilStep("matching chart selected", () => card().SelectedMd5 == 11.ToString("x32"));
            AddStep("search for an absent difficulty", () =>
            {
                click(search());
                search().Text = "nothing-in-this-pack";
            });
            AddUntilStep("no unrelated charts left", () => !card().ChildrenOfType<BmsDownloadChartRow>().Any(r => r.IsPresent));
            AddAssert("empty result count", () => search().ChildrenOfType<OsuSpriteText>().Any(text => text.Text.ToString() == "0 / 18"));
            AddStep("clear the pack search", () => InputManager.Key(Key.Escape));
            AddUntilStep("all original rows available", () => card().ChildrenOfType<BmsDownloadChartRow>().Count(r => r.IsPresent) == 18);
            AddUntilStep("reveal chosen row after clearing", () => inView(card().SelectedMd5));
            AddAssert("pack search kept the source query", () => overlay.CurrentOmsRoute.Query, () => Is.EqualTo(another_md5));
            AddAssert("no extra source read", () => metadata.Requests, () => Is.EqualTo(requests));
            AddAssert("no package requested", () => packages.Requests, () => Is.Zero);
        }

        [TestCase(BmsDownloadSource.Ginger)]
        [TestCase(BmsDownloadSource.Konmai)]
        public void TestMissingNativeMd5StaysEmptyWithoutFuzzyFallbackOrPaging(BmsDownloadSource source)
        {
            int resolves = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("return a genuine missing chart", () =>
            {
                metadata.Response = (request, token) =>
                {
                    if (request.RequestUri!.AbsolutePath.Contains("files/package/", StringComparison.Ordinal) || request.RequestUri.AbsolutePath.EndsWith("/hash", StringComparison.Ordinal))
                    {
                        Interlocked.Increment(ref resolves);
                        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
                    }
                    return defaultMetadata(request, token);
                };
                header.Source.Value = source;
                overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = another_md5 });
            });
            AddUntilStep("missing chart finishes loading", () => Volatile.Read(ref resolves) == 1 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("attempt another page", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Action!());
            AddWaitStep("leave the missing chart untouched", 5);
            AddAssert("missing identity stays an empty result", () => overlay.Cards.Count, () => Is.Zero);
            AddAssert("no background resolve or fuzzy fallback", () => Volatile.Read(ref resolves) == 1 && metadata.SearchRequests == 0);
            AddAssert("no source archive was downloaded", () => packages.Requests, () => Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestCancelledNativeMd5DoesNotPublishAfterHidingOrChangingSource(bool changeSource)
        {
            var late = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            var oldTokens = new ConcurrentQueue<CancellationToken>();
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold the Ginger MD5 response despite cancellation", () =>
            {
                pendingResolve = late;
                metadata.Response = async (request, token) =>
                {
                    if (request.RequestUri!.AbsolutePath.Contains("files/package/", StringComparison.Ordinal))
                    {
                        oldTokens.Enqueue(token);
                        if (oldTokens.Count > 1) return gingerResolvedPackage();
                        return await late.Task.ConfigureAwait(false);
                    }
                    if (request.RequestUri.AbsolutePath.EndsWith("/hash", StringComparison.Ordinal))
                        return await tableMetadata(request, token).ConfigureAwait(false);
                    return await defaultMetadata(request, token).ConfigureAwait(false);
                };
                overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = another_md5 });
            });
            AddUntilStep("original MD5 read is pending", () => oldTokens.Count == 1);
            AddStep(changeSource ? "choose 616 while resolving" : "close while resolving", () =>
            {
                if (changeSource) header.Source.Value = BmsDownloadSource.Konmai;
                else overlay.Hide();
            });
            AddAssert("the original source request is cancelled", () => oldTokens.Single().IsCancellationRequested);
            if (changeSource)
                AddUntilStep("new source selects the same original MD5", () => overlay.Cards.SingleOrDefault()?.Package.Source == BmsDownloadSource.Konmai
                    && overlay.Cards.Single().SelectedMd5 == another_md5);
            AddStep("release the old cancelled package", () => late.TrySetResult(gingerResolvedPackage()));
            AddWaitStep("allow the abandoned read to complete", 5);
            AddAssert("a cancelled identity never falls back to name search", () => metadata.SearchRequests, () => Is.Zero);
            if (changeSource)
                AddAssert("late Ginger metadata cannot replace 616", () => overlay.Cards.Single().Package.Source == BmsDownloadSource.Konmai && overlay.Cards.Single().SelectedMd5 == another_md5);
            else
            {
                AddAssert("late response leaves the browser closed and empty", () => overlay.State.Value == Visibility.Hidden && overlay.Cards.Count == 0);
                AddStep("reopen the original MD5", () => overlay.Show());
                AddUntilStep("fresh lookup selects the original difficulty", () => oldTokens.Count == 2 && overlay.Cards.SingleOrDefault()?.SelectedMd5 == another_md5);
                AddAssert("only the reopened lookup can show the package", () => overlay.Cards.Single().Package.Source, () => Is.EqualTo(BmsDownloadSource.Ginger));
            }
        }

        [TestCase("OMS")]
        [TestCase("0000000000000000000000000000000g")]
        public void TestNativeNameOrNonHexQueryStillUsesCatalogSearch(string query)
        {
            var queries = new ConcurrentQueue<string>();
            int resolves = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("record normal search parameters", () =>
            {
                metadata.Response = async (request, token) =>
                {
                    if (request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                    {
                        using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                        queries.Enqueue(body.RootElement.GetProperty("fuzzyKeyword").GetString()!);
                    }
                    if (request.RequestUri.AbsolutePath.Contains("files/package/", StringComparison.Ordinal)) Interlocked.Increment(ref resolves);
                    return await defaultMetadata(request, token).ConfigureAwait(false);
                };
                overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = query });
            });
            AddUntilStep("normal catalog results are displayed", () => overlay.Cards.Count == 1 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("original name query is preserved", () => !queries.IsEmpty && queries.All(value => value == query));
            AddAssert("a name or non-hex query never uses MD5 resolution", () => Volatile.Read(ref resolves), () => Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestNativeMd5RetainsSelectedTableAndGradeSearch(bool selectedGrade)
        {
            var tableQueries = new ConcurrentQueue<string>();
            int resolves = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide the original difficulty table", () =>
            {
                metadata.Response = async (request, token) =>
                {
                    if (request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                        tableQueries.Enqueue(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                    if (request.RequestUri.AbsolutePath.Contains("files/package/", StringComparison.Ordinal)) Interlocked.Increment(ref resolves);
                    return await tableMetadata(request, token).ConfigureAwait(false);
                };
                overlay.Show();
            });
            AddUntilStep("difficulty table is available", () => tableDropdown.Items.Contains("1"));
            AddStep("choose the difficulty table", () => header.Table.Value = "1");
            AddUntilStep("table grades finish loading", () => !header.Level.Disabled);
            AddStep("search MD5 inside the existing table scope", () =>
            {
                if (selectedGrade) header.Level.Value = new BmsDownloadHeader.TableLevel("2");
                header.Query.Value = another_md5;
            });
            if (selectedGrade)
            {
                AddUntilStep("grade lookup retains only its original chart", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 1 && overlay.Cards.Single().SelectedMd5 == another_md5);
                AddAssert("the existing table-grade resolver is used once", () => Volatile.Read(ref resolves), () => Is.EqualTo(1));
            }
            else
            {
                AddUntilStep("MD5 remains a table catalog query", () => tableQueries.Any(value =>
                {
                    using var body = JsonDocument.Parse(value);
                    return body.RootElement.GetProperty("fuzzyKeyword").GetString() == another_md5 && body.RootElement.GetProperty("tableID").GetInt32() == 1;
                }));
                AddAssert("table-only search does not switch to unscoped resolution", () => Volatile.Read(ref resolves), () => Is.Zero);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestFirstDownloadOffersExactChartBeforeRealmNotification(bool another)
        {
            string requestedMd5 = another ? another_md5 : normal_md5;
            Guid target = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package and both charts loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddUntilStep("card loaded", () => overlay.Cards.Single().IsLoaded);
            AddStep("complete first download before realm notifications", () =>
            {
                var card = overlay.Cards.Single();
                card.SelectChart(requestedMd5);
                Game.Realm.Realm.Refresh();
                Assert.That(Game.BeatmapManager.QueryBeatmap("Ruleset.ShortName == $0 AND MD5Hash == $1", "bms", requestedMd5), Is.Null);

                var task = manager.Download(card.Package, requestedMd5);
                Assert.That(task.Completion.Wait(TimeSpan.FromSeconds(10)), Is.True, "background import must finish without pumping the update thread");
                task.Completion.GetAwaiter().GetResult();
                Assert.That(task.Progress.State, Is.EqualTo(BmsDownloadState.Completed));
                target = task.Progress.Imported!.Single(chart => chart.Md5 == requestedMd5).BeatmapId;
                Assert.That(Game.BeatmapManager.QueryBeatmap("ID == $0", target), Is.Null, "the update realm has not yet observed the completed background write");

                // Run the overlay's actual completion update before the update thread processes Realm's notification.
                overlay.UpdateSubTree();
                Assert.That(card.ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == "Open in song select"), Is.True);
                Assert.That(packages.Requests, Is.EqualTo(1));
            });
            AddUntilStep("single completion notification", () => Game.Notifications.ChildrenOfType<ProgressCompletionNotification>().Count() == 1);
            AddUntilStep("card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("click first completed download", () => click(cardButton(overlay.Cards.Single(), "Open in song select")));
            AddUntilStep("exact selected chart opens", () => Game.ScreenStack.CurrentScreen is SoloSongSelect && Game.Beatmap.Value.BeatmapInfo.ID == target);
            AddUntilStep("song list settled", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.CarouselItemsPresented && !select.IsFiltering);
            AddWaitStep("allow selection debounce", 5);
            AddAssert("settled selection keeps original chart", () => Game.Beatmap.Value.BeatmapInfo.ID, () => Is.EqualTo(target));
            AddAssert("first download was enough", () => packages.Requests, () => Is.EqualTo(1));
            if (another)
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
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package and both charts loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddUntilStep("card loaded", () => overlay.Cards.Single().IsLoaded);
            AddStep("make completed chart unavailable before card refresh", () =>
            {
                var card = overlay.Cards.Single();
                card.SelectChart(another_md5);
                Game.Realm.Realm.Refresh();
                var task = manager.Download(card.Package, another_md5);
                Assert.That(task.Completion.Wait(TimeSpan.FromSeconds(10)), Is.True);
                task.Completion.GetAwaiter().GetResult();
                Assert.That(task.Progress.State, Is.EqualTo(BmsDownloadState.Completed));
                Guid target = task.Progress.Imported!.Single(chart => chart.Md5 == another_md5).BeatmapId;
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
                Assert.That(card.ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == "Open in song select"), Is.False);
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
        public void TestDownloadContinuesWhileClosedAndOpensExactDifficulty(bool another)
        {
            string requestedMd5 = another ? another_md5 : normal_md5;
            TaskCompletionSource releasePackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            BmsDownloadTask? task = null;
            Guid target = Guid.Empty;
            Task? screenshot = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("delay package response", () => packages.Response = async (_, token) =>
            {
                await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage()) };
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("both pages merge into one package", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddUntilStep("loaded card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("click chart selector", () => click(cardButton(overlay.Cards.Single(), "Charts")));
            AddUntilStep("chart list expanded", () => overlay.Cards.Single().ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow expansion layout", 3);
            AddStep("click exact difficulty row", () => click(overlay.Cards.Single().ChildrenOfType<BmsDownloadChartRow>().Single(row => row.Chart.Md5 == requestedMd5)));
            AddAssert("clicked row selects original MD5", () => overlay.Cards.Single().SelectedMd5, () => Is.EqualTo(requestedMd5));
            AddStep("click download icon", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddUntilStep("package request started", () => packages.Requests == 1 && (task = manager.GetTask(overlay.Cards.Single().Package.Key)) != null);
            AddAssert("download uses clicked original difficulty", () => task!.RequestedMd5, () => Is.EqualTo(requestedMd5));
            AddStep("capture downloading card if requested", () => screenshot = captureScreenshot("-downloading"));
            AddUntilStep("download screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface download screenshot failure", () => screenshot!.GetAwaiter().GetResult());
            AddStep("close while downloading", () => overlay.Hide());
            AddAssert("closing keeps task active", () => task!.Progress.State, () => Is.EqualTo(BmsDownloadState.Downloading));
            AddStep("finish download", () => releasePackage.SetResult());
            AddUntilStep("task finishes adding to library", () => task!.Completion.IsCompleted);
            AddAssert("download completed", () => task!.Progress.State, () => Is.EqualTo(BmsDownloadState.Completed));
            AddAssert("completion did not interrupt menu", () => Game.ScreenStack.CurrentScreen is MainMenu);
            AddStep("reopen browser", () => overlay.Show());
            AddUntilStep("card is ready to open", () => overlay.Cards.Single().ChildrenOfType<BeatmapDownloadCardButton>().Any(b => b.TooltipText.ToString().Contains("song select", StringComparison.OrdinalIgnoreCase)));
            AddStep("capture completed card if requested", () => screenshot = captureScreenshot("-completed"));
            AddUntilStep("completion screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface completion screenshot failure", () => screenshot!.GetAwaiter().GetResult());
            AddStep("click completion notification", () =>
            {
                target = task!.Progress.Imported!.First(b => b.Md5 == requestedMd5).BeatmapId;
                Game.Notifications.ChildrenOfType<ProgressCompletionNotification>().Single().Activated!();
            });
            AddUntilStep("song select opened", () => Game.ScreenStack.CurrentScreen is SoloSongSelect);
            AddUntilStep("exact selected difficulty opened", () => Game.Beatmap.Value.BeatmapInfo.ID == target);
            AddUntilStep("song list is settled", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.CarouselItemsPresented && !select.IsFiltering);
            AddWaitStep("allow selection debounce", 5);
            AddAssert("settled list keeps requested difficulty", () => Game.Beatmap.Value.BeatmapInfo.ID, () => Is.EqualTo(target));
            AddAssert("BMS ruleset selected", () => Game.Ruleset.Value.ShortName, () => Is.EqualTo("bms"));
            AddAssert("original chart lives in chartbms", () => Game.Beatmap.Value.BeatmapInfo.BeatmapSet!.FilesystemStoragePath!.StartsWith("chartbms", StringComparison.Ordinal));
        }

        [Test]
        public void TestOpenDownloadedChartSwitchesWithinBms()
        {
            BmsDownloadTask? task = null;
            Guid target = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("7K package loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddStep("download the 7K difficulty", () => task = manager.Download(overlay.Cards.Single().Package, another_md5));
            AddUntilStep("package imported", () => task!.Completion.IsCompleted);
            AddStep("start in BMS 5K", () =>
            {
                target = task!.Progress.Imported!.Single(b => b.Md5 == another_md5).BeatmapId;
                Game.PlayModes.Select(OmsPlayMode.Bms5K);
                overlay.Hide();
                DismissAnyNotifications();
            });
            PushAndConfirm(() => new SoloSongSelect());
            AddStep("open the exact 7K download", () => Game.PresentDownloadedBmsBeatmap(target));
            AddUntilStep("7K chart is selected in its own mode", () =>
                Game.PlayModes.Current.Value == OmsPlayMode.Bms7K && Game.Beatmap.Value.BeatmapInfo.ID == target
                && Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.CarouselItemsPresented && !select.IsFiltering);
            AddStep("expand only that 7K set", () =>
                ((SoloSongSelect)Game.ScreenStack.CurrentScreen).ScopeToBeatmapSet(Game.Beatmap.Value.BeatmapInfo.BeatmapSet!));
            AddUntilStep("the 7K set is scoped", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select
                                                     && select.ScopedBeatmapSet.Value != null && !select.IsFiltering);
            AddStep("switch to empty 5K and press Enter before the old selection is replaced", () =>
            {
                Game.PlayModes.Select(OmsPlayMode.Bms5K);
                InputManager.Key(Key.Enter);
            });
            AddWaitStep("allow any pending launch to run", 5);
            AddAssert("stale 7K selection did not launch or keep its scope", () =>
                Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.ScopedBeatmapSet.Value == null);
        }

        [TestCase(true, false, false)]
        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void TestOpenFromSettledSongSelect(bool switchRuleset, bool manualSelection, bool filteredHash)
        {
            BmsDownloadTask? task = null;
            Guid target = Guid.Empty;
            Guid normal = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddStep("download selected difficulty", () => task = manager.Download(overlay.Cards.Single().Package, another_md5));
            AddUntilStep("package imported", () => task!.Completion.IsCompleted);
            AddStep("prepare previous song selection", () =>
            {
                target = task!.Progress.Imported!.First(b => b.Md5 == another_md5).BeatmapId;
                normal = task.Progress.Imported!.First(b => b.Md5 == normal_md5).BeatmapId;
                var previous = switchRuleset
                    ? Game.BeatmapManager.Import(TestResources.CreateTestBeatmapSetInfo(1))!.Value.Beatmaps.Single()
                    : Game.BeatmapManager.QueryBeatmap("ID == $0", normal)!;
                Game.Ruleset.Value = previous.Ruleset;
                Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(previous);
                overlay.Hide();
                DismissAnyNotifications();
            });
            PushAndConfirm(() => new SoloSongSelect());
            AddUntilStep("previous song list settled", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.CarouselItemsPresented && !select.IsFiltering);
            AddStep("open exact downloaded chart", () =>
            {
                var select = (SoloSongSelect)Game.ScreenStack.CurrentScreen;
                if (!switchRuleset)
                {
                    ((ISongSelect)select).Search(filteredHash ? another_md5 + " bpm>250" : "OMS Download Test");
                    Assert.That(select.IsFiltering, Is.True);
                }
                Game.PresentDownloadedBmsBeatmap(target);
            });
            AddUntilStep("downloaded chart is presented", () => Game.Beatmap.Value.BeatmapInfo.ID == target);
            if (manualSelection)
            {
                AddUntilStep("normal difficulty has a visible panel", () => ((SoloSongSelect)Game.ScreenStack.CurrentScreen).ChildrenOfType<Panel>().Any(panel =>
                    panel.Item?.IsVisible == true && panel.Item.Model is GroupedBeatmap beatmap && beatmap.Beatmap.ID == normal));
                AddStep("player selects normal while another filter is pending", () =>
                {
                    var select = (SoloSongSelect)Game.ScreenStack.CurrentScreen;
                    ((ISongSelect)select).Search("OMS");
                    Assert.That(select.IsFiltering, Is.True);
                    select.ChildrenOfType<Panel>().Single(panel => panel.Item?.IsVisible == true && panel.Item.Model is GroupedBeatmap beatmap && beatmap.Beatmap.ID == normal).TriggerClick();
                });
            }
            AddUntilStep("new song list settled", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select && !select.IsFiltering);
            AddWaitStep("allow selection debounce", 5);
            AddAssert("settled global selection respects requested or manual chart", () => Game.Beatmap.Value.BeatmapInfo.ID, () => Is.EqualTo(manualSelection ? normal : target));
            AddAssert("carousel shows the same exact difficulty", () => ((SoloSongSelect)Game.ScreenStack.CurrentScreen).ChildrenOfType<BeatmapCarousel>().Single().CurrentBeatmap?.ID, () => Is.EqualTo(manualSelection ? normal : target));
            AddAssert("BMS ruleset selected", () => Game.Ruleset.Value.ShortName, () => Is.EqualTo("bms"));
            if (filteredHash)
            {
                AddAssert("only the requested chart is visible", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select
                    && select.ChildrenOfType<BeatmapCarousel>().Single().MatchedBeatmapsCount == 1);
                AddStep("return to original search", () => InputManager.Key(Key.Escape));
                AddUntilStep("original BPM filter excludes this chart", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select
                    && !select.IsFiltering && select.ChildrenOfType<BeatmapCarousel>().Single().MatchedBeatmapsCount == 0
                    && select.ChildrenOfType<FilterControl.SongSelectSearchTextBox>().Single().Current.Value == another_md5 + " bpm>250");
            }
        }

        [Test]
        public void TestSourceSwitchAndCloseDoNotPublishLateResults()
        {
            TaskCompletionSource<HttpResponseMessage> late = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("delay ginger query even after cancellation", () => metadata.Response = (request, token) =>
                request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal) ? late.Task : defaultMetadata(request, token));
            AddStep("open ginger", () => overlay.Show());
            AddUntilStep("ginger query started", () => metadata.SearchRequests == 1);
            AddStep("switch source then close", () =>
            {
                header.Source.Value = BmsDownloadSource.Konmai;
                overlay.Hide();
            });
            AddStep("release cancelled source", () => late.SetResult(gingerResponse(1)));
            AddWaitStep("allow response callback", 3);
            AddAssert("old source cannot show cards", () => overlay.Cards.Count, () => Is.Zero);
            AddStep("reopen new source", () => overlay.Show());
            AddUntilStep("616 missing-package result appears", () => overlay.Cards.SingleOrDefault()?.Package.Source == BmsDownloadSource.Konmai);
            AddAssert("missing package stays visible and unavailable", () => !overlay.Cards.Single().Package.CanDownload);
            AddAssert("missing package has no download action", () => !cardButton(overlay.Cards.Single(), "Download").Enabled.Value);
            AddUntilStep("missing-package card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("the source's unreported key count is explicit", () => hasVisibleFallbackText("Key count unknown"));
            AddStep("click unavailable download icon", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddAssert("unavailable action fetched no package", () => packages.Requests, () => Is.Zero);
        }

        [TestCase(BmsDownloadSource.Ginger)]
        [TestCase(BmsDownloadSource.Konmai)]
        public void TestSourceTableAndLevelSelectExactChartAndOpen(BmsDownloadSource source)
        {
            BmsDownloadTask? task = null;
            Guid target = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide tables and select source", () =>
            {
                metadata.Response = tableMetadata;
                header.Source.Value = source;
                overlay.Show();
            });
            AddUntilStep("selected source tables loaded", () => tableDropdown.Items.Contains(tableId(source)));
            AddAssert("grades require a selected table", () => header.Level.Disabled);
            AddStep("select difficulty table", () => header.Table.Value = tableId(source));
            AddUntilStep("full table grades loaded", () => !header.Level.Disabled);
            AddAssert("table order retains custom and empty grades", () => levelDropdown.Items.Select(item => item.Value),
                () => Is.EqualTo(new string?[] { null, "2", "1", "?", "" }));
            AddStep("select table grade two", () => header.Level.Value = new BmsDownloadHeader.TableLevel("2"));
            AddUntilStep("only the matching original chart is shown", () => overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
            AddAssert("other grade in same package stays out of results", () => overlay.Cards.Single().Package.Charts, () => Has.Count.EqualTo(1));
            if (source == BmsDownloadSource.Ginger)
                AddAssert("author play level remains separate", () => overlay.Cards.Single().Package.Charts.Single().Level, () => Is.EqualTo("7"));
            AddUntilStep("filter loading no longer intercepts buttons", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("download from filtered card", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddUntilStep("filtered chart package imported", () => (task = manager.GetTask(overlay.Cards.Single().Package.Key))?.Completion.IsCompleted == true);
            AddAssert("download succeeded", () => task!.Progress.State, () => Is.EqualTo(BmsDownloadState.Completed));
            AddStep("record selected original chart", () => target = task!.Progress.Imported!.First(chart => chart.Md5 == another_md5).BeatmapId);
            AddUntilStep("filtered card can open exact chart", () => overlay.Cards.Single().ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString().Contains("song select", StringComparison.OrdinalIgnoreCase)));
            AddStep("open selected chart", () => click(cardButton(overlay.Cards.Single(), "Open in song select")));
            AddUntilStep("song list settled on selected original chart", () => Game.ScreenStack.CurrentScreen is SoloSongSelect select && select.CarouselItemsPresented && !select.IsFiltering
                && select.ChildrenOfType<BeatmapCarousel>().Single().CurrentBeatmap?.ID == target && Game.Beatmap.Value.BeatmapInfo.ID == target);
            AddAssert("BMS play mode selected", () => Game.Ruleset.Value.ShortName, () => Is.EqualTo("bms"));
        }

        [Test]
        public void TestChangingTableAndSourceClearsGradeAndDiscardsLateTableData()
        {
            TaskCompletionSource<HttpResponseMessage> oldTable = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            bool oldTableStarted = false;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold first table even after cancellation", () => metadata.Response = async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectDataList", StringComparison.Ordinal))
                {
                    using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                    if (body.RootElement.GetProperty("headerID").GetInt32() == 1)
                    {
                        oldTableStarted = true;
                        return await oldTable.Task.ConfigureAwait(false);
                    }
                }
                return await tableMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("tables loaded", () => tableDropdown.Items.Contains("1"));
            AddStep("select first table", () => header.Table.Value = "1");
            AddUntilStep("first table read pending", () => oldTableStarted);
            AddStep("select second table", () => header.Table.Value = "2");
            AddUntilStep("second table grade available", () => !header.Level.Disabled && levelDropdown.Items.Any(item => item.Value == "Other"));
            AddStep("select second table grade", () => header.Level.Value = new BmsDownloadHeader.TableLevel("Other"));
            AddStep("release old table", () => oldTable.SetResult(gingerTableData(1)));
            AddWaitStep("allow old response to finish", 3);
            AddAssert("old levels did not replace selected table", () => levelDropdown.Items.Select(item => item.Value), () => Is.EqualTo(new string?[] { null, "Other" }));
            AddAssert("second table grade remains selected", () => header.Level.Value.Value, () => Is.EqualTo("Other"));
            AddStep("return to all tables", () => header.Table.Value = string.Empty);
            AddAssert("clearing table clears and disables grade", () => header.Level.Value.Value == null && header.Level.Disabled);
            AddStep("switch source", () => header.Source.Value = BmsDownloadSource.Konmai);
            AddAssert("new source starts without table or grade", () => header.Table.Value.Length == 0 && header.Level.Value.Value == null && header.Level.Disabled);
            AddUntilStep("new source table list replaces old list", () => tableDropdown.Items.Contains(tableId(BmsDownloadSource.Konmai)) && !tableDropdown.Items.Contains("2"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestTableGradeReadFailureRequiresManualRetryAndUngradedIsSelectable(bool keyboard)
        {
            bool fail = true;
            int tableReads = 0;
            int failedReads = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("fail selected table metadata", () => metadata.Response = async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectDataList", StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref tableReads);
                    if (fail)
                        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                }
                return await tableMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("tables loaded", () => tableDropdown.Items.Contains("1"));
            AddStep("select table", () => header.Table.Value = "1");
            AddUntilStep("grade failure shown", () => levelDropdown.ChildrenOfType<OsuSpriteText>().Any(text => text.Text.ToString().Contains("Could not read levels", StringComparison.Ordinal)));
            AddStep("record failed table reads", () => failedReads = tableReads);
            AddWaitStep("leave failed table without retry", 5);
            AddAssert("failed table is not retried automatically", () => tableReads, () => Is.EqualTo(failedReads));
            AddAssert("grade remains unavailable", () => header.Level.Disabled && header.Level.Value.Value == null);
            AddStep("prepare manual retry", () =>
            {
                fail = false;
                if (keyboard)
                    header.FocusSearch();
            });
            AddStep(keyboard ? "retry with search Enter" : "retry with search icon", () =>
            {
                if (keyboard)
                    InputManager.Key(Key.Enter);
                else
                    click(header.ChildrenOfType<IconButton>().Single());
            });
            AddUntilStep("grade list available after retry", () => !header.Level.Disabled);
            AddStep("select genuinely empty grade", () => header.Level.Value = new BmsDownloadHeader.TableLevel(""));
            AddUntilStep("ungraded chart shown without other grades", () => overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == normal_md5);
            AddAssert("empty grade differs from all levels", () => header.Level.Value.Value, () => Is.EqualTo(""));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestTableDirectoryFailureCanBeManuallyRetriedWithoutLosingSearchResults(bool keyboard)
        {
            bool fail = true;
            int tableReads = 0;
            int searchesBeforeRetry = 0;
            TaskCompletionSource releaseSongs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("fail the directory before songs finish", () => metadata.Response = async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref tableReads);
                    if (Volatile.Read(ref fail))
                        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                }
                if (request.RequestUri.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                    await releaseSongs.Task.WaitAsync(token).ConfigureAwait(false);
                return await tableMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser at a supported width", () =>
            {
                Game.Dependencies.Get<FrameworkConfigManager>().SetValue(FrameworkSetting.Locale, "en");
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = keyboard ? 800 : 420;
                overlay.Show();
            });
            AddUntilStep("directory failure remains visible during song loading", () => hasVisibleFallbackText("Tables unavailable"));
            AddAssert("directory retry warning fits the content width", () =>
            {
                var warning = overlay.ChildrenOfType<OsuSpriteText>().Single(sprite => sprite.IsPresent && sprite.Text.ToString().StartsWith("Tables unavailable", StringComparison.Ordinal));
                return warning.DrawWidth <= warning.Parent!.ChildSize.X;
            });
            AddStep("finish the successful song query", () => releaseSongs.SetResult());
            AddUntilStep("songs finish despite the directory failure", () => overlay.Cards.Count == 1 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("song success does not clear the directory warning", () => hasVisibleFallbackText("Tables unavailable"));
            AddAssert("failed directory has no selectable table", () => !tableDropdown.Items.Contains("1"));
            AddWaitStep("leave the directory failure untouched", 5);
            AddAssert("failed directory does not retry itself", () => Volatile.Read(ref tableReads), () => Is.EqualTo(1));
            AddStep("recover the table service", () =>
            {
                Volatile.Write(ref fail, false);
                searchesBeforeRetry = metadata.SearchRequests;
                if (keyboard)
                    header.FocusSearch();
            });
            AddStep(keyboard ? "retry with Enter" : "retry with the search icon", () =>
            {
                if (keyboard)
                    InputManager.Key(Key.Enter);
                else
                    click(header.ChildrenOfType<IconButton>().Single());
            });
            AddUntilStep("manual retry sends a song query and restores the directory", () => metadata.SearchRequests > searchesBeforeRetry && tableDropdown.Items.Contains("1"));
            AddAssert("manual retry reads the directory exactly once", () => Volatile.Read(ref tableReads), () => Is.EqualTo(2));
            AddAssert("directory success clears its own warning", () => !hasVisibleFallbackText("Tables unavailable"));
            AddStep("search again after recovery", () => header.Query.Value = "OMS");
            AddUntilStep("normal search completes", () => overlay.Cards.Count == 1 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddAssert("a healthy directory is not read on query changes", () => Volatile.Read(ref tableReads), () => Is.EqualTo(2));
            AddStep("select the recovered table", () => header.Table.Value = "1");
            AddUntilStep("recovered table levels become selectable", () => !header.Level.Disabled);
            AddStep("select the recovered table's level two", () => header.Level.Value = new BmsDownloadHeader.TableLevel("2"));
            AddUntilStep("only the chosen original difficulty is shown", () => overlay.Cards.SingleOrDefault()?.Package.Charts.SingleOrDefault()?.Md5 == another_md5);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestPendingDirectoryRetryDoesNotPublishAfterHidingOrChangingSource(bool changeSource)
        {
            int tableReads = 0;
            TaskCompletionSource<HttpResponseMessage> late = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("fail the directory then hold its retry despite cancellation", () => metadata.Response = async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal))
                {
                    int requestNumber = Interlocked.Increment(ref tableReads);
                    if (requestNumber == 1)
                        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                    if (requestNumber == 2)
                        return await late.Task.ConfigureAwait(false);
                }
                return await tableMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("directory failed but songs remain usable", () => hasVisibleFallbackText("Tables unavailable") && overlay.Cards.Count == 1
                && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("retry the directory", () => click(header.ChildrenOfType<IconButton>().Single()));
            AddUntilStep("directory retry is still pending", () => Volatile.Read(ref tableReads) == 2);
            AddStep(changeSource ? "choose a different source" : "close during directory retry", () =>
            {
                if (changeSource)
                    header.Source.Value = BmsDownloadSource.Konmai;
                else
                    overlay.Hide();
            });
            if (changeSource)
                AddUntilStep("new source's directory loaded", () => tableDropdown.Items.Contains(tableId(BmsDownloadSource.Konmai)));
            AddStep("release the old directory response", () => late.SetResult(json("[{\"id\":1,\"name\":\"Old Source Table\",\"originalURL\":\"\"}]")));
            AddWaitStep("allow the late response callback", 3);
            AddAssert("the old directory cannot repopulate the browser", () => !tableDropdown.Items.Contains("1"));
            if (changeSource)
            {
                AddAssert("new source keeps its own directory", () => tableDropdown.Items.Contains(tableId(BmsDownloadSource.Konmai)));
                AddAssert("old source's failure warning is cleared", () => !hasVisibleFallbackText("Tables unavailable"));
            }
            else
            {
                AddAssert("late response keeps the browser closed", () => overlay.State.Value, () => Is.EqualTo(Visibility.Hidden));
                AddStep("reopen after the abandoned retry", () => overlay.Show());
                AddUntilStep("fresh directory becomes available", () => tableDropdown.Items.Contains("1") && !hasVisibleFallbackText("Tables unavailable"));
                AddAssert("reopening made a fresh directory request", () => Volatile.Read(ref tableReads), () => Is.EqualTo(3));
            }
        }

        [Test]
        public void TestDirectoryRecoveryDoesNotHideAnIndependentSearchFailure()
        {
            bool failDirectory = true;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("fail directory and song reads independently", () => metadata.Response = async (request, token) =>
            {
                string path = request.RequestUri!.AbsolutePath;
                if (path.EndsWith("selectList", StringComparison.Ordinal)
                    || (path.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal) && Volatile.Read(ref failDirectory)))
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                return await tableMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("both independent failures are visible", () => hasVisibleFallbackText("Tables unavailable") && hasVisibleFallbackText("Could not load this source"));
            AddStep("recover only the directory and retry", () =>
            {
                Volatile.Write(ref failDirectory, false);
                click(header.ChildrenOfType<IconButton>().Single());
            });
            AddUntilStep("directory is selectable and song search still failed", () => tableDropdown.Items.Contains("1") && hasVisibleFallbackText("Could not load this source"));
            AddAssert("only the recovered directory warning is cleared", () => !hasVisibleFallbackText("Tables unavailable"));
            AddAssert("song retry remains available", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Text.ToString(), () => Is.EqualTo("Retry"));
        }

        [TestCase("tables", "Could not load BMS download source tables.")]
        [TestCase("search", "Could not search the selected BMS download source.")]
        [TestCase("levels", "Could not read the selected BMS table's levels.")]
        [TestCase("download", "BMS package download or import failed.")]
        [TestCase("transport", "BMS package download or import failed.")]
        public void TestHandledFailureKeepsFullNetworkLogWithoutDuplicateSystemNotification(string kind, string context)
        {
            var failure = new HttpRequestException("Full BMS source diagnostic " + new string('x', 400) + " end marker",
                new IOException("Full underlying source diagnostic."), kind == "transport" ? null : HttpStatusCode.ServiceUnavailable);
            BmsDownloadTask? task = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("observe full logging and use Chinese feedback", () =>
            {
                Logger.NewEntry += captureLog;
                Game.Dependencies.Get<FrameworkConfigManager>().SetValue(FrameworkSetting.Locale, "zh");
                metadata.Response = (request, token) =>
                {
                    string path = request.RequestUri!.AbsolutePath;
                    bool expectedFailure = kind switch
                    {
                        "tables" => path.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal),
                        "search" => path.EndsWith("selectList", StringComparison.Ordinal),
                        "levels" => path.EndsWith("selectDataList", StringComparison.Ordinal),
                        _ => false,
                    };
                    return expectedFailure ? Task.FromException<HttpResponseMessage>(failure) : tableMetadata(request, token);
                };
                if (kind == "download")
                    packages.Response = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                else if (kind == "transport")
                    packages.Response = (_, _) => Task.FromException<HttpResponseMessage>(failure);
            });
            AddStep("open browser", () => overlay.Show());
            switch (kind)
            {
                case "tables":
                    AddUntilStep("directory failure is explained in Chinese", () => hasVisibleLocalisedText("难度表暂不可用，点搜索重试。"));
                    break;

                case "search":
                    AddUntilStep("query failure is explained in Chinese", () => hasVisibleLocalisedText("暂时无法读取此来源。请重试，或在上方切换来源。"));
                    break;

                case "levels":
                    AddUntilStep("table is available", () => tableDropdown.Items.Contains("1"));
                    AddStep("read selected table levels", () => header.Table.Value = "1");
                    AddUntilStep("level failure is explained in Chinese", () => hasVisibleLocalisedText("等级读取失败，点搜索重试。"));
                    break;

                case "download":
                case "transport":
                    AddUntilStep("original package loaded", () => overlay.Cards.Count == 1);
                    AddStep("start failing package request", () => task = manager.Download(overlay.Cards.Single().Package, normal_md5));
                    AddUntilStep("package failure settles", () => task!.Completion.IsCompleted && task.Progress.State == BmsDownloadState.Failed);
                    AddUntilStep("package failure is explained in Chinese", () => Game.Notifications.AllNotifications.OfType<SimpleErrorNotification>().Any(notification =>
                        Game.Dependencies.Get<LocalisationManager>().GetLocalisedString(notification.Text).Contains("来源暂时无法提供此谱包，请稍后重试或更换来源。", StringComparison.Ordinal)));
                    break;
            }
            AddUntilStep("complete exception is retained in the Network log", () => logEntries.Any(entry =>
                entry.Target == LoggingTarget.Network && entry.Level == LogLevel.Verbose
                                                     && (kind == "download"
                                                         ? entry.Message.StartsWith(context + "\nSystem.Net.Http.HttpRequestException:", StringComparison.Ordinal)
                                                           && entry.Message.Contains("503", StringComparison.Ordinal) && entry.Message.Contains(" at ", StringComparison.Ordinal)
                                                         : entry.Message == $"{context}\n{failure}")));
            if (kind == "transport")
                AddAssert("stack includes the original package request", () => failure.StackTrace, () => Does.Contain("requestPackage"));
            AddWaitStep("allow general diagnostic forwarding", 3);
            AddAssert("handled failure has no raw system diagnostic", () => !Game.Notifications.AllNotifications.OfType<SimpleErrorNotification>().Any(notification =>
                notification.Text.ToString().Contains(context, StringComparison.Ordinal)));
            if (kind is "download" or "transport")
                AddAssert("only one actionable download failure notification is posted", () => Game.Notifications.AllNotifications.OfType<SimpleErrorNotification>().Count(notification =>
                    Game.Dependencies.Get<LocalisationManager>().GetLocalisedString(notification.Text).Contains("来源暂时无法提供此谱包，请稍后重试或更换来源。", StringComparison.Ordinal)), () => Is.EqualTo(1));
        }

        [Test]
        public void TestDownloadCompletionAndOpenDoNotInterruptGameplay()
        {
            TaskCompletionSource releasePackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            BmsDownloadTask? first = null;
            BmsDownloadTask? background = null;
            Guid target = Guid.Empty;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddStep("download song to play", () => first = manager.Download(overlay.Cards.Single().Package, normal_md5));
            AddUntilStep("song is in library", () => first!.Completion.IsCompleted);
            AddStep("select song and start another download", () =>
            {
                target = first!.Progress.Imported!.First(b => b.Md5 == normal_md5).BeatmapId;
                var beatmap = Game.BeatmapManager.QueryBeatmap("ID == $0", target)!;
                Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(beatmap);
                Game.Ruleset.Value = beatmap.Ruleset;
                overlay.Hide();
                DismissAnyNotifications();
                packages.Response = async (_, token) =>
                {
                    await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage()) };
                };
                background = manager.Download(overlay.Cards.Single().Package with { Id = "background" }, another_md5);
            });
            PushAndConfirm(() => new TestPlayer(false, false));
            AddStep("finish background download during play", () => releasePackage.SetResult());
            AddUntilStep("background import finished", () => background!.Completion.IsCompleted);
            AddAssert("completion keeps player current", () => Game.ScreenStack.CurrentScreen is Player);
            AddAssert("completion keeps current difficulty", () => Game.Beatmap.Value.BeatmapInfo.ID, () => Is.EqualTo(target));
            AddAssert("open refuses to interrupt player", () => !Game.PresentDownloadedBmsBeatmap(background!.Progress.Imported!.First(b => b.Md5 == another_md5).BeatmapId));
            AddAssert("player remains current after open", () => Game.ScreenStack.CurrentScreen is Player);
        }

        [Test]
        public void TestLoadingNextPageKeepsExistingCardsInteractive()
        {
            TaskCompletionSource<HttpResponseMessage> nextPage = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            BmsDownloadTask? task = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold the second metadata page", () => metadata.Response = async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                {
                    using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                    if (body.RootElement.GetProperty("pageRequest").GetProperty("page").GetInt32() == 2)
                        return await nextPage.Task.WaitAsync(token).ConfigureAwait(false);
                }
                return await defaultMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("next page is loading behind the first card", () => metadata.SearchRequests == 2 && overlay.Cards.Count == 1);
            AddAssert("next page does not block existing card input", () => overlay.ChildrenOfType<LoadingLayer>().Single().State.Value, () => Is.EqualTo(Visibility.Hidden));
            AddStep("download the already visible chart", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddUntilStep("download completes while metadata is pending", () => (task = manager.GetTask(overlay.Cards.Single().Package.Key))?.Completion.IsCompleted == true);
            AddAssert("visible chart is in the library", () => task!.Progress.State, () => Is.EqualTo(BmsDownloadState.Completed));
            AddStep("release next page", () => nextPage.SetResult(gingerResponse(2)));
            AddUntilStep("next page still merges its additional difficulty", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
        }

        [Test]
        public void TestModeRoundTripRestoresOnlyReadPagesAcrossEmptyResults()
        {
            const string query = "saved 7K query";
            var requestedPages = new ConcurrentQueue<int>();
            var holdRestoredPage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            bool holdSecondPage = false;
            float firstPageExtent = 0;
            float readingPosition = 0;
            OverlayScrollContainer scroll() => overlay.ChildrenOfType<OverlayScrollContainer>().Single();
            BeatmapBrowserModeSelector selector() => header.ChildrenOfType<BeatmapBrowserModeSelector>().Single();

            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide three readable source pages followed by an unread page", () => metadata.Response = async (request, token) =>
            {
                if (!request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                    return await defaultMetadata(request, token).ConfigureAwait(false);

                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                int page = body.RootElement.GetProperty("pageRequest").GetProperty("page").GetInt32();
                if (body.RootElement.TryGetProperty("fuzzyKeyword", out var keyword) && keyword.GetString() == query)
                {
                    requestedPages.Enqueue(page);
                    if (page == 2 && Volatile.Read(ref holdSecondPage))
                        await holdRestoredPage.Task.WaitAsync(token).ConfigureAwait(false);
                }

                return json(JsonSerializer.Serialize(new
                {
                    page, pageSize = 20, pageCount = 4, total = 80,
                    data = Enumerable.Range(page * 20, 20).Select(index => new
                    {
                        id = index, fileName = $"Package {index}.zip", downloadURL = $"https://gingerrush.com/packages/{index}.zip",
                        songs = new[] { new { md5 = index.ToString("x32"), title = $"Song {index}", fileName = $"{index}.bme", mode = page == 2 ? "BEAT_14K" : "BEAT_7K" } },
                    }),
                }));
            });
            AddStep("open a 7K search", () => overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = query }));
            AddUntilStep("first page has scrollable results", () => overlay.Cards.Count == 20 && scroll().ScrollableExtent > 400);
            AddStep("remember first page and load page two", () =>
            {
                firstPageExtent = (float)scroll().ScrollableExtent;
                if (!requestedPages.Contains(2))
                    overlay.ChildrenOfType<ShowMoreButton>().Single().Action!();
            });
            AddUntilStep("page two is empty after key filtering", () => requestedPages.SequenceEqual(new[] { 1, 2 })
                && overlay.CurrentOmsRoute.BrowserPage == 2 && overlay.Cards.Count == 20);
            AddStep("load page three", () => overlay.ChildrenOfType<ShowMoreButton>().Single().Action!());
            AddUntilStep("page three extends the 7K list", () => overlay.Cards.Count == 40 && scroll().ScrollableExtent > firstPageExtent + 500);
            AddStep("read results beyond page one", () =>
            {
                readingPosition = firstPageExtent + 250;
                scroll().ScrollTo(readingPosition, false);
            });
            AddUntilStep("record actual reading position", () => Math.Abs(scroll().Current - readingPosition) < 1);
            AddStep("switch away from 7K", () => selector().Current.Value = OmsPlayMode.Bms14K);
            AddUntilStep("14K replaces the previous results", () => overlay.CurrentOmsRoute.BrowserKeys == 14 && overlay.Cards.Count == 0);
            AddStep("start restoring 7K, holding the empty intermediate page", () =>
            {
                while (requestedPages.TryDequeue(out _)) { }
                Volatile.Write(ref holdSecondPage, true);
                selector().Current.Value = OmsPlayMode.Bms7K;
            });
            AddUntilStep("resume needs page two", () => requestedPages.SequenceEqual(new[] { 1, 2 }));
            AddAssert("pending restoration still reports the original target", () => overlay.CurrentOmsRoute.BrowserPage == 3 && Math.Abs(overlay.OmsScroll - readingPosition) < 1);
            AddStep("switch away before the restore completes", () => selector().Current.Value = OmsPlayMode.Bms14K);
            AddUntilStep("14K is current again", () => overlay.CurrentOmsRoute.BrowserKeys == 14);
            AddStep("return to 7K and allow all saved pages", () =>
            {
                while (requestedPages.TryDequeue(out _)) { }
                Volatile.Write(ref holdSecondPage, false);
                holdRestoredPage.SetResult();
                selector().Current.Value = OmsPlayMode.Bms7K;
            });
            AddUntilStep("exact restored scroll passes the first page extent", () => overlay.Cards.Count == 40 && Math.Abs(scroll().Current - readingPosition) < 1);
            AddAssert("resume replays only pages read before switching", () => requestedPages.SequenceEqual(new[] { 1, 2, 3 })
                && overlay.CurrentOmsRoute.BrowserPage == 3 && header.Query.Value == query);
            AddStep("move programmatically near the end of the restored list", () => scroll().ScrollTo(scroll().ScrollableExtent - 25, false));
            AddWaitStep("allow automatic pagination without user input", 3);
            AddAssert("programmatic scroll does not load an unread page", () => requestedPages.SequenceEqual(new[] { 1, 2, 3 }));
            AddStep("use the mouse wheel to continue reading", () =>
            {
                InputManager.MoveMouseTo(scroll().ScreenSpaceDrawQuad.Centre);
                InputManager.ScrollVerticalBy(-2);
            });
            AddUntilStep("user scrolling automatically loads page four", () => requestedPages.SequenceEqual(new[] { 1, 2, 3, 4 })
                && overlay.CurrentOmsRoute.BrowserPage == 4 && overlay.Cards.Count == 60);
        }

        [Test]
        public void TestFailedPaginationRequiresManualRetry()
        {
            bool pageFails = true;
            int requestsAfterFailure = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("fail second page", () => metadata.Response = async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                {
                    using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                    if (body.RootElement.GetProperty("pageRequest").GetProperty("page").GetInt32() == 2 && pageFails)
                        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                }
                return await defaultMetadata(request, token).ConfigureAwait(false);
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("second page failed", () => metadata.SearchRequests == 2);
            AddWaitStep("let failure render", 3);
            AddStep("record failed request count", () => requestsAfterFailure = metadata.SearchRequests);
            AddWaitStep("wait without clicking retry", 5);
            AddAssert("failure does not loop requests", () => metadata.SearchRequests, () => Is.EqualTo(requestsAfterFailure));
            AddStep("reveal pagination retry", () => overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollToEnd(false));
            AddWaitStep("allow retry button layout", 2);
            AddStep("retry second page manually", () =>
            {
                pageFails = false;
                click(overlay.ChildrenOfType<ShowMoreButton>().Single());
            });
            AddUntilStep("retry merges second chart", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
        }

        [Test]
        public void TestDeletedCompletedChartDoesNotSelectAnotherDifficulty()
        {
            BmsDownloadTask? task = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddStep("download package", () =>
            {
                var card = overlay.Cards.Single();
                task = manager.Download(card.Package, another_md5);
            });
            AddUntilStep("import finished", () => task!.Completion.IsCompleted);
            AddStep("delete target before opening", () =>
            {
                Guid id = task!.Progress.Imported!.First(b => b.Md5 == another_md5).BeatmapId;
                Game.Realm.Write(realm => realm.Find<BeatmapInfo>(id)!.BeatmapSet!.DeletePending = true);
                Game.PresentDownloadedBmsBeatmap(id);
            });
            AddWaitStep("allow navigation callback", 5);
            AddAssert("another difficulty was not selected", () => Game.Beatmap.Value.BeatmapInfo.MD5Hash != normal_md5);
            AddAssert("missing chart explains result", () => Game.Notifications.ChildrenOfType<SimpleNotification>().Any(n => n.Text.ToString().Contains("no longer available", StringComparison.OrdinalIgnoreCase)));
        }

        [Test]
        public void TestCancelAndRetryIconsKeepExactChartAndBackgroundCompletion()
        {
            TaskCompletionSource releasePackage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            BmsDownloadTask? cancelled = null;
            BmsDownloadTask? failed = null;
            BmsDownloadTask? retried = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("hold download response", () => packages.Response = async (_, token) =>
            {
                await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage()) };
            });
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package and charts loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddUntilStep("card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("select exact difficulty", () => overlay.Cards.Single().SelectChart(another_md5));
            AddStep("click download", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddUntilStep("download is cancellable", () => packages.Requests == 1 && overlay.Cards.Single().ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == "Cancel"));
            AddStep("click cancel", () =>
            {
                cancelled = manager.GetTask(overlay.Cards.Single().Package.Key);
                click(cardButton(overlay.Cards.Single(), "Cancel"));
            });
            AddUntilStep("task cancelled", () => cancelled!.Completion.IsCompleted);
            AddAssert("cancelled task never imported", () => cancelled!.Progress.State, () => Is.EqualTo(BmsDownloadState.Cancelled));
            AddUntilStep("cancelled card can retry", () => overlay.Cards.Single().ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == "Retry"));
            WeakReference<ProgressNotification>? oldNotification = null;
            AddUntilStep("cancelled progress is visible", () => Game.Notifications.AllNotifications.OfType<ProgressNotification>()
                .Any(n => n.State == ProgressNotificationState.Cancelled));
            AddStep("dismiss cancelled progress", () =>
            {
                var notification = Game.Notifications.AllNotifications.OfType<ProgressNotification>().Single(n => n.State == ProgressNotificationState.Cancelled);
                oldNotification = new WeakReference<ProgressNotification>(notification);
                notification.Close(false);
            });
            AddUntilStep("dismissed progress is released while the task can still be retried", () =>
            {
                GC.Collect();
                return !oldNotification!.TryGetTarget(out _);
            });
            AddStep("retry with server failure", () =>
            {
                packages.Response = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                click(cardButton(overlay.Cards.Single(), "Retry"));
            });
            AddUntilStep("retry creates a new task", () => (failed = manager.GetTask(overlay.Cards.Single().Package.Key)) != cancelled);
            AddUntilStep("retry reports server failure", () => failed!.Completion.IsCompleted);
            AddAssert("failed retry preserves requested difficulty", () => failed!.RequestedMd5 == another_md5 && failed.Progress.State == BmsDownloadState.Failed);
            AddUntilStep("failed card can retry", () => overlay.Cards.Single().ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == "Retry"));
            AddStep("retry held response again", () =>
            {
                packages.Response = async (_, token) =>
                {
                    await releasePackage.Task.WaitAsync(token).ConfigureAwait(false);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(createPackage()) };
                };
                click(cardButton(overlay.Cards.Single(), "Retry"));
            });
            AddUntilStep("new retry is downloading", () => (retried = manager.GetTask(overlay.Cards.Single().Package.Key)) != failed && retried!.Progress.State == BmsDownloadState.Downloading);
            AddStep("close page during retry", () => overlay.Hide());
            AddStep("finish retry in background", () => releasePackage.SetResult());
            AddUntilStep("background retry imported", () => retried!.Completion.IsCompleted);
            AddAssert("completed retry has exact requested chart", () => retried!.Progress.State == BmsDownloadState.Completed
                && retried.RequestedMd5 == another_md5 && retried.Progress.Imported!.Any(chart => chart.Md5 == another_md5));
            AddAssert("background retry leaves menu current", () => Game.ScreenStack.CurrentScreen is MainMenu);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestExpandedRowsRemainClickableAcrossCardsAndAtBottom(bool narrow)
        {
            BmsDownloadCard? first = null;
            BmsDownloadCard? last = null;
            Task? screenshot = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide long titles and multiple result rows", () =>
            {
                metadata.Response = (request, token) => request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal)
                    ? Task.FromResult(multiPackageResponse())
                    : defaultMetadata(request, token);
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = narrow ? 420 : 800;
                overlay.Show();
            });
            AddUntilStep("all packages loaded", () => overlay.Cards.Count == 12);
            AddUntilStep("result layout accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("click first card chart selector", () =>
            {
                first = overlay.Cards.First();
                last = overlay.Cards.Last();
                click(cardButton(first, "Charts"));
            });
            AddUntilStep("first chart list expands", () => first!.ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow expansion animation", 3);
            AddAssert("difficulty is over a later row of cards", () => overlay.Cards.Skip(1).Any(card => card.ScreenSpaceDrawQuad.Contains(
                first!.ChildrenOfType<BmsDownloadChartRow>().Single(row => row.Chart.Md5 == another_md5).ScreenSpaceDrawQuad.Centre)));
            AddStep("click row covering later card", () => click(first!.ChildrenOfType<BmsDownloadChartRow>().Single(row => row.Chart.Md5 == another_md5)));
            AddAssert("covered row selects its exact original chart", () => first!.SelectedMd5, () => Is.EqualTo(another_md5));
            AddAssert("later cards did not receive chart click", () => overlay.Cards.Skip(1).All(card => card.SelectedMd5 == normal_md5));
            AddStep("scroll to final package", () => overlay.ChildrenOfType<OverlayScrollContainer>().Single().ScrollToEnd(false));
            AddWaitStep("allow final card layout", 2);
            AddStep("click final chart selector", () => click(cardButton(last!, "Charts")));
            AddUntilStep("final chart list expands", () => last!.ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow final expansion animation", 3);
            AddAssert("final difficulty is inside visible browser", () =>
            {
                var row = last!.ChildrenOfType<BmsDownloadChartRow>().Single(row => row.Chart.Md5 == another_md5);
                var scroll = overlay.ChildrenOfType<OverlayScrollContainer>().Single();
                return row.ScreenSpaceDrawQuad.GetVertices().ToArray().All(vertex => scroll.ScreenSpaceDrawQuad.Contains(vertex));
            });
            AddStep("click final package difficulty", () => click(last!.ChildrenOfType<BmsDownloadChartRow>().Single(row => row.Chart.Md5 == another_md5)));
            AddAssert("final package selects exact chart", () => last!.SelectedMd5, () => Is.EqualTo(another_md5));
            AddAssert("long title did not hide download action", () => cardButton(last!, "Download").IsPresent && cardButton(last!, "Download").Enabled.Value);
            AddStep("click download beside long title", () => click(cardButton(last!, "Download")));
            AddUntilStep("long-title card downloads clicked chart", () => manager.GetTask(last!.Package.Key)?.Completion.IsCompleted == true);
            AddAssert("long-title card imports exact chart", () => manager.GetTask(last!.Package.Key)!.Progress.State == BmsDownloadState.Completed
                && manager.GetTask(last.Package.Key)!.RequestedMd5 == another_md5);
            AddStep("capture long-title result layout if requested", () => screenshot = captureScreenshot(narrow ? "-narrow" : "-multi-row"));
            AddUntilStep("layout screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface layout screenshot failure", () => screenshot!.GetAwaiter().GetResult());
        }

        [Test]
        public void TestBrowserVisualLayout()
        {
            Task? screenshot = null;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("use Chinese labels", () => Game.Dependencies.Get<FrameworkConfigManager>().SetValue(FrameworkSetting.Locale, "zh"));
            AddStep("open browser", () => overlay.Show());
            AddUntilStep("package and its charts loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddStep("expand package", () => overlay.Cards.Single().ToggleCharts());
            AddWaitStep("allow layout", 4);
            AddAssert("both original difficulties are available in expanded list", () => overlay.Cards.Single().ChildrenOfType<BmsDownloadChartRow>().Select(row => row.Chart.Md5),
                () => Is.EquivalentTo(new[] { normal_md5, another_md5 }));
            AddAssert("download icon remains available with chart list open", () => cardButton(overlay.Cards.Single(), "Download").IsPresent && cardButton(overlay.Cards.Single(), "Download").Enabled.Value);
            AddStep("capture browser if requested", () => screenshot = captureScreenshot());
            AddUntilStep("screenshot completes", () => screenshot!.IsCompleted);
            AddStep("surface screenshot failure", () => screenshot!.GetAwaiter().GetResult());
        }

        [TestCase(BmsDownloadSource.Ginger)]
        [TestCase(BmsDownloadSource.Konmai)]
        public void TestNativeCardMetadataSurvivesDifficultyAndDisplayChanges(BmsDownloadSource source)
        {
            BmsDownloadCard? card = null;
            string packageName = string.Empty;
            int searches = 0;
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("open source with normal cards", () =>
            {
                if (source == BmsDownloadSource.Konmai)
                    metadata.Response = (request, token) => request.RequestUri!.AbsolutePath.EndsWith("search", StringComparison.Ordinal)
                        ? Task.FromResult(json(JsonSerializer.Serialize(new
                        {
                            result = "success",
                            page = 1,
                            page_size = 20,
                            total_pages = 1,
                            total = 2,
                            data = new[]
                            {
                                new { md5 = normal_md5, chart_name = "[NORMAL]", title = "OMS Download Test", artist = "OMS", song_name = "Stable original song", song_url = "https://bms.alvorna.com/package.zip" },
                                new { md5 = another_md5, chart_name = "[ANOTHER]", title = "Another chart title", artist = "OMS / chart by B", song_name = "Stable original song", song_url = "https://bms.alvorna.com/package.zip" },
                            },
                        }))) : defaultMetadata(request, token);
                header.Source.Value = source;
                Game.BeatmapBrowserCardSize.Value = BeatmapCardSize.Normal;
                overlay.Show();
            });
            AddUntilStep("matching difficulties merged", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddUntilStep("card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("remember the stable original package", () =>
            {
                card = overlay.Cards.Single();
                packageName = card.Package.Name;
                searches = metadata.SearchRequests;
                card.SelectChart(another_md5);
            });
            AddAssert("chosen difficulty does not rename the package", () => card!.ChildrenOfType<SpriteText>().Any(text => text.Text.ToString() == packageName)
                && card!.SelectedMd5 == another_md5);
            AddAssert("card credits the selected chart", () => card!.ChildrenOfType<SpriteText>().Any(text => text.IsPresent && text.Text.ToString() == "OMS / chart by B")
                && card!.TooltipText.ToString().Contains("OMS / chart by B", StringComparison.Ordinal));
            AddAssert("normal card uses the native height and unscaled text", () => card!.Height == BeatmapCardNormal.HEIGHT && card.Scale == Vector2.One);
            AddAssert("matching chart count is independently visible", () => card!.ChildrenOfType<SpriteText>().Any(text => text.IsPresent && text.Text.ToString().Contains("2 matching charts", StringComparison.Ordinal)));
            AddStep("choose actual extra layout", () => header.ChildrenOfType<BeatmapListingCardSizeTabControl>().Single().Current.Value = BeatmapCardSize.Extra);
            AddUntilStep("extra card gains its own information space", () => card!.Height == BeatmapBrowserCard.EXTRA_HEIGHT
                && card!.ChildrenOfType<SpriteText>().Any(text => text.IsPresent && text.Text.ToString().Contains("[ANOTHER]", StringComparison.Ordinal)));
            AddAssert("actual extra body matches the card height", () => card!.ChildrenOfType<BeatmapCardContent>().Single().BodyHeight == BeatmapBrowserCard.EXTRA_HEIGHT);
            AddStep("expand the extra card through its native action", () => click(cardButton(card!, "Charts")));
            AddUntilStep("extra difficulty list is open", () => card!.ChildrenOfType<BeatmapCardContent>().Single().Expanded.Value);
            AddWaitStep("allow extra expansion geometry", 3);
            AddAssert("expanded rows begin below the real extra card body", () => card!.ChildrenOfType<BmsDownloadChartRow>().First().ScreenSpaceDrawQuad.TopLeft.Y
                >= card!.ScreenSpaceDrawQuad.BottomRight.Y);
            AddStep("close expanded chart list", () => card!.ToggleCharts());
            AddStep("use a narrow browser", () => { overlay.RelativeSizeAxes = Axes.Y; overlay.Width = 320; });
            AddWaitStep("allow bounded native layout", 2);
            AddAssert("narrow cards shrink their text area without scaling fonts", () => card!.Width < BeatmapCard.WIDTH && card.Scale == Vector2.One
                && card.ChildrenOfType<SpriteText>().Where(text => text.Text.ToString() == packageName).All(text => text.Font.Size == 18));
            AddAssert("display changes preserve query and selected original", () => metadata.SearchRequests == searches && card!.SelectedMd5 == another_md5);
            AddStep("restore desktop layout before download", () =>
            {
                overlay.RelativeSizeAxes = Axes.Both;
                overlay.Width = 0.85f;
                Game.BeatmapBrowserCardSize.Value = BeatmapCardSize.Normal;
            });
            AddWaitStep("allow restored layout", 2);
            AddStep("download selected original through its action", () => click(cardButton(card!, "Download")));
            AddUntilStep("selected original is available", () => manager.GetTask(card!.Package.Key)?.Progress.State == BmsDownloadState.Completed
                && card.ChildrenOfType<BeatmapDownloadCardButton>().Any(button => button.TooltipText.ToString() == "Open in song select"));
            AddAssert("availability keeps the original package and matching count", () => card!.ChildrenOfType<SpriteText>().Any(text => text.Text.ToString() == packageName)
                && card.ChildrenOfType<SpriteText>().Any(text => text.IsPresent && text.Text.ToString().Contains("2 matching charts", StringComparison.Ordinal))
                && manager.GetTask(card!.Package.Key)!.RequestedMd5 == another_md5);
            AddAssert("selected difficulty and footer do not overlap", () => card!.ChildrenOfType<SpriteText>().Single(text => text.Font.Size == 11
                && text.Text.ToString().Contains("[ANOTHER]", StringComparison.Ordinal)).ScreenSpaceDrawQuad.BottomRight.Y
                <= card.ChildrenOfType<SpriteText>().Single(text => text.Text.ToString().Contains("2 matching charts", StringComparison.Ordinal)).ScreenSpaceDrawQuad.TopLeft.Y);
        }

        [TestCase(OmsPlayMode.Bms7K)]
        [TestCase(OmsPlayMode.Pms9K)]
        public void TestMixedPackageDefaultsToMatchingChartWithoutReordering(OmsPlayMode mode)
        {
            const string pms_md5 = "cccccccccccccccccccccccccccccccc";
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide a mixed package with missing key counts", () => metadata.Response = (request, token) =>
                !request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal) ? defaultMetadata(request, token)
                : Task.FromResult(json(JsonSerializer.Serialize(new
                {
                    page = 1, pageSize = 20, pageCount = 1, total = 1,
                    data = new[]
                    {
                        new
                        {
                            id = 17, fileName = "Mixed.7z", downloadURL = "https://gingerrush.com/packages/song.7z",
                            songs = new[]
                            {
                                new { md5 = normal_md5, fileName = "first.bmson", mode = "" },
                                new { md5 = another_md5, fileName = "unknown.bme", mode = "" },
                                new { md5 = pms_md5, fileName = "hyper.pms", mode = "" },
                            },
                        },
                    },
                }))));
            AddStep("open 7K", () => overlay.Show());
            AddUntilStep("7K results", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            if (mode == OmsPlayMode.Pms9K)
            {
                AddStep("switch to PMS", () => click(header.ChildrenOfType<FilterTabItem<OmsPlayMode>>().Single(tab => tab.Value == mode)));
                AddUntilStep("PMS results", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 3);
            }

            AddAssert("first source row stays first", () => overlay.Cards.Single().Package.Charts[0].Md5, () => Is.EqualTo(normal_md5));
            AddAssert("prefer known layout, otherwise allow unknown keys", () => overlay.Cards.Single().SelectedMd5,
                () => Is.EqualTo(mode == OmsPlayMode.Pms9K ? pms_md5 : another_md5));
            AddAssert("download offered immediately", () => cardButton(overlay.Cards.Single(), "Download").Enabled.Value);
            AddStep("explicitly select unsupported original", () => overlay.Cards.Single().SelectChart(normal_md5));
            AddAssert("explicit choice is respected", () => overlay.Cards.Single().SelectedMd5, () => Is.EqualTo(normal_md5));
            AddAssert("unsupported choice cannot download", () => !cardButton(overlay.Cards.Single(), "Download").Enabled.Value);
        }

        [Test]
        public void TestSameNameAndLevelCanBeDistinguishedBeforeSelection()
        {
            const string easier = "cccccccccccccccccccccccccccccccc";
            BmsDownloadChartRow row(string md5) => overlay.Cards.Single().ChildrenOfType<BmsDownloadChartRow>().Single(item => item.Chart.Md5 == md5);
            string label(string md5) => row(md5).ChildrenOfType<TruncatingSpriteText>().Single().Text.ToString();

            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("provide two indistinguishable HYPER charts and one lower level", () =>
            {
                metadata.Response = (request, token) =>
                {
                    if (!request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
                        return defaultMetadata(request, token);

                    var songs = new[] { normal_md5, another_md5, easier }.Select(md5 => new
                    {
                        md5, fileName = "", title = "Song [HYPER]", mode = "BEAT_7K", playLevel = md5 == easier ? "8" : "10",
                    });
                    return Task.FromResult(json(JsonSerializer.Serialize(new
                    {
                        page = 1, pageSize = 20, pageCount = 1, total = 1,
                        data = new[] { new { id = 17, fileName = "Song.7z", downloadURL = "https://gingerrush.com/packages/song.7z", songs } },
                    })));
                };
                overlay.RelativeSizeAxes = Axes.Y;
                overlay.Width = 420;
                overlay.Show();
            });
            AddUntilStep("three charts available", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 3 && !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("show charts", () => click(cardButton(overlay.Cards.Single(), "Charts")));
            AddUntilStep("all rows visible", () => row(easier).IsPresent);
            AddAssert("duplicate labels carry their own short MD5", () => label(normal_md5).Contains(normal_md5[..8], StringComparison.Ordinal)
                && label(another_md5).Contains(another_md5[..8], StringComparison.Ordinal));
            AddAssert("no extra text on a distinct level", () => !label(easier).Contains(easier[..8], StringComparison.Ordinal));
            AddAssert("the tooltip has the full digest", () => row(another_md5).TooltipText.ToString().Contains(another_md5, StringComparison.Ordinal));
            AddStep("choose the second chart", () => click(row(another_md5)));
            AddUntilStep("the exact chart is selected", () => overlay.Cards.Single().SelectedMd5 == another_md5);
            AddStep("close the chart list", () => overlay.Cards.Single().ToggleCharts());
            AddAssert("collapsed card identifies the selected HYPER", () => summaryIncludes(another_md5[..8]));
            AddStep("select distinct level", () => overlay.Cards.Single().SelectChart(easier));
            AddAssert("the unique HYPER needs only its name and level", () => summaryIncludes("Song [HYPER]") && !summaryIncludes(easier[..8]));

            bool summaryIncludes(string value)
            {
                var card = overlay.Cards.Single();
                return card.ChildrenOfType<TruncatingSpriteText>().Any(text => text.IsPresent
                    && text.ScreenSpaceDrawQuad.BottomRight.Y <= card.ScreenSpaceDrawQuad.BottomRight.Y
                    && text.Text.ToString().Contains(value, StringComparison.Ordinal));
            }
        }

        [TestCase(".bmson", "BEAT_7K")]
        [TestCase(".bme", "BEAT_10K")]
        [TestCase(".bme", "KEYBOARD_24K")]
        [TestCase(".bme", "KEYBOARD_24K_DOUBLE")]
        public void TestKnownUnsupportedChartExplainsAvailability(string extension, string mode)
        {
            AddUntilStep("browser loaded", () => overlay.IsLoaded);
            AddStep("make the unsupported difficulty available through exact MD5 lookup", () => metadata.Response = (request, token) =>
                request.RequestUri!.AbsolutePath.Contains("files/package/", StringComparison.Ordinal)
                    ? Task.FromResult(gingerResolvedPackage(extension, mode)) : defaultMetadata(request, token));
            AddStep("find the unsupported difficulty by its MD5", () => overlay.ShowOmsPage(overlay.CurrentOmsRoute with { Query = normal_md5 }));
            AddUntilStep("package loaded", () => overlay.Cards.SingleOrDefault()?.Package.Charts.Count == 2);
            AddAssert("unsupported difficulty cannot download", () => !cardButton(overlay.Cards.Single(), "Download").Enabled.Value);
            AddAssert("unsupported reason is visible", () => overlay.Cards.Single().ChildrenOfType<OsuSpriteText>().Any(t => t.Text.ToString().Contains("not supported", StringComparison.OrdinalIgnoreCase)));
            AddUntilStep("unsupported card accepts input", () => !overlay.ChildrenOfType<LoadingLayer>().Single().IsPresent);
            AddStep("click unsupported download icon", () => click(cardButton(overlay.Cards.Single(), "Download")));
            AddAssert("unsupported action fetched no package", () => packages.Requests, () => Is.Zero);
            AddStep("select supported difficulty", () => overlay.Cards.Single().SelectChart(another_md5));
            AddAssert("supported difficulty can download", () => cardButton(overlay.Cards.Single(), "Download").Enabled.Value);
            AddAssert("no package fetched for unsupported chart", () => packages.Requests, () => Is.Zero);
        }

        private static BeatmapDownloadCardButton cardButton(BmsDownloadCard card, string tooltip) =>
            card.ChildrenOfType<BeatmapDownloadCardButton>().Single(button => button.TooltipText.ToString() == tooltip);

        private bool hasVisibleFallbackText(string text) => overlay.ChildrenOfType<OsuSpriteText>().Any(sprite => sprite.IsPresent && sprite.Text.ToString().Contains(text, StringComparison.Ordinal));

        private bool hasVisibleLocalisedText(string text) => overlay.ChildrenOfType<OsuSpriteText>().Any(sprite => sprite.IsPresent
            && Game.Dependencies.Get<LocalisationManager>().GetLocalisedString(sprite.Text).Contains(text, StringComparison.Ordinal));

        private void click(Drawable drawable)
        {
            InputManager.MoveMouseTo(drawable);
            InputManager.Click(MouseButton.Left);
        }

        private async Task captureScreenshot(string suffix = "")
        {
            string? path = Environment.GetEnvironmentVariable("OMS_BMS_DOWNLOAD_SCREENSHOT");
            if (string.IsNullOrEmpty(path) || host is HeadlessGameHost)
                return;
            if (suffix.Length != 0)
                path = Path.Combine(Path.GetDirectoryName(path)!, Path.GetFileNameWithoutExtension(path) + suffix + Path.GetExtension(path));
            using Image<Rgba32>? pixels = await host.TakeScreenshotAsync().ConfigureAwait(false);
            Assert.That(pixels, Is.Not.Null);
            await pixels!.SaveAsPngAsync(path).ConfigureAwait(false);
        }

        private static async Task<HttpResponseMessage> defaultMetadata(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal))
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                return gingerResponse(body.RootElement.GetProperty("pageRequest").GetProperty("page").GetInt32());
            }
            if (request.RequestUri.AbsolutePath.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal))
                return json("[]");
            if (request.RequestUri.AbsolutePath.EndsWith("tables", StringComparison.Ordinal))
                return json("{\"result\":\"success\",\"tables\":[]}");
            return json(JsonSerializer.Serialize(new
            {
                result = "success",
                page = 1,
                page_size = 20,
                total_pages = 1,
                total = 1,
                data = new[] { new { md5 = normal_md5, chart_name = "Unhosted chart", title = "Unhosted chart", artist = "OMS", song_name = "Song", song_url = (string?)null } }
            }));
        }

        private static string tableId(BmsDownloadSource source) => source == BmsDownloadSource.Ginger ? "1" : "https://table.example/original";

        private static async Task<HttpResponseMessage> tableMetadata(HttpRequestMessage request, CancellationToken token)
        {
            string path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("selectHeaderListWithFullInfo", StringComparison.Ordinal))
                return json("[{\"id\":1,\"name\":\"Test Table\",\"originalURL\":\"\"},{\"id\":2,\"name\":\"Other Table\",\"originalURL\":\"\"}]");
            if (path.Contains("selectOneHeader/", StringComparison.Ordinal))
            {
                bool other = path.EndsWith("/2", StringComparison.Ordinal);
                return json(JsonSerializer.Serialize(new { id = other ? 2 : 1, symbol = other ? "◇" : "★", levelOrders = other ? "Other" : "2,1,?" }));
            }
            if (path.EndsWith("selectDataList", StringComparison.Ordinal))
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                return gingerTableData(body.RootElement.GetProperty("headerID").GetInt32());
            }
            if (path.Contains("files/package/", StringComparison.Ordinal))
                return gingerResolvedPackage();
            if (path.EndsWith("/tables", StringComparison.Ordinal))
                return json(JsonSerializer.Serialize(new
                {
                    result = "success",
                    tables = new[] { new { diff_table_name = "Test Table", diff_table_url = tableId(BmsDownloadSource.Konmai), diff_table_full_local_url = "https://bms.alvorna.com/tables/test/header.json" } },
                }));
            if (path.EndsWith("header.json", StringComparison.Ordinal))
                return json("{\"symbol\":\"★\",\"level_order\":[2,1,\"?\"],\"data_url\":\"body.json\"}");
            if (path.EndsWith("body.json", StringComparison.Ordinal))
                return json(JsonSerializer.Serialize(tableEntries(1)));
            if (path.EndsWith("/hash", StringComparison.Ordinal))
            {
                bool another = request.RequestUri.Query.Contains(another_md5, StringComparison.Ordinal);
                return json(JsonSerializer.Serialize(new
                {
                    result = "success",
                    data = new
                    {
                        md5 = another ? another_md5 : normal_md5,
                        chart_name = another ? "OMS Download Test [ANOTHER]" : "OMS Download Test [NORMAL]",
                        title = "OMS Download Test",
                        artist = "OMS",
                        song_name = "OMS Download Test",
                        song_url = "https://bms.alvorna.com/bms/zipped/test.7z",
                    },
                }));
            }
            return await defaultMetadata(request, token).ConfigureAwait(false);
        }

        private static HttpResponseMessage gingerResolvedPackage(string extension = ".bme", string mode = "BEAT_7K") => json(JsonSerializer.Serialize(new
        {
            id = 17,
            fileName = "OMS Download Test.7z",
            downloadURL = "https://gingerrush.com/packages/song.7z",
            fileSize = createPackage().Length,
            songs = new[]
            {
                new { md5 = normal_md5, fileName = "normal" + extension, title = "OMS Download Test", artist = "OMS", subTitle = "[NORMAL]", mode, playLevel = "3" },
                new { md5 = another_md5, fileName = "another.bme", title = "OMS Download Test", artist = "OMS", subTitle = "[ANOTHER]", mode = "BEAT_7K", playLevel = "7" },
            },
        }));

        private static HttpResponseMessage gingerTableData(int table) => json(JsonSerializer.Serialize(new
        {
            page = 1,
            pageSize = 100,
            pageCount = 1,
            total = table == 1 ? 4 : 1,
            data = tableEntries(table),
        }));

        private static object[] tableEntries(int table) => table == 1
            ? new object[]
            {
                new { headerID = 1, md5 = normal_md5, level = "1", title = "OMS Download Test", artist = "OMS" },
                new { headerID = 1, md5 = another_md5, level = "2", title = "OMS Download Test", artist = "OMS" },
                new { headerID = 1, md5 = normal_md5, level = "?", title = "OMS Download Test", artist = "OMS" },
                new { headerID = 1, md5 = normal_md5, level = "", title = "OMS Download Test", artist = "OMS" },
            }
            : new object[] { new { headerID = 2, md5 = normal_md5, level = "Other", title = "OMS Download Test", artist = "OMS" } };

        private static HttpResponseMessage gingerResponse(int page, string extension = ".bme", string mode = "BEAT_7K") => json(JsonSerializer.Serialize(new
        {
            page,
            pageSize = 20,
            pageCount = 2,
            total = 21,
            data = new[]
            {
                new
                {
                    id = 17, fileName = "OMS Download Test.7z", downloadURL = "https://gingerrush.com/packages/song.7z", fileSize = createPackage().Length,
                    songs = new[] { new { md5 = page == 1 ? normal_md5 : another_md5, fileName = page == 1 ? "normal" + extension : "another.bme", title = "OMS Download Test", artist = page == 1 ? "OMS" : "OMS / chart by B", subTitle = page == 1 ? "[NORMAL]" : "[ANOTHER]", mode = page == 1 ? mode : "BEAT_7K", playLevel = page == 1 ? "3" : "7" } }
                }
            }
        }));

        private static HttpResponseMessage multiPackageResponse() => json(JsonSerializer.Serialize(new
        {
            page = 1,
            pageSize = 20,
            pageCount = 1,
            total = 12,
            data = Enumerable.Range(1, 12).Select(index => new
            {
                id = index,
                fileName = "很长的原始歌曲标题 Long original song title with extra information " + index + ".7z",
                downloadURL = "https://gingerrush.com/packages/song-" + index + ".7z",
                fileSize = createPackage().Length,
                songs = new[]
                {
                    new { md5 = normal_md5, fileName = "normal.bme", title = "很长的歌曲标题 Long original song title with extra information", artist = "很长的作者名字 Long original artist name", subTitle = "[NORMAL with a long original difficulty label]", mode = "BEAT_7K", playLevel = "3" },
                    new { md5 = another_md5, fileName = "another.bme", title = "很长的歌曲标题 Long original song title with extra information", artist = "很长的作者名字 Long original artist name", subTitle = "[ANOTHER with a long original difficulty label]", mode = "BEAT_7K", playLevel = "7" },
                },
            }).ToArray(),
        }));

        private static HttpResponseMessage json(string body) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        private static byte[] createPackage()
        {
            using var stream = new MemoryStream();
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                write("Song/normal.bme", normal_chart);
                write("Song/another.bme", another_chart);
                void write(string name, string text)
                {
                    using var output = archive.CreateEntry(name).Open();
                    output.Write(Encoding.UTF8.GetBytes(text));
                }
            }
            return stream.ToArray();
        }

        private static string hash(string text) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

        private partial class DownloadGame : TestOsuGame
        {
            private readonly StubHandler metadata;
            private readonly StubHandler packages;
            public BmsDownloadManager Manager { get; private set; } = null!;
            public override bool BmsDownloadsEnabled => true;

            public DownloadGame(Storage storage, IAPIProvider api, StubHandler metadata, StubHandler packages)
                : base(storage, api)
            {
                this.metadata = metadata;
                this.packages = packages;
            }

            protected override BmsDownloadManager CreateBmsDownloadManager() => Manager = new BmsDownloadManager(Storage,
                new BmsDownloadImporter(Storage, ClientRealm), new BmsDownloadClient(new HttpClient(metadata)), new HttpClient(packages));

            protected override IEnumerable<ICustomBeatmapLoader> CreateCustomBeatmapLoaders() => new[] { new BmsBeatmapLoader() };
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private int requests;
            private int searchRequests;
            public int Requests => Volatile.Read(ref requests);
            public int SearchRequests => Volatile.Read(ref searchRequests);
            public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Response { get; set; }

            public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> response) => Response = response;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Interlocked.Increment(ref requests);
                if (request.RequestUri!.AbsolutePath.EndsWith("selectList", StringComparison.Ordinal) || request.RequestUri.AbsolutePath.EndsWith("search", StringComparison.Ordinal))
                    Interlocked.Increment(ref searchRequests);
                return Response(request, cancellationToken);
            }
        }
    }
}
