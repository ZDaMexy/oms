// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Input;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Layout;
using osu.Framework.Localisation;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics.Containers;
using osu.Game.Input.Bindings;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Overlays.OSD;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Edit;
using osu.Game.Screens.Edit.Components;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Users;
using osu.Game.Utils;

namespace osu.Game.Overlays.SkinEditor
{
    public enum SkinEditorOpenResult
    {
        Opened,
        AlreadyOpen,
        DifferentGameplayMode,
        CompatibleChartRequired,
        DifferentKeyCount,
        GameplayActive,
        PreparationFailed,
    }

    /// <summary>
    /// A container which handles loading a skin editor on user request for a specified target.
    /// This also handles the scaling / positioning adjustment of the target.
    /// </summary>
    public partial class SkinEditorOverlay : OverlayContainer, IKeyBindingHandler<GlobalAction>
    {
        internal static bool IsLegacyAuthoringAvailable => SkinAuthoringAvailability.LegacyEditorAvailable;

        private readonly ScalingContainer scalingContainer;

        protected override bool BlockNonPositionalInput => State.Value == Visibility.Visible;

        public override bool IsPresent => base.IsPresent || Scheduler.HasPendingTasks;

        private bool finishingEditing;

        private SkinEditor? skinEditor;
        private EndlessPlayer? previewPlayer;
        private Live<SkinInfo>? pendingDraft;
        private long editorSourceRevision;
        private string? editorRuleset;
        private long pendingSourceRevision;
        private string? pendingRuleset;
        private SkinSelectionScope? requestedScope;
        private SkinSelectionScope? editorScope;
        private SkinSelectionScope? pendingScope;
        private Guid? editorSkinAssignment;
        private Guid? pendingSkinAssignment;
        private int openScopeRevision;
        private bool openingScope;

        [Resolved]
        private IPerformFromScreenRunner? performer { get; set; }

        [Resolved]
        private IOverlayManager? overlayManager { get; set; }

        [Cached]
        public readonly EditorClipboard Clipboard = new EditorClipboard();

        [Cached]
        // Retained as a fail-closed UI boundary for indirect/legacy callers. The SkinEditor menu is disabled and the
        // authoritative SkinManager backend rejects new operations until external edits join revision publication.
        private readonly ExternalEditOverlay externalEditOverlay = new ExternalEditOverlay();

        [Resolved]
        private OsuGame game { get; set; } = null!;

        [Resolved]
        private MusicController music { get; set; } = null!;

        [Resolved]
        private Bindable<IReadOnlyList<Mod>> mods { get; set; } = null!;

        [Resolved]
        private Bindable<RulesetInfo> ruleset { get; set; } = null!;

        [Resolved]
        private IBindable<WorkingBeatmap> beatmap { get; set; } = null!;

        private OmsPlayMode? activeBmsMode => ruleset.Value.ShortName == "bms" ? game.PlayModes.Current.Value : null;

        [Resolved]
        private RealmAccess realmAccess { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private SkinManager skinManager { get; set; } = null!;

        [Resolved]
        private OnScreenDisplay? onScreenDisplay { get; set; }

        private OsuScreen? lastTargetScreen;
        private InvokeOnDisposal? nestedInputManagerDisable;
        private IDisposable? externalEditOverlayRegistration;

        private readonly LayoutValue drawSizeLayout;

        public SkinEditorOverlay(ScalingContainer scalingContainer)
        {
            this.scalingContainer = scalingContainer;
            RelativeSizeAxes = Axes.Both;

            AddLayout(drawSizeLayout = new LayoutValue(Invalidation.DrawSize));
        }

        private readonly BindableBool useResultsV2 = new BindableBool();

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager config)
        {
            config.BindWith(OsuSetting.BeatmapSkins, beatmapSkins);
            config.BindWith(OsuSetting.UseResultsV2, useResultsV2);
            config.BindWith(OsuSetting.HUDVisibilityMode, configVisibilityMode);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            externalEditOverlayRegistration = overlayManager?.RegisterBlockingOverlay(externalEditOverlay);
        }

        /// <summary>
        /// Opens the exact settings object. Choosing a settings tab never changes the game's mode or chart; scoped
        /// editing requires an already compatible selection and reports that requirement before entering the editor.
        /// </summary>
        public Task<SkinEditorOpenResult> OpenForScopeAsync(SkinSelectionScope scope, CancellationToken cancellationToken = default)
            => openForScopeAsync(scope, requireChart: true, cancellationToken);

