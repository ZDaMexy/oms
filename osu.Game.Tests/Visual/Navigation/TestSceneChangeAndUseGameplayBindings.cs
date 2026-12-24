// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Input.Bindings;
using osu.Framework.Localisation;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.Input.Bindings;
using osu.Game.Overlays.Settings;
using osu.Game.Overlays.Settings.Sections.Input;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mania;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.HUD;
using osu.Game.Screens.Select;
using osu.Game.Tests.Beatmaps.IO;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Navigation
{
    public partial class TestSceneChangeAndUseGameplayBindings : OsuGameTestScene
    {
        [Test]
        public void TestGameplayKeyBindings()
        {
            AddStep("select mania", () => Game.PlayModes.Select(OmsPlayMode.Mania));
            AddAssert("7K first column uses S", () => hasFirstColumnBinding(InputKey.S));

            AddStep("open settings", () => { Game.Settings.Show(); });

            // Until step requires as settings has a delayed load.
            AddUntilStep("wait for button", () => configureBindingsButton?.Enabled.Value == true);
            AddStep("scroll to section", () => Game.Settings.SectionsContainer.ScrollTo(configureBindingsButton));
            AddStep("press button", () => configureBindingsButton.TriggerClick());
            AddUntilStep("wait for panel", () => keyBindingPanel?.IsLoaded == true);
            AddUntilStep("wait for mania 7K", () => firstColumn?.IsLoaded == true);
            AddStep("scroll to first column", () => keyBindingPanel.SectionsContainer.ScrollTo(firstColumn));
            AddUntilStep("hover primary binding", () =>
            {
                var button = firstColumn.ChildrenOfType<KeyBindingRow.KeyButton>()
                                        .Single(b => b.KeyBinding.Value.KeyCombination.Keys.Contains(InputKey.S));
                InputManager.MoveMouseTo(button);
                return button.IsHovered;
            });
            AddStep("start rebinding", () => InputManager.Click(MouseButton.Left));
            AddStep("press Z", () => InputManager.Key(Key.Z));
            AddUntilStep("check saved mapping", () => hasFirstColumnBinding(InputKey.Z) && !hasFirstColumnBinding(InputKey.S));

            AddStep("close settings", () => Game.Settings.Hide());

            AddStep("import beatmap", () => BeatmapImportHelper.LoadQuickOszIntoOsu(Game).WaitSafely());

            PushAndConfirm(() => new SoloSongSelect());

            AddUntilStep("wait for selection", () => !Game.Beatmap.IsDefault);
            AddUntilStep("wait for carousel load", () => songSelect.CarouselItemsPresented);

            AddStep("enter gameplay", () => InputManager.Key(Key.Enter));

            AddUntilStep("wait for player", () =>
            {
                DismissAnyNotifications();
                return player != null;
            });

            AddUntilStep("wait for gameplay", () => player?.IsBreakTime.Value == false);

            AddStep("press old binding", () => InputManager.Key(Key.S));
            AddAssert("old binding ignored", () => firstTrigger.ActivationCount.Value, () => Is.Zero);
            AddStep("press new binding", () => InputManager.Key(Key.Z));
            AddUntilStep("first column counted once", () => firstTrigger.ActivationCount.Value, () => Is.EqualTo(1));
        }

        // The three playable difficulties in the Renatus fixture are all 7K.
        private const int variant = 7;

        private KeyBindingRow firstColumn => keyBindingPanel.ChildrenOfType<KeyBindingRow>()
                                                             .SingleOrDefault(row => row.Action is ManiaAction.Key1 && row.KeyBindings.Any(b => b.Variant == variant));

        private SettingsButtonV2 configureBindingsButton =>
            Game.Settings.ChildrenOfType<BindingSettings>().SingleOrDefault()?.ChildrenOfType<SettingsButtonV2>().SingleOrDefault();

        private KeyBindingPanel keyBindingPanel => Game.Settings.ChildrenOfType<KeyBindingPanel>().SingleOrDefault();

        private bool hasFirstColumnBinding(InputKey key) =>
            Game.Dependencies.Get<RealmAccess>().Realm.All<RealmKeyBinding>()
                .Where(k => k.RulesetName == "mania" && k.Variant == variant && k.ActionInt == (int)ManiaAction.Key1)
                .AsEnumerable()
                .Any(k => k.KeyCombination.Keys.SequenceEqual(new[] { key }));

        private SoloSongSelect songSelect => Game.ScreenStack.CurrentScreen as SoloSongSelect;

        private Player player => Game.ScreenStack.CurrentScreen as Player;

        private KeyCounterActionTrigger<ManiaAction> firstTrigger =>
            player.ChildrenOfType<KeyCounterActionTrigger<ManiaAction>>().Single(t => t.Action == ManiaAction.Key1);
    }
}
