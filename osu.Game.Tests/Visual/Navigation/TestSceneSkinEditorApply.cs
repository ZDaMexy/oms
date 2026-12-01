// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Containers;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Skinning.Windows;
using osu.Game.Tests.Resources;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Navigation
{
    [HeadlessTest]
    public partial class TestSceneSkinEditorApply : OsuGameTestScene
    {
        private SkinManager skins => Game.Dependencies.Get<SkinManager>();
        private SkinEditorOverlay overlay => Game.Dependencies.Get<SkinEditorOverlay>();
        private SkinEditor editor => overlay.ChildrenOfType<SkinEditor>().Single();

        [Test]
        public void TestBmsLayoutEditorRejectsChartFromPreviousMode()
        {
            AddStep("retain a 7K chart after switching to BMS 5K", () =>
            {
                var chartSet = TestResources.CreateTestBeatmapSetInfo(1, new[] { new BmsRuleset().RulesetInfo });
                chartSet.Beatmaps.Single().Difficulty.CircleSize = 7;
                var imported = Game.BeatmapManager.Import(chartSet)!.Value.Beatmaps.Single();
                Game.PlayModes.Select(OmsPlayMode.Bms7K);
                Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(imported);
                Game.Dependencies.Get<ScoreManager>().Import(TestResources.CreateTestScoreInfo(imported));
                Game.PlayModes.Select(OmsPlayMode.Bms5K);
            });
            AddUntilStep("layout editor is available", () => overlay.IsLoaded && !skins.CurrentSkin.Disabled);
            AddStep("cannot open 7K layout while the 5K mode is active", () =>
            {
                Assert.That(Game.Beatmap.Value.BeatmapInfo.GetNativeMode(), Is.EqualTo(OmsPlayMode.Bms7K));
                var opening = overlay.OpenForScopeAsync(new SkinSelectionScope("bms", 7));
                Assert.That(opening.IsCompletedSuccessfully, Is.True);
                Assert.That(opening.GetAwaiter().GetResult(), Is.EqualTo(SkinEditorOpenResult.DifferentKeyCount));
            });
            PushAndConfirm(() => new SoloSongSelect());
            AddStep("open the layout editor's general view", () => overlay.Show());
            AddUntilStep("the editor is open", () => overlay.State.Value == Visibility.Visible);
            AddStep("request a gameplay preview in empty BMS 5K", () => overlay.PresentGameplay());
            AddUntilStep("gameplay preview asks for a compatible chart", () =>
                Game.ChildrenOfType<OsuSpriteText>().Any(text => text.Text == SkinEditorStrings.GameplayPreviewRequiresChart));
            AddStep("request a results preview with only a BMS 7K score", () => overlay.PresentResults());
            AddUntilStep("results preview asks for a compatible score", () =>
                Game.ChildrenOfType<OsuSpriteText>().Any(text => text.Text == SkinEditorStrings.ResultsPreviewUnavailable));
            AddAssert("neither preview switched away from BMS 5K song select", () =>
                Game.ScreenStack.CurrentScreen is SoloSongSelect && Game.PlayModes.Current.Value == OmsPlayMode.Bms5K);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestChangingModeOrAssignmentRejectsAnObsoleteEditorSkin(bool changeMode)
        {
            var completions = new ConcurrentQueue<Action>();
            var seven = new SkinSelectionScope("bms", 7);
            Task<SkinEditorOpenResult> opening = null!;
            Skin previous = null!;
            Action<Action> defaultCompletion = null!;

            AddUntilStep("layout editor is available", () => overlay.IsLoaded && !skins.CurrentSkin.Disabled);
            AddStep("request a managed 7K skin through the layout editor", () =>
            {
                const string relative_path = "chartskin/held-editor-scope";
                var storage = Game.Dependencies.Get<Storage>();
                string directory = storage.GetFullPath(relative_path);
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "skin.ini"), "[General]\nName: Held 7K editor skin\nAuthor: OMS tests\n");
                var scanner = new SkinManagedFolderScanner(Game.Dependencies.Get<RealmAccess>(), new WindowsSkinManagedFolderDiscoverySource(storage), skins.ManagedFolderOperationCoordinator);
                Assert.That(scanner.Scan().IsSuccess, Is.True);
                var target = skins.Query(info => info.FilesystemStoragePath == relative_path);
                Assert.That(target, Is.Not.Null);

                selectSevenKeyChart();
                previous = skins.CurrentSkin.Value;
                skins.SelectionPreferences!.SetSkin(seven, target!.ID);
                defaultCompletion = skins.ManagedFolderCompletionSchedule;
                skins.ManagedFolderCompletionSchedule = callback => completions.Enqueue(callback);
                opening = overlay.OpenForScopeAsync(seven);
            });
            AddUntilStep("the 7K skin finishes preparing", () => !completions.IsEmpty);
            AddStep("supersede the request before publishing the prepared 7K skin", () =>
            {
                if (changeMode)
                    Game.PlayModes.Select(OmsPlayMode.Bms5K);
                else
                    skins.SelectionPreferences!.SetSkin(seven, SkinInfo.OMS_SIMPLETOU_SKIN);
                skins.ManagedFolderCompletionSchedule = defaultCompletion;
                Assert.That(completions.TryDequeue(out Action? callback), Is.True);
                callback!();
            });
            AddUntilStep("the older request is rejected", () => opening.IsCompletedSuccessfully && opening.GetAwaiter().GetResult() == SkinEditorOpenResult.PreparationFailed);
            AddAssert("the previous skin still owns the projection and the editor stayed closed", () =>
                ReferenceEquals(skins.CurrentSkin.Value, previous) && overlay.State.Value != Visibility.Visible);
        }

        [Test]
        public void TestGeneralBmsEditorAndSkinShortcutUseSelectedMode()
        {
            var seven = new SkinSelectionScope("bms", 7);
            var five = new SkinSelectionScope("bms", 5);
            Task<bool> initial = null!;

            AddUntilStep("layout editor is available", () => overlay.IsLoaded && !skins.CurrentSkin.Disabled);
            AddStep("retain the skin set by the previous 7K game", () =>
            {
                selectSevenKeyChart();
                skins.SelectionPreferences!.SetSkin(seven, SkinInfo.OMS_SKIN);
                skins.SelectionPreferences.SetSkin(five, SkinInfo.OMS_SIMPLETOU_SKIN);
                initial = skins.ApplySkinScopeAsync(seven);
            });
            AddUntilStep("7K owns the active skin", () => initial.IsCompletedSuccessfully && initial.GetAwaiter().GetResult() && skins.CurrentSkinScope == seven);
            AddStep("switch to 5K and open the general editor", () =>
            {
                Game.PlayModes.Select(OmsPlayMode.Bms5K);
                useShortcut(Key.S);
            });
            AddUntilStep("the general editor uses the configured 5K skin", () =>
                overlay.State.Value == Visibility.Visible && skins.CurrentSkinScope == five && skins.CurrentSkinInfo.Value.ID == SkinInfo.OMS_SIMPLETOU_SKIN
                && overlay.ChildrenOfType<SkinEditor>().Any(view => view.DraftSkin != null));
            AddStep("close the editor and change the 5K assignment in settings", () =>
            {
                overlay.Hide();
                skins.SelectionPreferences!.SetSkin(five, SkinInfo.OMS_SKIN);
            });
            AddUntilStep("the earlier 5K skin remains projected after the editor closes", () => overlay.State.Value == Visibility.Hidden
                && !overlay.ChildrenOfType<SkinEditor>().Any()
                && skins.CurrentSkinScope == five && skins.CurrentSkinInfo.Value.ID == SkinInfo.OMS_SIMPLETOU_SKIN);
            AddStep("reopen the general editor within the same 5K mode", () => useShortcut(Key.S));
            AddUntilStep("the editor picks up the new 5K assignment", () => overlay.State.Value == Visibility.Visible
                && skins.CurrentSkinScope == five && skins.CurrentSkinInfo.Value.ID == SkinInfo.OMS_SKIN
                && overlay.ChildrenOfType<SkinEditor>().Any(view => view.DraftSkin != null));
            AddStep("close the editor from its shortcut", () => useShortcut(Key.S));
            AddUntilStep("the editor has closed", () => overlay.State.Value == Visibility.Hidden && !overlay.ChildrenOfType<SkinEditor>().Any());
            AddStep("keep the old 7K skin projected with a different 5K assignment", () =>
            {
                skins.SelectionPreferences!.SetSkin(five, SkinInfo.OMS_SIMPLETOU_SKIN);
                initial = skins.ApplySkinScopeAsync(seven);
            });
            AddUntilStep("the old appearance is still projected", () => initial.IsCompletedSuccessfully && initial.GetAwaiter().GetResult() && skins.CurrentSkinScope == seven);
            AddStep("use the next-skin shortcut in 5K", () => useShortcut(Key.T));
            AddUntilStep("the shortcut saves the newly chosen skin only for 5K", () =>
                skins.SelectionPreferences!.GetConfiguredSkinId(five) == SkinInfo.OMS_SKIN
                && skins.SelectionPreferences.GetConfiguredSkinId(seven) == SkinInfo.OMS_SKIN && skins.CurrentSkinScope == five);
        }

        private void useShortcut(Key key)
        {
            InputManager.PressKey(Key.ControlLeft);
            InputManager.PressKey(Key.ShiftLeft);
            InputManager.Key(key);
            InputManager.ReleaseKey(Key.ShiftLeft);
            InputManager.ReleaseKey(Key.ControlLeft);
        }

        private void selectSevenKeyChart()
        {
            var set = TestResources.CreateTestBeatmapSetInfo(1, new[] { new BmsRuleset().RulesetInfo });
            set.Beatmaps.Single().Difficulty.CircleSize = 7;
            var imported = Game.BeatmapManager.Import(set)!.Value.Beatmaps.Single();
            Game.PlayModes.Select(OmsPlayMode.Bms7K);
            Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(imported);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestSavedGameplayLayoutAppliesAfterClosingPreviewToOnlyEditedMode(bool perKey)
        {
            Task<Live<BeatmapSetInfo>?> import = null!;
            Guid sourceId = default;
            Guid draftId = default;
            string otherModePreference = string.Empty;
            string modePreference = string.Empty;
            SkinSelectionScope scope = default;
            Task<SkinEditorOpenResult>? opening = null;

            AddStep("import existing mania chart fixture", () => import = Game.BeatmapManager.Import(new ImportTask(TestResources.GetQuickTestBeatmapForImport())));
            AddUntilStep("chart import finishes", () => import.IsCompleted);
            AddStep("select mania chart and mode", () =>
            {
                Guid setId = import.GetAwaiter().GetResult()!.ID;
                BeatmapInfo chart = Game.BeatmapManager.GetAllUsableBeatmapSets().Single(s => s.ID == setId).Beatmaps.First(b => b.Ruleset.ShortName == "mania");
                Game.Ruleset.Value = chart.Ruleset;
                Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(chart);
            });
            AddUntilStep("mania selection settles", () => Game.Ruleset.Value.ShortName == "mania"
                && !skins.CurrentSkin.Disabled && overlay.IsLoaded);
            AddStep("open original editor", () =>
            {
                sourceId = skins.CurrentSkinInfo.Value.ID;
                otherModePreference = Game.LocalConfig.Get<string>(OsuSetting.SkinBms);
                modePreference = Game.LocalConfig.Get<string>(OsuSetting.SkinMania);
                scope = new SkinSelectionScope("mania", perKey
                    ? Game.Ruleset.Value.CreateInstance().GetGameplaySkinKeyCount(Game.Beatmap.Value.BeatmapInfo, Game.SelectedMods.Value) : null);
                if (perKey)
                    opening = overlay.OpenForScopeAsync(scope);
                else
                    overlay.Show();
            });
            AddUntilStep("explicit scope request finishes", () => !perKey || opening?.IsCompletedSuccessfully == true);
            AddAssert("explicit scope opens the original editor", () => !perKey || opening!.GetAwaiter().GetResult() == SkinEditorOpenResult.Opened);
            AddUntilStep("gameplay preview and editable targets ready", () =>
            {
                DismissAnyNotifications();
                return Game.ScreenStack.CurrentScreen is Player player && player.IsLoaded
                    && overlay.ChildrenOfType<SkinEditor>().Any(e => e.DraftSkin != null && e.CanFinishEditing)
                    && player.ChildrenOfType<SkinnableContainer>().Any()
                    && player.ChildrenOfType<SkinnableContainer>().All(c => c.ComponentsLoaded)
                    && editor.ChildrenOfType<SkinComponentToolbox.ToolboxComponentButton>().Any(b => b.IsLoaded);
            });
            AddStep("add component through editor toolbox", () =>
            {
                draftId = editor.DraftSkin!.SkinInfo.ID;
                editor.ChildrenOfType<SkinComponentToolbox.ToolboxComponentButton>().First(b => b.IsLoaded).TriggerClick();
            });
            AddUntilStep("new component selected and loaded", () => editor.SelectedComponents.Count == 1
                && Game.ScreenStack.CurrentScreen is Player player
                && player.ChildrenOfType<SkinnableContainer>().All(c => c.ComponentsLoaded));
            AddStep("save while preview retains original skin", () =>
            {
                editor.Save();
                Assert.Multiple(() =>
                {
                    Assert.That(editor.HasSavedChanges, Is.True);
                    Assert.That(editor.DraftSkin!.LayoutInfos, Is.Not.Empty);
                    Assert.That(skins.CurrentSkinInfo.Value.ID, Is.EqualTo(sourceId));
                });
            });
            AddStep("close editor", () => overlay.Hide());
            AddUntilStep("preview closes and saved skin applies", () => overlay.State.Value == Visibility.Hidden
                && Game.ScreenStack.CurrentScreen is not Player
                && skins.CurrentSkinInfo.Value.ID == draftId);
            AddUntilStep("edited scope preference persists", () => skins.SelectionPreferences!.GetConfiguredSkinId(scope) == draftId);
            AddAssert("key edit leaves mode default intact", () => !perKey || Game.LocalConfig.Get<string>(OsuSetting.SkinMania) == modePreference);
            AddAssert("other mode preference stays unchanged", () => Game.LocalConfig.Get<string>(OsuSetting.SkinBms) == otherModePreference);
            AddAssert("applied skin contains saved layout", () => skins.CurrentSkin.Value.LayoutInfos.Count > 0);
        }
    }
}
