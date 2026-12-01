// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Game.Configuration;
using osu.Game.Online.API;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Tests.Visual;

namespace osu.Game.Tests.Skins
{
    [TestFixture]
    public partial class BuiltInSkinColdStartTest
    {
        [TestCase("bms")]
        [TestCase("mania")]
        public Task TestFreshInstallationUsesItsModeDefault(string ruleset)
            => verifyColdStart(ruleset, _ => { }, SkinInfo.OMS_SKIN, SkinInfo.OMS_SIMPLETOU_SKIN);

        [TestCase("bms")]
        [TestCase("mania")]
        public Task TestExistingModeChoicesAreRetained(string ruleset)
            => verifyColdStart(ruleset, config =>
            {
                config.SetValue(OsuSetting.Skin, SkinInfo.OMS_SKIN.ToString());
                config.SetValue(OsuSetting.SkinBms, SkinInfo.OMS_SIMPLETOU_SKIN.ToString());
                config.SetValue(OsuSetting.SkinMania, SkinInfo.OMS_SKIN.ToString());
            }, SkinInfo.OMS_SIMPLETOU_SKIN, SkinInfo.OMS_SKIN);

        [TestCase("simple")]
        [TestCase("retired")]
        [TestCase("simpletou")]
        public async Task TestConfiguredBuiltInRestoredAtColdStart(string choice)
        {
            Guid selected = choice switch
            {
                "retired" => SkinInfo.OMS_COMPLEX_SKIN,
                "simpletou" => SkinInfo.OMS_SIMPLETOU_SKIN,
                _ => SkinInfo.OMS_SKIN,
            };
            Guid expected = selected == SkinInfo.OMS_COMPLEX_SKIN ? SkinInfo.OMS_SKIN : selected;
            await verifyColdStart("mania", config => config.SetValue(OsuSetting.Skin, selected.ToString()), expected, expected).ConfigureAwait(false);
        }

        private static async Task verifyColdStart(string ruleset, Action<OsuConfigManager> configure, Guid bms, Guid mania)
        {
            using var host = new ConfiguredHost(ruleset, configure);
            using var game = new ColdStartGame(ruleset, bms, mania);
            await Task.Factory.StartNew(() => host.Run(game), TaskCreationOptions.LongRunning)
                      .WaitAsync(TimeSpan.FromSeconds(60)).ConfigureAwait(false);
            Assert.That(game.SelectionRestored, Is.True);
        }

        private class ConfiguredHost : CleanRunHeadlessGameHost
        {
            private readonly string ruleset;
            private readonly Action<OsuConfigManager> configure;

            public ConfiguredHost(string ruleset, Action<OsuConfigManager> configure)
            {
                this.ruleset = ruleset;
                this.configure = configure;
            }

            protected override void SetupForRun()
            {
                base.SetupForRun();
                using var config = new OsuConfigManager(Storage);
                config.SetValue(OsuSetting.Ruleset, ruleset);
                configure(config);
                config.Save();
            }
        }

        private partial class ColdStartGame : OsuGameTestScene.TestOsuGame
        {
            public bool SelectionRestored { get; private set; }
            public override bool UseDevelopmentServer => false;

            private readonly string ruleset;
            private readonly Guid bms;
            private readonly Guid mania;

            public ColdStartGame(string ruleset, Guid bms, Guid mania)
                : base(null!, new DummyAPIAccess())
            {
                this.ruleset = ruleset;
                this.bms = bms;
                this.mania = mania;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();
                Schedule(() =>
                {
                    var manager = Dependencies.Get<SkinManager>();
                    Assert.That(Ruleset.Value.ShortName, Is.EqualTo(ruleset));
                    Guid expected = ruleset == "mania" ? mania : bms;
                    Assert.That(manager.CurrentSkinInfo.Value.ID, Is.EqualTo(expected));
                    Assert.That(manager.CurrentRevision.RecordId, Is.EqualTo(expected));
                    Assert.That(LocalConfig.Get<string>(OsuSetting.Skin), Is.EqualTo(expected.ToString()));
                    Assert.That(LocalConfig.Get<string>(OsuSetting.SkinBms), Is.EqualTo(bms.ToString()));
                    Assert.That(LocalConfig.Get<string>(OsuSetting.SkinMania), Is.EqualTo(mania.ToString()));
                    foreach (int keys in new[] { 5, 7, 9, 14 })
                        Assert.That(manager.GetConfiguredSkin(new SkinSelectionScope("bms", keys)).ID, Is.EqualTo(bms));
                    Assert.That(manager.GetConfiguredSkin(new SkinSelectionScope("mania", 7)).ID, Is.EqualTo(mania));
                    SelectionRestored = true;
                    Host.Exit();
                });
            }
        }
    }
}
