// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using NUnit.Framework;
using osu.Game.Replays;
using osu.Game.Rulesets.Bms.Replays;
using osu.Game.Rulesets.Bms.Input;

namespace osu.Game.Rulesets.Bms.Tests
{
    [TestFixture]
    public class BmsTurntableMotionTest
    {
        [Test]
        public void TestReplayAngleIsIndependentOfSeekDirection()
        {
            var replay = new Replay();
            replay.Frames.Add(new BmsReplayFrame(4000, BmsAction.Scratch1));
            replay.Frames.Add(new BmsReplayFrame(5500));
            replay.Frames.Add(new BmsReplayFrame(6000, BmsAction.Scratch2Motion, BmsAction.Scratch2));
            replay.Frames.Add(new BmsReplayFrame(7500));
            replay.Frames.Add(new BmsReplayFrame(8000, BmsAction.Scratch1));
            replay.Frames.Add(new BmsReplayFrame(9500));
            var motion = new BmsReplayTurntableMotion(replay);

            foreach (double time in new[] { 625d, 4800, 18420, 6700, 625, 12345, 18420 })
            {
                double held(double start, double end) => System.Math.Clamp(time - start, 0, end - start);
                Assert.That(motion.At(0, time), Is.EqualTo((time + held(4000, 5500) + held(8000, 9500)) / 1000));
                Assert.That(motion.At(1, time), Is.EqualTo((time + held(6000, 7500)) / 1000));
            }
        }

        [Test]
        public void TestSignedRevolutionsPauseAndReleasePreservePhase()
        {
            var platter = new BmsTurntableMotion();
            Assert.That(platter.At(500), Is.EqualTo(0.5));
            platter.MoveAxis(500, -0.75);
            platter.SetInput(500, digital: true, axis: true);
            Assert.That(platter.At(600), Is.EqualTo(-0.25));
            platter.MoveAxis(600, 0.125);
            Assert.That(platter.At(600), Is.EqualTo(-0.125));
            platter.SetInput(600, digital: true, axis: false);
            Assert.That(platter.At(850), Is.EqualTo(0.375));
            platter.SetInput(850, digital: false, axis: false);
            Assert.That(platter.At(1100), Is.EqualTo(0.625));
        }
    }
}
