// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using osu.Framework.Input.Bindings;
using osu.Game.Beatmaps.Formats;
using osu.Game.IO;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.Replays;
using osu.Game.Rulesets.Objects;

namespace osu.Game.Rulesets.Mania.Tests
{
    public class ManiaLegacyBeatmapEncoderTest
    {
        [Test]
        public void TestNativeLanesRoundTrip([Range(1, LegacyBeatmapDecoder.MAX_MANIA_KEY_COUNT)] int keys)
        {
            var mapText = new StringBuilder(FormattableString.Invariant(
                $"osu file format v128\n[General]\nMode:3\n[Difficulty]\nCircleSize:{keys}\n[TimingPoints]\n0,500,4,2,0,100,1,0\n[HitObjects]\n"));

            for (int lane = 0; lane < keys; lane++)
            {
                int centreX = (int)((lane + 0.5m) * 512 / keys);
                mapText.AppendLine(FormattableString.Invariant($"{centreX},192,{1000 * (lane + 1)},1,0,0:0:0:0:"));
                mapText.AppendLine(FormattableString.Invariant($"{centreX},192,{1000 * (lane + 1) + 125},128,0,{1000 * (lane + 1) + 375}:0:0:0:0:"));
            }

            ManiaBeatmap initial = decode(mapText.ToString());
            int[] stages = keys > ManiaRuleset.MAX_STAGE_KEYS ? new[] { keys / 2, keys - keys / 2 } : new[] { keys };
            Assert.That(initial.Stages.Select(stage => stage.Columns), Is.EqualTo(stages));
            Assert.That(initial.HitObjects.Select(h => h.Column), Is.EqualTo(Enumerable.Range(0, keys).SelectMany(lane => new[] { lane, lane })));

            using var output = new StringWriter(CultureInfo.InvariantCulture);
            new LegacyBeatmapEncoder(initial, null).Encode(output);

            ManiaBeatmap reloaded = decode(output.ToString());
            Assert.That(reloaded.HitObjects.Select(h => (h.Column, h.StartTime, h.GetEndTime())),
                Is.EqualTo(initial.HitObjects.Select(h => (h.Column, h.StartTime, h.GetEndTime()))));
        }

        [TestCase(11, "5K + 6K")]
        [TestCase(13, "6K + 7K")]
        [TestCase(15, "7K + 8K")]
        [TestCase(17, "8K + 9K")]
        public void TestOddDualStageInputAndReplay(int keys, string name)
        {
            var ruleset = new ManiaRuleset();
            int variant = (int)PlayfieldType.Dual + keys;
            Assert.That(ruleset.AvailableVariants, Does.Contain(variant));
            Assert.That(ruleset.GetVariantName(variant).ToString(), Is.EqualTo(name));
            var bound = ruleset.GetDefaultKeyBindings(variant).Where(binding => !binding.KeyCombination.Equals(new KeyCombination(InputKey.None))).ToArray();
            Assert.That(bound.Select(binding => binding.KeyCombination).Distinct().Count(), Is.EqualTo(keys));
            Assert.That(bound.Select(binding => (int)binding.GetAction<ManiaAction>()), Is.EqualTo(Enumerable.Range(0, keys)));

            var beatmap = decode($"osu file format v128\n[General]\nMode:3\n[Difficulty]\nCircleSize:{keys}\n[HitObjects]\n511,192,500,1,0,0:0:0:0:\n");
            Assert.That(ruleset.GetKeyCount(beatmap.BeatmapInfo), Is.EqualTo(keys));
            var pressed = new ManiaAutoGenerator(beatmap).Generate().Frames.Cast<ManiaReplayFrame>().First(frame => frame.Actions.Count > 0);
            var replayed = new ManiaReplayFrame();
            replayed.FromLegacy(pressed.ToLegacy(beatmap), beatmap);
            Assert.That(replayed.Actions, Is.EqualTo(new[] { (ManiaAction)(keys - 1) }));
        }

        private static ManiaBeatmap decode(string beatmap)
        {
            var ruleset = new ManiaRuleset();
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(beatmap));
            using var reader = new LineBufferedReader(stream);
            var decoded = new LegacyBeatmapDecoder(LegacyBeatmapEncoder.FIRST_LAZER_VERSION) { ApplyOffsets = false }.Decode(reader);
            decoded.BeatmapInfo.Ruleset = ruleset.RulesetInfo;
            return (ManiaBeatmap)new ManiaBeatmapConverter(decoded, ruleset).Convert();
        }
    }
}
