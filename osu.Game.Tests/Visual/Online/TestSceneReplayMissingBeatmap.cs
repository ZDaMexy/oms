// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using System.Net;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays.Notifications;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.Online
{
    public partial class TestSceneReplayMissingBeatmap : OsuGameTestScene
    {
        private DummyAPIAccess dummyAPI => (DummyAPIAccess)API;

        [Test]
        public void TestOfflineImportExplainsTheMissingChart()
        {
            int lookups = 0;
            AddStep("stay offline", () =>
            {
                dummyAPI.SetState(APIState.Offline);
                dummyAPI.HandleRequest = request =>
                {
                    if (request is GetBeatmapRequest) lookups++;
                    return false;
                };
            });
            importReplay();
            AddAssert("no disabled beatmap lookup", () => lookups == 0);
            AddUntilStep("player knows to import the original chart first", () =>
                Game.Notifications.AllNotifications.OfType<SimpleErrorNotification>()
                    .Any(n => n.Text == PlayerLoaderOmsStrings.ReplayBeatmapRequired));
            AddAssert("no score created", () => !Game.Realm.Run(r => r.All<Scoring.ScoreInfo>().Any()));
        }

        [Test]
        public void TestSceneMissingBeatmapWithOnlineAvailable()
        {
            var beatmap = new APIBeatmap
            {
                OnlineBeatmapSetID = 173612,
                BeatmapSet = new APIBeatmapSet
                {
                    Title = "FREEDOM Dive",
                    Artist = "xi",
                    Covers = new BeatmapSetOnlineCovers
                    {
                        Card = "https://assets.ppy.sh/beatmaps/173612/covers/card@2x.jpg"
                    },
                    OnlineID = 173612
                }
            };

            setupBeatmapResponse(beatmap);

            importReplay();

            AddUntilStep("Replay missing notification shown", () => Game.Notifications.ChildrenOfType<MissingBeatmapNotification>().Any());
        }

        [Test]
        public void TestSceneMissingBeatmapWithOnlineUnavailable()
        {
            setupFailedResponse();

            importReplay();
            AddAssert("no replay download offered", () => !Game.Notifications.ChildrenOfType<MissingBeatmapNotification>().Any());
        }

        private void importReplay()
        {
            Task import = null!;
            AddStep("import score", () =>
            {
                var resourceStream = TestResources.OpenResource("Replays/mania-replay.osr");
                var importTask = new ImportTask(resourceStream, "replay.osr");

                import = Game.ScoreManager.Import(new[] { importTask });
            });
            AddUntilStep("score import finished", () => import.IsCompleted);
            AddStep("import returned normally", () => import.GetAwaiter().GetResult());
        }

        private void setupBeatmapResponse(APIBeatmap b)
            => AddStep("setup response", () =>
            {
                dummyAPI.HandleRequest = request =>
                {
                    if (request is GetBeatmapRequest getBeatmapRequest)
                    {
                        getBeatmapRequest.TriggerSuccess(b);
                        return true;
                    }

                    return false;
                };
            });

        private void setupFailedResponse()
            => AddStep("setup failed response", () =>
            {
                dummyAPI.HandleRequest = request =>
                {
                    request.TriggerFailure(new WebException());
                    return true;
                };
            });
    }
}
