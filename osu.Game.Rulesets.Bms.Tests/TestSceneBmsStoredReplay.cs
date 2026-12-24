// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.IO.Archives;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.Placeholders;
using osu.Game.Overlays.Notifications;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Input;
using osu.Game.Rulesets.Bms.Replays;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Screens;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Screens.RankingV2;
using osu.Game.Tests.Visual;
using osuTK.Input;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    public partial class TestSceneBmsStoredReplay : OsuGameTestScene
    {
        protected override TestOsuGame CreateTestGame() => new FilesystemBmsTestGame(LocalStorage, API);

        [TestCase(ScorePresentType.Results)]
        [TestCase(ScorePresentType.Gameplay)]
        public void TestMissingChartDoesNotLoseStoredScore(ScorePresentType type)
        {
            const string chart = "#TITLE Replay\n#BPM 120\n#WAV01 note.wav\n#03019:01\n";
            ScoreInfo saved = null!;
            string path = null!;

            AddStep("save a replay then take its source offline", () =>
            {
                string folder = Game.Storage.GetFullPath("replay-song");
                Directory.CreateDirectory(folder);
                path = Path.Combine(folder, "source.bme");
                File.WriteAllText(path, chart);
                var import = new BmsFolderImporter(Game.Storage, Game.Realm).RegisterExternalDirectory(folder).GetAwaiter().GetResult();
                var info = import.ImportedBeatmapSet!.PerformRead(s => s.Beatmaps.Single().Detach());
                var score = new Score
                {
                    ScoreInfo = new ScoreInfo(info, info.Ruleset)
                    {
                        User = new GuestUser(),
                        TotalScore = 1000000,
                        Accuracy = 1,
                        Rank = ScoreRank.X,
                        MaxCombo = 1,
                        Statistics = { [HitResult.Perfect] = 1 },
                        MaximumStatistics = { [HitResult.Perfect] = 1 },
                    },
                };
                score.Replay.Frames.Add(new BmsReplayFrame(60000, BmsAction.Key7));
                score.Replay.Frames.Add(new BmsReplayFrame(60040));
                using var bytes = new MemoryStream();
                using (var stream = File.OpenRead(path))
                    new LegacyScoreEncoder(score, BmsImportedBeatmapFactory.Create(stream, "source.bme")).Encode(bytes);
                using var archive = new ByteArrayArchiveReader(bytes.ToArray(), "replay.osr");
                saved = Game.ScoreManager.Import(score.ScoreInfo, archive)!.PerformRead(s => s.Detach());
                File.Delete(path);
                DismissAnyNotifications();
            });

            AddStep("open stored score", () => Game.PresentScore(saved, type));

            if (type == ScorePresentType.Results)
            {
                AddUntilStep("score opens with original points", () =>
                    Game.ScreenStack.CurrentScreen is SoloResultsScreenV2 screen && screen.Score.TotalScore == 1000000);
                AddUntilStep("original details available", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().Any(b => b.IsPresent));
                AddStep("open original details", () => Game.ChildrenOfType<SoloResultsScreenV2.OriginalResultsButton>().First(b => b.IsPresent).TriggerClick());
                AddUntilStep("same saved score in details", () => Game.ScreenStack.CurrentScreen is SoloResultsScreen details && details.Score?.ID == saved.ID);
                AddUntilStep("saved score panel visible and expanded", () =>
                    Game.ChildrenOfType<ScorePanelList>().SingleOrDefault() is { AllPanelsVisible: true } panels
                    && panels.GetScorePanels().SingleOrDefault(p => p.State == PanelState.Expanded)?.Score.ID == saved.ID);
                AddStep("click the result to see details", () =>
                {
                    InputManager.MoveMouseTo(Game.ChildrenOfType<ScorePanel>().Single(p => p.State == PanelState.Expanded));
                    InputManager.Click(MouseButton.Left);
                });
                AddUntilStep("only chart-dependent statistics unavailable", () =>
                    Game.ChildrenOfType<StatisticsPanel>().Any(p => p.IsPresent && p.ChildrenOfType<MessagePlaceholder>().Any()));
            }
            else
            {
                AddUntilStep("replay explains the missing file", () => Game.Notifications.AllNotifications.OfType<SimpleErrorNotification>()
                    .Any(n => n.Text == PlayerLoaderOmsStrings.ReplayReadFailed));
                AddAssert("no empty replay", () => Game.ScreenStack.CurrentScreen is MainMenu);
            }

            AddStep("restore file and replay the same result", () =>
            {
                File.WriteAllText(path, chart);
                Game.PresentScore(saved, ScorePresentType.Gameplay);
            });
            AddUntilStep("original replay starts", () => Game.ScreenStack.CurrentScreen is ReplayPlayer player && player.LoadedBeatmapSuccessfully);
            AddAssert("no duplicate score", () => Game.Realm.Run(r => r.All<ScoreInfo>().Count() == 1 && r.All<ScoreInfo>().Single().ID == saved.ID));
        }
    }
}
