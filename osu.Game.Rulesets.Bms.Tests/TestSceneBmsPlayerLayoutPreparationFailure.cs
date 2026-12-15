// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Localisation;
using osu.Game.Overlays.Notifications;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsPlayerLayoutPreparationFailure : OsuGameTestScene
    {
        [Cached]
        private readonly PreparationProbe preparation = new PreparationProbe();

        protected override TestOsuGame CreateTestGame() => new FilesystemBmsTestGame(LocalStorage, API);

        // The intro can report a missing audio device on the headless host.
        private IEnumerable<LocalisableString> loadErrors => Game.Notifications.AllNotifications.OfType<SimpleErrorNotification>()
                                                           .Select(n => n.Text).Where(text => text != NotificationsStrings.AudioPlaybackIssue);

        [TestCase(true)]
        [TestCase(false)]
        public void TestUnavailableChartReturnsToMenuWithOneRecoveryHint(bool changed)
        {
            ProbePlayer player = null!;
            ProbeLoader loader = null!;
            const string original = "#TITLE Changed chart\n#BPM 120\n#WAV01 note.wav\n#03019:01\n";
            string path = null!;
            WorkingBeatmap working = null!;
            Task<StarDifficulty?> rating = null!;
            var mania = new ManiaRuleset().RulesetInfo;
            Mod[] mods = [new ManiaModDoubleTime()];

            AddStep("select an indexed BMS with changed or missing bytes", () =>
            {
                Game.Ruleset.Value = new BmsRuleset().RulesetInfo;
                Game.SelectedMods.SetDefault();
                string folder = Game.Storage.GetFullPath("changed-song");
                Directory.CreateDirectory(folder);
                path = Path.Combine(folder, "changed.bme");
                File.WriteAllText(path, original);
                var import = new BmsFolderImporter(Game.Storage, Game.Realm).RegisterExternalDirectory(folder).GetAwaiter().GetResult();
                var info = import.ImportedBeatmapSet!.PerformRead(set => set.Beatmaps.Single().Detach());

                if (changed)
                    File.WriteAllText(path, original + "#03112:01\n");
                else
                    File.Delete(path);

                Game.Beatmap.Value = working = Game.BeatmapManager.GetWorkingBeatmap(info);
                DismissAnyNotifications();
            });
            AddStep("request a converted rating with mods", () =>
                rating = Game.Dependencies.Get<BeatmapDifficultyCache>().GetDifficultyAsync(working.BeatmapInfo, mania, mods));
            AddUntilStep("wait for the converted rating", () => rating.IsCompleted);
            AddStep("no converted rating is fabricated", () => Assert.That(rating.GetAwaiter().GetResult(), Is.Null));
            AddStep("a preview does not post a separate error", () =>
                Assert.That(loadErrors, Is.Empty));
            AddStep("try to start gameplay", () => Game.ScreenStack.Push(loader = new ProbeLoader(() => player = new ProbePlayer())));
            AddUntilStep("failed load returns to the menu", () =>
                loader.CompletedPlayerLoad && Game.ScreenStack.CurrentScreen is MainMenu && player.Disposed);
            AddAssert("no empty gameplay or score", () => !player.LoadedBeatmapSuccessfully && player.ImportedScores == 0);
            AddStep("show one actionable message", () => Assert.That(
                loadErrors, Is.EqualTo(new[] { PlayerLoaderOmsStrings.SongFolderReadFailed })));
            AddStep("restore the file without changing selection", () => File.WriteAllText(path, original));
            AddStep("start the same chart again", () =>
                Game.ScreenStack.Push(loader = new ProbeLoader(() => player = new ProbePlayer())));
            AddUntilStep("retry completed", () => loader.CompletedPlayerLoad);
            AddAssert("the same chart loaded", () => player.LoadedBeatmapSuccessfully && working.Beatmap is BmsDecodedBeatmap);
            AddUntilStep("the restored chart starts gameplay", () => ReferenceEquals(Game.ScreenStack.CurrentScreen, player));
            AddStep("request the same rating", () =>
                rating = Game.Dependencies.Get<BeatmapDifficultyCache>().GetDifficultyAsync(working.BeatmapInfo, mania, mods));
            AddUntilStep("wait for the rating after recovery", () => rating.IsCompleted);
            AddStep("the original rating is available", () => Assert.That(rating.GetAwaiter().GetResult(), Is.Not.Null));
        }

        [TestCase(GameplaySkinLayoutPreparationResult.Rejected, 1)]
        [TestCase(GameplaySkinLayoutPreparationResult.Retry, 8)]
        public void TestFailedLayoutReturnsToMenuWithoutGameplayOrLeakedSubtree(GameplaySkinLayoutPreparationResult result, int expectedAttempts)
        {
            ProbePlayer player = null!;
            ProbeLoader loader = null!;
            SkinCurrentRevision revision = null!;
            int scoreCount = 0;
            int resultsShown = 0;

            AddStep("select the controlled BMS layout preparation result", () =>
            {
                preparation.Result = result;
                preparation.Attempts = 0;
                preparation.Owner = null;
                preparation.UnattachedChild = null;

                var ruleset = new LayoutFailureBmsRuleset();
                // RulesetInfo equality uses ShortName. Cross the other supported mode so the real game accepts
                // this test BMS instantiation instead of retaining an equal, previously selected BMS instance.
                Game.Ruleset.Value = new ManiaRuleset().RulesetInfo;
                Game.Ruleset.Value = ruleset.RulesetInfo;
                var decoded = new BmsBeatmapDecoder().DecodeText("#TITLE Failed layout entry\n#BPM 120\n#WAV01 note.wav\n#03011:01\n", "failed-layout-entry.bme");
                Game.Beatmap.Value = CreateWorkingBeatmap(new BmsDecodedBeatmap(decoded)
                {
                    BeatmapInfo = { Ruleset = ruleset.RulesetInfo },
                });
                Game.SelectedMods.Value = Array.Empty<Mod>();
                revision = Game.Dependencies.Get<SkinManager>().CurrentRevision;
                scoreCount = Game.Realm.Run(realm => realm.All<ScoreInfo>().Count());
                DismissAnyNotifications();
            });
            AddStep("enter the actual player loader", () => Game.ScreenStack.Push(loader = new ProbeLoader(() =>
            {
                player = new ProbePlayer();
                player.OnShowingResults += () => resultsShown++;
                return player;
            })));
            AddUntilStep("failed player load completes normally", () => loader.CompletedPlayerLoad);
            AddUntilStep("loader returns to the menu and reclaims the player", () =>
                Game.ScreenStack.CurrentScreen is MainMenu && player.Disposed);
            AddStep("layout failure is reported once", () => Assert.That(
                loadErrors,
                Is.EqualTo(new[] { PlayerLoaderOmsStrings.GameplaySkinLayoutPreparationFailed })));
            AddUntilStep("failed layout owner is released", () => preparation.Owner?.IsDisposed == true);
            // Returning to the menu creates legitimate visual and sample holders. Switching away from the
            // failed player's exact revision proves every consumer can detach, including those menu holders.
            AddStep("switch the skin after the failed play", () => Game.Dependencies.Get<SkinManager>().SelectNextSkin());
            AddUntilStep("the previous skin releases every participant", () =>
                !ReferenceEquals(Game.Dependencies.Get<SkinManager>().CurrentRevision, revision) && revision.ConsumersDetached.IsCompletedSuccessfully);
            AddAssert("rejected renderer subtree is reclaimed without being loaded", () =>
                preparation.UnattachedChild is { Disposed: true, IsLoaded: false });
            AddStep("no incomplete gameplay or score is published", () => Assert.Multiple(() =>
            {
                Assert.That(preparation.Attempts, Is.EqualTo(expectedAttempts));
                Assert.That(preparation.Owner!.CurrentPublication, Is.Null);
                Assert.That(player.LoadedBeatmapSuccessfully, Is.False);
                Assert.That(player.ImportedScores, Is.Zero);
                Assert.That(resultsShown, Is.Zero);
                Assert.That(Game.Realm.Run(realm => realm.All<ScoreInfo>().Count()), Is.EqualTo(scoreCount));
            }));
        }

        private sealed class PreparationProbe
        {
            public GameplaySkinLayoutPreparationResult Result;
            public int Attempts;
            public GameplaySkinLayoutRevisionOwner? Owner;
            public DisposalProbe? UnattachedChild;
        }

        public sealed class LayoutFailureBmsRuleset : BmsRuleset, IGameplaySkinLayoutPreparer
        {
            GameplaySkinLayoutPreparationResult IGameplaySkinLayoutPreparer.PrepareGameplaySkinLayout(
                IBeatmap beatmap,
                IReadOnlyDependencyContainer dependencies,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var probe = dependencies.Get<PreparationProbe>();
                if (Interlocked.Increment(ref probe.Attempts) == 1)
                {
                    probe.Owner = dependencies.Get<GameplaySkinLayoutRevisionOwner>();
                    // The production renderer already exists, but its subtree must stay unloaded until preparation
                    // succeeds. This child proves ownership survives rejection before that subtree is attached.
                    dependencies.Get<DrawableRuleset>().FrameStableComponents.Add(probe.UnattachedChild = new DisposalProbe());
                }
                return probe.Result;
            }
        }

        private partial class DisposalProbe : Drawable
        {
            public bool Disposed => IsDisposed;
        }

        private partial class ProbePlayer : BmsSoloPlayer
        {
            public bool Disposed => IsDisposed;
            public int ImportedScores { get; private set; }

            protected override Task ImportScore(Score score)
            {
                ImportedScores++;
                return Task.CompletedTask;
            }
        }

        private partial class ProbeLoader : PlayerLoader
        {
            public bool CompletedPlayerLoad { get; private set; }
            protected override double PlayerPushDelay => 0;
            protected override bool ReadyForGameplay => true;

            public ProbeLoader(Func<Player> createPlayer)
                : base(createPlayer)
            {
            }

            protected override void OnPlayerLoaded() => CompletedPlayerLoad = true;
        }
    }
}
