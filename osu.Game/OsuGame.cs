// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using osu.Game.Extensions;
using osu.Game.Overlays.Volume;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Humanizer;
using JetBrains.Annotations;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Configuration;
using osu.Framework.Extensions.IEnumerableExtensions;
using osu.Framework.Extensions.TypeExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Input.Handlers.Mouse;
using osu.Framework.Input.Handlers.Pen;
using osu.Framework.Input.Handlers.Tablet;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Threading;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables.Cards;
using osu.Game.Collections;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Input;
using osu.Game.Input.Bindings;
using osu.Game.IO;
using osu.Game.IPC;
using osu.Game.IPC.DataSources;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.Bms;
using osu.Game.Online.Chat;
using osu.Game.Online.IR;
using osu.Game.Online.Leaderboards;
using osu.Game.Online.Rooms;
using osu.Game.Online.Sayobot;
using osu.Game.Overlays;
using osu.Game.Overlays.BeatmapListing;
using osu.Game.Overlays.Mods;
using osu.Game.Overlays.Music;
using osu.Game.Overlays.Notifications;
using osu.Game.Overlays.OSD;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Overlays.Toolbar;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Screens;
using osu.Game.Screens.Edit;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Menu;
using osu.Game.Screens.OnlinePlay.DailyChallenge;
using osu.Game.Screens.OnlinePlay.Matchmaking.Queue;
using osu.Game.Screens.OnlinePlay.Multiplayer;
using osu.Game.Screens.OnlinePlay.Playlists;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.Select;
using osu.Game.Seasonal;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Skinning.Windows;
using osu.Game.Updater;
using osu.Game.Users;
using osu.Game.Utils;
using osuTK;
using osuTK.Graphics;
using Sentry;
using BrowserSource = osu.Game.Overlays.BeatmapListing.BeatmapBrowserSource;
using IntroScreen = osu.Game.Screens.Menu.IntroScreen;
using MatchType = osu.Game.Online.Rooms.MatchType;

namespace osu.Game
{
    /// <summary>
    /// The full osu! experience. Builds on top of <see cref="OsuGameBase"/> to add menus and binding logic
    /// for initial components that are generally retrieved via DI.
    /// </summary>
    [Cached(typeof(OsuGame))]
    public partial class OsuGame : OsuGameBase, IKeyBindingHandler<GlobalAction>, ILocalUserPlayInfo, IPerformFromScreenRunner, IOverlayManager, ILinkHandler, IScalingContainerDrawSizeSource
    {
#if DEBUG
        // Different port allows running release and debug builds alongside each other.
        public const string IPC_PIPE_NAME = "oms-debug";
#else
    public const string IPC_PIPE_NAME = "oms";
#endif

        /// <summary>
        /// The basis for sizing of the game. If the window is at this resolution, sprites and sizes will match 1:1.
        /// Used as default for <see cref="ScalingContainerTargetDrawSize"/>.
        /// </summary>
        public static readonly Vector2 DEFAULT_TARGET_DRAW_SIZE = new Vector2(1024, 768);

        /// <summary>
        /// The amount of global offset to apply when a left/right anchored overlay is displayed (ie. settings or notifications).
        /// </summary>
        protected const float SIDE_OVERLAY_OFFSET_RATIO = 0.05f;

        /// <summary>
        /// A common shear factor applied to most components of the game.
        /// </summary>
        public static readonly Vector2 SHEAR = new Vector2(0.2f, 0);

        /// <summary>
        /// For elements placed close to the screen edge, this is the margin to leave to the edge.
        /// </summary>
        public const float SCREEN_EDGE_MARGIN = 12f;

        private const double general_log_debounce = 60000;
        private const string tablet_log_prefix = @"[Tablet] ";

        public Toolbar Toolbar { get; private set; }

        private ChatOverlay chatOverlay;

        private ChannelManager channelManager;

        [NotNull]
        protected readonly NotificationOverlay Notifications = new NotificationOverlay();

        private BeatmapListingOverlay beatmapListing;

        public BmsDownloadOverlay BmsDownloads { get; private set; }

        public ManiaDownloadOverlay ManiaDownloads { get; private set; }
        public OmsIrOverlay Ir { get; private set; }

        public OmsPageNavigator OmsPages { get; private set; }
        public LoginOverlay Account { get; private set; }
        public readonly Bindable<BrowserSource> BeatmapBrowserSource = new Bindable<BrowserSource>();
        public readonly Bindable<OmsPlayMode> BeatmapBrowserMode = new Bindable<OmsPlayMode>(OmsPlayMode.Bms7K);
        public readonly Bindable<BeatmapCardSize> BeatmapBrowserCardSize = new Bindable<BeatmapCardSize>(BeatmapCardSize.Normal);
        private readonly Dictionary<(OmsPlayMode Mode, BrowserSource Source), (OmsPageRoute Route, float Scroll)> browserReadingStates =
            new Dictionary<(OmsPlayMode, BrowserSource), (OmsPageRoute, float)>();
        private bool selectingBrowserSource;
        private OmsPlayMode lastBmsBrowserMode = OmsPlayMode.Bms7K;
        private BrowserSource lastBmsBrowserSource = BrowserSource.Ginger;
        private Func<bool> waitingForBeatmapBrowser;

        public OverlayContainer BeatmapBrowserOverlay => BeatmapBrowserSource.Value switch
        {
            BrowserSource.Sayobot => ManiaDownloads,
            _ => BmsDownloads,
        };

        private BmsDownloadManager bmsDownloadManager;
        private readonly ConditionalWeakTable<object, ProgressNotification> downloadNotifications = new ConditionalWeakTable<object, ProgressNotification>();

        protected virtual BmsDownloadManager CreateBmsDownloadManager() => throw new InvalidOperationException("BMS downloads require an importer.");

        private ManiaDownloadManager maniaDownloadManager;

        protected virtual ManiaDownloadManager CreateManiaDownloadManager() => throw new InvalidOperationException("Mania downloads require an importer.");

        protected virtual ManiaDownloadOverlay CreateManiaDownloadOverlay() => new ManiaDownloadOverlay();

        private DashboardOverlay dashboard;

        private NewsOverlay news;
        private RankingsOverlay omsRankings;
        private OmsCommunityOverlay omsCommunity;

        private UserProfileOverlay userProfile;


        private NowPlayingOverlay nowPlayingOverlay;

        private BeatmapSetOverlay beatmapSetOverlay;

        private WikiOverlay wikiOverlay;

        private ChangelogOverlay changelogOverlay;

        private SkinEditorOverlay skinEditor;

        private Container overlayContent;

        private Container rightFloatingOverlayContent;

        private Container leftFloatingOverlayContent;

        private Container topMostOverlayContent;

        private Container screenContent;
        private PopoverContainer footerContainer;
        private Container footerBasedOverlayContent;

        protected ScalingContainer ScreenContainer { get; private set; }

        protected Container ScreenOffsetContainer { get; private set; }

        private Container overlayOffsetContainer;

        private OnScreenDisplay onScreenDisplay;

        private DialogOverlay dialogOverlay;

        [Resolved]
        private FrameworkConfigManager frameworkConfig { get; set; }

        private DifficultyRecommender difficultyRecommender;

        [Cached]
        private readonly LegacyImportManager legacyImportManager = new LegacyImportManager();

        [Cached]
        private readonly ScreenshotManager screenshotManager = new ScreenshotManager();

        private SentryLogger sentryLogger;

        public virtual StableStorage GetStorageForStableInstall() => null;

        private IdleTracker idleTracker;

        /// <summary>
        /// Whether the user is currently in an idle state.
        /// </summary>
        public IBindable<bool> IsIdle => idleTracker.IsIdle;

        /// <summary>
        /// Whether overlays should be able to be opened game-wide. Value is sourced from the current active screen.
        /// </summary>
        public readonly IBindable<OverlayActivation> OverlayActivationMode = new Bindable<OverlayActivation>();

        IBindable<LocalUserPlayingState> ILocalUserPlayInfo.PlayingState => UserPlayingState;

        protected readonly Bindable<LocalUserPlayingState> UserPlayingState = new Bindable<LocalUserPlayingState>();

        public OsuScreenStack ScreenStack { get; private set; }

        protected BackButton BackButton => screenStackFooter.BackButton;
        protected ScreenFooter ScreenFooter => screenStackFooter.Footer;

        protected SettingsOverlay Settings;

        protected FirstRunSetupOverlay FirstRunOverlay { get; private set; }

        private FPSCounter fpsCounter;

        private VolumeOverlay volume;

        private OsuLogo osuLogo;

        private MainMenu menuScreen;

        [CanBeNull]
        private DevBuildBanner devBuildBanner;

        [CanBeNull]
        private IntroScreen introScreen;

        private Bindable<string> configRuleset;

        private Bindable<bool> applySafeAreaConsiderations;

        private Bindable<float> uiScale;

        private Bindable<UserActivity> configUserActivity;

        private Bindable<string> configSkin;

        private Bindable<string> configBmsSkin;

        private Bindable<string> configManiaSkin;

        private bool applyingConfiguredSkin;

        private bool skinConfigurationReady;

        private string pendingConfiguredSkinRuleset;

        private Guid? pendingConfiguredSkinId;

        private RealmDetachedBeatmapStore detachedBeatmapStore;

        private ScreenStackFooter screenStackFooter;

        private readonly string[] args;

        private readonly List<OsuFocusedOverlayContainer> focusedOverlays = new List<OsuFocusedOverlayContainer>();
        private readonly List<OverlayContainer> externalOverlays = new List<OverlayContainer>();

        private readonly List<OverlayContainer> visibleBlockingOverlays = new List<OverlayContainer>();

        /// <summary>
        /// Whether the game should be limited to only display officially licensed content.
        /// </summary>
        public virtual bool HideUnlicensedContent => false;

        private bool tabletLogNotifyOnWarning = true;
        private bool tabletLogNotifyOnError = true;
        private int generalLogRecentCount;

        public OsuGame(string[] args = null)
        {
            this.args = args;

            Logger.NewEntry += forwardGeneralLogToNotifications;
            Logger.NewEntry += forwardTabletLogToNotifications;

            Schedule(() =>
            {
                ITabletHandler tablet = Host.AvailableInputHandlers.OfType<ITabletHandler>().SingleOrDefault();
                tablet?.Tablet.BindValueChanged(_ =>
                {
                    tabletLogNotifyOnWarning = true;
                    tabletLogNotifyOnError = true;
                }, true);
            });
        }

        #region IOverlayManager

        IBindable<OverlayActivation> IOverlayManager.OverlayActivationMode => OverlayActivationMode;

        private void updateBlockingOverlayFade() =>
            ScreenContainer.FadeColour(visibleBlockingOverlays.Any() ? OsuColour.Gray(0.5f) : Color4.White, 500, Easing.OutQuint);

        IDisposable IOverlayManager.RegisterBlockingOverlay(OverlayContainer overlayContainer)
        {
            if (overlayContainer.Parent != null)
                throw new ArgumentException($@"Overlays registered via {nameof(IOverlayManager.RegisterBlockingOverlay)} should not be added to the scene graph.");

            if (externalOverlays.Contains(overlayContainer))
                throw new ArgumentException($@"{overlayContainer} has already been registered via {nameof(IOverlayManager.RegisterBlockingOverlay)} once.");

            externalOverlays.Add(overlayContainer);

            if (overlayContainer is ShearedOverlayContainer)
                footerBasedOverlayContent.Add(overlayContainer);
            else
                overlayContent.Add(overlayContainer);

            if (overlayContainer is OsuFocusedOverlayContainer focusedOverlayContainer)
                focusedOverlays.Add(focusedOverlayContainer);

            return new InvokeOnDisposal(() => unregisterBlockingOverlay(overlayContainer));
        }

        void IOverlayManager.ShowBlockingOverlay(OverlayContainer overlay)
        {
            if (!visibleBlockingOverlays.Contains(overlay))
                visibleBlockingOverlays.Add(overlay);
            updateBlockingOverlayFade();
        }

        void IOverlayManager.HideBlockingOverlay(OverlayContainer overlay) => Schedule(() =>
        {
            visibleBlockingOverlays.Remove(overlay);
            updateBlockingOverlayFade();
        });

        /// <summary>
        /// Unregisters a blocking <see cref="OverlayContainer"/> that was not created by <see cref="OsuGame"/> itself.
        /// </summary>
        private void unregisterBlockingOverlay(OverlayContainer overlayContainer) => Schedule(() =>
        {
            externalOverlays.Remove(overlayContainer);

            if (overlayContainer is OsuFocusedOverlayContainer focusedOverlayContainer)
                focusedOverlays.Remove(focusedOverlayContainer);

            overlayContainer.Expire();
        });

        #endregion

        /// <summary>
        /// Close all game-wide overlays.
        /// </summary>
        /// <param name="hideToolbar">Whether the toolbar should also be hidden.</param>
        public void CloseAllOverlays(bool hideToolbar = true)
        {
            OmsPages?.BeginTemporaryPage();
            if (BmsDownloads != null) BmsDownloads.ReturnAction = null;
            if (ManiaDownloads != null) ManiaDownloads.ReturnAction = null;
            if (Ir != null) Ir.ReturnAction = null;
            foreach (var overlay in focusedOverlays)
                overlay.Hide();

            ScreenFooter.ActiveOverlay?.Hide();

            if (hideToolbar) Toolbar.Hide();
        }

