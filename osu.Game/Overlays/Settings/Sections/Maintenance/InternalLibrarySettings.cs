// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Graphics;
using osu.Game.Localisation;

namespace osu.Game.Overlays.Settings.Sections.Maintenance
{
    public partial class InternalLibrarySettings : SettingsSubsection
    {
        protected override LocalisableString Header => ExternalLibrarySettingsStrings.InternalLibraryHeader;

        [Resolved(CanBeNull = true)]
        private ManagedLibraryScanner? managedLibraryScanner { get; set; }

        [Resolved(CanBeNull = true)]
        private INotificationOverlay? notificationOverlay { get; set; }

        private SettingsButtonV2 scanInternalRebuildButton = null!;
        private SettingsButtonV2 scanInternalIncrementalButton = null!;

        [BackgroundDependencyLoader]
        private void load()
        {
            if (managedLibraryScanner == null)
                return;

            AddRange(new Drawable[]
            {
                scanInternalRebuildButton = new SettingsButtonV2
                {
                    Text = ExternalLibrarySettingsStrings.ScanInternalLibrariesRebuild,
                    Action = () => scanInternalLibraries(ExternalLibraryScanner.ScanMode.Rebuild),
                },
                scanInternalIncrementalButton = new SettingsButtonV2
                {
                    Text = ExternalLibrarySettingsStrings.ScanInternalLibrariesIncremental,
                    Action = () => scanInternalLibraries(ExternalLibraryScanner.ScanMode.Incremental),
                },
            });
        }

        private async void scanInternalLibraries(ExternalLibraryScanner.ScanMode mode)
        {
            if (managedLibraryScanner == null)
                return;

            setScanButtonsEnabled(false);

            var notification = new LibraryScanNotification(mode == ExternalLibraryScanner.ScanMode.Rebuild
                ? ExternalLibrarySettingsStrings.ScanningInternalLibrariesRebuild
                : ExternalLibrarySettingsStrings.ScanningInternalLibrariesIncremental);
            notificationOverlay?.Post(notification);
            await notification.Run((progress, token) => managedLibraryScanner.ScanAllRoots(mode, progress, token)).ConfigureAwait(false);

            Schedule(() =>
            {
                if (!IsDisposed)
                    setScanButtonsEnabled(true);
            });
        }

        private void setScanButtonsEnabled(bool enabled)
        {
            scanInternalRebuildButton.Enabled.Value = enabled;
            scanInternalIncrementalButton.Enabled.Value = enabled;
        }
    }
}
