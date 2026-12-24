// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Multiplayer.MatchTypes.TeamVersus;
using osu.Game.Online.Rooms;
using osu.Game.Online.Spectator;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Screens.OnlinePlay.Multiplayer.Spectate;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.HUD;
using osu.Game.Screens.Play.PlayerSettings;
using osu.Game.Storyboards;
using osu.Game.Tests.Beatmaps.IO;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Multiplayer
{
    public abstract partial class MultiSpectatorTestScene : MultiplayerTestScene
    {
        // Keep multi-user scenarios within the desktop runner's two-minute budget.
        // Buffering deadlines below remain relative to the actual spectator clock.
        protected override double TimePerAction => 50;

        [Resolved]
        private OsuGameBase game { get; set; } = null!;

        [Resolved]
        protected OsuConfigManager ConfigManager { get; private set; } = null!;

        [Resolved]
        private BeatmapManager beatmapManager { get; set; } = null!;

        protected MultiSpectatorScreen SpectatorScreen { get; private set; } = null!;
        private Room room = null!;

        protected readonly List<MultiplayerRoomUser> PlayingUsers = new List<MultiplayerRoomUser>();

        private BeatmapSetInfo importedSet = null!;
        private BeatmapInfo importedBeatmap = null!;

        protected int ImportedBeatmapId { get; private set; }

        [BackgroundDependencyLoader]
        private void load()
        {
            importedSet = BeatmapImportHelper.LoadOszIntoOsu(game, virtualTrack: true).GetResultSafely();
            importedBeatmap = importedSet.Beatmaps.Single(b => b.DifficultyName == "Normal" && b.Ruleset.ShortName == "mania");
            ImportedBeatmapId = importedBeatmap.OnlineID;
        }

        public override void SetUpSteps()
        {
            base.SetUpSteps();

            // some tests modify the working beatmap
            AddStep("refetch beatmap", () => beatmapManager.GetWorkingBeatmap(importedBeatmap, refetch: true));

            AddStep("clear playing users", () => PlayingUsers.Clear());

            AddStep("create room", () => room = CreateDefaultRoom());
            AddStep("join room", () => JoinRoom(room));
            WaitForJoined();
        }

        protected void LoadSpectateScreen(bool waitForPlayerLoad = true, Action<WorkingBeatmap>? applyToBeatmap = null)
        {
            AddStep("load screen", () =>
            {
                Beatmap.Value = beatmapManager.GetWorkingBeatmap(importedBeatmap);
                Ruleset.Value = importedBeatmap.Ruleset;

                applyToBeatmap?.Invoke(Beatmap.Value);

                LoadScreen(SpectatorScreen = new MultiSpectatorScreen(room, PlayingUsers.ToArray()));
            });

            AddUntilStep("wait for screen load", () => SpectatorScreen.LoadState == LoadState.Loaded && (!waitForPlayerLoad || SpectatorScreen.AllPlayersLoaded));
        }

        protected void Start(int userId, int? beatmapId = null) => Start(new[] { userId }, beatmapId);

        protected void Start(int[] userIds, int? beatmapId = null, APIMod[]? mods = null, bool teams = false)
        {
            AddStep("start play", () =>
            {
                for (int i = 0; i < userIds.Length; i++)
                {
                    int id = userIds[i];
                    var user = new MultiplayerRoomUser(id)
                    {
                        User = new APIUser { Id = id },
                        Mods = mods ?? Array.Empty<APIMod>(),
                        MatchState = teams ? new TeamVersusUserState { TeamID = i % 2 } : null,
                    };

                    OnlinePlayDependencies.MultiplayerClient.AddUser(user, true);
                    SpectatorClient.SendStartPlay(id, beatmapId ?? ImportedBeatmapId, mods);

                    PlayingUsers.Add(user);
                }
            });
        }

        /// <summary>
        /// Send new frames on behalf of a user.
        /// Frames will last for count * 100 milliseconds.
        /// </summary>
        protected void SendFrames(int userId, int count = 10) => SendFrames(new[] { userId }, count);

        protected void SendFrames(int[] userIds, int count = 10)
        {
            AddStep("send frames", () =>
            {
                foreach (int id in userIds)
                    SpectatorClient.SendFramesFromUser(id, count);
            });
        }

        protected void WaitUntilRunning(int userId)
            => AddUntilStep($"{nameof(WaitUntilRunning)}({userId})", () => GetPlayer(userId).ChildrenOfType<GameplayClockContainer>().First().IsRunning);

        protected Player GetPlayer(int userId) => GetInstance(userId).ChildrenOfType<Player>().Single();

        protected PlayerArea GetInstance(int userId) => SpectatorScreen.ChildrenOfType<PlayerArea>().Single(p => p.UserId == userId);

        protected int[] GetPlayerIds(int count) => Enumerable.Range(PLAYER_1_ID, count).ToArray();
    }

    public partial class TestSceneMultiSpectatorScreen : MultiSpectatorTestScene
    {
        [TestCase(1)]
        [TestCase(4)]
        [TestCase(9)]
        public void TestGeneral(int count)
        {
            int[] userIds = GetPlayerIds(count);

            Start(userIds);
            LoadSpectateScreen();

            SendFrames(userIds, 1000);
            AddWaitStep("wait a bit", 20);
        }

        [TestCase(2)]
        [TestCase(16)]
        public void TestTeams(int count)
        {
            int[] userIds = GetPlayerIds(count);

            Start(userIds, teams: true);
            LoadSpectateScreen();

            SendFrames(userIds, 1000);
            AddWaitStep("wait a bit", 20);
        }

        [Test]
        public void TestMultipleStartRequests()
        {
            int[] userIds = GetPlayerIds(2);

            Start(userIds);
            LoadSpectateScreen();

            SendFrames(userIds, 1000);
            AddWaitStep("wait a bit", 20);

            Start(userIds);
        }

        [Test]
        public void TestDelayedStart()
        {
            AddStep("start players silently", () =>
            {
                OnlinePlayDependencies.MultiplayerClient.AddUser(new APIUser { Id = PLAYER_1_ID }, true);
                OnlinePlayDependencies.MultiplayerClient.AddUser(new APIUser { Id = PLAYER_2_ID }, true);

                PlayingUsers.Add(new MultiplayerRoomUser(PLAYER_1_ID));
                PlayingUsers.Add(new MultiplayerRoomUser(PLAYER_2_ID));
            });

            LoadSpectateScreen(false);

            AddWaitStep("wait a bit", 10);
            AddStep("load player first_player_id", () => SpectatorClient.SendStartPlay(PLAYER_1_ID, ImportedBeatmapId));
            AddUntilStep("one player added", () => SpectatorScreen.ChildrenOfType<Player>().Count() == 1);

            AddWaitStep("wait a bit", 10);
            AddStep("load player second_player_id", () => SpectatorClient.SendStartPlay(PLAYER_2_ID, ImportedBeatmapId));
            AddUntilStep("two players added", () => SpectatorScreen.ChildrenOfType<Player>().Count() == 2);
        }

        [Test]
        public void TestSpectatorPlayerInteractiveElementsHidden()
        {
            HUDVisibilityMode originalConfigValue = default;

            AddStep("get original config hud visibility", () => originalConfigValue = ConfigManager.Get<HUDVisibilityMode>(OsuSetting.HUDVisibilityMode));
            AddStep("set config hud visibility to always", () => ConfigManager.SetValue(OsuSetting.HUDVisibilityMode, HUDVisibilityMode.Always));

            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen(false);

            AddUntilStep("wait for player loaders", () => this.ChildrenOfType<PlayerLoader>().Count() == 2);
            AddAssert("all player loader settings hidden", () => this.ChildrenOfType<PlayerLoader>().All(l => !l.ChildrenOfType<FillFlowContainer<PlayerSettingsGroup>>().Any()));

            AddUntilStep("wait for players to load", () => SpectatorScreen.AllPlayersLoaded);

            // components wrapped in skinnable target containers load asynchronously, potentially taking more than one frame to load.
            // therefore use until step rather than direct assert to account for that.
            AddUntilStep("all interactive elements removed", () => this.ChildrenOfType<Player>().All(p =>
                !p.ChildrenOfType<ReplaySettingsOverlay>().Any() &&
                !p.ChildrenOfType<HoldForMenuButton>().Any() &&
                p.ChildrenOfType<SongProgress>().Any() &&
                p.ChildrenOfType<SongProgress>().All(progress => !progress.Interactive.Value) &&
                p.ChildrenOfType<SongProgressBar>().All(bar => !bar.Interactive)));

            AddStep("restore ConfigManager hud visibility", () => ConfigManager.SetValue(OsuSetting.HUDVisibilityMode, originalConfigValue));
        }

        [Test]
        public void TestTeamDisplay()
        {
            AddStep("start players", () =>
            {
                var player1 = OnlinePlayDependencies.MultiplayerClient.AddUser(new APIUser { Id = PLAYER_1_ID }, true);
                player1.MatchState = new TeamVersusUserState
                {
                    TeamID = 0,
                };

                var player2 = OnlinePlayDependencies.MultiplayerClient.AddUser(new APIUser { Id = PLAYER_2_ID }, true);
                player2.MatchState = new TeamVersusUserState
                {
                    TeamID = 1,
                };

                SpectatorClient.SendStartPlay(player1.UserID, ImportedBeatmapId);
                SpectatorClient.SendStartPlay(player2.UserID, ImportedBeatmapId);

                PlayingUsers.Add(player1);
                PlayingUsers.Add(player2);
            });

            LoadSpectateScreen();

            SendFrames(PLAYER_1_ID, 1000);
            SendFrames(PLAYER_2_ID, 1000);

            AddWaitStep("wait a bit", 20);
        }

        [Test]
        public void TestPlayersLeaveWhileSpectating()
        {
            Start(GetPlayerIds(4));
            SendFrames(GetPlayerIds(4), 300);

            LoadSpectateScreen();

            for (int count = 3; count >= 0; count--)
            {
                int id = PLAYER_1_ID + count;

                end(id);
                AddUntilStep($"{id} area grayed", () => GetInstance(id).Colour != Color4.White);
                AddUntilStep($"{id} score quit set", () => getLeaderboardScore(id).HasQuit.Value);
                SendFrames(GetPlayerIds(count), 300);
            }

            Player? player = null;

            AddStep($"get {PLAYER_1_ID} player instance", () => player = GetInstance(PLAYER_1_ID).ChildrenOfType<Player>().Single());

            Start(new[] { PLAYER_1_ID });
            SendFrames(PLAYER_1_ID, 300);

            AddAssert($"{PLAYER_1_ID} player instance still same", () => GetInstance(PLAYER_1_ID).ChildrenOfType<Player>().Single() == player);
            AddAssert($"{PLAYER_1_ID} area still grayed", () => GetInstance(PLAYER_1_ID).Colour != Color4.White);
            AddAssert($"{PLAYER_1_ID} score quit still set", () => getLeaderboardScore(PLAYER_1_ID).HasQuit.Value);
        }

        [Test]
        public void TestFRankDisplay()
        {
            int[] userIds = GetPlayerIds(1);

            // mania does not drain health over time. A missed note with Sudden Death must produce an F.
            Start(userIds, mods: new[] { new APIMod(new ManiaModSuddenDeath()) });
            LoadSpectateScreen();

            SendFrames(userIds, 1000);
            AddUntilStep("player has F rank", () => GetPlayer(PLAYER_1_ID).GameplayState.ScoreProcessor.Rank.Value == ScoreRank.F);
        }

        [Test]
        public void TestPassedUserDrainFrames()
        {
            int hitObjectCount = 0;

            Start(PLAYER_1_ID);

            // trim the beatmap to let results screen show quickly
            LoadSpectateScreen(applyToBeatmap: b =>
            {
                List<HitObject> hitObjects = ((Beatmap)b.Beatmap).HitObjects;

                hitObjects.RemoveAll(h => h.StartTime > 3000 || h is IHasDuration);
                hitObjectCount = hitObjects.Count;
                Assert.That(hitObjectCount, Is.Positive);
            });

            SendFrames(PLAYER_1_ID, 20);
            AddStep("send last frames", () => SpectatorClient.SendFramesFromUser(PLAYER_1_ID, 20, initialResultCount: hitObjectCount));
            WaitUntilRunning(PLAYER_1_ID);

            // simulate that a user state changes to Passed while spectator hasn't reached the last hitobject yet
            AddStep("send passed", () => SpectatorClient.SendEndPlay(PLAYER_1_ID, SpectatedUserState.Passed));
            AddAssert("score not completed yet", () => !GetPlayer(PLAYER_1_ID).GameplayState.ScoreProcessor.HasCompleted.Value);

            AddUntilStep("score completed", () => GetPlayer(PLAYER_1_ID).GameplayState.ScoreProcessor.HasCompleted.Value);
            AddUntilStep("results screen shown", () => this.ChildrenOfType<MultiSpectatorResultsScreen>().SingleOrDefault()?.IsLoaded == true);
        }

        private void end(int userId)
        {
            AddStep($"end play for {userId}", () =>
            {
                var user = PlayingUsers.Single(u => u.UserID == userId);

                SpectatorClient.SendEndPlay(userId);
                OnlinePlayDependencies.MultiplayerClient.RemoveUser(user.User.AsNonNull());

                PlayingUsers.Remove(user);
            });
        }

        private DrawableGameplayLeaderboardScore getLeaderboardScore(int userId) => SpectatorScreen.Leaderboard.ChildrenOfType<DrawableGameplayLeaderboardScore>().Single(s => s.User?.OnlineID == userId);
    }

    public partial class TestSceneMultiSpectatorSync : MultiSpectatorTestScene
    {
        [Test]
        public void TestTimeDoesNotProgressWhileAllPlayersPaused()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            SendFrames(PLAYER_1_ID, 40);
            SendFrames(PLAYER_2_ID, 20);

            waitUntilPaused(PLAYER_2_ID);
            checkRunningInstant(PLAYER_1_ID);
            AddAssert("master clock still running", () => this.ChildrenOfType<MasterGameplayClockContainer>().Single().IsRunning);

            waitUntilPaused(PLAYER_1_ID);
            AddUntilStep("master clock paused", () => !this.ChildrenOfType<MasterGameplayClockContainer>().Single().IsRunning);
        }

        [Test]
        public void TestPlayersMustStartSimultaneously()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            // Send frames for one player only, both should remain paused.
            SendFrames(PLAYER_1_ID, 20);
            checkPausedInstant(PLAYER_1_ID);
            checkPausedInstant(PLAYER_2_ID);

            // Send frames for the other player, both should now start playing.
            SendFrames(PLAYER_2_ID, 20);
            checkRunningInstant(PLAYER_1_ID);
            checkRunningInstant(PLAYER_2_ID);
        }

        [Test]
        public void TestPlayersDoNotStartSimultaneouslyIfBufferingForMaximumStartDelay()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            // Send frames for one player only, both should remain paused.
            SendFrames(PLAYER_1_ID, 1000);
            checkPausedInstant(PLAYER_1_ID);
            checkPausedInstant(PLAYER_2_ID);

            // Wait for the start delay seconds...
            AddWaitStep("wait maximum start delay seconds", (int)(SpectatorSyncManager.MAXIMUM_START_DELAY / TimePerAction));

            // Player 1 should start playing by itself, player 2 should remain paused.
            checkRunningInstant(PLAYER_1_ID);
            checkPausedInstant(PLAYER_2_ID);
        }

        [Test]
        public void TestPlayersContinueWhileOthersBuffer()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            // Send initial frames for both players. A few more for player 1.
            SendFrames(PLAYER_1_ID, 20);
            SendFrames(PLAYER_2_ID);
            checkRunningInstant(PLAYER_1_ID);
            checkRunningInstant(PLAYER_2_ID);

            // Eventually player 2 will pause, player 1 must remain running.
            waitUntilPaused(PLAYER_2_ID);
            checkRunningInstant(PLAYER_1_ID);

            // Eventually both players will run out of frames and should pause.
            waitUntilPaused(PLAYER_1_ID);
            checkPausedInstant(PLAYER_2_ID);

            // Send more frames for the first player only. Player 1 should start playing with player 2 remaining paused.
            SendFrames(PLAYER_1_ID, 20);
            checkPausedInstant(PLAYER_2_ID);
            checkRunningInstant(PLAYER_1_ID);

            // Send more frames for the second player. Both should be playing
            SendFrames(PLAYER_2_ID, 20);
            checkRunningInstant(PLAYER_2_ID);
            checkRunningInstant(PLAYER_1_ID);
        }

        [Test]
        public void TestPlayersCatchUpAfterFallingBehind()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            // Send initial frames for both players. A few more for player 1.
            SendFrames(PLAYER_1_ID, 1000);
            SendFrames(PLAYER_2_ID, 30);
            checkRunningInstant(PLAYER_1_ID);
            checkRunningInstant(PLAYER_2_ID);

            // Eventually player 2 will run out of frames and should pause.
            waitUntilPaused(PLAYER_2_ID);
            AddWaitStep("wait a few more frames", 10);

            // Send more frames for player 2. It should unpause.
            SendFrames(PLAYER_2_ID, 1000);
            checkRunningInstant(PLAYER_2_ID);

            // Player 2 should catch up to player 1 after unpausing.
            waitForCatchup(PLAYER_2_ID);
            AddWaitStep("wait a bit", 10);
        }

        [Test]
        [Explicit("Test relies on timing of arriving frames to exercise assertions which doesn't work headless.")]
        public void TestMaximisedUserIsAudioSource()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            // With no frames, the synchronisation state will be TooFarAhead.
            // In this state, all players should be muted.
            assertMuted(PLAYER_1_ID, true);
            assertMuted(PLAYER_2_ID, true);

            // Send frames for both players.
            SendFrames(PLAYER_1_ID, 20);
            SendFrames(PLAYER_2_ID, 40);

            WaitUntilRunning(PLAYER_1_ID);
            AddStep("maximise player 1", () =>
            {
                InputManager.MoveMouseTo(GetInstance(PLAYER_1_ID));
                InputManager.Click(MouseButton.Left);
            });
            assertMuted(PLAYER_1_ID, false);
            assertMuted(PLAYER_2_ID, true);

            waitUntilPaused(PLAYER_1_ID);
            assertMuted(PLAYER_1_ID, false);
            assertMuted(PLAYER_2_ID, true);

            AddStep("minimise player 1", () =>
            {
                InputManager.MoveMouseTo(GetInstance(PLAYER_1_ID));
                InputManager.Click(MouseButton.Left);
            });
            assertMuted(PLAYER_1_ID, true);
            assertMuted(PLAYER_2_ID, false);

            AddStep("maximise player 2", () =>
            {
                InputManager.MoveMouseTo(GetInstance(PLAYER_2_ID));
                InputManager.Click(MouseButton.Left);
            });
            assertMuted(PLAYER_1_ID, true);
            assertMuted(PLAYER_2_ID, false);

            waitUntilPaused(PLAYER_2_ID);
            SendFrames(PLAYER_1_ID, 60);
            WaitUntilRunning(PLAYER_1_ID);
            waitForCatchup(PLAYER_1_ID);

            assertMuted(PLAYER_1_ID, true);
            assertMuted(PLAYER_2_ID, false);

            AddStep("minimise player 2", () =>
            {
                InputManager.MoveMouseTo(GetInstance(PLAYER_2_ID));
                InputManager.Click(MouseButton.Left);
            });
            assertMuted(PLAYER_1_ID, false);
            assertMuted(PLAYER_2_ID, true);
        }

        [Test]
        [FlakyTest]
        public void TestMostInSyncUserIsAudioSourceIfNoneMaximised()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            LoadSpectateScreen();

            // With no frames, the synchronisation state will be TooFarAhead.
            // In this state, all players should be muted.
            assertMuted(PLAYER_1_ID, true);
            assertMuted(PLAYER_2_ID, true);

            // Send frames for both players, with more frames for player 2.
            SendFrames(PLAYER_1_ID, 5);
            SendFrames(PLAYER_2_ID, 20);

            // While both players are running, one of them should be un-muted.
            WaitUntilRunning(PLAYER_1_ID);
            assertOnePlayerNotMuted();

            // After player 1 runs out of frames, the un-muted player should always be player 2.
            waitUntilPaused(PLAYER_1_ID);
            WaitUntilRunning(PLAYER_2_ID);
            assertMuted(PLAYER_1_ID, true);
            assertMuted(PLAYER_2_ID, false);

            SendFrames(PLAYER_1_ID, 100);
            waitForCatchup(PLAYER_1_ID);
            waitUntilPaused(PLAYER_2_ID);
            assertMuted(PLAYER_1_ID, false);
            assertMuted(PLAYER_2_ID, true);

            SendFrames(PLAYER_2_ID, 100);
            waitForCatchup(PLAYER_2_ID);
            assertMuted(PLAYER_1_ID, false);
            assertMuted(PLAYER_2_ID, true);
        }

        [Test]
        public void TestSpectatingDuringGameplay()
        {
            int[] players = { PLAYER_1_ID, PLAYER_2_ID };

            Start(players);
            SendFrames(players, 300);

            LoadSpectateScreen();
            SendFrames(players, 300);

            AddUntilStep("playing from correct point in time", () => this.ChildrenOfType<DrawableRuleset>().All(r => r.FrameStableClock.CurrentTime > 30000));
        }

        [Test]
        public void TestSpectatingDuringGameplayWithLateFrames()
        {
            Start(new[] { PLAYER_1_ID, PLAYER_2_ID });
            SendFrames(new[] { PLAYER_1_ID, PLAYER_2_ID }, 300);

            LoadSpectateScreen();
            SendFrames(PLAYER_1_ID, 300);

            AddWaitStep("wait maximum start delay seconds", (int)(SpectatorSyncManager.MAXIMUM_START_DELAY / TimePerAction));
            WaitUntilRunning(PLAYER_1_ID);

            SendFrames(PLAYER_2_ID, 300);
            AddUntilStep("player 2 playing from correct point in time", () => GetPlayer(PLAYER_2_ID).ChildrenOfType<DrawableRuleset>().Single().FrameStableClock.CurrentTime > 30000);
        }

        [Test]
        public void TestGameplayRateAdjust()
        {
            Start(GetPlayerIds(4), mods: new[] { new APIMod(new ManiaModDoubleTime()) });

            LoadSpectateScreen();

            SendFrames(GetPlayerIds(4), 300);

            AddUntilStep("wait for correct track speed",
                () => this.ChildrenOfType<MultiSpectatorPlayer>().All(player => player.ClockAdjustmentsFromMods.AggregateTempo.Value == 1.5));
        }

        /// <summary>
        /// Tests spectating with a beatmap that has a high <see cref="IBeatmap.AudioLeadIn"/> value.
        ///
        /// This test is not intended not to check the correct initial time value, but only to guard against
        /// gameplay potentially getting stuck in a stopped state due to lead in time being present.
        /// </summary>
        [Test]
        public void TestAudioLeadIn() => testLeadIn(b => b.Beatmap.AudioLeadIn = 2000);

        /// <summary>
        /// Tests spectating with a beatmap that has a storyboard element with a negative start time (i.e. intro storyboard element).
        ///
        /// This test is not intended not to check the correct initial time value, but only to guard against
        /// gameplay potentially getting stuck in a stopped state due to lead in time being present.
        /// </summary>
        [Test]
        public void TestIntroStoryboardElement() => testLeadIn(b =>
        {
            var sprite = new StoryboardSprite(StoryboardElementSource.Beatmap, "unknown", Anchor.TopLeft, Vector2.Zero);
            sprite.Commands.AddAlpha(Easing.None, -2000, 0, 0, 1);
            b.Storyboard.GetLayer("Background").Add(sprite);
        });

        private void testLeadIn(Action<WorkingBeatmap>? applyToBeatmap = null)
        {
            Start(PLAYER_1_ID);

            LoadSpectateScreen(false, applyToBeatmap);

            // to ensure negative gameplay start time does not affect spectator, send frames exactly after StartGameplay().
            // (similar to real spectating sessions in which the first frames get sent between StartGameplay() and player load complete)
            AddStep("send frames at gameplay start", () => GetInstance(PLAYER_1_ID).OnGameplayStarted += () => SpectatorClient.SendFramesFromUser(PLAYER_1_ID, 100));

            AddUntilStep("wait for player load", () => SpectatorScreen.AllPlayersLoaded);

            AddUntilStep("wait for clock running", () => GetInstance(PLAYER_1_ID).SpectatorPlayerClock.IsRunning);

            assertNotCatchingUp(PLAYER_1_ID);
            WaitUntilRunning(PLAYER_1_ID);
        }

        private void checkRunningInstant(int userId)
        {
            WaitUntilRunning(userId);

            // Todo: The following should work, but is broken because SpectatorScreen retrieves the WorkingBeatmap via the BeatmapManager, bypassing the test scene clock and running real-time.
            // AddAssert($"{userId} is {(state ? "paused" : "playing")}", () => GetPlayer(userId).ChildrenOfType<GameplayClockContainer>().First().GameplayClock.IsRunning != state);
        }

        private void checkPausedInstant(int userId)
        {
            waitUntilPaused(userId);

            // Todo: The following should work, but is broken because SpectatorScreen retrieves the WorkingBeatmap via the BeatmapManager, bypassing the test scene clock and running real-time.
            // AddAssert($"{userId} is {(state ? "paused" : "playing")}", () => GetPlayer(userId).ChildrenOfType<GameplayClockContainer>().First().GameplayClock.IsRunning != state);
        }

        private void assertOnePlayerNotMuted() => AddAssert(nameof(assertOnePlayerNotMuted), () => SpectatorScreen.ChildrenOfType<PlayerArea>().Count(p => !p.Mute) == 1);

        private void assertMuted(int userId, bool muted)
            => AddAssert($"{nameof(assertMuted)}({userId}, {muted})", () => GetInstance(userId).Mute == muted);

        private void assertRunning(int userId)
            => AddAssert($"{nameof(assertRunning)}({userId})", () => GetInstance(userId).SpectatorPlayerClock.IsRunning);

        private void waitUntilPaused(int userId)
            => AddUntilStep($"{nameof(waitUntilPaused)}({userId})", () => !GetPlayer(userId).ChildrenOfType<GameplayClockContainer>().First().IsRunning);

        private void assertNotCatchingUp(int userId)
            => AddAssert($"{nameof(assertNotCatchingUp)}({userId})", () => !GetInstance(userId).SpectatorPlayerClock.IsCatchingUp);

        private void waitForCatchup(int userId)
            => AddUntilStep($"{nameof(waitForCatchup)}({userId})", () => !GetInstance(userId).SpectatorPlayerClock.IsCatchingUp);
    }
}