        protected override UserInputManager CreateUserInputManager()
        {
            var userInputManager = base.CreateUserInputManager();
            (userInputManager as OsuUserInputManager)?.PlayingState.BindTo(UserPlayingState);
            return userInputManager;
        }

        protected new DependencyContainer Dependencies { get; private set; }

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent) =>
            Dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

        private readonly List<string> dragDropFiles = new List<string>();
        private ScheduledDelegate dragDropImportSchedule;

        public override void SetupLogging(Storage gameStorage, Storage cacheStorage)
        {
            base.SetupLogging(gameStorage, cacheStorage);
            sentryLogger = new SentryLogger(this, cacheStorage);
        }

        public override void SetHost(GameHost host)
        {
            base.SetHost(host);

            if (host.Window != null)
            {
                host.Window.CursorState |= CursorState.Hidden;
                host.Window.DragDrop += onWindowDragDrop;
            }
        }

        private void onWindowDragDrop(string path)
        {
            // on macOS/iOS, URL associations are handled via SDL_DROPFILE events.
            if (path.StartsWith(OSU_PROTOCOL, StringComparison.Ordinal))
            {
                HandleLink(path);
                return;
            }

            lock (dragDropFiles)
            {
                dragDropFiles.Add(path);

                Logger.Log($@"Adding ""{Path.GetFileName(path)}"" for import");

                // File drag drop operations can potentially trigger hundreds or thousands of these calls on some platforms.
                // In order to avoid spawning multiple import tasks for a single drop operation, debounce a touch.
                dragDropImportSchedule?.Cancel();
                dragDropImportSchedule = Scheduler.AddDelayed(handlePendingDragDropImports, 100);
            }

            void handlePendingDragDropImports()
            {
                lock (dragDropFiles)
                {
                    Logger.Log($"Handling batch import of {dragDropFiles.Count} files");

                    string[] paths = dragDropFiles.ToArray();
                    dragDropFiles.Clear();

                    Task.Factory.StartNew(() => Import(paths), TaskCreationOptions.LongRunning);
                }
            }
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            if (BmsDownloadsEnabled)
                Dependencies.Cache(bmsDownloadManager = CreateBmsDownloadManager());
            if (ManiaDownloadsEnabled)
                Dependencies.Cache(maniaDownloadManager = CreateManiaDownloadManager());

            LocalConfig.BindWith(OsuSetting.BeatmapListingCardSize, BeatmapBrowserCardSize);
            BeatmapBrowserSource.BindValueChanged(change =>
            {
                if (!selectingBrowserSource)
                    switchBeatmapBrowser(change.NewValue == BrowserSource.Sayobot ? OmsPlayMode.Mania : lastBmsBrowserMode, change.NewValue);
            });

            sentryLogger.AttachUser(API.LocalUser);

            if (SeasonalUIConfig.Enabled)
                // Logo handles disabling dynamically if user changes festive setting, so unnecessary to apply any special handling here.
                Dependencies.CacheAs(osuLogo = new OsuLogoChristmas { Alpha = 0 });
            else
                Dependencies.CacheAs(osuLogo = new OsuLogo { Alpha = 0 });

            // bind config int to database RulesetInfo
            configRuleset = LocalConfig.GetBindable<string>(OsuSetting.Ruleset);
            uiScale = LocalConfig.GetBindable<float>(OsuSetting.UIScale);

            var preferredRuleset = RulesetStore.GetRuleset(configRuleset.Value);

            try
            {
                Ruleset.Value = preferredRuleset ?? RulesetStore.AvailableRulesets.First();
            }
            catch (Exception e)
            {
                // on startup, a ruleset may be selected which has compatibility issues.
                Logger.Error(e, $@"Failed to switch to preferred ruleset {preferredRuleset}.");
                Ruleset.Value = RulesetStore.AvailableRulesets.First();
            }

            lastBmsBrowserMode = PlayModes.BmsMode;
            var initialBrowserMode = BmsDownloadsEnabled ? lastBmsBrowserMode : OmsPlayMode.Mania;
            selectBrowser(initialBrowserMode, initialBrowserMode == OmsPlayMode.Mania ? BrowserSource.Sayobot : lastBmsBrowserSource);

            configUserActivity = SessionStatics.GetBindable<UserActivity>(Static.UserOnlineActivity);

            configSkin = LocalConfig.GetBindable<string>(OsuSetting.Skin);
            configBmsSkin = LocalConfig.GetBindable<string>(OsuSetting.SkinBms);
            configManiaSkin = LocalConfig.GetBindable<string>(OsuSetting.SkinMania);

            Ruleset.ValueChanged += rulesetChanged;

            // Keep the config value aligned with any runtime fallback that happens during startup.
            SkinManager.CurrentSkinInfo.ValueChanged += skin =>
            {
                configSkin.Value = skin.NewValue.ID.ToString();

                // A skin selected while a ruleset is active becomes that ruleset's preference. During startup and
                // ruleset changes the manager is applying a stored value, so it must not overwrite the preference
                // being restored with the transient global projection.
                if (applyingConfiguredSkin || SkinManager.IsApplyingSkinScope || SkinManager.IsProjectingProtectedSkinTransition
                    || !skinConfigurationReady || Ruleset.Value == null)
                    return;

                string activeRuleset = Ruleset.Value.ShortName;

                // A filesystem-backed configured skin may publish after the ruleset event has returned. Keep that
                // completion tied to the mode which requested it, otherwise a late BMS publication could overwrite
                // the mania preference after the player has already switched modes.
                if (pendingConfiguredSkinRuleset != null)
                {
                    if (!string.Equals(pendingConfiguredSkinRuleset, activeRuleset, StringComparison.Ordinal))
                    {
                        pendingConfiguredSkinRuleset = null;
                        pendingConfiguredSkinId = null;
                    }
                    else if (pendingConfiguredSkinId == skin.NewValue.ID)
                    {
                        getSkinConfiguration(activeRuleset).Value = skin.NewValue.ID.ToString();
                        pendingConfiguredSkinRuleset = null;
                        pendingConfiguredSkinId = null;
                        return;
                    }
                    else
                    {
                        // A different selection made while preparation was pending is a deliberate override.
                        pendingConfiguredSkinRuleset = null;
                        pendingConfiguredSkinId = null;
                    }
                }

                if (SkinManager.CurrentSkinScope is { KeyCount: not null } activeScope && activeScope.RulesetId == activeRuleset)
                    SkinManager.SelectionPreferences?.SetSkin(activeScope, skin.NewValue.ID);
                else
                    getSkinConfiguration(activeRuleset).Value = skin.NewValue.ID.ToString();
            };

            UserPlayingState.BindValueChanged(p =>
            {
                BeatmapManager.PauseImports = p.NewValue != LocalUserPlayingState.NotPlaying;
                SkinManager.PauseImports = p.NewValue != LocalUserPlayingState.NotPlaying;
                ScoreManager.PauseImports = p.NewValue != LocalUserPlayingState.NotPlaying;
            }, true);

            IsActive.BindValueChanged(active => updateActiveState(active.NewValue), true);

            Audio.AddAdjustment(AdjustableProperty.Volume, inactiveVolumeFade);

            SelectedMods.BindValueChanged(modsChanged);
            Beatmap.BindValueChanged(beatmapChanged, true);
            configUserActivity.BindValueChanged(_ => updateWindowTitle());

            applySafeAreaConsiderations = LocalConfig.GetBindable<bool>(OsuSetting.SafeAreaConsiderations);
            applySafeAreaConsiderations.BindValueChanged(apply => SafeAreaContainer.SafeAreaOverrideEdges = apply.NewValue ? SafeAreaOverrideEdges : Edges.All, true);
        }

        private void rulesetChanged(ValueChangedEvent<RulesetInfo> change)
        {
            if (change.NewValue == null)
                return;

            configRuleset.Value = change.NewValue.ShortName;

            if (!skinConfigurationReady)
                return;

            // The shared ruleset handler may reject an unavailable ruleset and synchronously restore the previous
            // value. Only apply the new mode's preference once the authoritative bindable still points at it.
            if (!string.Equals(Ruleset.Value?.ShortName, change.NewValue.ShortName, StringComparison.Ordinal))
                return;

            applyConfiguredSkin(change.NewValue.ShortName);
        }

        private void applyConfiguredSkin(string rulesetShortName)
        {
            SkinManager.SetCurrentSkinMode(rulesetShortName);
            string configured = getSkinConfigurationValue(rulesetShortName);
            if (Guid.TryParse(configured, out Guid configuredSkin))
            {
                Guid resolvedSkin = resolveConfiguredSkinId(configured);
                if (resolvedSkin != configuredSkin)
                {
                    configured = resolvedSkin.ToString();
                    getSkinConfiguration(rulesetShortName).Value = configured;
                }
            }

            pendingConfiguredSkinRuleset = isModeRuleset(rulesetShortName) ? rulesetShortName : null;
            pendingConfiguredSkinId = pendingConfiguredSkinRuleset == null ? null : resolveConfiguredSkinId(configured);

            applyingConfiguredSkin = true;
            try
            {
                SkinManager.SetSkinFromConfiguration(configured);
            }
            finally
            {
                applyingConfiguredSkin = false;

                // Ordinary package selections publish synchronously. Filesystem-backed selections remain pending
                // until their prepared revision reaches the manager callback above.
                commitConfiguredSkinIfReady(rulesetShortName);
            }
        }

        private void commitConfiguredSkinIfReady(string rulesetShortName)
        {
            if (pendingConfiguredSkinRuleset == rulesetShortName
                && pendingConfiguredSkinId == SkinManager.CurrentSkinInfo.Value.ID)
            {
                getSkinConfiguration(rulesetShortName).Value = SkinManager.CurrentSkinInfo.Value.ID.ToString();
                pendingConfiguredSkinRuleset = null;
                pendingConfiguredSkinId = null;
            }
        }

        private static bool isModeRuleset(string rulesetShortName)
            => string.Equals(rulesetShortName, "bms", StringComparison.Ordinal)
               || string.Equals(rulesetShortName, "mania", StringComparison.Ordinal);

        private Bindable<string> getSkinConfiguration(string rulesetShortName)
        {
            if (string.Equals(rulesetShortName, "bms", StringComparison.Ordinal))
                return configBmsSkin ?? configSkin;

            if (string.Equals(rulesetShortName, "mania", StringComparison.Ordinal))
                return configManiaSkin ?? configSkin;

            return configSkin;
        }

        private string getSkinConfigurationValue(string rulesetShortName)
        {
            string configured = getSkinConfiguration(rulesetShortName)?.Value;
            return string.IsNullOrWhiteSpace(configured)
                ? (string.IsNullOrWhiteSpace(configSkin?.Value) ? SkinSelectionPreferences.GetDefaultSkinId(rulesetShortName).ToString() : configSkin.Value)
                : configured;
        }

        private Guid resolveConfiguredSkinId(string configured)
        {
            return Guid.TryParse(configured, out Guid id) ? SkinManager.FindSelectableSkin(id)?.ID ?? SkinInfo.OMS_SKIN : SkinInfo.OMS_SKIN;
        }

        private void initialiseSkinConfiguration(string rulesetShortName, Bindable<string> modeConfiguration)
        {
            if (string.IsNullOrWhiteSpace(modeConfiguration.Value))
                modeConfiguration.Value = getSkinConfigurationValue(rulesetShortName);

            normaliseSkinConfiguration(modeConfiguration);
        }

        private static void migrateSkinConfiguration(Bindable<string> configuration)
        {
            if (configuration == null)
                return;

            if (Guid.TryParse(configuration.Value, out Guid configuredSkin) && configuredSkin == SkinInfo.OMS_COMPLEX_SKIN)
                configuration.Value = SkinInfo.OMS_SKIN.ToString();
        }

        private void normaliseSkinConfiguration(Bindable<string> configuration)
        {
            if (configuration == null || string.IsNullOrWhiteSpace(configuration.Value))
                return;

            if (!Guid.TryParse(configuration.Value, out Guid configuredSkin))
            {
                configuration.Value = SkinInfo.OMS_SKIN.ToString();
                return;
            }

            Guid resolvedSkin = resolveConfiguredSkinId(configuration.Value);
            if (resolvedSkin != configuredSkin)
                configuration.Value = resolvedSkin.ToString();
        }

        private ExternalLinkOpener externalLinkOpener;

        /// <summary>
        /// Handle an arbitrary URL. Displays via in-game overlays where possible.
        /// This can be called from a non-thread-safe non-game-loaded state.
        /// </summary>
        /// <param name="url">The URL to load.</param>
        public void HandleLink(string url) => HandleLink(MessageFormatter.GetLinkDetails(url));