        public override void Show()
        {
            if (IsLoaded && State.Value != Visibility.Visible && activeBmsMode?.GetKeyCount() is int keys)
            {
                var scope = new SkinSelectionScope("bms", keys);
                if (skinManager.CurrentSkinScope != scope
                    || (lastTargetScreen is not Player && skinManager.CurrentSkinInfo.Value.ID != skinManager.GetConfiguredSkin(scope).ID))
                {
                    var opening = openForScopeAsync(scope, requireChart: false, CancellationToken.None);
                    _ = reportOpenFailureAsync(opening, scope, openScopeRevision);
                    return;
                }
            }

            invalidateOpenScope();
            base.Show();
        }

        public override void Hide()
        {
            invalidateOpenScope();
            base.Hide();
        }

        private void invalidateOpenScope()
        {
            openScopeRevision++;
            openingScope = false;
        }

        private async Task reportOpenFailureAsync(Task<SkinEditorOpenResult> opening, SkinSelectionScope scope, int revision)
        {
            SkinEditorOpenResult result = await opening.ConfigureAwait(false);
            if (result is not (SkinEditorOpenResult.PreparationFailed or SkinEditorOpenResult.GameplayActive))
                return;

            Schedule(() =>
            {
                if (revision == openScopeRevision && State.Value != Visibility.Visible && validateEditorScope(scope, requireChart: false) == null)
                {
                    onScreenDisplay?.Display(new GameplayPreviewUnavailableToast(result == SkinEditorOpenResult.GameplayActive
                        ? "请结束当前游玩后再打开布局编辑器。"
                        : "未能打开此皮肤的布局编辑器，请刷新后重试。"));
                }
            });
        }

        private async Task<SkinEditorOpenResult> openForScopeAsync(SkinSelectionScope scope, bool requireChart, CancellationToken cancellationToken)
        {
            if (State.Value == Visibility.Visible || finishingEditing)
                return SkinEditorOpenResult.AlreadyOpen;
            if (validateEditorScope(scope, requireChart) is SkinEditorOpenResult invalidScope)
                return invalidScope;

            if (skinManager.CaptureRevisionParticipantSnapshot(out _) == null)
                return SkinEditorOpenResult.GameplayActive;

            int revision = ++openScopeRevision;
            openingScope = true;
            Guid? assignment = getSkinAssignment(scope);
            try
            {
                if (!await skinManager.ApplySkinScopeAsync(scope, () => isCurrentRequest() && validateEditorScope(scope, requireChart) == null,
                        cancellationToken).ConfigureAwait(false))
                    return SkinEditorOpenResult.PreparationFailed;

                var completion = new TaskCompletionSource<SkinEditorOpenResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                using CancellationTokenRegistration registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
                Schedule(() =>
                {
                    if (completion.Task.IsCompleted)
                        return;
                    if (!isCurrentRequest() || skinManager.CurrentSkinScope != scope)
                    {
                        completion.TrySetResult(SkinEditorOpenResult.PreparationFailed);
                        return;
                    }
                    if (validateEditorScope(scope, requireChart) is SkinEditorOpenResult changedScope)
                    {
                        completion.TrySetResult(changedScope);
                        return;
                    }

                    requestedScope = scope;
                    base.Show();
                    completion.TrySetResult(SkinEditorOpenResult.Opened);
                });
                return await completion.Task.ConfigureAwait(false);
            }
            finally
            {
                Schedule(() =>
                {
                    if (revision == openScopeRevision)
                        openingScope = false;
                });
            }

            bool isCurrentRequest() => revision == openScopeRevision && !IsDisposed && getSkinAssignment(scope) == assignment;
        }

        private Guid? getSkinAssignment(SkinSelectionScope scope)
            => scope.RulesetId is "bms" or "mania" ? skinManager.SelectionPreferences?.GetEffectiveSkinId(scope) : null;

