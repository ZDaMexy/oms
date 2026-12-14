// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Bms.Audio;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Screens.Play;
using osu.Game.Tests.Visual;
using osuTK.Input;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    public partial class TestSceneBmsTrailingBgm : PlayerTestScene
    {
        protected override bool Autoplay => true;

        protected override Ruleset CreatePlayerRuleset() => new BmsRuleset();

        protected override TestPlayer CreatePlayer(Ruleset ruleset) => new TestPlayer();

        protected override IBeatmap CreateBeatmap(RulesetInfo ruleset)
        {
            // One scored note at 1s, two backing samples at 4s and 5s. The unresolved slot at 10s is silent.
            const string text = @"#TITLE Trailing audio
#BPM 240
#WAV01 key.wav
#WAV02 bass.wav
#WAV03 end.wav
#00111:01
#00401:02
#00501:03
#01001:04";
            var chart = new BmsBeatmapDecoder().DecodeText(text, "outro.bme");
            return new BmsDecodedBeatmap(chart) { BeatmapInfo = { Ruleset = ruleset } };
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestResultsCanWaitForOrSkipBackingSamples(bool skip)
        {
            BmsKeysoundStore store = null!;
            double? resultsTime = null;
            string?[] played = null!;

            AddStep("record backing samples and results", () =>
            {
                store = Player.ChildrenOfType<BmsKeysoundStore>().Single();
                store.EnablePlaybackLogForTesting();
                Player.OnShowingResults += () =>
                {
                    resultsTime = Player.GameplayClockContainer.CurrentTime;
                    played = store.PlaybackLogForTesting.Select(p => p.Filename).ToArray();
                };
            });
            AddUntilStep("score completed before the backing samples", () => Player.ScoreProcessor.HasCompleted.Value);
            AddAssert("only the note counts", () => Player.ScoreProcessor.JudgedHits == 1 && Player.GameplayClockContainer.CurrentTime < 4000);

            if (skip)
            {
                AddUntilStep("outro skip offered", () => Player.ChildrenOfType<SkipOverlay>().Any(o => o.IsPresent && o.IsButtonVisible));
                AddStep("skip outro", () => InputManager.Key(Key.Space));
            }

            AddUntilStep("results displayed", () => resultsTime.HasValue);
            AddStep("verify transition and audio", () =>
            {
                Assert.That(played, Is.EqualTo(skip ? new[] { "key.wav" } : new[] { "key.wav", "bass.wav", "end.wav" }));
                Assert.That(resultsTime, skip ? Is.LessThan(4000) : Is.InRange(5000, 9000));
            });
        }
    }
}
