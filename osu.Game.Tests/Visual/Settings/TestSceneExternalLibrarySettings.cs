// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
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

        private void showSettings(ExternalLibraryConfig config)
        {
            posted = null;
            var notifications = new Mock<INotificationOverlay>();
            notifications.Setup(n => n.Post(It.IsAny<Notification>())).Callback<Notification>(n => posted = n);
            Child = new DependencyProvidingContainer
            {
                RelativeSizeAxes = Axes.Both,
                CachedDependencies = new (Type, object)[]
                {
                    (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Purple)),
                    (typeof(ExternalLibraryConfig), config),
                    (typeof(ExternalLibraryScanner), new ExternalLibraryScanner(config)),
                    (typeof(INotificationOverlay), notifications.Object),
                },
                Child = settings = new ExternalLibrarySettings(),
            };
        }
    }
}