        private SkinEditorOpenResult? validateEditorScope(SkinSelectionScope scope, bool requireChart)
        {
            if (ruleset.Value.ShortName != scope.RulesetId)
                return SkinEditorOpenResult.DifferentGameplayMode;
            if (scope.KeyCount is not int keys)
                return null;
            if (activeBmsMode?.GetKeyCount() is int activeKeys && activeKeys != keys)
                return SkinEditorOpenResult.DifferentKeyCount;
            if (!requireChart)
                return null;
            if (beatmap.Value is DummyWorkingBeatmap || beatmap.Value.BeatmapInfo.Ruleset.ShortName != scope.RulesetId)
                return SkinEditorOpenResult.CompatibleChartRequired;
            if (ruleset.Value.CreateInstance().GetGameplaySkinKeyCount(beatmap.Value.BeatmapInfo, mods.Value) != keys)
                return SkinEditorOpenResult.DifferentKeyCount;
            return null;
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            switch (e.Action)
            {
                case GlobalAction.Back:
                    if (skinEditor?.State.Value != Visibility.Visible)
                        break;

                    Hide();
                    return true;
            }

            return false;
        }

        protected override void PopIn()
        {
            if (finishingEditing)
            {
                finishingEditing = false;
                skinEditor?.Show();
                return;
            }

            if (!SkinAuthoringAvailability.LegacyEditorAvailable)
            {
                Hide();
                return;
            }

            pendingDraft = null;
            overrideSkinEditorRelevantSettings();

            if (skinEditor != null)
            {
                disableNestedInputManagers();
                skinEditor.Show();

                if (lastTargetScreen is MainMenu)
                    PresentGameplay();

                return;
            }

            editorSourceRevision = skinManager.CurrentRevision.Generation;
            editorRuleset = ruleset.Value.ShortName;
            editorScope = requestedScope ?? skinManager.CurrentSkinScope ?? new SkinSelectionScope(editorRuleset);
            editorSkinAssignment = getSkinAssignment(editorScope.Value);
            requestedScope = null;
            var editor = new SkinEditor();

            editor.State.BindValueChanged(_ => updateComponentVisibility());

            skinEditor = editor;

            LoadComponentAsync(editor, _ =>
            {
                if (editor != skinEditor)
                {
                    editor.Dispose();
                    return;
                }

                editor.DraftReady += () =>
                {
                    if (editor != skinEditor || State.Value != Visibility.Visible)
                        return;
                    if (lastTargetScreen is MainMenu)
                        PresentGameplay();
                    if (lastTargetScreen != null)
                        SetTarget(lastTargetScreen);
                };
                AddInternal(editor);
            });
        }

        protected override void PopOut()
        {
            skinEditor?.Hide();
            finishingEditing = true;
            finishEditing();
        }

        private void finishEditing()
        {
            if (IsDisposed || !finishingEditing)
                return;

            // Revert and layout restoration attach components asynchronously. Preserve the editor and its source
            // screen until those components can be serialised, including when Escape follows Revert immediately.
            if (skinEditor?.IsLoaded == true && !skinEditor.CanFinishEditing)
            {
                Scheduler.AddDelayed(finishEditing, 16);
                return;
            }

            finishingEditing = false;
            if (skinEditor?.IsLoaded == true)
            {
                skinEditor.Save(false);
                pendingDraft = skinEditor.HasSavedChanges ? skinEditor.DraftSkin?.SkinInfo : null;
                pendingSourceRevision = editorSourceRevision;
                pendingRuleset = editorRuleset;
                pendingScope = editorScope;
                pendingSkinAssignment = editorSkinAssignment;
                skinEditor.EndPreview();
            }

            skinEditor?.Hide();
            skinEditor?.Expire();
            skinEditor = null;
            nestedInputManagerDisable?.Dispose();
            nestedInputManagerDisable = null;
            restoreSkinEditorRelevantSettings();

            // Only the player created by this editor is ours to close. A real game continues normally.
            if (previewPlayer?.IsCurrentScreen() == true)
                previewPlayer.Exit();
            previewPlayer = null;
            Schedule(applyPendingDraft);
        }

        private void applyPendingDraft()
        {
            if (IsDisposed || pendingDraft == null)
                return;

            // A later player choice wins over a deferred application from an earlier editing session.
            if (skinManager.CurrentRevision.Generation != pendingSourceRevision || ruleset.Value.ShortName != pendingRuleset
                || (pendingScope?.KeyCount is int keys && activeBmsMode?.GetKeyCount() is int activeKeys && activeKeys != keys))
            {
                pendingDraft = null;
                return;
            }

            if (skinManager.CurrentSkinInfo.Disabled || skinManager.CaptureRevisionParticipantSnapshot(out _) == null)
            {
                // IsPresent keeps this scheduler alive while the preview/real player is detaching.
                Scheduler.AddDelayed(applyPendingDraft, 250);
                return;
            }

            var saved = pendingDraft;
            pendingDraft = null;
            if (pendingScope is SkinSelectionScope scope)
                _ = applyScopedDraftAsync(scope, saved, pendingSkinAssignment);
            else
                skinManager.CurrentSkinInfo.Value = saved;
        }

