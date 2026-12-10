// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using NUnit.Framework;
using osu.Game.Rulesets.Bms.Input;

namespace osu.Game.Rulesets.Bms.Tests
{
    [TestFixture]
    public class BmsTurntableMotionTest
    {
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
