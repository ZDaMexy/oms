// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Overlays.Notifications;
using osu.Game.Replays.Legacy;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Screens.Play;
using osu.Game.Tests.Beatmaps.IO;
using osu.Game.Tests.Visual;

namespace osu.Game.Tests.Database
{
    [HeadlessTest]
    public partial class BackgroundDataStoreProcessorTests : OsuTestScene, ILocalUserPlayInfo
    {
        public IBindable<LocalUserPlayingState> PlayingState => isPlaying;

        private readonly Bindable<LocalUserPlayingState> isPlaying = new Bindable<LocalUserPlayingState>();

        private BeatmapSetInfo importedSet = null!;

        [BackgroundDependencyLoader]
        private void load(OsuGameBase osu)
        {
            importedSet = BeatmapImportHelper.LoadQuickOszIntoOsu(osu).GetResultSafely();
        }

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("Set not playing", () => isPlaying.Value = LocalUserPlayingState.NotPlaying);
        }

        [Test]
        public void TestDifficultyProcessing()
        {
            AddAssert("Difficulty is initially set", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });

            AddStep("Reset difficulty", () =>
            {
                Realm.Write(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    foreach (var b in beatmapSetInfo.Beatmaps)
                        b.StarRating = -1;
                });
            });

            runBackgroundProcessor();

            AddAssert("Difficulties repopulated", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestLockedChartCanBeProcessedAfterRelease(bool missingMaxStatistics)
        {
            Guid id = default;
            Guid scoreId = default;
            FileStream exclusiveRead = null!;

            AddStep("hold one imported mania chart open", () =>
            {
                var chart = importedSet.Beatmaps.First();
                id = chart.ID;
                var store = Dependencies.Get<Storage>().GetStorageForDirectory("files");
                string path = Realm.Run(r => r.Find<BeatmapInfo>(id)!.File!.File.GetStoragePath());
                Realm.Write(r =>
                {
                    var live = r.Find<BeatmapInfo>(id)!;
                    live.StarRating = -1;
                    live.TotalObjectCount = -1;
                    var score = new ScoreInfo(ruleset: live.Ruleset, beatmap: live)
                    {
                        IsLegacyScore = true,
                        LegacyTotalScore = 123456,
                        TotalScoreWithoutMods = 234567,
                        TotalScoreVersion = 30000002,
                        StatisticsJson = @"{""Perfect"":1}",
                        MaximumStatisticsJson = missingMaxStatistics ? string.Empty : @"{""Perfect"":1}",
                    };
                    r.Add(score);
                    scoreId = score.ID;
                });
                ((IWorkingBeatmapCache)Dependencies.Get<BeatmapManager>()).Invalidate(chart);
                exclusiveRead = File.Open(store.GetFullPath(path), FileMode.Open, FileAccess.Read, FileShare.None);
            });
            runBackgroundProcessor();
            AddStep("unlock and check pending values", () =>
            {
                exclusiveRead.Dispose();
                Realm.Run(r =>
                {
                    var chart = r.Find<BeatmapInfo>(id)!;
                    var score = r.Find<ScoreInfo>(scoreId)!;
                    Assert.That((chart.StarRating, chart.TotalObjectCount, score.BackgroundReprocessingFailed, score.TotalScoreVersion),
                        Is.EqualTo((-1d, -1, false, 30000002)));
                });
            });
            runBackgroundProcessor();
            AddStep("the chart and score are updated on the next run", () => Realm.Run(r =>
            {
                var chart = r.Find<BeatmapInfo>(id)!;
                var score = r.Find<ScoreInfo>(scoreId)!;
                Assert.That(chart.StarRating, Is.GreaterThan(0));
                Assert.That(chart.TotalObjectCount, Is.GreaterThan(0));
                Assert.That(score.BackgroundReprocessingFailed, Is.False);
                Assert.That(score.MaximumStatistics, Is.Not.Empty);
                Assert.That(score.TotalScoreVersion, Is.EqualTo(LegacyScoreEncoder.LATEST_VERSION));
                Assert.That(score.LegacyTotalScore, Is.EqualTo(123456));
            }));
        }

        [Test]
        public void TestDifficultyProcessingWhilePlaying()
        {
            AddAssert("Difficulty is initially set", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });

            AddStep("Set playing", () => isPlaying.Value = LocalUserPlayingState.Playing);

            AddStep("Reset difficulty", () =>
            {
                Realm.Write(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    foreach (var b in beatmapSetInfo.Beatmaps)
                        b.StarRating = -1;
                });
            });

            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));

            AddWaitStep("wait some", 500);
            AddAssert("Difficulty still not populated", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating == -1);
                });
            });

            AddStep("Set not playing", () => isPlaying.Value = LocalUserPlayingState.NotPlaying);
            AddUntilStep("Wait for completion", () => processor.Completed);

            AddAssert("Difficulties repopulated", () =>
            {
                return Realm.Run(r =>
                {
                    var beatmapSetInfo = r.Find<BeatmapSetInfo>(importedSet.ID)!;
                    return beatmapSetInfo.Beatmaps.All(b => b.StarRating > 0);
                });
            });
        }

        [TestCase(30000001)]
        [TestCase(30000002)]
        [TestCase(30000003)]
        [TestCase(30000004)]
        [TestCase(30000005)]
        public void TestScoreUpgradeSuccess(int scoreVersion)
        {
            ScoreInfo scoreInfo = null!;

            AddStep("Add score which requires upgrade (and has beatmap)", () =>
            {
                Realm.Write(r =>
                {
                    r.Add(scoreInfo = new ScoreInfo(ruleset: r.All<RulesetInfo>().First(), beatmap: r.All<BeatmapInfo>().First())
                    {
                        TotalScoreVersion = scoreVersion,
                        LegacyTotalScore = 123456,
                        IsLegacyScore = true,
                    });
                });
            });

            runBackgroundProcessor();

            AddAssert("Score version upgraded", () => Realm.Run(r => r.Find<ScoreInfo>(scoreInfo.ID)!.TotalScoreVersion), () => Is.EqualTo(LegacyScoreEncoder.LATEST_VERSION));
            AddAssert("Score not marked as failed", () => Realm.Run(r => r.Find<ScoreInfo>(scoreInfo.ID)!.BackgroundReprocessingFailed), () => Is.False);
        }

        [TestCase(30000002)]
        [TestCase(30000013)]
        public void TestScoreUpgradeFailed(int scoreVersion)
        {
            ScoreInfo scoreInfo = null!;

            AddStep("Add score which requires upgrade (but has no beatmap)", () =>
            {
                Realm.Write(r =>
                {
                    r.Add(scoreInfo = new ScoreInfo(ruleset: r.All<RulesetInfo>().First(), beatmap: new BeatmapInfo
                    {
                        BeatmapSet = new BeatmapSetInfo(),
                        Ruleset = r.All<RulesetInfo>().First(),
                    })
                    {
                        TotalScoreVersion = scoreVersion,
                        IsLegacyScore = true,
                    });
                });
            });

            runBackgroundProcessor();

            AddAssert("Score marked as failed", () => Realm.Run(r => r.Find<ScoreInfo>(scoreInfo.ID)!.BackgroundReprocessingFailed), () => Is.True);
            AddAssert("Score version not upgraded", () => Realm.Run(r => r.Find<ScoreInfo>(scoreInfo.ID)!.TotalScoreVersion), () => Is.EqualTo(scoreVersion));
        }

        [Test]
        public void TestRankUpgradeDoesNotRequireLegacyConversion()
        {
            Guid id = default;
            AddStep("add a score that needs only a new rank", () => Realm.Write(r =>
            {
                var chart = r.Find<BeatmapInfo>(importedSet.Beatmaps.First().ID)!;
                var score = new ScoreInfo(ruleset: chart.Ruleset, beatmap: chart)
                {
                    TotalScoreVersion = 30000002,
                    TotalScore = 654321,
                    Accuracy = 1,
                    StatisticsJson = @"{""Perfect"":1}",
                    MaximumStatisticsJson = @"{""Perfect"":1}",
                };
                r.Add(score);
                id = score.ID;
            }));
            runBackgroundProcessor();
            AddStep("rank updated without changing total score", () => Realm.Run(r =>
            {
                var score = r.Find<ScoreInfo>(id)!;
                Assert.That(score.TotalScoreVersion, Is.EqualTo(30000013));
                Assert.That(score.TotalScore, Is.EqualTo(654321));
                Assert.That(score.Rank, Is.EqualTo(ScoreRank.X));
            }));
        }

        [TestCase(30000016, 960000)]
        [TestCase(LegacyScoreEncoder.LATEST_VERSION, 1000000)]
        public void TestScoreIdentityAfterReprocessingAndReplayReimport(int version, long total)
        {
            byte[] replayBytes = null!;
            ScoreInfo first = null!;

            ScoreInfo importReplay() => Dependencies.Get<ScoreManager>()
                                                       .Import(new ProgressNotification(), [new ImportTask(new MemoryStream(replayBytes), "classic.osr")])
                                                       .GetResultSafely().Single().PerformRead(s => s.Detach());

            AddStep("import a Classic replay", () =>
            {
                var chart = importedSet.Beatmaps.First();
                var score = new Score
                {
                    ScoreInfo = new ScoreInfo(chart, chart.Ruleset)
                    {
                        Date = new DateTimeOffset(2026, 10, 19, 0, 0, 0, TimeSpan.Zero),
                        ClientVersion = "2026.1019.0",
                        RealmUser = { Username = "local" },
                        TotalScoreVersion = version,
                        TotalScoreWithoutMods = 1000000,
                        TotalScore = total,
                        Rank = ScoreRank.X,
                        Mods = [new ManiaModClassic()],
                        Statistics = { [HitResult.Perfect] = 1 },
                        MaximumStatistics = { [HitResult.Perfect] = 1 },
                    },
                };
                score.Replay.Frames.Add(new LegacyReplayFrame(1000, 1, 0, default));
                using var encoded = new MemoryStream();
                new LegacyScoreEncoder(score, null).Encode(encoded);
                replayBytes = encoded.ToArray();
                first = importReplay();
            });
            runBackgroundProcessor();
            AddStep("reimport and play the same score", () =>
            {
                var again = importReplay();
                var replay = Dependencies.Get<ScoreManager>().GetScore(again)!;
                Assert.That(again.ID, Is.EqualTo(first.ID));
                Assert.That(again.Hash, Is.EqualTo(first.Hash).And.Not.Empty);
                Assert.That(again.RealmUser.Username, Is.EqualTo("local"));
                Assert.That(again.Date, Is.EqualTo(first.Date));
                Assert.That(again.ClientVersion, Is.EqualTo("2026.1019.0"));
                Assert.That(replay.ScoreInfo.TotalScoreVersion, Is.EqualTo(version));
                Assert.That(replay.ScoreInfo.TotalScore, Is.EqualTo(total));
                Assert.That(replay.ScoreInfo.TotalScoreWithoutMods, Is.EqualTo(1000000));
                Assert.That(replay.Replay.Frames.Single().Time, Is.EqualTo(1000));
            });
        }

        [TestCase("mania", 30000012, false, LegacyScoreEncoder.LATEST_VERSION, 1000000, ScoreRank.X)]
        [TestCase("mania", 30000016, true, 30000016, 960000, ScoreRank.A)]
        [TestCase("bms", 30000012, false, 30000012, 960000, ScoreRank.A)]
        public void TestSelectiveScoreUpgrade(string ruleset, int version, bool stable, int expectedVersion, long expectedTotal, ScoreRank expectedRank)
        {
            Guid id = default;
            AddStep("insert a historical score", () => Realm.Write(r =>
            {
                var chart = r.Find<BeatmapInfo>(importedSet.Beatmaps.First().ID)!;
                var score = new ScoreInfo(chart, r.Find<RulesetInfo>(ruleset)!)
                {
                    TotalScoreVersion = version,
                    TotalScore = 960000,
                    TotalScoreWithoutMods = 1000000,
                    IsLegacyScore = stable,
                    LegacyTotalScore = stable ? 876543 : null,
                    Rank = ScoreRank.A,
                    Accuracy = 1,
                    OnlineID = 1234,
                    RealmUser = { OnlineID = 2345 },
                    StatisticsJson = @"{""Perfect"":1}",
                    MaximumStatisticsJson = @"{""Perfect"":1}",
                };
                if (ruleset == "mania")
                    score.Mods = [new ManiaModClassic()];
                r.Add(score);
                id = score.ID;
            }));
            runBackgroundProcessor();
            AddStep("check score and identity", () => Realm.Run(r =>
            {
                var score = r.Find<ScoreInfo>(id)!;
                Assert.That(score.BackgroundReprocessingFailed, Is.False);
                Assert.That(score.TotalScoreVersion, Is.EqualTo(expectedVersion));
                Assert.That(score.TotalScore, Is.EqualTo(expectedTotal));
                Assert.That(score.TotalScoreWithoutMods, Is.EqualTo(1000000));
                Assert.That(score.Rank, Is.EqualTo(expectedRank));
                Assert.That(score.OnlineID, Is.EqualTo(1234));
                Assert.That(score.RealmUser.OnlineID, Is.EqualTo(2345));
                Assert.That(score.IsLegacyScore, Is.EqualTo(stable));
                if (stable)
                    Assert.That(score.LegacyTotalScore, Is.EqualTo(876543));
            }));
        }

        [Test]
        public void TestCustomRulesetScoreNotSubjectToUpgrades([Values] bool available)
        {
            RulesetInfo rulesetInfo = null!;
            ScoreInfo scoreInfo = null!;

            AddStep("Add unavailable ruleset", () => Realm.Write(r => r.Add(rulesetInfo = new RulesetInfo
            {
                ShortName = Guid.NewGuid().ToString(),
                Available = available
            })));

            AddStep("Add score for unavailable ruleset", () => Realm.Write(r => r.Add(scoreInfo = new ScoreInfo(
                ruleset: rulesetInfo,
                beatmap: r.All<BeatmapInfo>().First())
            {
                TotalScoreVersion = 30000001
            })));

            runBackgroundProcessor();

            AddAssert("Score not marked as failed", () => Realm.Run(r => r.Find<ScoreInfo>(scoreInfo.ID)!.BackgroundReprocessingFailed), () => Is.False);
            AddAssert("Score version not upgraded", () => Realm.Run(r => r.Find<ScoreInfo>(scoreInfo.ID)!.TotalScoreVersion), () => Is.EqualTo(30000001));
        }

        private void runBackgroundProcessor()
        {
            TestBackgroundDataStoreProcessor processor = null!;
            AddStep("Run background processor", () => Add(processor = new TestBackgroundDataStoreProcessor()));
            AddUntilStep("Wait for completion", () => processor.Completed);
        }

        public partial class TestBackgroundDataStoreProcessor : BackgroundDataStoreProcessor
        {
            protected override bool SkipProcessing => false;

            protected override int TimeToSleepDuringGameplay => 10;

            public bool Completed => ProcessingTask.IsCompletedSuccessfully;
        }
    }
}
