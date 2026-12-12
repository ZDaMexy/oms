// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Overlays;
using osu.Game.Overlays.FirstRunSetup;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;

namespace osu.Game.Tests.Visual.UserInterface
{
    public partial class TestSceneFirstRunScreenBehaviour : OsuManualInputManagerTestScene
    {
        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Purple);

        private readonly SetupRulesets rulesets = new SetupRulesets();

        [BackgroundDependencyLoader]
        private void load() => Dependencies.CacheAs<RulesetStore>(rulesets);

        [Test]
        public void TestRetryOnlyFailedTables()
        {
            ScreenBehaviour screen = null!;
            AddStep("load screen", () =>
            {
                Child = new ScreenStack(screen = new ScreenBehaviour());
            });
            AddUntilStep("options available", () => screen.IsLoaded && screen.ChildrenOfType<SettingsCheckbox>().Count() >= 2);
            AddAssert("nothing selected", () => !button().Enabled.Value);
            AddStep("select two tables", () => option(0).Current.Value = option(1).Current.Value = true);
            AddStep("import tables", () => button().TriggerClick());
            AddUntilStep("only failed table selected", () => button().Enabled.Value && !option(0).Current.Value && option(1).Current.Value);
            AddStep("retry", () => button().TriggerClick());
            AddUntilStep("all imported", () => !option(1).Current.Value && !button().Enabled.Value);

            SettingsButtonV2 button() => screen.ChildrenOfType<SettingsButtonV2>().Single();
            SettingsCheckbox option(int index) => screen.ChildrenOfType<SettingsCheckbox>().ElementAt(index);
        }

        protected override void Dispose(bool isDisposing)
        {
            rulesets.Dispose();
            base.Dispose(isDisposing);
        }

        private class SetupRulesets : RulesetStore
        {
            public override IEnumerable<RulesetInfo> AvailableRulesets { get; } = new[] { new SetupBms().RulesetInfo };
        }

        private class SetupBms : BmsRuleset, IBmsDifficultyTableImporter
        {
            private readonly List<string> requested = new List<string>();

            async Task IBmsDifficultyTableImporter.ImportDifficultyTableAsync(Storage storage, RealmAccess realm, string path)
            {
                await Task.Yield();
                requested.Add(path);
                if (requested.Count == 2 || requested.Count == 3 && path != requested[1])
                    throw new IOException("Simulated table read failure");
            }
        }
    }
}