        private async Task applyScopedDraftAsync(SkinSelectionScope scope, Live<SkinInfo> saved, Guid? assignment)
        {
            bool applied = await skinManager.SelectSkinForScopeAsync(scope, saved,
                () => getSkinAssignment(scope) == assignment && validateEditorScope(scope, requireChart: false) == null).ConfigureAwait(false);
            if (!applied)
                Schedule(() => onScreenDisplay?.Display(new GameplayPreviewUnavailableToast("编辑副本已保存；当前无法切换皮肤，请在皮肤设置重新选择。")));
        }

        public void PresentGameplay() => presentGameplay(false);

        public void PresentResults()
        {
            performer?.PerformFromScreen(screen =>
            {
                if (State.Value != Visibility.Visible)
                    return;

                if (screen is ResultsScreen or IResultsScreenV2)
                    return;

                var previewScore = getResultsPreviewScore();

                if (previewScore == null)
                {
                    onScreenDisplay?.Display(new ResultsPreviewUnavailableToast(SkinEditorStrings.ResultsPreviewUnavailable));
                    return;
                }

                if (useResultsV2.Value)
                {
                    screen.Push(new SoloResultsScreenV2(previewScore)
                    {
                        CanRetry = false,
                        AllowWatchingReplay = false,
                        IsLocalPlay = isLocalScore(previewScore),
                    });
                    return;
                }

                screen.Push(new SoloResultsScreen(previewScore)
                {
                    AllowRetry = false,
                    AllowWatchingReplay = false,
                    IsLocalPlay = isLocalScore(previewScore),
                });
            }, new[] { typeof(SongSelect), typeof(ResultsScreen), typeof(IResultsScreenV2) });
        }

        private void presentGameplay(bool attemptedBeatmapSwitch)
        {
            performer?.PerformFromScreen(screen =>
            {
                if (State.Value != Visibility.Visible)
                    return;

                if (beatmap.Value is DummyWorkingBeatmap)
                {
                    onScreenDisplay?.Display(new GameplayPreviewUnavailableToast(SkinEditorStrings.GameplayPreviewRequiresChart));
                    return;
                }

                // If we're playing the intro, switch away to another beatmap.
                if (beatmap.Value.BeatmapSetInfo.Protected)
                {
                    if (!attemptedBeatmapSwitch)
                    {
                        music.NextTrack();
                        Schedule(() => presentGameplay(true));
                    }
                    else
                        onScreenDisplay?.Display(new GameplayPreviewUnavailableToast(SkinEditorStrings.GameplayPreviewRequiresChart));

                    return;
                }

                if (screen is Player)
                    return;

                // Editing retains the mode and package selected when it opened. Pick a compatible chart in song
                // select before opening gameplay preview rather than silently editing the other mode's skin.
                if (beatmap.Value.BeatmapInfo.Ruleset.ShortName != ruleset.Value.ShortName
                    || (activeBmsMode is OmsPlayMode mode && beatmap.Value.BeatmapInfo.GetNativeMode() != mode))
                {
                    onScreenDisplay?.Display(new GameplayPreviewUnavailableToast(SkinEditorStrings.GameplayPreviewRequiresChart));
                    return;
                }
                var replayGeneratingMod = ruleset.Value.CreateInstance().GetAutoplayMod();

                IReadOnlyList<Mod> usableMods = mods.Value;

                if (replayGeneratingMod != null)
                    usableMods = usableMods.Append(replayGeneratingMod).ToArray();

                if (!ModUtils.CheckCompatibleSet(usableMods, out var invalid))
                    mods.Value = mods.Value.Except(invalid).ToArray();

                if (replayGeneratingMod != null)
                    screen.Push(previewPlayer = new EndlessPlayer(replayGeneratingMod.CreateScoreFromReplayData));
            }, new[] { typeof(Player), typeof(SoloSongSelect) });
        }

