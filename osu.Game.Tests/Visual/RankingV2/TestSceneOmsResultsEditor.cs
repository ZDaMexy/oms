// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics.Containers;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Framework.Threading;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.Select;
using osu.Game.Skinning;
using osu.Game.Tests.Beatmaps.IO;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.RankingV2
{
    [HeadlessTest]
    public partial class TestSceneOmsResultsEditor : OsuGameTestScene
    {
        private SkinManager skins => Game.Dependencies.Get<SkinManager>();
        private SkinEditorOverlay overlay => Game.Dependencies.Get<SkinEditorOverlay>();
        private SkinEditor editor => overlay.ChildrenOfType<SkinEditor>().Single();
        private SkinnableContainer? layer => (Game.ScreenStack.CurrentScreen as SoloResultsScreenV2)
                                               ?.ChildrenOfType<SkinnableContainer>().SingleOrDefault(c => c.Lookup.Lookup == GlobalSkinnableContainers.ResultsV2);

        [TestCase(false)]
        [TestCase(true)]
        public void TestHistoryOpensEditableResultsWithOriginalDetails(bool bms)
        {
            ScoreInfo score = null!;
            AddStep("store local score", () => score = importScore(bms));
            AddStep("show historical score", () => Game.PresentScore(score, ScorePresentType.Results));
            AddUntilStep("new results loaded", () => layer?.ComponentsLoaded == true && layer.Components.OfType<ArgonTotalScorePanel>().Any());
            AddAssert("score and ruleset label match the saved play", () =>
            {
                var total = layer!.Components.OfType<ArgonTotalScorePanel>().Single();
                Assert.That(total.ChildrenOfType<ArgonTotalScorePanel.TotalScoreCounter>().Single().Current.Value, Is.EqualTo(score.TotalScore));
                return total.ChildrenOfType<OsuSpriteText>().Any(t => t.Text == "EX-SCORE") == bms;
            });
            AddAssert("a saved score without a replay cannot be watched", () => !((SoloResultsScreenV2)Game.ScreenStack.CurrentScreen).CanWatchReplay.Value);
            AddUntilStep("original details available", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().Any(b => b.IsPresent));
            AddStep("open original details", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().First(b => b.IsPresent).TriggerClick());
            AddUntilStep("original details retain score identity", () => Game.ScreenStack.CurrentScreen is SoloResultsScreen details && details.Score?.ID == score.ID);
            AddStep("return to new results", () => Game.ScreenStack.CurrentScreen.Exit());
            AddUntilStep("the same new layout is still present", () => layer?.ComponentsLoaded == true);
            AddAssert("same play after returning", () => ((SoloResultsScreenV2)Game.ScreenStack.CurrentScreen).Score is ScoreInfo shown && shown.ID == score.ID);
        }

        [Test]
        public void TestLocalLeaderboardSwitchesVersionsAndOpensTheOriginalPlay()
        {
            ScoreInfo current = null!;
            ScoreInfo previous = null!;
            BeatmapDetailsArea.Header.ScoreVersionDropdown? selector() => Game.ChildrenOfType<BeatmapDetailsArea.Header.ScoreVersionDropdown>()
                .SingleOrDefault(d => d.IsPresent);
            BeatmapLeaderboardScore[] rows() => Game.ChildrenOfType<BeatmapLeaderboardScore>().Where(r => r.IsPresent).ToArray();

            AddStep("store both versions on the same chart", () =>
            {
                current = importScore(false);
                var old = TestResources.CreateTestScoreInfo(current.BeatmapInfo!);
                old.Hash = Guid.NewGuid().ToString();
                old.User = API.LocalUser.Value;
                old.Mods = [];
                old.TotalScoreVersion = 30000016;
                old.TotalScore = 900000;
                previous = Game.ScoreManager.Import(old)!.Value;
                Game.LocalConfig.SetValue(OsuSetting.BeatmapDetailTab, BeatmapDetailTab.Local);
            });

            PushAndConfirm(() => new SoloSongSelect());
            AddUntilStep("only the current play is ranked", () => selector()?.Current.Value == 30000019 &&
                rows().Select(r => r.Score.ID).SequenceEqual(new[] { current.ID }));
            AddStep("choose previous scoring", () => selector()!.Current.Value = 30000016);
            AddUntilStep("previous play has its own ranking", () => rows().Select(r => r.Score.ID).SequenceEqual(new[] { previous.ID }));
            AddStep("open previous play", () => rows().Single().TriggerClick());
            AddUntilStep("original total on the new layout", () => layer?.ComponentsLoaded == true
                && layer.Components.OfType<ArgonTotalScorePanel>().Single().ChildrenOfType<ArgonTotalScorePanel.TotalScoreCounter>()
                        .Single().Current.Value == previous.TotalScore);
            AddStep("return to the selected version", () => Game.ScreenStack.CurrentScreen.Exit());
            AddUntilStep("still on previous scoring", () => selector()?.Current.Value == 30000016 &&
                rows().Select(r => r.Score.ID).SequenceEqual(new[] { previous.ID }));
            AddStep("switch back to 1223", () => selector()!.Current.Value = 30000019);
            AddUntilStep("higher old score excluded", () => rows().Select(r => r.Score.ID).SequenceEqual(new[] { current.ID }));
        }

        [Test]
        public void TestEditorReturnsFromOriginalDetailsToEditableResults()
        {
            ScoreInfo score = null!;
            AddStep("store and present a score", () =>
            {
                score = importScore(false);
                Game.PresentScore(score, ScorePresentType.Results);
            });
            AddUntilStep("original details available", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().Any(b => b.IsPresent));
            AddStep("open details", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().First(b => b.IsPresent).TriggerClick());
            AddUntilStep("viewing original details", () => Game.ScreenStack.CurrentScreen is SoloResultsScreen);
            AddStep("open editor", () => overlay.Show());
            AddUntilStep("editor ready", () => overlay.ChildrenOfType<SkinEditor>().Any(e => e.DraftSkin != null));
            AddStep("choose results", () => editor.ChildrenOfType<SkinEditorSceneLibrary.SceneButton>().Single(b => b.Text == SkinEditorStrings.Results).TriggerClick());
            AddUntilStep("editing the same play", () => Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 { Score: ScoreInfo shown }
                && shown.ID == score.ID && layer?.ComponentsLoaded == true
                && editor.ChildrenOfType<SkinEditor.WorkingLayerDropdown>().Any(c => c.Current.Value?.Lookup == GlobalSkinnableContainers.ResultsV2));
        }

        [Test]
        public void TestEditAndReopenResults()
        {
            Guid source = default;
            Guid saved = default;
            string originalOverlay = string.Empty;

            string captureOriginalOverlay()
            {
                editor.DraftSkin!.LayoutInfos.TryGetValue(GlobalSkinnableContainers.Results, out var original);
                return Newtonsoft.Json.JsonConvert.SerializeObject(original);
            }

            ScoreInfo score = null!;
            AddStep("store a mania play", () => score = importScore(false));
            PushAndConfirm(() => new SoloSongSelect());
            AddUntilStep("skin editor available", () => Game.Ruleset.Value.ShortName == "mania" && overlay.IsLoaded && !skins.CurrentSkin.Disabled);
            AddStep("open editor", () =>
            {
                source = skins.CurrentSkinInfo.Value.ID;
                overlay.Show();
            });
            AddUntilStep("editor ready", () => overlay.ChildrenOfType<SkinEditor>().Any(e => e.DraftSkin != null));
            AddStep("preview results", () => editor.ChildrenOfType<SkinEditorSceneLibrary.SceneButton>().Single(b => b.Text == SkinEditorStrings.Results).TriggerClick());
            AddUntilStep("results are editable", () => layer?.ComponentsLoaded == true && layer.Components.OfType<ArgonPlayerInfoPanel>().Any()
                && editor.ChildrenOfType<SkinEditor.WorkingLayerDropdown>().Any(c => c.Current.Value?.Lookup == GlobalSkinnableContainers.ResultsV2));
            AddAssert("preview cannot retry or replay", () => Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 { CanRetry: false, AllowWatchingReplay: false });
            AddStep("remove player panel from results", () =>
            {
                saved = editor.DraftSkin!.SkinInfo.ID;
                // SimpleTou already has an empty Results.json. Editing the new page must preserve it.
                originalOverlay = captureOriginalOverlay();
                editor.DeleteItems([layer!.Components.OfType<ArgonPlayerInfoPanel>().Single()]);
            });
            AddUntilStep("other panels remain", () => editor.CanFinishEditing && layer!.Components.OfType<ArgonTotalScorePanel>().Any()
                && !layer.Components.OfType<ArgonPlayerInfoPanel>().Any());
            AddStep("save a separate skin", () =>
            {
                editor.Save();
                Assert.That(editor.HasSavedChanges, Is.True);
                Assert.That(editor.DraftSkin!.LayoutInfos.ContainsKey(GlobalSkinnableContainers.ResultsV2), Is.True);
                Assert.That(captureOriginalOverlay(), Is.EqualTo(originalOverlay));
                Assert.That(saved, Is.Not.EqualTo(source));
                Assert.That(skins.CurrentSkinInfo.Value.ID, Is.EqualTo(source));
            });
            // Keep the restored panel off the update thread even if its samples finish loading immediately.
            var callbacks = new Scheduler();
            bool requestedDuringRestore = false;
            Action<Live<SkinInfo>> previous = null!;
            AddStep("close editor", () =>
            {
                layer!.ContentLoadCallbackScheduler = callbacks;
                previous = skins.SelectionRequestBeforeCommitLock;
                skins.SelectionRequestBeforeCommitLock = candidate =>
                {
                    if (candidate.ID == saved)
                        requestedDuringRestore = true;
                    previous(candidate);
                };
                overlay.Hide();
            });
            AddUntilStep("editor hidden", () => overlay.State.Value == Visibility.Hidden && !overlay.ChildrenOfType<SkinEditor>().Any());
            AddUntilStep("old panel waiting to be attached", () => layer?.PendingContentLoadTask?.IsCompleted == true && callbacks.HasPendingTasks);
            AddStep("finish restoring the old panel", () =>
            {
                skins.SelectionRequestBeforeCommitLock = previous;
                layer!.ContentLoadCallbackScheduler = null;
                callbacks.Update();
                Assert.That(requestedDuringRestore, Is.False);
            });
            AddStep("leave preview", () =>
            {
                if (Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 results)
                    results.Exit();
            });
            AddUntilStep("saved skin applied", () => skins.CurrentSkinInfo.Value.ID == saved && Game.ScreenStack.CurrentScreen is SoloSongSelect);
            AddStep("reopen through history", () => Game.PresentScore(score, ScorePresentType.Results));
            AddUntilStep("edited layout reloaded", () => layer?.ComponentsLoaded == true && layer.Components.OfType<ArgonTotalScorePanel>().Any()
                && !layer.Components.OfType<ArgonPlayerInfoPanel>().Any());
        }

        private ScoreInfo importScore(bool bms, bool failedLamp = false)
        {
            BeatmapInfo chart;
            if (bms)
            {
                var set = TestResources.CreateTestBeatmapSetInfo(1, [new BmsRuleset().RulesetInfo]);
                set.Beatmaps.Single().Difficulty.CircleSize = 7;
                chart = Game.BeatmapManager.Import(set)!.Value.Beatmaps.Single();
            }
            else
            {
                var set = BeatmapImportHelper.LoadOszIntoOsu(Game, virtualTrack: true).GetResultSafely();
                chart = set.Beatmaps.Single(b => b.DifficultyName == "Normal");
            }

            Game.PlayModes.Select(bms ? OmsPlayMode.Bms7K : OmsPlayMode.Mania);
            Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(chart);
            var score = TestResources.CreateTestScoreInfo(chart);
            score.Hash = Guid.NewGuid().ToString();
            score.User = API.LocalUser.Value;
            score.Mods = [];
            score.TotalScore = bms ? 1632 : 714532;
            if (failedLamp)
            {
                score.Passed = true;
                score.SetRulesetData(new BmsScoreInfoData { ClearLamp = BmsClearLamp.Failed, FinalGauge = 0.62 });
            }

            return Game.ScoreManager.Import(score)!.Value;
        }
    }
}
