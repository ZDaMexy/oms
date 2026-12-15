// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.Settings;
using osu.Game.Overlays.Settings.Sections.Maintenance;

namespace osu.Game.Tests.Visual.Settings
{
    [HeadlessTest]
    public partial class TestSceneExternalLibrarySettings : OsuTestScene
    {
        protected override bool UseFreshStoragePerRun => true;

        private ExternalLibrarySettings settings = null!;
        private Notification? posted;

        [Test]
        public void TestFailedRemovalKeepsTheRowUntilRetry()
        {
            AddStep("open library settings", () =>
            {
                string folder = LocalStorage.GetFullPath("songs");
                Directory.CreateDirectory(folder);
                var config = new ExternalLibraryConfig(LocalStorage);
                config.AddRoot(folder, ExternalLibraryRootType.Mania);
                showSettings(config);
            });

            AddUntilStep("registered folder visible", () => settings.ChildrenOfType<DangerousSettingsButtonV2>().Count() == 1);
            AddStep("remove with locked file", () =>
            {
                using (File.Open(LocalStorage.GetFullPath("library-roots.json"), FileMode.Open, FileAccess.Read, FileShare.Read))
                    settings.ChildrenOfType<DangerousSettingsButtonV2>().Single().TriggerClick();
            });

            AddUntilStep("save error shown", () => posted is SimpleErrorNotification && posted.Text.Equals(ExternalLibrarySettingsStrings.LibraryConfigWriteFailed));
            AddAssert("folder remains registered", () => new ExternalLibraryConfig(LocalStorage).Roots.Count == 1);
            AddStep("retry removal", () => settings.ChildrenOfType<DangerousSettingsButtonV2>().Single().TriggerClick());
            AddUntilStep("row removed", () => !settings.ChildrenOfType<DangerousSettingsButtonV2>().Any());
            AddAssert("removal persisted", () => new ExternalLibraryConfig(LocalStorage).Roots.Count == 0);
        }

        [Test]
        public void TestUnreadableListShowsRecoveryInstructions()
        {
            AddStep("open settings with truncated list", () =>
            {
                File.WriteAllText(LocalStorage.GetFullPath("library-roots.json"), "[");
                showSettings(new ExternalLibraryConfig(LocalStorage));
            });

            AddUntilStep("recovery note shown", () => settings.ChildrenOfType<SettingsNote>().Any(n => n.Current.Value?.Text.Equals(ExternalLibrarySettingsStrings.LibraryConfigUnreadable) == true));
            AddAssert("no edit actions", () => !settings.ChildrenOfType<SettingsButtonV2>().Any());
        }

        [Test]
        public void TestScanShowsCurrentFolderAndOffersLogOnlyOnFailure()
        {
            var pending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            bool retry = false;
            SettingsButtonV2 button() => settings.ChildrenOfType<SettingsButtonV2>().Single(b => b.Text == ExternalLibrarySettingsStrings.ScanExternalLibrariesIncremental);
            ProgressNotification progress() => (ProgressNotification)posted!;

            AddStep("open two folders", () =>
            {
                string root = LocalStorage.GetFullPath("library");
                foreach (string name in new[] { "one", "two" })
                {
                    Directory.CreateDirectory(Path.Combine(root, name));
                    File.WriteAllText(Path.Combine(root, name, "chart.bms"), string.Empty);
                }

                var config = new ExternalLibraryConfig(LocalStorage);
                config.AddRoot(root, ExternalLibraryRootType.BMS);
                showSettings(config, new ExternalLibraryScanner(config)
                {
                    BmsDirectoryImporter = (dir, _, token) => !retry && Path.GetFileName(dir) == "two" ? pending.Task.WaitAsync(token) : Task.CompletedTask,
                });
            });
            AddUntilStep("ready to scan", () => settings.IsLoaded && button().IsLoaded);
            AddStep("start incremental scan", () => button().TriggerClick());
            AddUntilStep("current directory, not previous", () => !button().Enabled.Value && progress().Progress == 2f / 3
                && progress().Text == ExternalLibrarySettingsStrings.ScanningDirectoryProgress("library", 1, 1, "two", 3, 3, 1, 0, 0));
            AddStep("cancel from progress bar", () => progress().Close(false));
            AddUntilStep("can rescan after cancellation", () => button().Enabled.Value && progress().State == ProgressNotificationState.Cancelled && progress().CompletionClickAction == null);
            AddStep("start again", () => button().TriggerClick());
            AddUntilStep("second folder pending again", () => progress().Ongoing && progress().Progress == 2f / 3);
            AddStep("fail second folder", () => pending.SetException(new IOException("test read failure")));
            AddUntilStep("log available after error", () => button().Enabled.Value && progress().State == ProgressNotificationState.Completed
                && progress().CompletionClickAction != null && progress().CompletionText.ToString().Contains(ExternalLibrarySettingsStrings.LocateScanLog("two").ToString(), StringComparison.Ordinal));
            AddStep("retry after repair", () =>
            {
                retry = true;
                button().TriggerClick();
            });
            AddUntilStep("clean scan has no log action", () => button().Enabled.Value && progress().State == ProgressNotificationState.Completed
                && progress().CompletionText == ExternalLibrarySettingsStrings.ScanComplete(2, 0, 0) && progress().CompletionClickAction == null);
        }

        private void showSettings(ExternalLibraryConfig config, ExternalLibraryScanner? scanner = null)
        {
            posted = null;
            var notifications = new Mock<INotificationOverlay>();
            var container = new DependencyProvidingContainer
            {
                RelativeSizeAxes = Axes.Both,
                CachedDependencies = new (Type, object)[]
                {
                    (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Purple)),
                    (typeof(ExternalLibraryConfig), config),
                    (typeof(ExternalLibraryScanner), scanner ?? new ExternalLibraryScanner(config)),
                    (typeof(INotificationOverlay), notifications.Object),
                },
                Child = settings = new ExternalLibrarySettings(),
            };
            notifications.Setup(n => n.Post(It.IsAny<Notification>())).Callback<Notification>(n =>
            {
                posted = n;
                if (n is ProgressNotification)
                    container.Add(n);
            });
            Child = container;
        }
    }
}