        private ScoreInfo? getResultsPreviewScore()
        {
            var currentRuleset = ruleset.Value;
            string? scoreDisplayBucket = currentRuleset.CreateInstance().GetScoreDisplayBucket(mods.Value);
            var currentBeatmapInfo = beatmap.Value is DummyWorkingBeatmap ? null : beatmap.Value.BeatmapInfo;
            OmsPlayMode? bmsMode = activeBmsMode;

            return queryPreviewScore(currentBeatmapInfo, scoreDisplayBucket, localUserOnly: true)
                   ?? queryPreviewScore(currentBeatmapInfo, null, localUserOnly: true)
                   ?? queryPreviewScore(currentBeatmapInfo, scoreDisplayBucket, localUserOnly: false)
                   ?? queryPreviewScore(currentBeatmapInfo, null, localUserOnly: false)
                   ?? queryPreviewScore(null, scoreDisplayBucket, localUserOnly: true)
                   ?? queryPreviewScore(null, null, localUserOnly: true)
                   ?? queryPreviewScore(null, scoreDisplayBucket, localUserOnly: false)
                   ?? queryPreviewScore(null, null, localUserOnly: false);

            ScoreInfo? queryPreviewScore(BeatmapInfo? targetBeatmap, string? targetScoreDisplayBucket, bool localUserOnly)
            {
                return realmAccess.Run(realm =>
                {
                    IEnumerable<ScoreInfo> scores = localUserOnly
                        ? realm.GetAllLocalScoresForUser(api.LocalUser.Value.Id).AsEnumerable()
                        : realm.All<ScoreInfo>().AsEnumerable().Where(score => !score.DeletePending && score.BeatmapInfo != null);

                    scores = scores.Where(score => score.Ruleset?.ShortName == currentRuleset.ShortName);
                    if (bmsMode is OmsPlayMode mode)
                        scores = scores.Where(score => score.BeatmapInfo?.GetNativeMode() == mode);

                    if (targetBeatmap != null)
                        scores = scores.Where(score => score.BeatmapInfo?.ID == targetBeatmap.ID);

                    if (targetScoreDisplayBucket != null)
                        scores = scores.FilterToScoreDisplayBucket(currentRuleset.CreateInstance(), targetScoreDisplayBucket);

                    return scores.OrderByTotalScore().FirstOrDefault()?.Detach();
                });
            }
        }

        private bool isLocalScore(ScoreInfo score)
            => score.User.OnlineID == api.LocalUser.Value.Id || score.User.OnlineID <= 1;

        protected override void Update()
        {
            base.Update();

            if (!drawSizeLayout.IsValid)
            {
                updateScreenSizing();
                drawSizeLayout.Validate();
            }
        }

        private void updateScreenSizing()
        {
            if (skinEditor?.State.Value != Visibility.Visible) return;

            const float padding = 10;

            float relativeSidebarWidth = (EditorSidebar.WIDTH + padding) / DrawWidth;
            float relativeToolbarHeight = (SkinEditorSceneLibrary.HEIGHT + SkinEditor.MENU_HEIGHT + padding) / DrawHeight;

            var rect = new RectangleF(
                relativeSidebarWidth,
                relativeToolbarHeight,
                1 - relativeSidebarWidth * 2,
                1f - relativeToolbarHeight - padding / DrawHeight);

            scalingContainer.SetCustomRect(rect, true);
        }

        private void updateComponentVisibility()
        {
            Debug.Assert(skinEditor != null);

            if (skinEditor.State.Value == Visibility.Visible)
            {
                Scheduler.AddOnce(updateScreenSizing);

                game.Toolbar.Hide();
                if (externalEditOverlay.State.Value != Visibility.Visible)
                    game.CloseAllOverlays();
            }
            else
            {
                scalingContainer.SetCustomRect(null);

                if (lastTargetScreen?.HideOverlaysOnEnter != true)
                    game.Toolbar.Show();
            }
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }

        /// <summary>
        /// Set a new target screen which will be used to find skinnable components.
        /// </summary>
        public void SetTarget(OsuScreen screen)
        {
            nestedInputManagerDisable?.Dispose();
            nestedInputManagerDisable = null;

            lastTargetScreen = screen;

            if (skinEditor == null) return;

            // ensure the toolbar is re-hidden even if a new screen decides to try and show it.
            updateComponentVisibility();

            // AddOnce with parameter will ensure the newest target is loaded if there is any overlap.
            Scheduler.AddOnce(setTarget, screen);
        }

