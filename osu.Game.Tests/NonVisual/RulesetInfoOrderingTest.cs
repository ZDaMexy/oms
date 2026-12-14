// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Mania;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class RulesetInfoOrderingTest
    {
        [Test]
        public void TestOrdering()
        {
            var rulesets = new[]
            {
                new RulesetInfo("custom2", "Custom Ruleset 2", string.Empty, -1),
                new BmsRuleset().RulesetInfo,
                new RulesetInfo("custom3", "Custom Ruleset 3", string.Empty, -1),
                new RulesetInfo("custom2", "Custom Ruleset 2", string.Empty, -1),
                new ManiaRuleset().RulesetInfo,
                new RulesetInfo("custom3", "Custom Ruleset 3", string.Empty, -1),
            };

            Assert.That(rulesets.Order().Select(r => r.ShortName),
                Is.EqualTo(new[] { "mania", "bms", "custom2", "custom2", "custom3", "custom3" }));
        }
    }
}