        /// <summary>
        /// Handle a specific <see cref="LinkDetails"/>.
        /// This can be called from a non-thread-safe non-game-loaded state.
        /// </summary>
        /// <param name="link">The link to load.</param>
        public void HandleLink(LinkDetails link) => Schedule(() =>
        {
            string argString = link.Argument.ToString() ?? string.Empty;

            switch (link.Action)
            {
                case LinkAction.OpenBeatmap:
                    // TODO: proper query params handling
                    if (int.TryParse(argString.Contains('?') ? argString.Split('?')[0] : argString, out int beatmapId))
                        ShowBeatmap(beatmapId);
                    break;

                case LinkAction.OpenBeatmapSet:
                    if (int.TryParse(argString, out int setId))
                        ShowBeatmapSet(setId);
                    break;

                case LinkAction.OpenChannel:
                    ShowChannel(argString);
                    break;

                case LinkAction.SearchBeatmapSet:
                    if (link.Argument is LocalisableString localisable)
                        SearchBeatmapSet(Localisation.GetLocalisedString(localisable));
                    else
                        SearchBeatmapSet(argString);

                    break;

                case LinkAction.FilterBeatmapSetGenre:
                    FilterBeatmapSetGenre((SearchGenre)link.Argument);
                    break;

                case LinkAction.FilterBeatmapSetLanguage:
                    FilterBeatmapSetLanguage((SearchLanguage)link.Argument);
                    break;

                case LinkAction.OpenEditorTimestamp:
                    HandleTimestamp(argString);
                    break;

                case LinkAction.Spectate:
                    waitForReady(() => Notifications, _ => Notifications.Post(new SimpleNotification
                    {
                        Text = NotificationsStrings.LinkTypeNotSupported,
                        Icon = FontAwesome.Solid.LifeRing,
                    }));
                    break;

                case LinkAction.External:
                    OpenUrlExternally(argString);
                    break;

                case LinkAction.OpenUserProfile:
                    ShowUser((IUser)link.Argument);
                    break;

                case LinkAction.OpenWiki:
                    ShowWiki(argString);
                    break;

                case LinkAction.OpenChangelog:
                    if (string.IsNullOrEmpty(argString))
                        ShowChangelogListing();
                    else
                    {
                        string[] changelogArgs = argString.Split("/");
                        ShowChangelogBuild($"{changelogArgs[1]}-{changelogArgs[0]}");
                    }

                    break;

                case LinkAction.JoinRoom:
                    if (long.TryParse(argString, out long roomId))
                        JoinRoom(roomId);
                    break;

                default:
                    throw new NotImplementedException($"This {nameof(LinkAction)} ({link.Action.ToString()}) is missing an associated action.");
            }
        });

        public void CopyToClipboard(string value) => waitForReady(() => onScreenDisplay, _ =>
        {
            Dependencies.Get<Clipboard>().SetText(value);
            onScreenDisplay.Display(new CopiedToClipboardToast());
        });

        public void OpenUrlExternally(string url, LinkWarnMode warnMode = LinkWarnMode.Default) => waitForReady(() => externalLinkOpener, _ => externalLinkOpener.OpenUrlExternally(url, warnMode));

        /// <summary>
        /// Open a specific channel in chat.
        /// </summary>
        /// <param name="channel">The channel to display.</param>
        public void ShowChannel(string channel)
        {
            if (!OnlineFeaturesEnabled || channelManager == null)
                return;

            waitForReady(() => channelManager, _ =>
            {
                try
                {
                    channelManager.OpenChannel(channel);
                }
                catch (ChannelNotFoundException)
                {
                    Logger.Log($"The requested channel \"{channel}\" does not exist");
                }
            });
        }

        /// <summary>
        /// Show a beatmap set as an overlay.
        /// </summary>
        /// <param name="setId">The set to display.</param>
        public void ShowBeatmapSet(int setId)
        {
            if (!OnlineFeaturesEnabled || beatmapSetOverlay == null)
                return;

            waitForReady(() => beatmapSetOverlay, _ => beatmapSetOverlay.FetchAndShowBeatmapSet(setId));
        }

        /// <summary>
        /// Show a user's profile as an overlay.
        /// </summary>
        /// <param name="user">The user to display.</param>
        public void ShowUser(IUser user)
        {
            if (!OnlineFeaturesEnabled || userProfile == null)
                return;

            waitForReady(() => userProfile, _ => userProfile.ShowUser(user));
        }

        public void ShowOmsAccount()
        {
            Ir?.HideForNavigation();
            waitForReady(() => Account, _ => Account.Show());
        }

        public void ShowOwnOmsProfile()
        {
            if (OnlineFeaturesEnabled)
                return;
            Ir?.HideForNavigation();
            HideOmsPages(userProfile);
            Func<bool> isCurrent = OmsPages.ShowPrivateAccount();
            waitForReady(() => userProfile, _ =>
            {
                if (!isCurrent()) return;
                userProfile.ReturnAction = null;
                userProfile.Header.ClearPageActions();
                userProfile.ShowOwnOmsUser();
            });
        }

        private static OmsPageRoute chartRoute(IBeatmapInfo beatmap, OmsPageKind kind) => new OmsPageRoute
        {
            Kind = kind,
            Md5 = beatmap.MD5Hash.ToLowerInvariant(),
            Title = beatmap.Metadata.Title,
            Ruleset = beatmap.Ruleset.ShortName,
        };

        public void OpenOmsBeatmap(IBeatmapInfo beatmap) => OpenOmsPage(chartRoute(beatmap, OmsPageKind.Chart));

        public void OpenOmsRankings()
        {
            OpenOmsPage(CurrentOmsRoute(OmsPageKind.Rankings));
        }

        public OmsPageRoute CurrentOmsRoute(OmsPageKind kind)
        {
            var scope = OmsWebsite.CurrentScope(Beatmap.Value.BeatmapInfo, Ruleset.Value, PlayModes.Current.Value,
                LocalConfig.Get<ConvertedBeatmapsDisplay>(OsuSetting.ConvertedBeatmapsDisplay));
            return new OmsPageRoute { Kind = kind, Ruleset = scope.Ruleset, Keymode = scope.Keymode, Sources = "oms" };
        }

        public void OpenOmsPage(OmsPageRoute route)
        {
            Ir?.HideForNavigation();
            waitForReady(() => OmsPages, _ => OmsPages.Open(route));
        }

        public void OpenRelatedOmsPage(OmsPageRoute route)
            => waitForReady(() => OmsPages, _ => OmsPages.OpenRelated(route));

        public void OpenOmsLink(string url)
        {
            // The native browser loads cumulative source pages. A website page number cannot restore its cursor.
            if (OmsPageRoute.TryParse(OmsIr.State.ServiceAddress, url, out var route) && (route.Kind != OmsPageKind.Library || route.Page == 1))
                OpenRelatedOmsPage(route);
            else OpenUrlExternally(new Uri(new Uri(OmsIr.State.ServiceAddress), url).AbsoluteUri);
        }

        public void ShowOmsPublicProfile(long id, string ruleset, string keymode = null, int? totalScoreVersion = null)
        {
            var next = new OmsPageRoute { Kind = OmsPageKind.Profile, UserId = id, Ruleset = ruleset, Keymode = keymode, TotalScoreVersion = totalScoreVersion, Sources = "oms" };
            OmsPageRoute previous = Ir?.CurrentRoute;
            bool fromBoard = Ir?.State.Value == Visibility.Visible && previous != null;
            Ir?.HideForNavigation();
            waitForReady(() => OmsPages, _ =>
            {
                if (fromBoard) OmsPages.NavigateFromBoard(next, previous);
                else OmsPages.OpenRelated(next);
            });
        }

        internal void DisplayOmsPage(OmsPageRoute route, bool restore, float scroll, Func<bool> isCurrent, Action<IOmsPageOverlay> displayed)
        {
            if (route.Kind == OmsPageKind.Library && route.Ruleset == "bms" && !OmsPlayModeExtensions.FromBmsKeyCount(route.BrowserKeys).HasValue)
                route = route with { BrowserKeys = lastBmsBrowserMode.GetKeyCount().GetValueOrDefault() };

            switch (route.Kind)
            {
                case OmsPageKind.Rankings:
                    waitForReady(() => omsRankings, view => show(view, view));
                    break;
                case OmsPageKind.Profile:
                    waitForReady(() => userProfile, view => show(view, view));
                    break;
                case OmsPageKind.Chart:
                    waitForReady(() => beatmapSetOverlay, view => show(view, view));
                    break;
                case OmsPageKind.Community:
                case OmsPageKind.Topic:
                    waitForReady(() => omsCommunity, view => show(view, view));
                    break;
                case OmsPageKind.Help:
                    waitForReady(() => wikiOverlay, view => show(view, view));
                    break;
                case OmsPageKind.Board:
                    waitForReady(() => Ir, view =>
                    {
                        if (!isCurrent()) return;
                        HideOmsPages(view);
                        view.ReturnAction = OmsPages.Back;
                        view.ShowRoute(restore ? route with { BoardScroll = scroll } : route);
                    });
                    break;
                case OmsPageKind.Library:
                    waitingForBeatmapBrowser = isCurrent;
                    OverlayContainer previousBrowser = visibleBeatmapBrowser();
                    if (previousBrowser != null && (previousBrowser == BmsDownloads) != (route.Ruleset == "bms"))
                    {
                        hideOverlayForNavigation(previousBrowser);
                        previousBrowser.FinishTransforms();
                    }
                    if (route.Ruleset == "bms")
                        waitForReady(() => BmsDownloads, view => show(view, view));
                    else
                        waitForReady(() => ManiaDownloads, view => show(view, view));
                    break;
                case OmsPageKind.Account:
                    HideOmsPages();
                    ShowOmsAccount();
                    break;
                default:
                    waitForReady(() => news, view => show(view, view));
                    break;
            }

            void show<THeader>(FullscreenOverlay<THeader> overlay, IOmsPageOverlay page) where THeader : OverlayHeader
            {
                if (!isCurrent()) return;
                HideOmsPages(overlay);
                if (route.Kind == OmsPageKind.Library)
                {
                    waitingForBeatmapBrowser = null;
                    NotifyBeatmapBrowserShown(route);
                }
                overlay.ReturnAction = OmsPages.Back;
                overlay.Header.SetPageActions(OmsPages.Back,
                    () => page.ShowOmsPage(page.CurrentOmsRoute ?? route),
                    () => OpenUrlExternally((page.CurrentOmsRoute ?? route).WebsiteUrl(OmsIr.State.ServiceAddress)));
                displayed(page);
                if (restore) page.RestoreOmsPage(route, scroll);
                else page.ShowOmsPage(route);
            }

        }

        internal void HideOmsPages(OverlayContainer keep = null)
        {
            if (BmsDownloads != keep && BmsDownloads != null) BmsDownloads.ReturnAction = null;
            if (ManiaDownloads != keep && ManiaDownloads != null) ManiaDownloads.ReturnAction = null;
            foreach (var overlay in new OverlayContainer[] { news, wikiOverlay, omsRankings, userProfile, beatmapListing, beatmapSetOverlay, omsCommunity, Ir, BmsDownloads, ManiaDownloads })
                if (overlay != null && overlay != keep)
                    hideOverlayForNavigation(overlay);
        }

        private void hideOverlayForNavigation(OverlayContainer overlay)
        {
            if (overlay == Ir) Ir.HideForNavigation();
            else
            {
                if (overlay == BmsDownloads) BmsDownloads.ReturnAction = null;
                if (overlay == ManiaDownloads) ManiaDownloads.ReturnAction = null;
                overlay.Hide();
            }
        }

        public void ShowOmsChartDownload(string query, bool bms, int? bmsKeyCount = null)
        {
            var mode = bms ? OmsPlayModeExtensions.FromBmsKeyCount(bmsKeyCount.GetValueOrDefault()) ?? lastBmsBrowserMode : OmsPlayMode.Mania;
            OpenRelatedOmsPage(newBrowserRoute(mode, bms ? lastBmsBrowserSource : BrowserSource.Sayobot) with { Query = query });
        }

        public IEnumerable<OsuMenuItem> GetOmsBeatmapActions(BeatmapInfo beatmap)
        {
            if (!OmsWebsite.HasChart(beatmap))
                yield break;

            yield return new OsuMenuItem(CommonStrings.Details, MenuItemType.Standard, () => OpenOmsBeatmap(beatmap));
            yield return new OsuMenuItem("谱面排行榜", MenuItemType.Standard,
                () => OpenOmsPage(chartRoute(beatmap, OmsPageKind.Board)));
            if (OmsWebsite.Chart(OmsIr.State.ServiceAddress, beatmap) != null)
                yield return new OsuMenuItem(CommonStrings.CopyLink, MenuItemType.Standard, () =>
                {
                    string url = OmsWebsite.Chart(OmsIr.State.ServiceAddress, beatmap);
                    if (url != null)
                        CopyToClipboard(url);
                });
        }

        /// <summary>
        /// Show a beatmap's set as an overlay, displaying the given beatmap.
        /// </summary>
        /// <param name="beatmapId">The beatmap to show.</param>
        public void ShowBeatmap(int beatmapId)
        {
            if (!OnlineFeaturesEnabled || beatmapSetOverlay == null)
                return;

            waitForReady(() => beatmapSetOverlay, _ => beatmapSetOverlay.FetchAndShowBeatmap(beatmapId));
        }

