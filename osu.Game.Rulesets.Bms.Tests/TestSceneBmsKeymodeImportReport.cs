// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Overlays.Notifications;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsKeymodeImportReport : ScreenTestScene
    {
        [Test]
        public void TestReportOpensOnDemandAndRetainsOnlyReferencedSources()
        {
            var posts = new List<Notification>();
            var original = new Source();
            var duplicate = new Source();
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int chosen = 0;
            var entries = Enumerable.Range(1, 5).Select(i => new BmsKeymodeReportEntry("song",
                new BmsKeymodeIssue($"{i}.bms", $"{i}", new[] { BmsKeymode.Key5K, BmsKeymode.Key7K }), (mode, _) =>
                {
                    if (mode == BmsKeymode.Key7K)
                        chosen = i;
                    return release.Task;
                })).ToArray();
            BmsKeymodeImportReports reports = null!;

            AddStep("collect batch and its duplicate", () =>
            {
                reports = new BmsKeymodeImportReports(action => Schedule(action), posts.Add, DialogOverlay.Push);
                reports.Add(entries, original);
                reports.Add(entries, duplicate);
            });
            AddUntilStep("one notification without a modal", () => posts.Count == 1 && DialogOverlay.CurrentDialog == null);
            AddAssert("duplicate extraction released", () => duplicate.Disposed && !original.Disposed);
            AddStep("open report", () => posts[0].Activated!());
            AddUntilStep("first page loaded", () => DialogOverlay.CurrentDialog?.IsLoaded == true);
            AddStep("close without selecting chart", () => DialogOverlay.CurrentDialog.PerformOkAction());
            AddUntilStep("no dialog or retry", () => DialogOverlay.CurrentDialog == null && chosen == 0);
            openLastChart();
            AddStep("cancel key mode", () => DialogOverlay.CurrentDialog.PerformOkAction());
            AddUntilStep("report still accessible from notification", () => DialogOverlay.CurrentDialog == null && !posts[0].WasClosed && chosen == 0);
            openLastChart();
            AddStep("choose 7K", () => DialogOverlay.CurrentDialog.Buttons.ElementAt(1).TriggerClick());
            AddUntilStep("only fifth chart retried", () => chosen == 5);
            AddStep("dismiss while reading", () => posts[0].Close(false));
            AddAssert("active reader still owns extraction", () => !original.Disposed);
            AddStep("finish retry", () => release.SetResult());
            AddUntilStep("extraction released after last reader", () => original.Disposed);
            AddStep("dispose report", () => reports.Dispose());

            void openLastChart()
            {
                AddStep("reopen report", () => posts[0].Activated!());
                AddUntilStep("first page ready", () => DialogOverlay.CurrentDialog?.IsLoaded == true);
                AddStep("next page", () => DialogOverlay.CurrentDialog.Buttons.ElementAt(4).TriggerClick());
                AddUntilStep("last page ready", () => DialogOverlay.CurrentDialog?.IsLoaded == true && DialogOverlay.CurrentDialog.Buttons.Count() == 3);
                AddStep("open fifth chart", () => DialogOverlay.CurrentDialog.Buttons.First().TriggerClick());
                AddUntilStep("correction dialog ready", () => DialogOverlay.CurrentDialog is BmsKeymodeCorrectionDialog { IsLoaded: true });
            }
        }

        private sealed class Source : IDisposable
        {
            public volatile bool Disposed;
            public void Dispose() => Disposed = true;
        }
    }
}
