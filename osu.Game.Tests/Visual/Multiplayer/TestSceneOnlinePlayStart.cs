// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Online.Metadata;
using osu.Game.Online.Rooms;
using osu.Game.Screens;
using osu.Game.Screens.OnlinePlay.Playlists;
using osu.Game.Tests.Resources;
using osu.Game.Tests.Visual.Metadata;
using osu.Game.Tests.Visual.OnlinePlay;

namespace osu.Game.Tests.Visual.Multiplayer
{
    public partial class TestSceneOnlinePlayStart : OnlinePlayTestScene
    {
        [Cached(typeof(MetadataClient))]
        private readonly TestMetadataClient metadata = new TestMetadataClient();

        [BackgroundDependencyLoader]
        private void load() => Add(metadata);

        [TestCase(true)]
        [TestCase(false)]
        public void TestStartFromCoveredRoomIsIgnored(bool daily)
        {
            var chart = TestResources.CreateTestBeatmapSetInfo(1).Beatmaps.Single();
            var room = new Room
            {
                Name = "Local room",
                Password = string.Empty,
                Playlist = [new PlaylistItem(chart) { RulesetID = chart.Ruleset.OnlineID }],
                EndDate = DateTimeOffset.Now.AddHours(1),
            };

            if (daily)
                room.Category = RoomCategory.DailyChallenge;

            AddStep("create local room", () => API.Perform(new CreateRoomRequest(room)));
            OsuScreen screen = null!;
            if (daily)
                AddStep("open challenge", () => LoadScreen(screen = new Screens.OnlinePlay.DailyChallenge.DailyChallenge(room)));
            else
            {
                var playlists = new Screens.OnlinePlay.Playlists.Playlists();
                AddStep("open playlists", () => LoadScreen(screen = playlists));
                AddUntilStep("wait for lounge", () => playlists.IsCurrentScreen() && playlists.CurrentSubScreen?.IsCurrentScreen() == true);
                AddStep("join playlist", () => playlists.Join(room));
            }

            AddUntilStep("room ready", () => screen.ChildrenOfType<PlaylistsReadyButton>().SingleOrDefault()?.IsLoaded == true);
            Action start = null!;
            var cover = new CoverScreen();
            AddStep("leave the room behind another screen", () =>
            {
                start = screen.ChildrenOfType<PlaylistsReadyButton>().Single().Action!;
                LoadScreen(cover);
            });
            AddUntilStep("room covered", () => cover.IsCurrentScreen());
            AddStep("deliver late start", () => start());
            AddAssert("no second loader", () => cover.IsCurrentScreen());
        }

        private partial class CoverScreen : OsuScreen
        {
        }
    }
}