        /// <summary>
        /// Shows the beatmap listing overlay, with the given <paramref name="query"/> in the search box.
        /// </summary>
        /// <param name="query">The query to search for.</param>
        public void SearchBeatmapSet(string query)
        {
            if (!OnlineFeaturesEnabled || beatmapListing == null)
                return;

            waitForReady(() => beatmapListing, _ => beatmapListing.ShowWithSearch(query));
        }

        public void FilterBeatmapSetGenre(SearchGenre genre)
        {
            if (!OnlineFeaturesEnabled || beatmapListing == null)
                return;

            waitForReady(() => beatmapListing, _ => beatmapListing.ShowWithGenreFilter(genre));
        }

        public void FilterBeatmapSetLanguage(SearchLanguage language)
        {
            if (!OnlineFeaturesEnabled || beatmapListing == null)
                return;

            waitForReady(() => beatmapListing, _ => beatmapListing.ShowWithLanguageFilter(language));
        }

        /// <summary>
        /// Show a wiki's page as an overlay
        /// </summary>
        /// <param name="path">The wiki page to show</param>
        public void ShowWiki(string path)
        {
            if (!OnlineFeaturesEnabled || wikiOverlay == null)
                return;

            waitForReady(() => wikiOverlay, _ => wikiOverlay.ShowPage(path));
        }

        /// <summary>
        /// Show changelog listing overlay
        /// </summary>
        public void ShowChangelogListing()
        {
            if (!OnlineFeaturesEnabled || changelogOverlay == null)
                return;

            waitForReady(() => changelogOverlay, _ => changelogOverlay.ShowListing());
        }

        /// <summary>
        /// Show changelog's build as an overlay
        /// </summary>
        /// <param name="version">The build version, including stream suffix.</param>
        public void ShowChangelogBuild(string version)
        {
            if (!OnlineFeaturesEnabled || changelogOverlay == null)
                return;

            waitForReady(() => changelogOverlay, _ => changelogOverlay.ShowBuild(version));
        }

        /// <summary>
        /// Joins a multiplayer or playlists room with the given <paramref name="id"/>.
        /// </summary>
        public void JoinRoom(long id)
        {
            if (!OnlineFeaturesEnabled)
                return;

            var request = new GetRoomRequest(id);
            request.Success += room =>
            {
                switch (room.Type)
                {
                    case MatchType.Playlists:
                        PresentPlaylist(room);
                        break;

                    default:
                        PresentMultiplayerMatch(room, string.Empty);
                        break;
                }
            };
            API.Queue(request);
        }

        /// <summary>
        /// Seeks to the provided <paramref name="timestamp"/> if the editor is currently open.
        /// Can also select objects as indicated by the <paramref name="timestamp"/> (depends on ruleset implementation).
        /// </summary>
        public void HandleTimestamp(string timestamp)
        {
            if (ScreenStack.CurrentScreen is not Editor editor)
            {
                Schedule(() => Notifications.Post(new SimpleErrorNotification
                {
                    Icon = FontAwesome.Solid.ExclamationTriangle,
                    Text = EditorStrings.MustBeInEditorToHandleLinks
                }));
                return;
            }

            editor.HandleTimestamp(timestamp, notifyOnError: true);
        }

        /// <summary>
        /// Present a skin select immediately.
        /// </summary>
        /// <param name="skin">The skin to select.</param>
        public void PresentSkin(SkinInfo skin)
        {
            var databasedSkin = SkinManager.Query(s => s.ID == skin.ID);

            if (databasedSkin == null)
            {
                Logger.Log("The requested skin could not be loaded.", LoggingTarget.Information);
                return;
            }

            SkinManager.CurrentSkinInfo.Value = databasedSkin;
        }

        /// <summary>
        /// Present a beatmap at song select immediately.
        /// The user should have already requested this interactively.
        /// </summary>
        /// <param name="beatmap">The beatmap to select.</param>
        /// <param name="difficultyCriteria">Optional predicate used to narrow the set of difficulties to select from when presenting.</param>
        /// <remarks>
        /// Among items satisfying the predicate, the order of preference is:
        /// <list type="bullet">
        /// <item>beatmap with recommended difficulty, as provided by <see cref="DifficultyRecommender"/>,</item>
        /// <item>first beatmap from the current ruleset,</item>
        /// <item>first beatmap from any ruleset.</item>
        /// </list>
        /// </remarks>
        public void PresentBeatmap(IBeatmapSetInfo beatmap, Predicate<BeatmapInfo> difficultyCriteria = null)
        {
            Logger.Log($"Beginning {nameof(PresentBeatmap)} with beatmap {beatmap}");
            Live<BeatmapSetInfo> databasedSet = null;

            if (beatmap.OnlineID > 0)
                databasedSet = BeatmapManager.QueryBeatmapSet(s => s.OnlineID == beatmap.OnlineID && !s.DeletePending);

            if (beatmap is BeatmapSetInfo localBeatmap)
                databasedSet ??= BeatmapManager.QueryBeatmapSet(s => s.Hash == localBeatmap.Hash && !s.DeletePending);

            if (databasedSet == null)
            {
                Logger.Log("The requested beatmap could not be loaded.", LoggingTarget.Information);
                return;
            }

            var detachedSet = databasedSet.PerformRead(s => s.Detach());

            if (detachedSet.DeletePending)
            {
                Logger.Log("The requested beatmap has since been deleted.", LoggingTarget.Information);
                return;
            }

            PerformFromScreen(screen =>
            {
                // Find beatmaps that match our predicate.
                var beatmaps = detachedSet.Beatmaps.Where(b => difficultyCriteria?.Invoke(b) ?? true).ToList();

                // Use all beatmaps if predicate matched nothing
                if (beatmaps.Count == 0)
                    beatmaps = detachedSet.Beatmaps.ToList();

                // Prefer recommended beatmap if recommendations are available, else fallback to a sane selection.
                var currentModeBeatmaps = Ruleset.Value.ShortName == "bms"
                    ? beatmaps.Where(b => b.GetNativeMode() == PlayModes.Current.Value).ToList()
                    : new List<BeatmapInfo>();
                var selection = difficultyRecommender.GetRecommendedBeatmap(currentModeBeatmaps)
                                ?? currentModeBeatmaps.FirstOrDefault()
                                ?? difficultyRecommender.GetRecommendedBeatmap(beatmaps)
                                ?? beatmaps.FirstOrDefault(b => b.Ruleset.Equals(Ruleset.Value))
                                ?? beatmaps.First();

                if (screen is IHandlePresentBeatmap presentableScreen)
                {
                    presentableScreen.PresentBeatmap(BeatmapManager.GetWorkingBeatmap(selection), selection.Ruleset);
                }
                else
                {
                    // Don't change the local ruleset if the user is on another ruleset and is showing converted beatmaps at song select.
                    // Eventually we probably want to check whether conversion is actually possible for the current ruleset.
                    bool requiresRulesetSwitch = selection.RequiresRulesetSwitch(Ruleset.Value, LocalConfig.Get<ConvertedBeatmapsDisplay>(OsuSetting.ConvertedBeatmapsDisplay) != ConvertedBeatmapsDisplay.Hidden);

                    if (requiresRulesetSwitch || Ruleset.Value.ShortName == "bms" && selection.Ruleset.ShortName == "bms")
                    {
                        selectNativeBeatmapMode(selection);
                        Beatmap.Value = BeatmapManager.GetWorkingBeatmap(selection);

                        Logger.Log($"Completing {nameof(PresentBeatmap)} with beatmap {beatmap} ruleset {selection.Ruleset}");
                    }
                    else
                    {
                        Beatmap.Value = BeatmapManager.GetWorkingBeatmap(selection);

                        Logger.Log($"Completing {nameof(PresentBeatmap)} with beatmap {beatmap} (maintaining ruleset)");
                    }
                }
            }, validScreens: new[]
            {
                typeof(SongSelect), typeof(IHandlePresentBeatmap)
            });
        }

        internal void ToggleBeatmapBrowser()
        {
            OverlayContainer visible = visibleBeatmapBrowser();
            if (visible is IOmsPageOverlay || waitingForBeatmapBrowser?.Invoke() == true)
            {
                waitingForBeatmapBrowser = null;
                OmsPages.BeginTemporaryPage();
                HideOmsPages();
                return;
            }
            OpenBeatmapBrowser();
        }

        internal void OpenBeatmapBrowser()
        {
            if (browserReadingStates.TryGetValue((BeatmapBrowserMode.Value, BeatmapBrowserSource.Value), out var saved))
            {
                OmsPages.OpenBrowser(saved.Route, saved.Scroll);
            }
            else OpenOmsPage(newBrowserRoute(BeatmapBrowserMode.Value, BeatmapBrowserSource.Value));
        }

        private OverlayContainer visibleBeatmapBrowser()
            => new OverlayContainer[] { BmsDownloads, ManiaDownloads }.FirstOrDefault(view => view?.State.Value == Visibility.Visible);

        private static OmsPageRoute newBrowserRoute(OmsPlayMode mode, BrowserSource source)
            => new OmsPageRoute
            {
                Kind = OmsPageKind.Library,
                Ruleset = mode.RulesetShortName(),
                BrowserKeys = mode.GetKeyCount().GetValueOrDefault(),
                BmsSource = source == BrowserSource.Alvorna ? BmsDownloadSource.Konmai : BmsDownloadSource.Ginger,
            };

        private void selectBrowser(OmsPlayMode mode, BrowserSource source)
        {
            if (mode != OmsPlayMode.Mania)
            {
                lastBmsBrowserMode = mode;
                lastBmsBrowserSource = source;
            }

            selectingBrowserSource = true;
            try
            {
                BeatmapBrowserMode.Value = mode;
                BeatmapBrowserSource.Value = source;
            }
            finally
            {
                selectingBrowserSource = false;
            }
        }

        private void saveBrowserReadingState(OverlayContainer visible)
        {
            if (visible is IOmsPageOverlay page && page.CurrentOmsRoute is { } route)
                browserReadingStates[(browserModeFor(route), browserSourceFor(route))] = (route, page.OmsScroll);
        }

        private void switchBeatmapBrowser(OmsPlayMode mode, BrowserSource source)
        {
            OverlayContainer previous = visibleBeatmapBrowser();
            saveBrowserReadingState(previous);
            selectBrowser(mode, source);

            if (previous == null && waitingForBeatmapBrowser?.Invoke() != true)
                return;

            var state = browserReadingStates.TryGetValue((mode, source), out var saved)
                ? saved : (newBrowserRoute(mode, source), 0f);
            OmsPages.ReplaceBrowserSource(state.Item1, state.Item2);
        }

        internal void SelectBeatmapBrowserMode(OmsPlayMode mode)
        {
            if (selectingBrowserSource || mode == BeatmapBrowserMode.Value)
                return;

            switchBeatmapBrowser(mode, mode == OmsPlayMode.Mania ? BrowserSource.Sayobot : lastBmsBrowserSource);
        }

        internal void NotifyBeatmapBrowserShown(OmsPageRoute route)
            => selectBrowser(browserModeFor(route), browserSourceFor(route));

        private OmsPlayMode browserModeFor(OmsPageRoute route)
            => route.Ruleset == "mania" ? OmsPlayMode.Mania : OmsPlayModeExtensions.FromBmsKeyCount(route.BrowserKeys) ?? lastBmsBrowserMode;

        private static BrowserSource browserSourceFor(OmsPageRoute route)
            => route.Ruleset == "mania" ? BrowserSource.Sayobot
                : route.BmsSource == BmsDownloadSource.Konmai ? BrowserSource.Alvorna : BrowserSource.Ginger;

        public bool PresentDownloadedBmsBeatmap(Guid beatmapId) => presentDownloadedBeatmap(beatmapId, "bms");

        public bool PresentDownloadedManiaBeatmap(Guid beatmapId) => presentDownloadedBeatmap(beatmapId, "mania");

        private bool presentDownloadedBeatmap(Guid beatmapId, string ruleset)
        {
            if (ScreenStack.CurrentScreen is Player)
            {
                Notifications.Post(new SimpleNotification { Text = BmsDownloadStrings.OutsideGameplay });
                return false;
            }

            if (BmsDownloads != null) BmsDownloads.ReturnAction = null;
            if (ManiaDownloads != null) ManiaDownloads.ReturnAction = null;
            BmsDownloads?.Hide();
            ManiaDownloads?.Hide();
            PerformFromScreen(screen =>
            {
                // Re-query at the end of navigation: the chart may have been removed while screens changed.
                var available = BeatmapManager.QueryBeatmap("ID == $0 AND Ruleset.ShortName == $1", beatmapId, ruleset);
                if (available == null)
                {
                    Notifications.Post(new SimpleNotification { Text = BmsDownloadStrings.NoLongerAvailable });
                    return;
                }

                var selection = available;
                var working = BeatmapManager.GetWorkingBeatmap(selection);
                selectNativeBeatmapMode(selection);
                if (screen is IHandlePresentBeatmap presentable)
                    presentable.PresentBeatmap(working, selection.Ruleset);
                else
                    Beatmap.Value = working;
            }, new[] { typeof(SongSelect), typeof(IHandlePresentBeatmap) });
            return true;
        }

