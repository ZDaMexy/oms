// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Game.Configuration;
using osu.Game.Online.API;
using osu.Game.Skinning;
using osu.Game.Tests.Visual;

namespace osu.Game.Tests.Skins
{
    [TestFixture]
    public partial class BuiltInSkinColdStartTest
    {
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
            using var host = new ConfiguredHost(selected);
            using var game = new ColdStartGame(selected == SkinInfo.OMS_COMPLEX_SKIN ? SkinInfo.OMS_SKIN : selected);
            await Task.Factory.StartNew(() => host.Run(game), TaskCreationOptions.LongRunning)
                      .WaitAsync(TimeSpan.FromSeconds(60)).ConfigureAwait(false);
            Assert.That(game.SelectionRestored, Is.True);
        }

        private class ConfiguredHost : CleanRunHeadlessGameHost
        {
            private readonly Guid selected;

            public ConfiguredHost(Guid selected)
            {
                this.selected = selected;
            }

            protected override void SetupForRun()
            {
                base.SetupForRun();
                using var config = new OsuConfigManager(Storage);
                config.SetValue(OsuSetting.Skin, selected.ToString());
                config.Save();
            }
        }

        private partial class ColdStartGame : OsuGameTestScene.TestOsuGame
        {
            public bool SelectionRestored { get; private set; }

            private readonly Guid expected;

            public ColdStartGame(Guid expected)
                : base(null!, new DummyAPIAccess())
            {
                this.expected = expected;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();
                Schedule(() =>
                {
                    var manager = Dependencies.Get<SkinManager>();
                    Assert.That(manager.CurrentSkinInfo.Value.ID, Is.EqualTo(expected));
                    Assert.That(manager.CurrentRevision.RecordId, Is.EqualTo(expected));
                    Assert.That(LocalConfig.Get<string>(OsuSetting.Skin), Is.EqualTo(expected.ToString()));
                    Assert.That(LocalConfig.Get<string>(OsuSetting.SkinBms), Is.EqualTo(expected.ToString()));
                    Assert.That(LocalConfig.Get<string>(OsuSetting.SkinMania), Is.EqualTo(expected.ToString()));
                    SelectionRestored = true;
                    Host.Exit();
                });
            }
        }
    }
}
