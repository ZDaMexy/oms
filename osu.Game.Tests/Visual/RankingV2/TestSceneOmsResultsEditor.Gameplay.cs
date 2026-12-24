// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Extensions;
using osu.Framework.Testing;
using osu.Game.Configuration;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.Select;
using osu.Game.Tests.Beatmaps.IO;
using osuTK.Input;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneOmsResultsEditor
    {
        [TestCase(false)]
        [TestCase(true)]
        public void TestSoloAndStoredReplayFinishOnSelectedResults(bool useV2)
        {
            ScoreInfo saved = null!;

            AddStep("start an offline mania play", () =>
            {
                Assert.That(Game.OnlineFeaturesEnabled, Is.False);
                Game.LocalConfig.SetValue(OsuSetting.UseResultsV2, useV2);
                var set = BeatmapImportHelper.LoadQuickOszIntoOsu(Game).GetResultSafely();
                var chart = set.Beatmaps.Single(b => b.DifficultyName == "Normal");
                Game.PlayModes.Select(OmsPlayMode.Mania);
                Game.Beatmap.Value = Game.BeatmapManager.GetWorkingBeatmap(chart);
            });
            PushAndConfirm(() => new SoloSongSelect());
            AddUntilStep("mania chart ready", () => Game.Ruleset.Value.ShortName == "mania" && !Game.Beatmap.IsDefault);
            AddStep("start from song select", () =>
            {
                DismissAnyNotifications();
                Game.SelectedMods.Value = [new ManiaModNoFail()];
                InputManager.Key(Key.Enter);
            });
            AddUntilStep("solo player loaded", () =>
            {
                DismissAnyNotifications();
                return Game.ScreenStack.CurrentScreen is PlayerLoader loader
                    ? $"loading {loader.CurrentPlayer?.LoadState} {loader.CurrentPlayer?.LoadedBeatmapSuccessfully}"
                    : Game.ScreenStack.CurrentScreen?.GetType().Name;
            }, () => Is.EqualTo(nameof(SoloPlayer)));
            AddUntilStep("solo clock running", () => runningClock<SoloPlayer>() != null);
            AddStep("record a simulated key tap", () => InputManager.Key(Key.Space));
            // The virtual quick fixture's final object is at 9857 ms. Let the processor
            // judge every note and schedule results through the normal completion path.
            AddStep("advance to the end of the chart", () => runningClock<SoloPlayer>()!.Seek(10300));
            AddUntilStep("local play finished on selected layout", () => displayedScore(local: true) != null);
            AddStep("score and replay committed together", () =>
            {
                var displayed = displayedScore(local: true)!;
                saved = Game.ScoreManager.Query(s => s.ID == displayed.ID)!;
                Assert.That(saved, Is.Not.Null);
                Assert.That(saved.Hash, Is.Not.Empty);
                Assert.That(saved.TotalScoreVersion, Is.EqualTo(30000019));
                Assert.That(saved.TotalScore, Is.EqualTo(displayed.TotalScore));
                Assert.That(Game.ScoreManager.GetScore(saved)?.Replay.Frames, Is.Not.Empty);
            });
            AddUntilStep("watch action resolves to a local file", () => Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 modern
                ? modern.CanWatchReplay.Value
                : localReplayButton() != null);
            AddStep("watch the saved replay", () =>
            {
                if (Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 modern)
                    modern.WatchReplay();
                else
                    localReplayButton()!.TriggerClick();
            });
            AddUntilStep("stored replay is running", () =>
            {
                DismissAnyNotifications();
                return runningClock<ReplayPlayer>() != null;
            });
            AddStep("finish the recorded play", () =>
            {
                var player = (ReplayPlayer)Game.ScreenStack.CurrentScreen;
                Assert.That(player.Score.ScoreInfo.ID, Is.EqualTo(saved.ID));
                player.Seek(10300);
            });
            AddUntilStep("replay finished on selected layout", () => displayedScore(local: false)?.ID == saved.ID);
            AddStep("replay did not create another score", () =>
            {
                Assert.That(displayedScore(local: false)!.TotalScoreVersion, Is.EqualTo(saved.TotalScoreVersion));
                Assert.That(Game.Realm.Run(r => r.All<ScoreInfo>().Where(s => s.BeatmapHash == saved.BeatmapHash).Count()), Is.EqualTo(1));
            });

            GameplayClockContainer? runningClock<T>() where T : Player =>
                Game.ScreenStack.CurrentScreen is T { LoadedBeatmapSuccessfully: true } player
                    ? player.ChildrenOfType<GameplayClockContainer>().SingleOrDefault(c => c.IsRunning)
                    : null;

            DownloadButton? localReplayButton() =>
                Game.ChildrenOfType<ReplayDownloadButton>().Where(b => b.Score.Value?.ID == saved.ID && b.IsPresent)
                    .SelectMany(b => b.ChildrenOfType<DownloadButton>()).FirstOrDefault(b => b.State.Value == DownloadState.LocallyAvailable);

            ScoreInfo? displayedScore(bool local) => Game.ScreenStack.CurrentScreen switch
            {
                SoloResultsScreen original when !useV2 && original.IsLocalPlay == local && original.AllowRetry == local => original.Score,
                SoloResultsScreenV2 modern when useV2 && modern.IsLocalPlay == local && modern.CanRetry == local
                    && layer?.ComponentsLoaded == true && layer.Components.OfType<ArgonTotalScorePanel>().Any()
                    => modern.ChildrenOfType<ResultsReplayHandler>().SingleOrDefault()?.Score.Value as ScoreInfo,
                _ => null,
            };
        }
    }
}