        private void setTarget(OsuScreen? target)
        {
            if (target == null || skinEditor == null || finishingEditing)
                return;

            if (!target.IsLoaded || !skinEditor.IsLoaded || skinEditor.DraftSkin == null)
            {
                Scheduler.AddOnce(setTarget, target);
                return;
            }

            if (skinEditor.State.Value == Visibility.Visible)
            {
                if (externalEditOverlay.State.Value != Visibility.Visible)
                    skinEditor.Save(false);
                skinEditor.UpdateTargetScreen(target);
                disableNestedInputManagers();
            }
            else
            {
                skinEditor.Hide();
                skinEditor.Expire();
                skinEditor = null;
            }
        }

        private void disableNestedInputManagers()
        {
            if (lastTargetScreen == null)
                return;

            var nestedInputManagers = lastTargetScreen.ChildrenOfType<PassThroughInputManager>().Where(manager => manager.UseParentInput).ToArray();
            foreach (var inputManager in nestedInputManagers)
                inputManager.UseParentInput = false;
            nestedInputManagerDisable = new InvokeOnDisposal(() =>
            {
                foreach (var inputManager in nestedInputManagers)
                    inputManager.UseParentInput = true;
            });
        }

        private readonly Bindable<bool> beatmapSkins = new Bindable<bool>();
        private LeasedBindable<bool>? leasedBeatmapSkins;

        private readonly Bindable<HUDVisibilityMode> configVisibilityMode = new Bindable<HUDVisibilityMode>();
        private LeasedBindable<HUDVisibilityMode>? leasedVisibilityMode;

        private void overrideSkinEditorRelevantSettings()
        {
            if (!beatmapSkins.Disabled)
            {
                // The skin editor doesn't work well if beatmap skins are being applied to the player screen.
                // To keep things simple, disable the setting game-wide while using the skin editor.
                //
                // This causes a full reload of the skin, which is pretty ugly.
                // TODO: Investigate if we can avoid this when a beatmap skin is not being applied by the current beatmap.
                leasedBeatmapSkins = beatmapSkins.BeginLease(true);
                leasedBeatmapSkins.Value = false;
            }

            leasedVisibilityMode = configVisibilityMode.BeginLease(true);
            leasedVisibilityMode.Value = HUDVisibilityMode.Always;
        }

        private void restoreSkinEditorRelevantSettings()
        {
            leasedBeatmapSkins?.Return();
            leasedBeatmapSkins = null;

            leasedVisibilityMode?.Return();
            leasedVisibilityMode = null;
        }

        private partial class GameplayPreviewUnavailableToast : Toast
        {
            public GameplayPreviewUnavailableToast(LocalisableString value)
                : base(SkinEditorStrings.Gameplay, value)
            {
            }
        }

        private partial class ResultsPreviewUnavailableToast : Toast
        {
            public ResultsPreviewUnavailableToast(LocalisableString value)
                : base(SkinEditorStrings.Results, value)
            {
            }
        }

        public new void ToggleVisibility()
        {
            if (skinEditor?.ExternalEditInProgress == true)
                return;

            if (openingScope || State.Value == Visibility.Visible)
                Hide();
            else
                Show();
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            pendingDraft = null;
            externalEditOverlayRegistration?.Dispose();
            externalEditOverlayRegistration = null;
        }

        private partial class EndlessPlayer : ReplayPlayer
        {
            protected override UserActivity? InitialActivity => null;

            public override bool DisallowExternalBeatmapRulesetChanges => true;

            public override bool? AllowGlobalTrackControl => false;

            protected override bool ResolveGameplaySkinScope => false;

            public EndlessPlayer(Func<IBeatmap, IReadOnlyList<Mod>, Score> createScore)
                : base(createScore, new PlayerConfiguration
                {
                    ShowResults = false,
                    AutomaticallySkipIntro = true,
                })
            {
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                if (!LoadedBeatmapSuccessfully)
                    Scheduler.AddDelayed(this.Exit, 1000);
            }

            protected override void Update()
            {
                base.Update();

                if (!LoadedBeatmapSuccessfully)
                    return;

                if (GameplayState.HasPassed)
                    GameplayClockContainer.Seek(0);
            }
        }
    }
}