        private void selectNativeBeatmapMode(BeatmapInfo beatmap)
        {
            if (beatmap.GetNativeMode() is OmsPlayMode mode)
                PlayModes.Select(mode);
            else
                Ruleset.Value = beatmap.Ruleset;
        }

        private ProgressNotification getDownloadNotification(object task, string title, Action cancel)
        {
            if (downloadNotifications.TryGetValue(task, out var notification))
                return notification;

            notification = new ProgressNotification
            {
                Text = title,
                CancelRequested = () => { cancel(); return true; },
            };
            downloadNotifications.Add(task, notification);
            // Queued progress may arrive after dismissal. Remember the dismissal only for the lifetime of this task.
            notification.Closed += () => downloadNotifications.AddOrUpdate(task, null);
            Notifications.Post(notification);
            return notification;
        }

        private void onBmsDownloadChanged(BmsDownloadTask task) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            var notification = getDownloadNotification(task, task.Package.Name, task.Cancel);
            if (notification?.Ongoing != true)
                return;

            var progress = task.Progress;
            LocalisableString label = progress.State switch
            {
                BmsDownloadState.Queued => BmsDownloadStrings.Queued,
                BmsDownloadState.Importing => BmsDownloadStrings.Importing,
                _ => BmsDownloadStrings.Downloading,
            };
            notification.Text = LocalisableString.Format("{0} · {1}", task.Package.Name, label);
            notification.Progress = progress.TotalBytes > 0 ? (float)Math.Clamp((double)progress.Bytes / progress.TotalBytes.Value, 0, 1) : 0;

