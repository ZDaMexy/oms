// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using Microsoft.Win32;
using osu.Desktop.Performance;
using osu.Desktop.Security;
using osu.Desktop.Windows;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Input.Handlers;
using osu.Framework.Input.Handlers.Mouse;
using osu.Framework.Input.Handlers.Tablet;
using osu.Framework.Input.Handlers.Touch;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Input;
using osu.Game.IO;
using osu.Game.IPC;
using osu.Game.Online.Bms;
using osu.Game.Online.Sayobot;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings;
using osu.Game.Performance;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Updater;
using osu.Game.Utils;

namespace osu.Desktop
{
    internal partial class OsuGameDesktop : OsuGame
    {
        private OsuSchemeLinkIPCChannel? osuSchemeLinkIPCChannel;
        private ArchiveImportIPCChannel? archiveImportIPCChannel;
        private BmsBeatmapImporter? bmsBeatmapImporter;
        private ManiaBeatmapImporter? maniaBeatmapImporter;
        private BmsKeymodeImportReports? keymodeReports;
        private ManagedLibraryScanner? managedLibraryScanner;
        private DependencyContainer desktopDependencies = null!;
        private readonly SdlRelativeMouseSource relativeMouse = new SdlRelativeMouseSource();
        private WindowsRawKeyboardSource? rawKeyboard;

        [Cached(typeof(IHighPerformanceSessionManager))]
        private readonly HighPerformanceSessionManager highPerformanceSessionManager = new HighPerformanceSessionManager();

        public bool IsFirstRun { get; init; }

        public override bool BmsDownloadsEnabled => true;

        public override bool ManiaDownloadsEnabled => true;

        protected override BmsDownloadManager CreateBmsDownloadManager() => new BmsDownloadManager(Storage, new BmsDownloadImporter(Storage, ClientRealm));

        protected override ManiaDownloadManager CreateManiaDownloadManager() => new ManiaDownloadManager(Storage, new ManiaDownloadImporter(Storage, ClientRealm));

        public OsuGameDesktop(string[]? args = null)
            : base(args)
        {
        }

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent) =>
            desktopDependencies = new DependencyContainer(base.CreateChildDependencies(parent));

        public override StableStorage? GetStorageForStableInstall()
        {
            try
            {
                if (Host is DesktopGameHost desktopHost)
                {
                    string? stablePath = getStableInstallPath();
                    if (!string.IsNullOrEmpty(stablePath))
                        return new StableStorage(stablePath, desktopHost);
                }
            }
            catch (Exception)
            {
                Logger.Log("Could not find a stable install", LoggingTarget.Runtime, LogLevel.Important);
            }

            return null;
        }

        private string? getStableInstallPath()
        {
            static bool checkExists(string p) => Directory.Exists(Path.Combine(p, "Songs")) || File.Exists(Path.Combine(p, "osu!.cfg"));

            string? stableInstallPath;

            if (OperatingSystem.IsWindows())
            {
                try
                {
                    stableInstallPath = getStableInstallPathFromRegistry("osustable.File.osz");

                    if (!string.IsNullOrEmpty(stableInstallPath) && checkExists(stableInstallPath))
                        return stableInstallPath;

                    stableInstallPath = getStableInstallPathFromRegistry("osu!");

                    if (!string.IsNullOrEmpty(stableInstallPath) && checkExists(stableInstallPath))
                        return stableInstallPath;
                }
                catch
                {
                }
            }

            stableInstallPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"osu!");
            if (checkExists(stableInstallPath))
                return stableInstallPath;

            stableInstallPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".osu");
            if (checkExists(stableInstallPath))
                return stableInstallPath;

            return null;
        }

        [SupportedOSPlatform("windows")]
        private string? getStableInstallPathFromRegistry(string progId)
        {
            using (RegistryKey? key = Registry.ClassesRoot.OpenSubKey(progId))
                return key?.OpenSubKey(WindowsAssociationManager.SHELL_OPEN_COMMAND)?.GetValue(string.Empty)?.ToString()?.Split('"')[1].Replace("osu!.exe", "");
        }

        public static bool IsPackageManaged => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OSU_EXTERNAL_UPDATE_PROVIDER"));

        // OMS 当前首发阶段只支持便携整包发布与手工覆盖更新，暂不开放游戏内在线更新。
        public static bool IsInAppUpdateEnabled => false;

        /// <summary>
        /// Whether the game is running in portable data mode (a <c>portable.ini</c> file
        /// was found next to the executable at startup).
        /// </summary>
        public static bool IsPortableMode => resolvePortableDataPath() != null;

        protected override UpdateManager CreateUpdateManager()
        {
            // If this is the first time we've run the game, ie it is being installed,
            // reset the user's release stream to "lazer".
            //
            // This ensures that if a user is trying to recover from a failed startup on an unstable release stream,
            // the game doesn't immediately try and update them back to the release stream after starting up.
            if (IsFirstRun)
                LocalConfig.SetValue(OsuSetting.ReleaseStream, ReleaseStream.Lazer);

            if (!IsInAppUpdateEnabled)
                return new UpdateManager();

            if (IsPackageManaged)
                return new NoActionUpdateManager();

            return new Updater.VelopackUpdateManager();
        }

        public override bool RestartAppWhenExited()
        {
            if (!IsInAppUpdateEnabled)
                return false;

            return base.RestartAppWhenExited();
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            // Cache external library services during BDL so they are available before
            // the Settings overlay async-loads (loadComponentSingleFile uses Schedule,
            // but dependency resolution must find these already registered).
            ExternalLibraryConfig = new ExternalLibraryConfig(Storage);
            ExternalLibraryScanner = new ExternalLibraryScanner(ExternalLibraryConfig, new FilesystemBeatmapIndex(Storage, ClientRealm));
            managedLibraryScanner = new ManagedLibraryScanner(ExternalLibraryScanner, new[]
            {
                new ExternalLibraryScanner.ScanRootDefinition(Storage.GetFullPath(BmsFolderImporter.SONGS_STORAGE_PATH), ExternalLibraryRootType.BMS, external: false),
                new ExternalLibraryScanner.ScanRootDefinition(Storage.GetFullPath(ManiaFolderImporter.MANIA_STORAGE_PATH), ExternalLibraryRootType.Mania, external: false),
            });

            desktopDependencies.CacheAs(ExternalLibraryConfig);
            desktopDependencies.CacheAs(ExternalLibraryScanner);
            desktopDependencies.CacheAs(managedLibraryScanner);
            desktopDependencies.CacheAs<IOmsMouseAxisSource>(relativeMouse);
            if (RuntimeInfo.OS == RuntimeInfo.Platform.Windows)
            {
                rawKeyboard = new WindowsRawKeyboardSource();
                desktopDependencies.CacheAs<IOmsKeyboardEventSource>(rawKeyboard);
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Add(relativeMouse);

            keymodeReports = new BmsKeymodeImportReports(action => Schedule(action),
                notification => BeatmapManager.PostNotification?.Invoke(notification), dialog => desktopDependencies.Get<IDialogOverlay>().Push(dialog));
            bmsBeatmapImporter = new BmsBeatmapImporter(Storage, ClientRealm, managedLibraryScanner)
            {
                PostNotification = notification => BeatmapManager.PostNotification?.Invoke(notification),
                ReportKeymodes = keymodeReports.Add,
            };
            RegisterImportHandler(bmsBeatmapImporter);

            maniaBeatmapImporter = new ManiaBeatmapImporter(Storage, ClientRealm)
            {
                PostNotification = notification => BeatmapManager.PostNotification?.Invoke(notification)
            };
            RegisterImportHandler(maniaBeatmapImporter);

            // Wire scanner delegates to direct-read registration, preserving source directories as read-only.
            ExternalLibraryScanner!.BmsDirectoryImporter = (path, rootPath, ct) => bmsBeatmapImporter.RegisterExternalDirectory(path, rootPath, ct);
            ExternalLibraryScanner!.ManiaDirectoryImporter = (path, ct) => maniaBeatmapImporter.RegisterExternalDirectory(path, ct);
            ExternalLibraryScanner.BmsDirectoryShouldImport = bmsBeatmapImporter.ShouldImportExternalDirectory;
            ExternalLibraryScanner.ManiaDirectoryShouldImport = maniaBeatmapImporter.ShouldImportExternalDirectory;
            managedLibraryScanner!.BmsDirectoryImporter = (path, _, ct) => bmsBeatmapImporter.RegisterManagedDirectory(path, ct);
            managedLibraryScanner!.ManiaDirectoryImporter = (path, ct) => maniaBeatmapImporter.RegisterManagedDirectory(path, ct);
            managedLibraryScanner.BmsDirectoryShouldImport = (path, _) => bmsBeatmapImporter.ShouldImportManagedDirectory(path);
            managedLibraryScanner.ManiaDirectoryShouldImport = maniaBeatmapImporter.ShouldImportManagedDirectory;

            if (OnlineFeaturesEnabled)
                LoadComponentAsync(new DiscordRichPresence(), Add);

            if (RuntimeInfo.OS == RuntimeInfo.Platform.Windows)
            {
                LoadComponentAsync(new GameplayWinKeyBlocker(), Add);
                Add(rawKeyboard!);
            }

            LoadComponentAsync(new ElevatedPrivilegesChecker(), Add);

            osuSchemeLinkIPCChannel = new OsuSchemeLinkIPCChannel(Host, this);
            archiveImportIPCChannel = new ArchiveImportIPCChannel(Host, this);
        }

        public override void SetHost(GameHost host)
        {
            base.SetHost(host);

            // Apple operating systems use a better icon provided via external assets.
            if (!RuntimeInfo.IsApple)
            {
                var iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(GetType(), "lazer.ico");
                if (iconStream != null)
                    host.Window.SetIconFromStream(iconStream);
            }

            host.Window.Title = Name;
        }

        public override SettingsSubsection CreateSettingsSubsectionFor(InputHandler handler)
        {
            if (handler is MouseHandler || handler is ITabletHandler || handler is TouchHandler)
                return null!;

            return base.CreateSettingsSubsectionFor(handler);
        }

        protected override BatteryInfo CreateBatteryInfo() => FrameworkEnvironment.UseSDL3 ? new SDL3BatteryInfo() : new SDL2BatteryInfo();

        /// <summary>
        /// When a <c>portable.ini</c> marker file exists next to the executable, the game
        /// stores all user data inside a <c>data/</c> subdirectory in the same location.
        /// This gives a beatoraja-style single-package portable layout where the entire
        /// installation (binaries + user data) can live on a removable drive.
        /// </summary>
        protected override Storage CreateStorage(GameHost host, Storage defaultStorage)
        {
            string? portableDataPath = resolvePortableDataPath();

            if (portableDataPath != null)
            {
                Logger.Log($"Portable mode active. Data root: {portableDataPath}");
                Directory.CreateDirectory(portableDataPath);
                return new OsuStorage(host, new NativeStorage(portableDataPath, host));
            }

            return base.CreateStorage(host, defaultStorage);
        }

        /// <summary>
        /// Returns the resolved portable data directory path if <c>portable.ini</c> exists
        /// next to the running executable, otherwise <c>null</c>.
        /// </summary>
        private static string? resolvePortableDataPath()
        {
            string baseDir = AppContext.BaseDirectory;
            string portableMarker = Path.Combine(baseDir, "portable.ini");

            if (!File.Exists(portableMarker))
                return null;

            return Path.Combine(baseDir, "data");
        }

        protected override IEnumerable<ICustomBeatmapLoader> CreateCustomBeatmapLoaders() => new ICustomBeatmapLoader[]
        {
            new BmsBeatmapLoader()
        };

        /// <summary>
        /// Expose the external library scanner for use by settings UI or console commands.
        /// </summary>
        public ExternalLibraryScanner? ExternalLibraryScanner { get; private set; }

        /// <summary>
        /// Expose the external library config for use by settings UI.
        /// </summary>
        public ExternalLibraryConfig? ExternalLibraryConfig { get; private set; }

        protected override void Dispose(bool isDisposing)
        {
            keymodeReports?.Dispose();
            if (maniaBeatmapImporter != null)
                UnregisterImportHandler(maniaBeatmapImporter);

            if (bmsBeatmapImporter != null)
                UnregisterImportHandler(bmsBeatmapImporter);

            base.Dispose(isDisposing);
            osuSchemeLinkIPCChannel?.Dispose();
            archiveImportIPCChannel?.Dispose();
        }
    }
}
