// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Linq;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Online.Bms;
using osu.Game.Online.IR;
using osu.Game.Rulesets;

namespace osu.Game.Overlays
{
    public partial class BmsDownloadOverlay : IOmsPageOverlay
    {
        private OmsPageRoute? browserResultsRoute;
        private OmsPageRoute? pendingBrowserFilters;
        private float browserRestoreScroll;
        private int browserRestorePage;
        private bool awaitingUserScrollAfterRestore;
        private int browserKeys = 7;

        private bool browserRestorePending => browserRestorePage > 0 || browserRestoreScroll != 0;

        public OmsPageRoute CurrentOmsRoute => searchRoute with { BrowserPage = Math.Max(browserRestorePage, page) };

        private OmsPageRoute searchRoute => pendingBrowserFilters ?? new OmsPageRoute
        {
            Kind = OmsPageKind.Library,
            Ruleset = "bms",
            Sources = Header.Source.Value == BmsDownloadSource.Konmai ? "alvorna" : "ginger",
            Query = Header.Query.Value,
            BrowserKeys = browserKeys,
            BrowserTable = Header.Table.Value.Length == 0 ? null : Header.Table.Value,
            BrowserLevel = Header.Level.Value.Value,
        };

        public float OmsScroll
        {
            get => browserRestorePending ? browserRestoreScroll : (float)ScrollFlow.Current;
            set => ScrollFlow.ScrollTo(value, false);
        }

        public void ShowOmsPage(OmsPageRoute route) => showBrowserRoute(route, false, 0);
        public void RestoreOmsPage(OmsPageRoute route, float scroll) => showBrowserRoute(route, true, scroll);

        private void showBrowserRoute(OmsPageRoute route, bool restore, float scroll)
        {
            if (route.Kind != OmsPageKind.Library || route.Ruleset != "bms")
                throw new ArgumentException("The BMS browser requires a BMS library route.", nameof(route));
            browserRestorePage = restore ? route.BrowserPage : 0;
            route = route with
            {
                BrowserPage = 0,
                Sources = route.Sources == "alvorna" ? "alvorna" : "ginger",
                BrowserKeys = OmsPlayModeExtensions.FromBmsKeyCount(route.BrowserKeys) == null
                    ? game.BeatmapBrowserMode.Value.GetKeyCount() ?? browserKeys
                    : route.BrowserKeys,
            };
            browserRestoreScroll = scroll;
            if (restore && route == browserResultsRoute && route == searchRoute && page >= browserRestorePage && cards.Count > 0)
            {
                Show();
                restoreBrowserReadingPosition();
                return;
            }

            debounce?.Cancel();
            queryCancellation?.Cancel();
            revision++;
            results.Clear();
            cards.Clear();
            browserResultsRoute = null;
            page = 0;
            searching = true;
            more.Alpha = 0;
            status.Text = string.Empty;
            openingSearch = true;
            pendingBrowserFilters = route.BrowserTable != null ? route : null;
            browserKeys = route.BrowserKeys;
            Header.Source.Value = route.Sources == "alvorna" ? BmsDownloadSource.Konmai : BmsDownloadSource.Ginger;
            Header.Query.Value = route.Query;
            Header.Table.Value = string.Empty;
            Header.ClearLevels();
            bool alreadyVisible = State.Value == Visibility.Visible;
            Show();
            if (alreadyVisible)
                game.NotifyBeatmapBrowserShown(CurrentOmsRoute);
            openingSearch = false;
            if (pendingBrowserFilters == null) search(true);
            // The source's table catalogue is loaded by Show; its levels must exist before restoring a level.
            else if (Header.HasTable(route.BrowserTable!)) restoreBrowserTable();
        }

        private void restoreBrowserTable()
        {
            if (pendingBrowserFilters is not { } requested) return;
            openingSearch = true;
            bool selected = Header.SelectTable(requested.BrowserTable!);
            openingSearch = false;
            if (!selected)
            {
                showMissingFilter(BmsDownloadStrings.MissingTable);
                return;
            }
            if (requested.BrowserLevel == null)
            {
                pendingBrowserFilters = null;
                search(true);
            }
            else if (tableData != null) restoreBrowserLevel();
        }

        private void restoreBrowserLevel()
        {
            if (pendingBrowserFilters is not { } requested || tableData == null) return;
            if (!tableData.Levels.Contains(requested.BrowserLevel!))
            {
                showMissingFilter(BmsDownloadStrings.MissingLevel);
                return;
            }
            openingSearch = true;
            Header.Level.Value = new BmsDownloadHeader.TableLevel(requested.BrowserLevel);
            openingSearch = false;
            pendingBrowserFilters = null;
            search(true);
        }

        private void showMissingFilter(LocalisableString message)
        {
            searching = false;
            Loading.Hide();
            status.Text = message;
            more.IsLoading = false;
            more.Alpha = 1;
            more.Text = BmsDownloadStrings.ClearMissingFilter;
            // The selectors still contain the query and any table that was successfully restored.
            more.Action = queueSearch;
        }

        private void restoreBrowserReadingPosition()
        {
            if (page < browserRestorePage && page < totalPages)
            {
                search(reset: false);
                return;
            }

            int requestRevision = revision;
            ScheduleAfterChildren(() =>
            {
                if (State.Value != Visibility.Visible || revision != requestRevision)
                    return;

                // A programmatic scroll to the restored position must not load another source page.
                awaitingUserScrollAfterRestore = browserRestorePending;
                ScrollFlow.ScrollTo(browserRestoreScroll, false);
                browserRestoreScroll = 0;
                browserRestorePage = 0;
            });
        }
    }
}