            switch (progress.State)
            {
                case BmsDownloadState.Completed:
                    var target = progress.Imported.First(b => b.Md5 == task.RequestedMd5).BeatmapId;
                    notification.CompletionText = LocalisableString.Format("{0} · {1}", task.Package.Name, BmsDownloadStrings.Available);
                    notification.CompletionClickAction = () => PresentDownloadedBmsBeatmap(target);
                    notification.State = ProgressNotificationState.Completed;
                    break;

                case BmsDownloadState.Failed:
                    notification.State = ProgressNotificationState.Cancelled;
                    Notifications.Post(new SimpleErrorNotification { Text = LocalisableString.Format("{0} · {1}", task.Package.Name, BmsDownloadStrings.Failure(progress.Failure)) });
                    break;

                case BmsDownloadState.Cancelled:
                    notification.State = ProgressNotificationState.Cancelled;
                    break;

                default:
                    notification.State = progress.State == BmsDownloadState.Queued ? ProgressNotificationState.Queued : ProgressNotificationState.Active;
                    break;
            }
        });

        private void onManiaDownloadChanged(ManiaDownloadTask task) => Schedule(() =>
        {
            if (IsDisposed)
                return;

            var notification = getDownloadNotification(task, task.Set.Title, task.Cancel);
            if (notification?.Ongoing != true)
                return;

            var progress = task.Progress;
            LocalisableString label = progress.State switch
            {
                ManiaDownloadState.Queued => BmsDownloadStrings.Queued,
                ManiaDownloadState.Importing => BmsDownloadStrings.Importing,
                _ => BmsDownloadStrings.Downloading,
            };
            notification.Text = LocalisableString.Format("{0} · {1}", task.Set.Title, label);
            notification.Progress = progress.TotalBytes > 0 ? (float)Math.Clamp((double)progress.Bytes / progress.TotalBytes.Value, 0, 1) : 0;

            switch (progress.State)
            {
                case ManiaDownloadState.Completed:
                    var target = progress.Imported.First(b => b.OnlineId == task.RequestedBeatmapId).BeatmapId;
                    notification.CompletionText = LocalisableString.Format("{0} · {1}", task.Set.Title, BmsDownloadStrings.Available);
                    notification.CompletionClickAction = () => PresentDownloadedManiaBeatmap(target);
                    notification.State = ProgressNotificationState.Completed;
                    break;

                case ManiaDownloadState.Failed:
                    notification.State = ProgressNotificationState.Cancelled;
                    Notifications.Post(new SimpleErrorNotification { Text = LocalisableString.Format("{0} · {1}", task.Set.Title, BmsDownloadStrings.ManiaFailure(progress.Failure)) });
                    break;

                case ManiaDownloadState.Cancelled:
                    notification.State = ProgressNotificationState.Cancelled;
                    break;

                default:
                    notification.State = progress.State == ManiaDownloadState.Queued ? ProgressNotificationState.Queued : ProgressNotificationState.Active;
                    break;
            }
        });

        /// <summary>
        /// Join a multiplayer match immediately.
        /// </summary>
        /// <param name="room">The room to join.</param>
        /// <param name="password">The password to join the room, if any is given.</param>
        public void PresentMultiplayerMatch(Room room, string password)
        {
            if (room.HasEnded)
            {
                // TODO: Eventually it should be possible to display ended multiplayer rooms in game too,
                // but it generally will require turning off the entirety of communication with spectator server which is currently embedded into multiplayer screens.
                Notifications.Post(new SimpleNotification
                {
                    Text = NotificationsStrings.MultiplayerRoomEnded,
                    Activated = () =>
                    {
                        OpenUrlExternally($@"/multiplayer/rooms/{room.RoomID}");
                        return true;
                    }
                });
                return;
            }

            PerformFromScreen(screen =>
            {
                if (!(screen is Multiplayer multiplayer))
                    screen.Push(multiplayer = new Multiplayer());

                multiplayer.Join(room, password);
            });
            // TODO: We should really be able to use `validScreens: new[] { typeof(Multiplayer) }` here
            // but `PerformFromScreen` doesn't understand nested stacks.
        }

        /// <summary>
        /// Join a playlist immediately.
        /// </summary>
        /// <param name="room">The playlist to join.</param>
        public void PresentPlaylist(Room room)
        {
            PerformFromScreen(screen =>
            {
                if (!(screen is Playlists playlists))
                    screen.Push(playlists = new Playlists());

                playlists.Join(room);
            });
            // TODO: We should really be able to use `validScreens: new[] { typeof(Playlists) }` here
            // but `PerformFromScreen` doesn't understand nested stacks.
        }

        /// <summary>
        /// Present a score's replay immediately.
        /// The user should have already requested this interactively.
        /// </summary>
        public void PresentScore(IScoreInfo score, ScorePresentType presentType = ScorePresentType.Results)
        {
            Logger.Log($"Beginning {nameof(PresentScore)} with score {score}");

            Score replay = null;
            ScoreInfo localScore;
            if (presentType == ScorePresentType.Gameplay)
            {
                try
                {
                    replay = ScoreManager.GetScore(score);
                }
                catch (LegacyScoreDecoder.BeatmapNotFoundException notFound) when (API.IsLoggedIn)
                {
                    var req = new GetBeatmapRequest(new BeatmapInfo { MD5Hash = notFound.Hash });
                    req.Success += res => Notifications.Post(new MissingBeatmapNotification(res, notFound.Hash, null));
                    API.Queue(req);
                    return;
                }
                catch (Exception ex) when (ex is LegacyScoreDecoder.BeatmapNotFoundException || WorkingBeatmap.IsFileReadFailure(ex))
                {
                    Logger.Log($"Could not read replay or source beatmap: {ex}", LoggingTarget.Information);
                }

                if (replay == null)
                {
                    Notifications.Post(new SimpleErrorNotification { Text = PlayerLoaderOmsStrings.ReplayReadFailed });
                    return;
                }

                localScore = replay.ScoreInfo;
            }
            else
            {
                localScore = ScoreManager.GetLocalScoreInfo(score);
                if (localScore == null)
                    return;
            }

            var databasedBeatmap = localScore.BeatmapInfo;
            Debug.Assert(databasedBeatmap != null);

            // This should be able to be performed from song select always, but that is disabled for now
            // due to the weird decoupled ruleset logic (which can cause a crash in certain filter scenarios).
            //
            // As a special case, if the beatmap and ruleset already match, allow immediately displaying the score from song select.
            // This is guaranteed to not crash, and feels better from a user's perspective (ie. if they are clicking a score in the
            // song select leaderboard).
            // Similar exemptions are made here for daily challenge where it is guaranteed that beatmap and ruleset match.
            // `OnlinePlayScreen` is excluded because when resuming back to it,
            // `RoomSubScreen` changes the global beatmap to the next playlist item on resume,
            // which may not match the score, and thus crash.
            IEnumerable<Type> validScreens =
                Beatmap.Value.BeatmapInfo.Equals(databasedBeatmap) && Ruleset.Value.Equals(localScore.Ruleset)
                    ? new[] { typeof(SongSelect), typeof(DailyChallenge) }
                    : Array.Empty<Type>();

            PerformFromScreen(screen =>
            {
                Logger.Log($"{nameof(PresentScore)} updating beatmap ({databasedBeatmap}) and ruleset ({localScore.Ruleset}) to match score");

                // some screens (mostly online) disable the ruleset/beatmap bindable.
                // attempting to set the ruleset/beatmap in that state will crash.
                // however, the `validScreens` pre-check above should ensure that we actually never come from one of those screens
                // while simultaneously having mismatched ruleset/beatmap.
                // therefore this is just a safety against touching the possibly-disabled bindables if we don't actually have to touch them.
                // if it ever fails, then this probably *should* crash anyhow (so that we can fix it).
                if (localScore.Ruleset.ShortName == "bms" && databasedBeatmap.GetNativeMode() is OmsPlayMode mode)
                    PlayModes.Select(mode);
                else if (!Ruleset.Value.Equals(localScore.Ruleset))
                    Ruleset.Value = localScore.Ruleset;

                if (!Beatmap.Value.BeatmapInfo.Equals(databasedBeatmap))
                    Beatmap.Value = BeatmapManager.GetWorkingBeatmap(databasedBeatmap);

                var currentLeaderboard = LeaderboardManager.CurrentCriteria;
                string scoreDisplayBucket = localScore.Ruleset.CreateInstance().GetScoreDisplayBucket(localScore);

                bool leaderboardBeatmapMatches = currentLeaderboard != null && databasedBeatmap.Equals(currentLeaderboard.Beatmap);
                bool leaderboardRulesetMatches = currentLeaderboard != null && localScore.Ruleset.Equals(currentLeaderboard.Ruleset);
                bool leaderboardScoreBucketMatches = currentLeaderboard != null && currentLeaderboard.ScoreDisplayBucket == scoreDisplayBucket;

                if (!leaderboardBeatmapMatches || !leaderboardRulesetMatches || !leaderboardScoreBucketMatches)
                {
                    var newLeaderboard = currentLeaderboard != null
                        ? currentLeaderboard with { Beatmap = databasedBeatmap, Ruleset = localScore.Ruleset, ScoreDisplayBucket = scoreDisplayBucket }
                        : new LeaderboardCriteria(databasedBeatmap, localScore.Ruleset, LeaderboardManager.DefaultScope, null, ScoreDisplayBucket: scoreDisplayBucket);
                    LeaderboardManager.FetchWithCriteria(newLeaderboard);
                }

                switch (presentType)
                {
                    case ScorePresentType.Gameplay:
                        screen.Push(new ReplayPlayerLoader(replay));
                        break;

                    case ScorePresentType.Results:
                        if (LocalConfig.Get<bool>(OsuSetting.UseResultsV2))
                            screen.Push(new SoloResultsScreenV2(localScore));
                        else
                            screen.Push(new SoloResultsScreen(localScore));
                        break;
                }
            }, validScreens: validScreens);
        }

        public override Task Import(ImportTask[] imports, ImportParameters parameters = default)
        {
            // encapsulate task as we don't want to begin the import process until in a ready state.

            // ReSharper disable once AsyncVoidLambda
            // TODO: This is bad because `new Task` doesn't have a Func<Task?> override.
            // Only used for android imports and a bit of a mess. Probably needs rethinking overall.
            var importTask = new Task(async () => await base.Import(imports, parameters).ConfigureAwait(false));

            waitForReady(() => this, _ => importTask.Start());

            return importTask;
        }

        protected virtual Loader CreateLoader() => new Loader();

        protected virtual UpdateManager CreateUpdateManager() => new UpdateManager();

        /// <summary>
        /// Adjust the globally applied <see cref="DrawSizePreservingFillContainer.TargetDrawSize"/> in every <see cref="ScalingContainer"/>.
        /// Useful for changing how the game handles different aspect ratios.
        /// </summary>
        public virtual Vector2 ScalingContainerTargetDrawSize { get; } = DEFAULT_TARGET_DRAW_SIZE;

        protected override Container CreateScalingContainer() => new ScalingContainer(ScalingMode.Everything);

        #region Beatmap progression

        private void beatmapChanged(ValueChangedEvent<WorkingBeatmap> beatmap)
        {
            beatmap.OldValue?.CancelAsyncLoad();
            beatmap.NewValue?.BeginAsyncLoad();
            updateWindowTitle();
        }

        private void updateWindowTitle()
        {
            if (Host.Window == null)
                return;

            string newTitle;

            switch (configUserActivity.Value)
            {
                default:
                    newTitle = Name;
                    break;

                case UserActivity.InGame:
                case UserActivity.TestingBeatmap:
                case UserActivity.WatchingReplay:
                    newTitle = $"{Name} - {Beatmap.Value.BeatmapInfo.GetDisplayTitleRomanisable(true, false)}";
                    break;

                case UserActivity.EditingBeatmap:
                    newTitle = $"{Name} - {Beatmap.Value.BeatmapInfo.Path ?? "new beatmap"}";
                    break;
            }

            if (newTitle != Host.Window.Title)
                Host.Window.Title = newTitle;
        }

        private void modsChanged(ValueChangedEvent<IReadOnlyList<Mod>> mods)
        {
            // a lease may be taken on the mods bindable, at which point we can't really ensure valid mods.
            if (SelectedMods.Disabled)
                return;

            if (!ModUtils.CheckValidForGameplay(mods.NewValue, out var invalid))
            {
                // ensure we always have a valid set of mods.
                SelectedMods.Value = mods.NewValue.Except(invalid).ToArray();
            }
        }

        #endregion

        private PerformFromMenuRunner performFromMainMenuTask;

        private CancellationTokenSource managedSkinFolderScanCancellation;
        private Task managedSkinFolderScanTask;

        public void PerformFromScreen(Action<IScreen> action, IEnumerable<Type> validScreens = null)
        {
            performFromMainMenuTask?.Cancel();
            Add(performFromMainMenuTask = new PerformFromMenuRunner(action, validScreens, () => ScreenStack.CurrentScreen));
        }

        public override void AttemptExit()
        {
            // The main menu exit implementation gives the user a chance to interrupt the exit process if needed.
            PerformFromScreen(menu => menu.Exit(), new[] { typeof(MainMenu) });
        }

        /// <summary>
        /// Wait for the game (and target component) to become loaded and then run an action.
        /// </summary>
        /// <param name="retrieveInstance">A function to retrieve a (potentially not-yet-constructed) target instance.</param>
        /// <param name="action">The action to perform on the instance when load is confirmed.</param>
        /// <typeparam name="T">The type of the target instance.</typeparam>
        private void waitForReady<T>(Func<T> retrieveInstance, Action<T> action)
            where T : Drawable
        {
            var instance = retrieveInstance();

            if (ScreenStack == null || ScreenStack.CurrentScreen is StartupScreen || instance?.IsLoaded != true)
                Schedule(() => waitForReady(retrieveInstance, action));
            else
                action(instance);
        }

        protected override void Dispose(bool isDisposing)
        {
            stopManagedSkinFolderScan();

            if (bmsDownloadManager != null)
            {
                bmsDownloadManager.TaskChanged -= onBmsDownloadChanged;
                bmsDownloadManager.Dispose();
            }

            if (maniaDownloadManager != null)
            {
                maniaDownloadManager.TaskChanged -= onManiaDownloadChanged;
                maniaDownloadManager.Dispose();
            }

            // Without this, tests may deadlock due to cancellation token not becoming cancelled before disposal.
            // To reproduce, run `TestSceneButtonSystemNavigation` ensuring `TestConstructor` runs before `TestFastShortcutKeys`.
            detachedBeatmapStore?.Dispose();

            base.Dispose(isDisposing);

            sentryLogger.Dispose();

            if (Host?.Window != null)
                Host.Window.DragDrop -= onWindowDragDrop;

            Logger.NewEntry -= forwardGeneralLogToNotifications;
            Logger.NewEntry -= forwardTabletLogToNotifications;
        }

        protected override IDictionary<FrameworkSetting, object> GetFrameworkConfigDefaults()
        {
            return new Dictionary<FrameworkSetting, object>
            {
                // General expectation that osu! starts in fullscreen by default (also gives the most predictable performance).
                // However, macOS is bound to have issues when using exclusive fullscreen as it takes full control away from OS, therefore borderless is default there.
                { FrameworkSetting.WindowMode, RuntimeInfo.OS == RuntimeInfo.Platform.macOS ? WindowMode.Borderless : WindowMode.Fullscreen },
                { FrameworkSetting.VolumeUniversal, 0.6 },
                { FrameworkSetting.VolumeMusic, 0.6 },
                { FrameworkSetting.VolumeEffect, 0.6 },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            // Host bootstrap loads dependencies before the update thread starts. Restore the saved selection
            // here so publication runs on that thread, before constructing the initial screen graph.
            migrateSkinConfiguration(configSkin);
            migrateSkinConfiguration(configBmsSkin);
            migrateSkinConfiguration(configManiaSkin);
            normaliseSkinConfiguration(configSkin);

            initialiseSkinConfiguration("bms", configBmsSkin);
            initialiseSkinConfiguration("mania", configManiaSkin);
            if (string.IsNullOrWhiteSpace(configSkin.Value))
                configSkin.Value = SkinInfo.OMS_SKIN.ToString();

            applyConfiguredSkin(Ruleset.Value?.ShortName);
            skinConfigurationReady = true;

            var languages = Enum.GetValues<Language>();

            var mappings = languages.Select(language =>
            {
#if DEBUG
                if (language == Language.debug)
                    return new LocaleMapping("debug", new DebugLocalisationStore());
#endif

                string cultureCode = language.ToCultureCode();

                try
                {
                    return new LocaleMapping(new ResourceManagerLocalisationStore(cultureCode));
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, $"Could not load localisations for language \"{cultureCode}\"");
                    return null;
                }
            }).Where(m => m != null);

            Localisation.AddLocaleMappings(mappings);

            // The next time this is updated is in UpdateAfterChildren, which occurs too late and results
            // in the cursor being shown for a few frames during the intro.
            // This prevents the cursor from showing until we have a screen with CursorVisible = true
            GlobalCursorDisplay.ShowCursor = menuScreen?.CursorVisible ?? false;

            // todo: all archive managers should be able to be looped here.
            SkinManager.PostNotification = n => Notifications.Post(n);
            if (!SkinManager.IsGameplaySkinInstallationAvailable)
                Notifications.Post(new SimpleErrorNotification { Text = SkinManager.GameplaySkinInstallationRepairMessage });
            SkinManager.PresentImport = items => PresentSkin(items.First().Value);

            BeatmapManager.PostNotification = n => Notifications.Post(n);
            BeatmapManager.PresentImport = items => PresentBeatmap(items.First().Value);

            BeatmapDownloader.PresentDialog = d => dialogOverlay.Push(d);
            LocalConfig.BindWith(OsuSetting.PreferNoVideo, BeatmapDownloader.PreferNoVideo);

            BeatmapDownloader.PostNotification = n => Notifications.Post(n);
            ScoreDownloader.PostNotification = n => Notifications.Post(n);

            if (bmsDownloadManager != null)
                bmsDownloadManager.TaskChanged += onBmsDownloadChanged;
            if (maniaDownloadManager != null)
                maniaDownloadManager.TaskChanged += onManiaDownloadChanged;

            ScoreManager.PostNotification = n => Notifications.Post(n);
            ScoreManager.PresentImport = items => PresentScore(items.First().Value);

            MultiplayerClient.PostNotification = n => Notifications.Post(n);
            MultiplayerClient.PresentMatch = PresentMultiplayerMatch;

            if (API is APIAccess api)
                api.PostNotification = n => Notifications.Post(n);

            ScreenFooter.InputReceptor inputReceptor;

            Dependencies.CacheAs(idleTracker = new GameIdleTracker(6000));

            var sessionIdleTracker = new GameIdleTracker(300000);
            sessionIdleTracker.IsIdle.BindValueChanged(idle =>
            {
                if (idle.NewValue)
                    SessionStatics.ResetAfterInactivity();
            });

            Add(sessionIdleTracker);

            Container logoContainer;

            AddRange(new Drawable[]
            {
                ScreenOffsetContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        ScreenContainer = new ScalingContainer(ScalingMode.ExcludeOverlays)
                        {
                            RelativeSizeAxes = Axes.Both,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Children = new Drawable[]
                            {
                                screenContent = new Container
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Children = new Drawable[]
                                    {
                                        inputReceptor = new ScreenFooter.InputReceptor(),
                                        ScreenStack = new OsuScreenStack { RelativeSizeAxes = Axes.Both },
                                        logoContainer = new Container { RelativeSizeAxes = Axes.Both },
                                        footerBasedOverlayContent = new Container
                                        {
                                            Depth = -1,
                                            RelativeSizeAxes = Axes.Both,
                                        },
                                        footerContainer = new PopoverContainer
                                        {
                                            // Ensure the footer is displayed above any content and/or overlays.
                                            Depth = -1,
                                            RelativeSizeAxes = Axes.Both,
                                            Child = screenStackFooter = new ScreenStackFooter(ScreenStack, inputReceptor)
                                            {
                                                RequestLogoInFront = inFront => screenContent.ChangeChildDepth(logoContainer, inFront ? float.MinValue : 0),
                                                BackButtonPressed = handleBackButton
                                            },
                                        },
                                    }
                                },
                            }
                        },
                    }
                },
                overlayOffsetContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        overlayContent = new Container { RelativeSizeAxes = Axes.Both },
                        leftFloatingOverlayContent = new Container { RelativeSizeAxes = Axes.Both },
                        rightFloatingOverlayContent = new Container { RelativeSizeAxes = Axes.Both },
                    }
                },
                topMostOverlayContent = new Container { RelativeSizeAxes = Axes.Both },
                idleTracker,
                new ConfineMouseTracker(),
            });

            // Load volume overlay before anything else, so users can adjust volume as soon as feasible after startup.
            loadComponentSingleFile(volume = new VolumeOverlay(), leftFloatingOverlayContent.Add, true);
            Add(new ScrollAdjustsVolume(requireAltPressed: true));

            Dependencies.Cache(ScreenFooter);

            ScreenStack.ScreenPushed += screenPushed;
            ScreenStack.ScreenExited += screenExited;

            loadComponentSingleFile(fpsCounter = new FPSCounter
            {
                Anchor = Anchor.BottomRight,
                Origin = Anchor.BottomRight,
                Margin = new MarginPadding(5),
            }, topMostOverlayContent.Add);

            if (!IsDeployedBuild)
                loadComponentSingleFile(devBuildBanner = new DevBuildBanner(), ScreenContainer.Add);

            loadComponentSingleFile(osuLogo, _ =>
            {
                osuLogo.SetupDefaultContainer(logoContainer);

                // Loader has to be created after the logo has finished loading as Loader performs logo transformations on entering.
                ScreenStack.Push(CreateLoader().With(l => l.RelativeSizeAxes = Axes.Both));
            });

            LocalUserStatisticsProvider statisticsProvider;

            loadComponentSingleFile(statisticsProvider = new LocalUserStatisticsProvider(), Add, true);
            loadComponentSingleFile(difficultyRecommender = new DifficultyRecommender(statisticsProvider), Add, true);
            loadComponentSingleFile(new UserStatisticsWatcher(statisticsProvider), Add, true);
            loadComponentSingleFile(Toolbar = new Toolbar
            {
                OnHome = delegate
                {
                    CloseAllOverlays(false);

                    if (menuScreen?.GetChildScreen() != null)
                        menuScreen.MakeCurrent();
                },
            }, topMostOverlayContent.Add);

            onScreenDisplay = new OnScreenDisplay();

            onScreenDisplay.BeginTracking(this, frameworkConfig);
            onScreenDisplay.BeginTracking(this, LocalConfig);

            loadComponentSingleFile(onScreenDisplay, Add, true);

            loadComponentSingleFile<INotificationOverlay>(Notifications.With(d =>
            {
                d.Anchor = Anchor.TopRight;
                d.Origin = Anchor.TopRight;
            }), rightFloatingOverlayContent.Add, true);

            loadComponentSingleFile(legacyImportManager, Add);

            loadComponentSingleFile(screenshotManager, Add);

            // dependency on notification overlay, dependent by settings overlay
            loadComponentSingleFile(CreateUpdateManager(), Add, true);

            // overlay elements
            loadComponentSingleFile(FirstRunOverlay = new FirstRunSetupOverlay(), footerBasedOverlayContent.Add, true);
            loadComponentSingleFile(new ManageCollectionsDialog(), overlayContent.Add, true);

            RankingsOverlay rankingsOverlay = null;

            if (OnlineFeaturesEnabled)
            {
                loadComponentSingleFile(dashboard = new DashboardOverlay(), overlayContent.Add, true);
                loadComponentSingleFile(channelManager = new ChannelManager(API), Add, true);
                loadComponentSingleFile(chatOverlay = new ChatOverlay(), overlayContent.Add, true);
                loadComponentSingleFile(new MessageNotifier(), Add, true);
            }

            if (OnlineFeaturesEnabled)
                loadComponentSingleFile(beatmapListing = new BeatmapListingOverlay(), overlayContent.Add, true);
            loadComponentSingleFile(news = new NewsOverlay(!OnlineFeaturesEnabled), overlayContent.Add, true);
            rankingsOverlay = loadComponentSingleFile(omsRankings = new RankingsOverlay(!OnlineFeaturesEnabled), overlayContent.Add, true);
            loadComponentSingleFile(beatmapSetOverlay = new BeatmapSetOverlay(!OnlineFeaturesEnabled), overlayContent.Add, true);
            loadComponentSingleFile(wikiOverlay = new WikiOverlay(!OnlineFeaturesEnabled), overlayContent.Add, true);
            loadComponentSingleFile(omsCommunity = new OmsCommunityOverlay(), overlayContent.Add, true);
            loadComponentSingleFile(OmsPages = new OmsPageNavigator(), Add, true);

            if (BmsDownloadsEnabled)
                loadComponentSingleFile(BmsDownloads = new BmsDownloadOverlay(), overlayContent.Add, true);
            if (ManiaDownloadsEnabled)
                loadComponentSingleFile(ManiaDownloads = CreateManiaDownloadOverlay(), overlayContent.Add, true);

            foreach (var browser in new OverlayContainer[] { BmsDownloads, ManiaDownloads }.Where(view => view != null))
                browser.State.BindValueChanged(change =>
                {
                    if (change.OldValue == Visibility.Visible && change.NewValue == Visibility.Hidden)
                        saveBrowserReadingState(browser);
                });

            loadComponentSingleFile(Ir = new OmsIrOverlay(), overlayContent.Add, true);

            loadComponentSingleFile(Settings = new SettingsOverlay(), leftFloatingOverlayContent.Add, true);

            if (OnlineFeaturesEnabled)
                loadComponentSingleFile(changelogOverlay = new ChangelogOverlay(), overlayContent.Add, true);

            if (OnlineFeaturesEnabled)
            {
                loadComponentSingleFile(userProfile = new UserProfileOverlay(), overlayContent.Add, true);
            }
            else
                loadComponentSingleFile(userProfile = new UserProfileOverlay(true), overlayContent.Add, true);

            loadComponentSingleFile(skinEditor = new SkinEditorOverlay(ScreenContainer), overlayContent.Add, true);

            loadComponentSingleFile(Account = new LoginOverlay(!OnlineFeaturesEnabled)
            {
                Anchor = Anchor.TopRight,
                Origin = Anchor.TopRight,
            }, rightFloatingOverlayContent.Add, true);

            loadComponentSingleFile(nowPlayingOverlay = new NowPlayingOverlay
            {
                Anchor = Anchor.TopRight,
                Origin = Anchor.TopRight,
            }, rightFloatingOverlayContent.Add, true);

            if (OnlineFeaturesEnabled)
                loadComponentSingleFile(new AccountCreationOverlay(), topMostOverlayContent.Add, true);

            loadComponentSingleFile<IDialogOverlay>(dialogOverlay = new DialogOverlay(), topMostOverlayContent.Add, true);
            loadComponentSingleFile(new MedalOverlay(), topMostOverlayContent.Add);

            loadComponentSingleFile(new BackgroundDataStoreProcessor(), Add);
            loadComponentSingleFile<BeatmapStore>(detachedBeatmapStore = new RealmDetachedBeatmapStore(), Add, true);
            loadComponentSingleFile(new QueueController(), Add, true);

            Add(externalLinkOpener = new ExternalLinkOpener());
            Add(new MusicKeyBindingHandler());

            if (OnlineFeaturesEnabled)
            {
                Add(new OnlineStatusNotifier(() => ScreenStack.CurrentScreen));
                Add(new FriendPresenceNotifier());
            }

            // side overlays which cancel each other.
            var singleDisplaySideOverlays = new OverlayContainer[] { Settings, Notifications, FirstRunOverlay, Account, nowPlayingOverlay };

            foreach (var overlay in singleDisplaySideOverlays)
            {
                overlay.State.ValueChanged += state =>
                {
                    if (state.NewValue == Visibility.Hidden) return;

                    singleDisplaySideOverlays.Where(o => o != overlay).ForEach(o => o.Hide());
                };
            }

            // eventually informational overlays should be displayed in a stack, but for now let's only allow one to stay open at a time.
            var informationalOverlays = new OverlayContainer[] { beatmapSetOverlay, userProfile }.Where(o => o != null).ToArray();

            foreach (var overlay in informationalOverlays)
            {
                overlay.State.ValueChanged += state =>
                {
                    if (state.NewValue != Visibility.Hidden)
                        showOverlayAboveOthers(overlay, informationalOverlays);
                };
            }

            // ensure only one of these overlays are open at once.
            var singleDisplayOverlays = new OverlayContainer[] { chatOverlay, news, dashboard, beatmapListing, changelogOverlay, rankingsOverlay, wikiOverlay, omsCommunity, BmsDownloads, ManiaDownloads, Ir }.Where(o => o != null).ToArray();

            foreach (var overlay in singleDisplayOverlays)
            {
                overlay.State.ValueChanged += state =>
                {
                    // informational overlays should be dismissed on a show or hide of a full overlay.
                    informationalOverlays.ForEach(o => o.Hide());

                    if (state.NewValue != Visibility.Hidden)
                        showOverlayAboveOthers(overlay, singleDisplayOverlays);
                };
            }

            OverlayActivationMode.ValueChanged += mode =>
            {
                if (mode.NewValue != OverlayActivation.All) CloseAllOverlays();
            };

            // Importantly, this should be run after binding PostNotification to the import handlers so they can present the import after game startup.
            handleStartupImport();

            startManagedSkinFolderScan();

            if (Dependencies.Get<IWebSocketProvider>() is { } provider)
            {
                AddRange([
                    new UserActivityWebSocketDataSource(provider),
                    new BeatmapStateWebSocketDataSource(provider)
                ]);
            }
        }

        private void startManagedSkinFolderScan()
        {
            var cancellation = new CancellationTokenSource();
            managedSkinFolderScanCancellation = cancellation;
            managedSkinFolderScanTask = Task.Run(() => performManagedSkinFolderStartup(cancellation.Token), cancellation.Token);
        }

        /// <summary>
        /// Refreshes the fixed skin folder after earlier discovery has finished. Called on the update thread.
        /// </summary>
        internal Task<SkinManagedFolderScanResult> RefreshManagedSkinFoldersAsync()
        {
            CancellationToken cancellationToken = managedSkinFolderScanCancellation.Token;
            Task previousScan = managedSkinFolderScanTask;
            Task<SkinManagedFolderScanResult> refresh = Task.Run(async () =>
            {
                await previousScan.ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                using SkinManagedFolderOperationCoordinator.Lease lease =
                    SkinManager.ManagedFolderOperationCoordinator.EnterStartupSequence(cancellationToken);
                PerformManagedSkinFolderMutationRecovery(cancellationToken);
                return scanManagedSkinFolders(cancellationToken);
            }, cancellationToken);

            // Disposal cancels and joins the entire chain before releasing Realm.
            managedSkinFolderScanTask = refresh;
            return refresh;
        }

        private void stopManagedSkinFolderScan()
        {
            CancellationTokenSource cancellation = Interlocked.Exchange(ref managedSkinFolderScanCancellation, null);
            Task scanTask = Interlocked.Exchange(ref managedSkinFolderScanTask, null);

            try
            {
                cancellation?.Cancel();
            }
            catch
            {
                // Cancellation callback failures must not bypass the join below.
            }

            try
            {
                scanTask?.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException) when (cancellation?.IsCancellationRequested == true)
            {
            }
            catch
            {
                // Observe unexpected failures without exposing a potentially path-bearing exception.
                Logger.Log("Managed skin folder scan ended unexpectedly.", level: LogLevel.Error);
            }
            finally
            {
                cancellation?.Dispose();
            }
        }

        /// <summary>
        /// Re-runs durable managed-folder mutation recovery immediately before startup discovery.
        /// </summary>
        /// <remarks>
        /// The same recovery is primed by <see cref="SkinManager"/> construction before configured skin selection. This
        /// second idempotent pass fixes the worker ordering at recovery-before-scanner and catches a journal which may
        /// have appeared during startup.
        /// </remarks>
        protected virtual void PerformManagedSkinFolderMutationRecovery(CancellationToken cancellationToken)
        {
            SkinManager.RecoverManagedFolderMutations(cancellationToken);
        }

        private void performManagedSkinFolderStartup(CancellationToken cancellationToken)
        {
            using SkinManagedFolderOperationCoordinator.Lease startupLease =
                SkinManager.ManagedFolderOperationCoordinator.EnterStartupSequence(cancellationToken);
            PerformManagedSkinFolderMutationRecovery(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            PerformManagedSkinFolderScan(cancellationToken);
        }

        /// <summary>
        /// Performs the one-shot managed skin folder scan on a worker thread after mutation recovery.
        /// </summary>
        /// <remarks>
        /// This method must not wait on the update scheduler because disposal synchronously joins it before Realm is
        /// released. It is virtual only to allow deterministic headless lifecycle coverage.
        /// </remarks>
        protected virtual void PerformManagedSkinFolderScan(CancellationToken cancellationToken)
            => scanManagedSkinFolders(cancellationToken);

        private SkinManagedFolderScanResult scanManagedSkinFolders(CancellationToken cancellationToken)
        {
            var scanner = new SkinManagedFolderScanner(
                ClientRealm,
                new WindowsSkinManagedFolderDiscoverySource(Storage),
                SkinManager.ManagedFolderOperationCoordinator);

            return scanner.Scan(cancellationToken);
        }

        private void handleBackButton()
        {
            // TODO: this is SUPER SUPER bad.
            // It can potentially exit the wrong screen if screens are not loaded yet.
            // ScreenFooter / ScreenBackButton should be aware of which screen it is currently being handled by.
            if (!(ScreenStack.CurrentScreen is IOsuScreen currentScreen)) return;

            if (!((Drawable)currentScreen).IsLoaded || (currentScreen.AllowUserExit && !currentScreen.OnBackButton())) ScreenStack.Exit();
        }

        private void handleStartupImport()
        {
            if (args?.Length > 0)
            {
                string[] paths = args.Where(a => !a.StartsWith('-')).ToArray();

                if (paths.Length > 0)
                {
                    string firstPath = paths.First();

                    if (firstPath.StartsWith(OSU_PROTOCOL, StringComparison.Ordinal))
                    {
                        HandleLink(firstPath);
                    }
                    else
                    {
                        Task.Run(() => Import(paths));
                    }
                }
            }
        }

        private void showOverlayAboveOthers(OverlayContainer overlay, OverlayContainer[] otherOverlays)
        {
            otherOverlays.Where(o => o != overlay).ForEach(hideOverlayForNavigation);

            Settings.Hide();
            Notifications.Hide();

            // Partially visible so leave it at the current depth.
            if (overlay.IsPresent)
                return;

            // Show above all other overlays.
            if (overlay.IsLoaded)
                overlayContent.ChangeChildDepth(overlay, (float)-Clock.CurrentTime);
            else
                overlay.Depth = (float)-Clock.CurrentTime;
        }

        private void forwardGeneralLogToNotifications(LogEntry entry)
        {
            if (entry.Level < LogLevel.Important || entry.Target > LoggingTarget.Database || entry.Target == null) return;

            if (entry.Exception is SentryOnlyDiagnosticsException)
                return;

            const int short_term_display_limit = 3;

            if (generalLogRecentCount < short_term_display_limit)
            {
                LocalisableString message;

                if (entry.Target == LoggingTarget.Runtime
                    && entry.Level == LogLevel.Important
                    && entry.Exception == null
                    && entry.Message.StartsWith("Gameplay skin material diagnostic: count=", StringComparison.Ordinal))
                {
                    message = NotificationsStrings.GameplaySkinContentUnavailable;
                }
                else if (entry.Exception != null && IsDeployedBuild)
                    message = LocalisableString.Interpolate($"{entry.Message.Truncate(256)}\n\n{NotificationsStrings.ErrorAutomaticallyReported}");
                else
                    message = entry.Message.Truncate(256);

                Schedule(() => Notifications.Post(new SimpleErrorNotification
                {
                    Icon = entry.Level == LogLevel.Important ? FontAwesome.Solid.ExclamationCircle : FontAwesome.Solid.Bomb,
                    Text = message
                }));
            }
            else if (generalLogRecentCount == short_term_display_limit)
            {
                string logFile = Logger.GetLogger(entry.Target.Value).Filename;

                Schedule(() => Notifications.Post(new SimpleNotification
                {
                    Icon = FontAwesome.Solid.EllipsisH,
                    Text = NotificationsStrings.SubsequentMessagesLogged,
                    Activated = () =>
                    {
                        Logger.Storage.PresentFileExternally(logFile);
                        return true;
                    }
                }));
            }

            Interlocked.Increment(ref generalLogRecentCount);
            Scheduler.AddDelayed(() => Interlocked.Decrement(ref generalLogRecentCount), general_log_debounce);
        }

        private void forwardTabletLogToNotifications(LogEntry entry)
        {
            if (entry.Level < LogLevel.Important || entry.Target != LoggingTarget.Input || !entry.Message.StartsWith(tablet_log_prefix, StringComparison.OrdinalIgnoreCase))
                return;

            string message = entry.Message.Replace(tablet_log_prefix, string.Empty);

            if (entry.Level == LogLevel.Error)
            {
                if (!tabletLogNotifyOnError)
                    return;

                tabletLogNotifyOnError = false;

                Schedule(() =>
                {
                    Notifications.Post(new SimpleNotification
                    {
                        Text = NotificationsStrings.TabletSupportDisabledDueToError(message),
                        Icon = FontAwesome.Solid.PenSquare,
                        IconColour = Colours.RedDark,
                    });

                    // We only have one tablet handler currently.
                    // The loop here is weakly guarding against a future where more than one is added.
                    // If this is ever the case, this logic needs adjustment as it should probably only
                    // disable the relevant tablet handler rather than all.
                    foreach (var tabletHandler in Host.AvailableInputHandlers.OfType<ITabletHandler>())
                        tabletHandler.Enabled.Value = false;
                });
            }
            else if (tabletLogNotifyOnWarning)
            {
                Schedule(() => Notifications.Post(new SimpleNotification
                {
                    Text = NotificationsStrings.EncounteredTabletWarning,
                    Icon = FontAwesome.Solid.PenSquare,
                    IconColour = Colours.YellowDark,
                    Activated = () =>
                    {
                        OpenUrlExternally("https://opentabletdriver.net/Tablets", LinkWarnMode.NeverWarn);
                        return true;
                    }
                }));

                tabletLogNotifyOnWarning = false;
            }
        }

        private Task asyncLoadStream;

        /// <summary>
        /// Queues loading the provided component in sequential fashion.
        /// This operation is limited to a single thread to avoid saturating all cores.
        /// </summary>
        /// <param name="component">The component to load.</param>
        /// <param name="loadCompleteAction">An action to invoke on load completion (generally to add the component to the hierarchy).</param>
        /// <param name="cache">Whether to cache the component as type <typeparamref name="T"/> into the game dependencies before any scheduling.</param>
        private T loadComponentSingleFile<T>(T component, Action<Drawable> loadCompleteAction, bool cache = false)
            where T : class
        {
            if (cache)
                Dependencies.CacheAs(component);

            var drawableComponent = component as Drawable ?? throw new ArgumentException($"Component must be a {nameof(Drawable)}", nameof(component));

            if (component is OsuFocusedOverlayContainer overlay)
                focusedOverlays.Add(overlay);

            // schedule is here to ensure that all component loads are done after LoadComplete is run (and thus all dependencies are cached).
            // with some better organisation of LoadComplete to do construction and dependency caching in one step, followed by calls to loadComponentSingleFile,
            // we could avoid the need for scheduling altogether.
            Schedule(() =>
            {
                var previousLoadStream = asyncLoadStream;

                // chain with existing load stream
                asyncLoadStream = Task.Run(async () =>
                {
                    if (previousLoadStream != null)
                        await previousLoadStream.ConfigureAwait(false);

                    try
                    {
                        Logger.Log($"Loading {component}...");

                        // Since this is running in a separate thread, it is possible for OsuGame to be disposed after LoadComponentAsync has been called
                        // throwing an exception. To avoid this, the call is scheduled on the update thread, which does not run if IsDisposed = true
                        Task task = null;
                        var del = new ScheduledDelegate(() => task = LoadComponentAsync(drawableComponent, loadCompleteAction));
                        Scheduler.Add(del);

                        // The delegate won't complete if OsuGame has been disposed in the meantime
                        while (!IsDisposed && !del.Completed)
                            await Task.Delay(10).ConfigureAwait(false);

                        // Either we're disposed or the load process has started successfully
                        if (IsDisposed)
                            return;

                        Debug.Assert(task != null);

                        await task.ConfigureAwait(false);

                        Logger.Log($"Loaded {component}!");
                    }
                    catch (OperationCanceledException)
                    {
                    }
                });
            });

            return component;
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            switch (e.Action)
            {
                case GlobalAction.DecreaseVolume:
                case GlobalAction.IncreaseVolume:
                    return volume.Adjust(e.Action);
            }

            // All actions below this point don't allow key repeat.
            if (e.Repeat)
                return false;

            // Wait until we're loaded at least to the intro before allowing various interactions.
            if (introScreen == null) return false;

            switch (e.Action)
            {
                case GlobalAction.ToggleMute:
                case GlobalAction.NextVolumeMeter:
                case GlobalAction.PreviousVolumeMeter:
                    return volume.Adjust(e.Action);

                case GlobalAction.ToggleFPSDisplay:
                    fpsCounter.ToggleVisibility();
                    return true;

                case GlobalAction.ToggleSkinEditor:
                    if (!SkinAuthoringAvailability.LegacyEditorAvailable)
                    {
                        Notifications.Post(new SimpleErrorNotification
                        {
                            Text = SkinSettingsStrings.SkinAuthoringUnavailable,
                        });
                        return true;
                    }

                    skinEditor.ToggleVisibility();
                    return true;

                case GlobalAction.ResetInputSettings:
                    Host.ResetInputHandlers();
                    frameworkConfig.GetBindable<ConfineMouseMode>(FrameworkSetting.ConfineMouseMode).SetDefault();
                    return true;

                case GlobalAction.ToggleGameplayMouseButtons:
                    var mouseDisableButtons = LocalConfig.GetBindable<bool>(OsuSetting.MouseDisableButtons);
                    mouseDisableButtons.Value = !mouseDisableButtons.Value;
                    return true;

                case GlobalAction.ToggleProfile:
                    if (!OnlineFeaturesEnabled || userProfile == null)
                        return false;

                    if (userProfile.State.Value == Visibility.Visible)
                        userProfile.Hide();
                    else
                        ShowUser(API.LocalUser.Value);
                    return true;

                case GlobalAction.RandomSkin:
                    // Don't allow random skin selection while in the skin editor.
                    // This is mainly to stop many "osu! default (modified)" skins being created via the SkinManager.EnsureMutableSkin() path.
                    // If people want this to work we can potentially avoid selecting default skins when the editor is open, or allow a maximum of one mutable skin somehow.
                    if (skinEditor.State.Value == Visibility.Visible)
                        return false;

                    chooseSkinFromShortcut();
                    return true;

                case GlobalAction.NextSkin:
                    if (skinEditor.State.Value == Visibility.Visible)
                        return false;

                    chooseSkinFromShortcut(1);
                    return true;

                case GlobalAction.PreviousSkin:
                    if (skinEditor.State.Value == Visibility.Visible)
                        return false;

                    chooseSkinFromShortcut(-1);
                    return true;
            }

            return false;
        }

        private void chooseSkinFromShortcut(int? direction = null)
        {
            var mode = PlayModes.Current.Value;
            SkinSelectionScope? scope = mode.GetKeyCount() is int keys ? new SkinSelectionScope("bms", keys) : null;
            Guid currentSkin = scope is SkinSelectionScope scoped ? SkinManager.GetConfiguredSkin(scoped).ID : SkinManager.CurrentSkinInfo.Value.ID;
            Guid? expectedAssignment = scope is SkinSelectionScope assigned ? SkinManager.SelectionPreferences?.GetEffectiveSkinId(assigned) : null;
            if (direction is int step)
                SkinManager.CycleSkins(step, currentSkin, select);
            else
                SkinManager.SelectRandomSkin(currentSkin, select);

            void select(Live<SkinInfo> skin)
            {
                if (scope is SkinSelectionScope selection)
                {
                    _ = SkinManager.SelectSkinForScopeAsync(selection, skin,
                        () => PlayModes.Current.Value == mode && SkinManager.SelectionPreferences?.GetEffectiveSkinId(selection) == expectedAssignment);
                }
                else
                    SkinManager.CurrentSkinInfo.Value = skin;
            }
        }

        public override bool OnPressed(KeyBindingPressEvent<PlatformAction> e)
        {
            const float adjustment_increment = 0.05f;

            switch (e.Action)
            {
                case PlatformAction.ZoomIn:
                    uiScale.Value += adjustment_increment;
                    return true;

                case PlatformAction.ZoomOut:
                    uiScale.Value -= adjustment_increment;
                    return true;

                case PlatformAction.ZoomDefault:
                    uiScale.SetDefault();
                    return true;
            }

            return base.OnPressed(e);
        }

        #region Inactive audio dimming

        private readonly BindableDouble inactiveVolumeFade = new BindableDouble();

        private void updateActiveState(bool isActive)
        {
            if (isActive)
                this.TransformBindableTo(inactiveVolumeFade, 1, 400, Easing.OutQuint);
            else
                this.TransformBindableTo(inactiveVolumeFade, LocalConfig.Get<double>(OsuSetting.VolumeInactive), 4000, Easing.OutQuint);
        }

        #endregion

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        protected override bool OnExiting()
        {
            if (ScreenStack.CurrentScreen is Loader)
                return false;

            if (introScreen?.DidLoadMenu == true && !(ScreenStack.CurrentScreen is IntroScreen))
            {
                Scheduler.Add(introScreen.MakeCurrent);
                return true;
            }

            return base.OnExiting();
        }

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            float toolbarOffset = (Toolbar?.Position.Y ?? 0) + (Toolbar?.DrawHeight ?? 0);

            ScreenOffsetContainer.Padding = new MarginPadding { Top = toolbarOffset };
            overlayOffsetContainer.Padding = new MarginPadding { Top = toolbarOffset };

            // Reserve the animated footer height once, in the same coordinate space as the screen and logo.
            float footerOffset = ScreenFooter.VisibleHeight;
            screenContent.Padding = new MarginPadding { Bottom = footerOffset };
            footerContainer.Padding = new MarginPadding { Bottom = -footerOffset };

            adjustGlobalScreenOffset();

            GlobalCursorDisplay.ShowCursor = (ScreenStack.CurrentScreen as IOsuScreen)?.CursorVisible ?? false;
        }

        private float horizontalOffsetAdjust;

        /// <summary>
        /// When a screen-edge overlay is present, we push the game content slightly in its direction to create a sense of depth.
        /// </summary>
        private void adjustGlobalScreenOffset()
        {
            float adjust = 0f;

            if (Settings.IsLoaded && Settings.State.Value == Visibility.Visible)
                adjust += SettingsPanel.WIDTH * SIDE_OVERLAY_OFFSET_RATIO;
            if (Notifications.IsLoaded && Notifications.State.Value == Visibility.Visible)
                adjust -= NotificationOverlay.WIDTH * SIDE_OVERLAY_OFFSET_RATIO;

            horizontalOffsetAdjust = (float)Interpolation.DampContinuously(horizontalOffsetAdjust, adjust, 100, Time.Elapsed);
            // Avoid having everything on the screen moving by miniscule amounts (can create overhead on busy screens).
            if (adjust == 0 && Math.Abs(horizontalOffsetAdjust) < 0.2f)
                horizontalOffsetAdjust = 0;

            ScreenOffsetContainer.X = horizontalOffsetAdjust;
            overlayContent.X = horizontalOffsetAdjust * 1.2f;
        }

        protected virtual void ScreenChanged([CanBeNull] IOsuScreen current, [CanBeNull] IOsuScreen newScreen)
        {
            SentrySdk.ConfigureScope(scope =>
            {
                scope.Contexts[@"screen stack"] = new
                {
                    Current = newScreen?.GetType().ReadableName(),
                    Previous = current?.GetType().ReadableName(),
                };

                scope.SetTag(@"screen", newScreen?.GetType().ReadableName() ?? @"none");
            });

            switch (current)
            {
                case Player player:
                    player.PlayingState.UnbindFrom(UserPlayingState);

                    // reset for sanity.
                    UserPlayingState.Value = LocalUserPlayingState.NotPlaying;
                    break;
            }

            switch (newScreen)
            {
                case IntroScreen intro:
                    introScreen = intro;
                    devBuildBanner?.Show();
                    break;

                case MainMenu menu:
                    menuScreen = menu;
                    devBuildBanner?.Show();
                    break;

                case Player player:
                    player.PlayingState.BindTo(UserPlayingState);
                    break;

                default:
                    devBuildBanner?.Hide();
                    break;
            }

            if (current != null)
            {
                OverlayActivationMode.UnbindFrom(current.OverlayActivationMode);
                configUserActivity.UnbindFrom(current.Activity);
            }

            // Bind to new screen.
            if (newScreen is OsuScreen newOsuScreen)
            {
                OverlayActivationMode.BindTo(newScreen.OverlayActivationMode);
                configUserActivity.BindTo(newScreen.Activity);

                // Handle various configuration updates based on new screen settings.
                GlobalCursorDisplay.MenuCursor.HideCursorOnNonMouseInput = newScreen.HideMenuCursorOnNonMouseInput;

                if (newScreen.HideOverlaysOnEnter)
                    CloseAllOverlays();
                else
                    Toolbar.Show();

                skinEditor.SetTarget(newOsuScreen);
            }
        }

        private void screenPushed(IScreen lastScreen, IScreen newScreen) => ScreenChanged((OsuScreen)lastScreen, (OsuScreen)newScreen);

        private void screenExited(IScreen lastScreen, IScreen newScreen)
        {
            ScreenChanged((OsuScreen)lastScreen, (OsuScreen)newScreen);

            if (newScreen == null)
                Exit();
        }
    }
}
