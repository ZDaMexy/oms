// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Game.Configuration;
using osu.Game.Rulesets;
using osu.Game.Skinning;

namespace osu.Game.Tests.Visual.Navigation
{
    [TestFixture]
    public partial class TestSceneBuiltInOmsSkins : OsuGameTestScene
    {
        [Test]
        public void TestBothBuiltInsCanBeSelectedAndRetiredComplexReturnsToSimple()
        {
            SkinManager manager = null!;
            Task<SkinSettingsPreview> preview = null!;
            AddStep("start from the built-in BMS default", () => Game.PlayModes.Select(OmsPlayMode.Bms7K));
            AddStep("inspect both built-in skins without importing anything", () =>
            {
                manager = Game.Dependencies.Get<SkinManager>();
                var installed = manager.GetAllUsableSkins();
                Assert.That(installed.Select(skin => skin.ID), Is.EqualTo(new[] { SkinInfo.OMS_SKIN, SkinInfo.OMS_SIMPLETOU_SKIN }));
                foreach (var skin in installed)
                {
                    Assert.That(manager.CanModify(skin), Is.False);
                    Assert.That(manager.CanDelete(skin.ID), Is.False);
                    Assert.That(manager.CanExport(skin), Is.True);
                }
                preview = manager.PrepareSettingsSkinAsync(installed[1]);
                Assert.That(CanonicalSkinPackage.IsCanonicalSkin(manager.DefaultOmsSkin), Is.True);
            });
            AddUntilStep("wait for optional skin preview", () => preview.IsCompleted);
            AddStep("close settings preview and select SimpleTou", () =>
            {
                using (SkinSettingsPreview prepared = preview.GetAwaiter().GetResult())
                    Assert.That(prepared.Skin, Is.SameAs(manager.BuiltInSimpleTouSkin));
                manager.SelectNextSkin();
            });
            AddUntilStep("second built-in selected", () => ReferenceEquals(manager.CurrentSkin.Value, manager.BuiltInSimpleTouSkin));
            AddAssert("simple stays the sole fallback behind SimpleTou", () => manager.AllSources.OfType<Skin>().Select(skin => skin.SkinInfo.ID)
                .SequenceEqual(new[] { SkinInfo.OMS_SIMPLETOU_SKIN, SkinInfo.OMS_SKIN }));
            AddAssert("SimpleTou is an optional protected revision", () => manager.CurrentRevision.SourceKind == SkinCurrentRevisionSourceKind.ProtectedBuiltIn);
            AddStep("cycle back to simple", () => manager.SelectPreviousSkin());
            AddUntilStep("simple selected", () => ReferenceEquals(manager.CurrentSkin.Value, manager.DefaultOmsSkin));
            AddStep("restore a retired complex selection", () => manager.SetSkinFromConfiguration(SkinInfo.OMS_COMPLEX_SKIN.ToString()));
            AddUntilStep("retired selection resolves to simple", () => manager.CurrentSkinInfo.Value.ID == SkinInfo.OMS_SKIN);
            AddUntilStep("configuration records the replacement", () => Game.LocalConfig.Get<string>(OsuSetting.Skin) == SkinInfo.OMS_SKIN.ToString());
            AddStep("save selection", () => Game.LocalConfig.Save());
            AddStep("restore the previous installed name before restart", () => Game.Realm.Write(realm =>
            {
                realm.Find<SkinInfo>(SkinInfo.OMS_SKIN)!.Name = "OMS 简洁";
            }));
            AddStep("remove game", () => Remove(Game, true));
            AddStep("create game again", CreateGame);
            AddUntilStep("wait for restart", () => Game.IsLoaded);
            AddUntilStep("simple selected after restart without import", () => Game.Dependencies.Get<SkinManager>().CurrentSkinInfo.Value.ID == SkinInfo.OMS_SKIN);
            AddStep("the previous installation keeps its selection under the new name", () =>
            {
                var restarted = Game.Dependencies.Get<SkinManager>();
                restarted.EnsureGameplaySkinInstallationAvailable();
                Assert.That(restarted.GetAllUsableSkins().Select(skin => skin.Value.Name), Is.EqualTo(new[] { "oms iidx style", "SimpleTou" }));
            });
        }
    }
}
