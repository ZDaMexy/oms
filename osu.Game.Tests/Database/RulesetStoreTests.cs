// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Tests.Database
{
    public class RulesetStoreTests : RealmTest
    {
        [Test]
        public void TestBundledRulesetsSurviveReopen()
        {
            RunTestWithRealm((realm, storage) =>
            {
                using var first = new RealmRulesetStore(realm, storage);
                using var second = new RealmRulesetStore(realm, storage);

                Assert.That(first.AvailableRulesets.Select(r => (r.ShortName, r.OnlineID)), Is.EqualTo(new[] { ("mania", 3), ("bms", -1) }));
                Assert.That(second.AvailableRulesets, Is.EqualTo(first.AvailableRulesets));
                Assert.That(realm.Realm.All<RulesetInfo>().Count(), Is.EqualTo(2));
                Assert.That(second.AvailableRulesets.All(r => !r.IsManaged), Is.True);
                Assert.That(second.GetRuleset(3)?.ShortName, Is.EqualTo("mania"));
                Assert.That(second.GetRuleset("bms")?.CreateInstance(), Is.TypeOf<BmsRuleset>());
            });
        }

        [Test]
        public void TestUnassignedOnlineIdDoesNotIdentifyARuleset()
        {
            RunTestWithRealm((realm, storage) =>
            {
                realm.Write(r => r.Add(new CustomRuleset().RulesetInfo));
                using var rulesets = new RealmRulesetStore(realm, storage);

                Assert.That(rulesets.GetRuleset("addon")?.OnlineID, Is.EqualTo(-1));
                Assert.That(rulesets.GetRuleset("bms")?.OnlineID, Is.EqualTo(-1));
                Assert.That(rulesets.GetRuleset(-1), Is.Null);
                Assert.That(rulesets.GetRuleset(new APIBeatmap.APIRuleset { OnlineID = -1 }), Is.Null);
                Assert.That(rulesets.GetRuleset(new BmsRuleset().RulesetInfo)?.ShortName, Is.EqualTo("bms"));
                Assert.That(rulesets.GetRuleset(new CustomRuleset().RulesetInfo)?.ShortName, Is.EqualTo("addon"));
                Assert.Throws<InvalidOperationException>(() => new SoloScoreInfo { RulesetID = -1 }.ToScoreInfo(rulesets));
                Assert.That(new SoloScoreInfo { RulesetID = 3 }.ToScoreInfo(rulesets).Ruleset.ShortName, Is.EqualTo("mania"));
            });
        }

        [Test]
        public void TestRulesetThrowingOnMethods()
        {
            RunTestWithRealm((realm, storage) =>
            {
                var info = new BrokenRuleset().RulesetInfo;
                realm.Write(r => r.Add(info));
                using var store = new RealmRulesetStore(realm, storage);
                Assert.That(info.Available, Is.False);
            });
        }

        [Test]
        public void TestOutdatedRulesetBecomesAvailableAfterUpdate()
        {
            RunTestWithRealm((realm, storage) =>
            {
                var info = new OutdatedRuleset().RulesetInfo;
                realm.Write(r => r.Add(info));
                using var first = new RealmRulesetStore(realm, storage);
                Assert.That(info.Available, Is.False);

                realm.Write(_ => info.InstantiationInfo = new CustomRuleset().RulesetInfo.InstantiationInfo);
                using var second = new RealmRulesetStore(realm, storage);
                Assert.That(info.Available, Is.True);
            });
        }

        [Test]
        public void TestFakedRulesetIdIsDetected()
        {
            RunTestWithRealm((realm, storage) =>
            {
                var info = new CustomRuleset().RulesetInfo;
                info.OnlineID = 0;
                realm.Write(r => r.Add(info));
                using var store = new RealmRulesetStore(realm, storage);
                Assert.That(info.Available, Is.False);
            });
        }

        [Test]
        public void TestDuplicateManiaIdIsDetected()
        {
            RunTestWithRealm((realm, storage) =>
            {
                var duplicate = new DuplicateManiaRuleset().RulesetInfo;
                var mania = new ManiaRuleset().RulesetInfo;
                realm.Write(r =>
                {
                    r.Add(duplicate);
                    r.Add(mania);
                });

                using var first = new RealmRulesetStore(realm, storage);
                Assert.That(duplicate.Available, Is.False);
                Assert.That(mania.Available, Is.False);

                realm.Write(r => r.Remove(duplicate));
                using var second = new RealmRulesetStore(realm, storage);
                Assert.That(mania.Available, Is.True);
            });
        }

        private class CustomRuleset : BmsRuleset
        {
            public override string ShortName => "addon";
        }

        private class BrokenRuleset : CustomRuleset
        {
            public override IEnumerable<Mod> GetModsFor(ModType type) => throw new NotImplementedException();
        }

        private class OutdatedRuleset : CustomRuleset
        {
            public override string RulesetAPIVersionSupported => "2021.101.0";
        }

        private class DuplicateManiaRuleset : ManiaRuleset
        {
            public override string ShortName => "duplicate";
        }
    }
}
