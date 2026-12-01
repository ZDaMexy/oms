// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using osu.Framework.Graphics.Containers;
using osu.Game.Online.IR;

namespace osu.Game.Overlays
{
    public partial class ManiaDownloadOverlay : IOmsPageOverlay
    {
        private OmsPageRoute? browserResultsRoute;
        private float browserRestoreScroll;
        private int browserRestorePage;
        private bool awaitingUserScrollAfterRestore;

        private bool browserRestorePending => browserRestorePage > 0 || browserRestoreScroll != 0;

        public OmsPageRoute CurrentOmsRoute => searchRoute with { BrowserPage = Math.Max(browserRestorePage, loadedPages) };

        private OmsPageRoute searchRoute => new OmsPageRoute
        {
            Kind = OmsPageKind.Library,
            Ruleset = "mania",
            Query = Header.Query.Value,
            BrowserKeys = Header.Keys.Value,
            BrowserStars = (int)Header.Stars.Value,
            BrowserCategory = Header.Category.Value,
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
            if (route.Kind != OmsPageKind.Library || route.Ruleset != "mania")
                throw new ArgumentException("The mania browser requires a mania library route.", nameof(route));
            browserRestorePage = restore ? route.BrowserPage : 0;
            route = route with { BrowserPage = 0 };
            browserRestoreScroll = scroll;
            if (restore && route == browserResultsRoute && route == searchRoute && loadedPages >= browserRestorePage && cards.Count > 0)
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
            loadedPages = 0;
            searching = true;
            more.Alpha = 0;
            status.Text = string.Empty;
            openingSearch = true;
            Header.Query.Value = route.Query;
            Header.Keys.Value = route.BrowserKeys;
            Header.Stars.Value = (ManiaDownloadHeader.StarRange)route.BrowserStars;
            Header.Category.Value = route.BrowserCategory;
            Show();
            openingSearch = false;
            search(true);
        }

        private void restoreBrowserReadingPosition()
        {
            if (loadedPages < browserRestorePage && hasMore)
            {
                search(reset: false);
                return;
            }

            int requestRevision = revision;
            ScheduleAfterChildren(() =>
            {
                if (State.Value != Visibility.Visible || revision != requestRevision)
                    return;

                awaitingUserScrollAfterRestore = browserRestorePending;
                ScrollFlow.ScrollTo(browserRestoreScroll, false);
                browserRestoreScroll = 0;
                browserRestorePage = 0;
            });
        }
    }
}
