// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Configuration;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Pooling;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps.Formats;
using osu.Game.Database;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.IO;
using osu.Game.Overlays;
using osu.Game.Overlays.Settings;
using osu.Game.Overlays.Settings.Sections;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mania.Objects.Drawables;
using osu.Game.Rulesets.Mania.Skinning;
using osu.Game.Rulesets.Mania.Skinning.Legacy;
using osu.Game.Rulesets.Mania.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI.Scrolling;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.HUD;
using osu.Game.Screens.Play.HUD.ClicksPerSecond;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Tests;
using osu.Game.Tests.Visual;
using osu.Game.Tests.Visual.Skinning;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace osu.Game.Rulesets.Mania.Tests.Skinning
{
    /// <summary>Opt-in desktop evidence through ordinary import, exact publication, real autoplay and results.</summary>
    [TestFixture]
    public partial class TestSceneManiaAuthorSkinCapture : OsuGameTestScene
    {
        [Resolved]
        private GameHost host { get; set; } = null!;

        private Live<SkinInfo> captureSkin = null!;
        private Task<(bool Applied, double Milliseconds)>? selection;
        private Task? capture;
        private string output = null!;
        private Player player = null!;
        private DrawableManiaRuleset renderer = null!;
        private ScoreProcessor score = null!;
        private int totalColumns;
        private int windowWidth;
        private readonly Dictionary<string, (float Width, float Height)> effectGeometry = new Dictionary<string, (float, float)>();
        private readonly Dictionary<string, object> noteGeometry = new Dictionary<string, object>();

        public override bool AutomaticallyRunFirstStep => false;

        protected override double TimePerAction => 50;

        [BackgroundDependencyLoader(permitNulls: true)]
        private void requireIsolation(ExactVisualTestIsolation? isolation)
        {
            if (host is not HeadlessGameHost && isolation == null)
                throw new InvalidOperationException("Author capture requires the disposable --exact-test runner.");
        }

        [Test]
        public void CaptureImportedManiaPackageThroughCompletePlayer()
        {
            bool captureStartOptions = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_START_OPTIONS") == "1";
            bool verifyKeyFlash = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_KEY_FLASH") == "1";
            AddStep("resolve the requested skin in disposable desktop storage", () =>
            {
                if (host is HeadlessGameHost)
                    Assert.Ignore("Opt-in desktop pixel evidence.");
                string? directory = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_DIRECTORY");
                if (string.IsNullOrEmpty(directory))
                    Assert.Ignore("Set OMS_AUTHOR_SKIN_CAPTURE_DIRECTORY.");
                output = Path.GetFullPath(directory!);
                Directory.CreateDirectory(output);
                totalColumns = int.Parse(Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_KEYMODE")!.TrimEnd('K', 'k'));
                if (totalColumns is < 1 or > LegacyBeatmapDecoder.MAX_MANIA_KEY_COUNT)
                    throw new InvalidOperationException("Unsupported author capture key count.");
                var framework = Game.Dependencies.Get<FrameworkConfigManager>();
                windowWidth = int.Parse(Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_WIDTH") ?? "1920");
                framework.SetValue(FrameworkSetting.WindowMode, WindowMode.Windowed);
                framework.SetValue(FrameworkSetting.WindowedSize, new System.Drawing.Size(windowWidth, 1080));
                captureSkin = AuthorSkinCaptureSource.Resolve(Game.Dependencies.Get<SkinManager>());
            });
            AddStep("select native mania and a chart with exact stage definitions", () =>
            {
                var ruleset = new ManiaRuleset();
                Game.Ruleset.Value = ruleset.RulesetInfo;
                Game.Beatmap.Value = CreateWorkingBeatmap(createChart(ruleset, verifyKeyFlash));
                Game.SelectedMods.Value = new[] { ruleset.GetAutoplayMod()! };
                DismissAnyNotifications();
            });
            AddStep("select the skin as the actual mania preference", () =>
            {
                var skins = Game.Dependencies.Get<SkinManager>();
                var watch = Stopwatch.StartNew();
                selection = select();
                async Task<(bool, double)> select() =>
                    (await skins.SelectSkinForScopeAsync(new SkinSelectionScope("mania"), captureSkin).ConfigureAwait(false), watch.Elapsed.TotalMilliseconds);
            });
            // The real package preparation has its own budget outside the framework's ten-second UntilStep.
            if (!AuthorSkinCaptureSource.UsesInstalledPackage)
                AddWaitStep("allow the large author selection its separate preparation budget", 600);
            AddUntilStep("wait for coherent selection", () =>
            {
                if (selection?.IsCompleted != true)
                    return false;

                var skins = Game.Dependencies.Get<SkinManager>();
                Assert.Multiple(() =>
                {
                    Assert.That(selection.GetAwaiter().GetResult().Applied, Is.True);
                    Assert.That(skins.CurrentSkin.Value.SkinInfo.ID, Is.EqualTo(captureSkin.ID));
                    Assert.That(skins.CurrentSkinInfo.Value.ID, Is.EqualTo(captureSkin.ID));
                    Assert.That(skins.CurrentSkinScope, Is.EqualTo(new SkinSelectionScope("mania")));
                    Assert.That(skins.SelectionPreferences!.GetConfiguredSkinId(new SkinSelectionScope("mania")),
                        Is.EqualTo(captureSkin.ID));
                });
                File.WriteAllText(Path.Combine(output, "skin-selection.json"), JsonSerializer.Serialize(new
                {
                    selection.GetAwaiter().GetResult().Applied,
                    selection.GetAwaiter().GetResult().Milliseconds,
                    selectedId = skins.CurrentSkinInfo.Value.ID,
                    source = skins.CurrentRevision.SourceKind.ToString(),
                    scope = skins.CurrentSkinScope.ToString(),
                }));
                return true;
            });
            if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_SETTINGS") == "omni")
            {
                SettingsOverlay settings = null!;
                SkinSection section = null!;
                FormSliderBar<double> originalScale = null!;
                GameplaySkinOptionDefinition[] definitions = null!;
                var changedNumbers = new Dictionary<string, string>();
                string graphValue = null!;
                bool verifySubTarget = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_GAMEPLAY_CONTROLS") == "1";
                AddStep("open the complete skin configuration", () =>
                {
                    Game.Dependencies.Get<SkinManager>().SelectionPreferences!.SetSkin(new SkinSelectionScope("mania"), captureSkin.ID);
                    settings = Game.ChildrenOfType<SettingsOverlay>().Single();
                    settings.Show();
                });
                AddUntilStep("wait for the skin scope selector", () => settings.ChildrenOfType<SkinSection>().SingleOrDefault()?.IsLoaded == true);
                AddStep("inspect the imported mania mode default", () =>
                {
                    section = settings.ChildrenOfType<SkinSection>().Single();
                    section.ScopeSelector.Current.Value = new SkinSelectionScope("mania");
                    settings.ShowAtControl<SkinOptionsSettings>();
                    definitions = maniaSettingsDefinitions();
                });
                AddUntilStep("wait for all declared configuration controls", () =>
                {
                    var controls = settings.ChildrenOfType<SkinOptionsSettings>().SingleOrDefault();
                    return section.IsTargetReady && section.EditingScope == new SkinSelectionScope("mania")
                        && controls != null && hasDeclaredSettingsControls(controls, definitions);
                });
                AddStep("change a frame, a note style, an effect size and a toggle", () =>
                {
                    var controls = settings.ChildrenOfType<SkinOptionsSettings>().Single();
                    Assert.That(Game.Dependencies.Get<SkinOptionPreferences>().GetOverrides(captureSkin.ID, "mania"), Is.Empty);
                    controls.ChildrenOfType<SkinOptionChoiceSettings>().Single(choice => choice.OptionId == "frame").Current.Value = "bpl-tradz";
                    controls.ChildrenOfType<SkinOptionChoiceSettings>().Single(choice => choice.OptionId == "notes").Current.Value = "n03";
                    originalScale = controls.ChildrenOfType<FormSliderBar<double>>().Single(slider => slider.Caption.ToString() == "爆炸缩放");
                    Assert.That(originalScale.Current.Value, Is.EqualTo(1));
                    originalScale.Current.Value = 1.25;
                    GameplaySkinOptionDefinition graph = definitions.Single(definition => definition.Id == "graph-visible");
                    graphValue = graph.DefaultValue == "true" ? "false" : "true";
                    controls.ChildrenOfType<FormCheckBox>().Single(toggle => toggle.Caption.ToString() == graph.Label).Current.Value = graphValue == "true";
                    GameplaySkinOptionDefinition[] numericDefinitions = definitions.Where(definition => brightness_options.Contains(definition.Id)
                        || definition.Id is "judgement-position" or "pacemaker-percent").ToArray();
                    Assert.That(numericDefinitions.Select(definition => definition.Id), Is.SupersetOf(brightness_options));
                    foreach (GameplaySkinOptionDefinition definition in numericDefinitions)
                    {
                        FormSliderBar<double> control = controls.ChildrenOfType<FormSliderBar<double>>().Single(slider => slider.Caption.ToString() == definition.Label);
                        Assert.That(definition.TryValidateValue(definition.DefaultValue, out GameplaySkinOptionValue authorDefault), Is.True);
                        Assert.That(control.Current.Value, Is.EqualTo(authorDefault.NumberValue).Within(0.000001), definition.Id);
                        double changed = authorDefault.NumberValue > definition.Minimum ? authorDefault.NumberValue - definition.Step : authorDefault.NumberValue + definition.Step;
                        Assert.That(definition.TryValidateValue(changed.ToString("G17", System.Globalization.CultureInfo.InvariantCulture), out GameplaySkinOptionValue requested), Is.True);
                        changedNumbers.Add(definition.Id, requested.CanonicalValue);
                        control.Current.Value = requested.NumberValue;
                    }
                    if (verifySubTarget)
                    {
                        GameplaySkinOptionDefinition definition = definitions.Single(item => item.Id == "graph-sub-target");
                        var control = controls.ChildrenOfType<FormDropdown<string>>().Single(dropdown => dropdown.Caption.ToString() == definition.Label);
                        Assert.That(control.Current.Value, Is.EqualTo("none"));
                        control.Current.Value = "aaa";
                    }
                });
                AddUntilStep("save the independent typed values for this package and mode", () =>
                {
                    var saved = Game.Dependencies.Get<SkinOptionPreferences>().GetOverrides(captureSkin.ID, "mania");
                    return saved.Count == 4 + changedNumbers.Count + (verifySubTarget ? 1 : 0) && saved["frame"] == "bpl-tradz" && saved["notes"] == "n03"
                        && saved["explosion-scale"] == "1.25" && saved["graph-visible"] == graphValue
                        && (!verifySubTarget || saved.TryGetValue("graph-sub-target", out string? subTarget) && subTarget == "aaa")
                        && changedNumbers.All(pair => saved.TryGetValue(pair.Key, out string? actual) && actual == pair.Value);
                });
                AddUntilStep("rebuild controls with the saved size", () =>
                {
                    var rebuilt = settings.ChildrenOfType<SkinOptionsSettings>().Single().ChildrenOfType<FormSliderBar<double>>()
                        .Single(slider => slider.Caption.ToString() == "爆炸缩放");
                    SkinOptionsSettings controls = settings.ChildrenOfType<SkinOptionsSettings>().Single();
                    return !ReferenceEquals(originalScale, rebuilt) && rebuilt.Current.Value == 1.25
                        && (!verifySubTarget || controls.ChildrenOfType<FormDropdown<string>>()
                            .Single(dropdown => dropdown.Caption.ToString() == definitions.Single(item => item.Id == "graph-sub-target").Label).Current.Value == "aaa")
                        && changedNumbers.All(pair => Math.Abs(controls.ChildrenOfType<FormSliderBar<double>>()
                            .Single(slider => slider.Caption.ToString() == definitions.Single(definition => definition.Id == pair.Key).Label).Current.Value
                            - double.Parse(pair.Value, System.Globalization.CultureInfo.InvariantCulture)) < 0.000001);
                });
                AddWaitStep("allow the configuration layout to settle", 3);
                AddStep("capture the complete configuration", () => capture = save(0));
                AddUntilStep("wait for configuration pixels", () => capture?.IsCompleted == true);
                AddStep("restore the package defaults", () => settings.ChildrenOfType<SkinOptionsSettings>().Single()
                    .ChildrenOfType<SettingsButtonV2>().Single().Action());
                AddUntilStep("reset clears only these overrides", () =>
                    Game.Dependencies.Get<SkinOptionPreferences>().GetOverrides(captureSkin.ID, "mania").Count == 0);
                AddUntilStep("all generated numeric controls restore the author values", () =>
                {
                    SkinOptionsSettings controls = settings.ChildrenOfType<SkinOptionsSettings>().Single();
                    return hasDeclaredSettingsControls(controls, definitions)
                        && (!verifySubTarget || controls.ChildrenOfType<FormDropdown<string>>()
                            .Single(dropdown => dropdown.Caption.ToString() == definitions.Single(item => item.Id == "graph-sub-target").Label).Current.Value == "none")
                        && definitions.Where(definition => changedNumbers.ContainsKey(definition.Id)).All(definition =>
                            Math.Abs(controls.ChildrenOfType<FormSliderBar<double>>().Single(slider => slider.Caption.ToString() == definition.Label).Current.Value
                                - double.Parse(definition.DefaultValue, System.Globalization.CultureInfo.InvariantCulture)) < 0.000001);
                });
                AddStep("record the generated number controls and successful reset", () => File.WriteAllText(Path.Combine(output, "settings-control-values.json"),
                    JsonSerializer.Serialize(definitions.Where(definition => changedNumbers.ContainsKey(definition.Id)).Select(definition => new
                    {
                        definition.Id,
                        definition.Label,
                        definition.Minimum,
                        definition.Maximum,
                        definition.Step,
                        definition.DefaultValue,
                        changed = changedNumbers[definition.Id],
                        restored = settings.ChildrenOfType<SkinOptionsSettings>().Single().ChildrenOfType<FormSliderBar<double>>()
                            .Single(slider => slider.Caption.ToString() == definition.Label).Current.Value,
                    }))));
                if (verifySubTarget)
                {
                    AddStep("record the real sub-target control persistence and reset", () => File.WriteAllText(Path.Combine(output, "settings-sub-target.json"),
                        JsonSerializer.Serialize(new { option = "graph-sub-target", initial = "none", savedAndRebuilt = "aaa", restored = "none" })));
                }
                AddStep("close the configuration and propagate capture failures", () => { capture!.GetAwaiter().GetResult(); settings.Hide(); });
            }
            if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_SETTINGS") == "1")
            {
                SettingsOverlay settings = null!;
                FormSliderBar<double> oldNumber = null!;
                bool offsetNumber = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_NUMBER_OFFSET") == "1";
                double expectedNumber = offsetNumber ? 0.13 : 1.25;
                AddStep("open the real skin settings", () =>
                {
                    settings = Game.ChildrenOfType<SettingsOverlay>().Single();
                    settings.ShowAtControl<SkinOptionsSettings>();
                });
                AddUntilStep("wait for author-generated choice, toggle and number controls", () =>
                    settings.ChildrenOfType<SkinOptionsSettings>().SingleOrDefault()?.ChildrenOfType<FormDropdown<string>>().Count() == 6);
                AddStep("change an actual generated dropdown and number control", () =>
                {
                    var options = settings.ChildrenOfType<SkinOptionsSettings>().Single();
                    Assert.That(Game.Dependencies.Get<SkinOptionPreferences>().GetOverrides(captureSkin.ID, "mania"), Is.Empty,
                        "Loading generated controls must not manufacture player overrides.");
                    oldNumber = options.ChildrenOfType<FormSliderBar<double>>().Single();
                    Assert.That(oldNumber.Current.Value, Is.EqualTo(offsetNumber ? 0.08 : 1).Within(0.000001));
                    options.ChildrenOfType<FormDropdown<string>>().Single(dropdown => dropdown.Caption.ToString() == "音符样式").Current.Value = "n03";
                    oldNumber.Current.Value = offsetNumber ? 0.129 : 1.25;
                    options.ChildrenOfType<FormCheckBox>().Single().Current.Value = false;
                });
                AddUntilStep("settings save both typed values for this skin and mode", () =>
                {
                    var values = Game.Dependencies.Get<SkinOptionPreferences>().GetOverrides(captureSkin.ID, "mania");
                    return values.TryGetValue("notes", out string? notes) && notes == "n03"
                        && values.TryGetValue("bomb-scale", out string? scale)
                        && Math.Abs(double.Parse(scale, System.Globalization.CultureInfo.InvariantCulture) - expectedNumber) < 0.000001
                        && values.TryGetValue("beam-visible", out string? beam) && beam == "false";
                });
                AddUntilStep("rebuild replaces old controls and preserves the saved number", () =>
                {
                    var rebuilt = settings.ChildrenOfType<SkinOptionsSettings>().Single().ChildrenOfType<FormSliderBar<double>>().Single();
                    return !ReferenceEquals(oldNumber, rebuilt) && Math.Abs(rebuilt.Current.Value - expectedNumber) < 0.000001;
                });
                AddWaitStep("allow settings layout to settle", 3);
                AddStep("capture the generated settings", () => capture = save(0));
                AddUntilStep("wait for settings PNG", () => capture?.IsCompleted == true);
                AddStep("restore defaults with the generated button", () =>
                {
                    settings.ChildrenOfType<SkinOptionsSettings>().Single().ChildrenOfType<SettingsButtonV2>().Single().Action();
                });
                AddUntilStep("reset clears only the selected skin and mode overrides", () =>
                    Game.Dependencies.Get<SkinOptionPreferences>().GetOverrides(captureSkin.ID, "mania").Count == 0);
                AddStep("close settings and propagate capture errors", () => { capture!.GetAwaiter().GetResult(); settings.Hide(); });
            }
            AddStep("enter the normal replay Player", () =>
            {
                var preferences = Game.Dependencies.Get<SkinOptionPreferences>();
                if (Game.Dependencies.Get<SkinManager>().CurrentSkin.Value.PreparedGameplaySkinPackage?.Manifest?.Options.Any(option => option.Id == "layout") == true)
                    preferences.SetOverride(captureSkin.ID, "mania", "layout",
                        Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_PRESENTATION") == "p2" ? "p2" : "p1");
                if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_OPTIONS") is string overrides)
                    foreach (var choice in JsonSerializer.Deserialize<Dictionary<string, string>>(overrides)!)
                        preferences.SetOverride(captureSkin.ID, "mania", choice.Key, choice.Value);
                var ruleset = new ManiaRuleset();
                Game.ScreenStack.Push(new PlayerLoader(() => player = new ReplayPlayer(ruleset.GetAutoplayMod()!.CreateScoreFromReplayData)));
            });
            AddUntilStep("wait for the real loaded Player", () => player != null && ReferenceEquals(Game.ScreenStack.CurrentScreen, player)
                && player.LoadedBeatmapSuccessfully && player.ChildrenOfType<DrawableManiaRuleset>().SingleOrDefault()?.IsLoaded == true);
            AddStep("verify exact materials and expose the game framebuffer", () =>
            {
                renderer = player.ChildrenOfType<DrawableManiaRuleset>().Single();
                if (captureStartOptions)
                    Assert.That(renderer.BarLines, Is.Not.Empty, "The native chart must generate bar lines for actual material evidence.");
                if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_BEAM_LAYER") is string beamCheck)
                    recordBeamLayer(beamCheck == "verify");
                score = renderer.Dependencies.Get<ScoreProcessor>();
                var owner = renderer.Dependencies.Get<GameplaySkinLayoutRevisionOwner>();
                AuthorSkinCaptureSource.VerifyPublication(Game.Dependencies.Get<SkinManager>(), owner, captureSkin);
                string expectedKeymode = string.Join("-", ((ManiaBeatmap)renderer.Beatmap).Stages.Select(stage => $"{stage.Columns}k"));
                Assert.That(owner.CurrentPublication!.Snapshot.Context.KeymodeId, Is.EqualTo(expectedKeymode));
                Assert.That(owner.CurrentPublication.Snapshot.Context.Topology.LanesInLogicalOrder.Count,
                    Is.EqualTo(totalColumns));
                var materials = owner.CurrentPublication.MaterialSet;
                File.WriteAllText(Path.Combine(output, "materials.json"), JsonSerializer.Serialize(new
                {
                    entries = materials.Entries.Select(entry => new
                    {
                        slot = entry.Slot.Id,
                        target = entry.Target.ToString(),
                        source = entry.Source.StableId,
                        state = entry.State.ToString(),
                    }),
                    diagnostics = materials.Diagnostics.Select(diagnostic => diagnostic.ToString()),
                }));
                Assert.That(renderer.GameplaySkinSceneRuntime, Is.Not.Null);
                Assert.That(player.ChildrenOfType<GameplaySkinAuxiliaryPanel>().Count(),
                    Is.EqualTo(Game.Dependencies.Get<SkinManager>().CurrentSkin.Value.PreparedGameplaySkinPackage?.Manifest?.AuxiliaryDisplay == null ? 0 : 1));
                GameplaySkinOptionValues publishedOptions = owner.CurrentPublication.Snapshot.Context.OptionValues;
                File.WriteAllText(Path.Combine(output, "options.json"), JsonSerializer.Serialize(
                    publishedOptions.Values.ToDictionary(pair => pair.Key, pair => pair.Value.CanonicalValue)));
                if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_OPTIONS") is string requestedOptions)
                    foreach (var requested in JsonSerializer.Deserialize<Dictionary<string, string>>(requestedOptions)!)
                    {
                        GameplaySkinOptionDefinition definition = Game.Dependencies.Get<SkinManager>().CurrentSkin.Value
                            .PreparedGameplaySkinPackage!.Manifest!.Options.Single(option => option.Id == requested.Key);
                        Assert.That(definition.TryValidateValue(requested.Value, out GameplaySkinOptionValue expected), Is.True, requested.Key);
                        GameplaySkinLayoutContext context = owner.CurrentPublication.Snapshot.Context;
                        if (!definition.AppliesTo(context.RulesetId, context.KeymodeId))
                        {
                            Assert.That(publishedOptions.Values.ContainsKey(requested.Key), Is.False, "An out-of-scope saved value must not become the applied presentation.");
                            continue;
                        }
                        Assert.That(publishedOptions.TryGetValue(requested.Key, out GameplaySkinOptionValue actual), Is.True, requested.Key);
                        Assert.That(actual.CanonicalValue, Is.EqualTo(expected.CanonicalValue), requested.Key);
                    }
                if (owner.CurrentPublication.Snapshot.Context.OptionValues.TryGetValue("frame", out _))
                {
                    GameplaySkinResolvedMaterialEntry[] information = owner.CurrentPublication.MaterialSet.Entries
                        .Where(entry => entry.State == GameplaySkinResolvedMaterialState.Provide
                                        && entry.Material is GameplaySkinPublicSlotMaterial { ResourceName: { } resource }
                                        && resource.StartsWith("markers/frame-", StringComparison.Ordinal)
                                        && resource.EndsWith("-information", StringComparison.Ordinal)).ToArray();
                    Assert.That(information, Has.Length.EqualTo(1));
                    Assert.That(information[0].Target.Kind, Is.EqualTo(GameplaySkinResolvedMaterialTargetKind.Global),
                        "Frame information must not be inherited and redrawn inside stages, groups or lanes.");
                }
                if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_EFFECT_GEOMETRY") == "1")
                {
                    GameplaySkinOptionValues options = owner.CurrentPublication.Snapshot.Context.OptionValues;
                    bool compact = options.Values["bomb"].StringValue == "compact";
                    string suffix = compact ? ".f.c" : ".f";
                    Scheduler.AddDelayed(() =>
                    {
                        foreach (PoolableHitExplosion explosion in renderer.Playfield.Stages.SelectMany(stage => stage.Columns)
                                     .SelectMany(column => column.ActiveHitExplosions))
                            foreach (GameplaySkinSceneRuntimeNode runtime in explosion.SpecialisedSceneVisual!.RuntimeNodes
                                         .Where(node => node.PreparedNode.Source.Id.StartsWith("x.m.", StringComparison.Ordinal)
                                             && node.PreparedNode.Source.Id.EndsWith(suffix, StringComparison.Ordinal)))
                            {
                                var quad = runtime.TransformDrawable.ScreenSpaceDrawQuad;
                                if (quad.Width > 0 && quad.Height > 0)
                                    effectGeometry[runtime.PreparedNode.Source.Id] = (quad.Width, quad.Height);
                            }
                    }, 10, true);
                }
                File.WriteAllText(Path.Combine(output, "layout.json"), JsonSerializer.Serialize(new
                {
                    context = owner.CurrentPublication.Snapshot.Context.KeymodeId,
                    presentation = owner.CurrentPublication.Snapshot.Context.PresentationStyleId,
                    hitTarget = owner.CurrentPublication.Snapshot.GetSurface(ManiaGameplaySkinLayout.HIT_TARGET_SURFACE).Rect,
                    judgement = owner.CurrentPublication.Snapshot.GetSurface(ManiaGameplaySkinLayout.JUDGEMENT_SURFACE).Rect,
                    lanes = owner.CurrentPublication.Snapshot.LanesInLogicalOrder.Select(lane => new { id = lane.TopologyEntry.Identity.Id.Value, lane.Rect }),
                }));
                OsuGameBase? outer = null;
                for (Drawable? ancestor = Parent; ancestor != null; ancestor = ancestor.Parent)
                    if (ancestor is OsuGameBase game) { outer = game; break; }
                Assert.That(outer, Is.Not.Null);
                var content = (Container<Drawable>)typeof(OsuGameBase).GetProperty("Content", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!.GetValue(outer)!;
                AlwaysPresent = true;
                Remove(Game, false);
                foreach (Drawable chrome in content.Children) { chrome.Alpha = 0; chrome.AlwaysPresent = true; }
                content.Add(Game);
                if (captureStartOptions)
                    content.Add(new LiveHitExplosionProbe(recordLiveHitExplosionRgb) { AlwaysPresent = true });
                if (AuthorSkinCaptureSource.UsesInstalledPackage)
                    Game.GlobalCursorDisplay.ShowCursor = false;
                Game.Notifications.Hide();
            });
            if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_OPENING") == "1")
                addOpeningCaptureSteps();
            bool verifyNotes = Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_NOTE_GEOMETRY") == "omni";
            int[] sampleTimes = verifyNotes ? [1850, 2600, 3250, 3600, 4100, 4300, 5200, 6800, 10000] : [2600, 3600, 5200, 6800, 10000];
            if (verifyKeyFlash)
                sampleTimes = [.. sampleTimes, 14030];
            foreach (int time in sampleTimes)
            {
                int sample = time;
                AddUntilStep("play naturally to " + sample, () => renderer.GameplaySkinEventRuntime!.AuthoritativeGameplayTime >= sample);
                if (verifyNotes)
                    AddWaitStep("settle visible pooled note layout", 2);
                AddStep("verify scene and capture framebuffer", () =>
                {
                    Assert.That(renderer.GameplaySkinSceneRuntime!.RuntimeFaults, Is.Empty);
                    if (AuthorSkinCaptureSource.UsesInstalledPackage)
                        verifySimpleTouHudEdges();
                    if (verifyNotes)
                        recordNoteGeometry();
                    if (verifyKeyFlash && sample == 14030)
                    {
                        bool visible = renderer.GameplaySkinSceneRuntime.MaterialSet.Snapshot.Context.OptionValues.KeyFlashVisible;
                        int count = 0;
                        foreach (var stage in renderer.Playfield.Stages)
                        {
                            var target = (IManiaGameplaySkinProgrammaticVisualPartProvider)stage.ChildrenOfType<LegacyHitTarget>().First();
                            var line = target.GameplaySkinProgrammaticVisualParts.Single(part => part.Slot == GameplaySkinSlotCatalog.JudgementLine).Owner;
                            foreach (IManiaGameplaySkinProgrammaticVisualPartProvider lane in stage.ChildrenOfType<LegacyColumnBackground>())
                            {
                                var flash = (Container)lane.GameplaySkinProgrammaticVisualParts.Single(part => part.Slot == GameplaySkinSlotCatalog.KeyFlash).Owner;
                                if (visible)
                                {
                                    Assert.That(flash.Alpha, Is.EqualTo(1));
                                    Assert.That(flash.Child.ScreenSpaceDrawQuad.AABBFloat.Bottom, Is.EqualTo(line.ScreenSpaceDrawQuad.AABBFloat.Top).Within(0.01));
                                }
                                else
                                    Assert.That(flash.Alpha, Is.Zero);
                                count++;
                            }
                        }
                        Assert.That(count, Is.EqualTo(totalColumns));
                    }
                    capture = save(sample);
                });
                AddUntilStep("wait for PNG", () => capture?.IsCompleted == true);
                AddStep("propagate capture errors", () => capture!.GetAwaiter().GetResult());
            }
            AddUntilStep("complete the actual scored chart", () => score.HasCompleted.Value);
            AddAssert("autoplay produced real score and combo", () => score.TotalScore.Value > 0 && score.HighestCombo.Value > 0);
            AddUntilStep("normal results transition", () => !ReferenceEquals(Game.ScreenStack.CurrentScreen, player));
            AddAssert("no scene runtime faults", () => renderer.GameplaySkinSceneRuntime!.RuntimeFaults.Count == 0);
            AddStep("verify captured material diagnostics", () =>
                Assert.That(renderer.GameplaySkinSceneRuntime!.MaterialSet.Diagnostics, Is.Empty));
            if (verifyNotes)
            {
                AddStep("verify each lane rendered single notes and both hold caps", () =>
                {
                    File.WriteAllText(Path.Combine(output, "note-geometry.json"), JsonSerializer.Serialize(noteGeometry));
                    Assert.That(noteGeometry.Count, Is.EqualTo(totalColumns * 3));
                });
            }
            AddStep("verify original effect geometry in the actual native host", () =>
            {
                if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_EFFECT_GEOMETRY") != "1")
                    return;
                GameplaySkinOptionValues values = renderer.Dependencies.Get<GameplaySkinLayoutRevisionOwner>().CurrentPublication!.Snapshot.Context.OptionValues;
                double scale = values.Values["bomb-scale"].NumberValue * (values.Values["bomb"].StringValue == "compact" ? 0.7 : 1);
                Assert.That(effectGeometry, Is.Not.Empty);
                foreach (var geometry in effectGeometry.Values)
                {
                    Assert.That(geometry.Width, Is.EqualTo(253.173828125 * scale).Within(1));
                    Assert.That(geometry.Height, Is.EqualTo(229.345703125 * scale).Within(1));
                }
                File.WriteAllText(Path.Combine(output, "effect-geometry.json"), JsonSerializer.Serialize(
                    effectGeometry.Select(pair => new { source = pair.Key, pair.Value.Width, pair.Value.Height, scale })));
            });
            if (Environment.GetEnvironmentVariable("OMS_AUTHOR_SKIN_CAPTURE_START_OPTIONS") == "1")
                AddStep("verify requested brightness reached every live material", assertRgbEvidenceCoverage);
        }

        private void verifySimpleTouHudEdges()
        {
            var hud = player.ChildrenOfType<HUDOverlay>().Single();
            var screen = hud.ScreenSpaceDrawQuad.AABBFloat;
            var field = renderer.Playfield.SkinnableComponentScreenSpaceDrawQuad.AABBFloat;
            var fieldLayer = (SkinnableContainer)hud.PlayfieldSkinLayer;
            var progress = hud.ChildrenOfType<DefaultSongProgressBar>().Single().ScreenSpaceDrawQuad.AABBFloat;
            var points = fieldLayer.Components.OfType<ArgonPerformancePointsCounter>().Single().ScreenSpaceDrawQuad.AABBFloat;
            var combo = fieldLayer.Components.OfType<ArgonComboCounter>().Single().ScreenSpaceDrawQuad.AABBFloat;
            var clicks = fieldLayer.Components.OfType<ClicksPerSecondCounter>().Single().ScreenSpaceDrawQuad.AABBFloat;
            var totalScore = hud.ChildrenOfType<ArgonScoreCounter>().Single().ScreenSpaceDrawQuad.AABBFloat;

            Assert.Multiple(() =>
            {
                Assert.That(field.Top, Is.EqualTo(screen.Top).Within(1));
                Assert.That(points.Top, Is.EqualTo(field.Top).Within(1));
                Assert.That(combo.Top, Is.EqualTo(field.Top).Within(1));
                Assert.That(clicks.Top, Is.EqualTo(field.Top).Within(1));
                Assert.That(points.Right, Is.LessThan(combo.Left));
                Assert.That(combo.Right, Is.LessThan(clicks.Left));
                Assert.That(clicks.Right, Is.LessThanOrEqualTo(screen.Right));
                Assert.That(clicks.Bottom, Is.LessThan(totalScore.Top));
                Assert.That(progress.Left, Is.EqualTo(screen.Left).Within(1));
                Assert.That(progress.Right, Is.EqualTo(screen.Right).Within(1));
                Assert.That(progress.Bottom, Is.EqualTo(screen.Bottom).Within(1));
            });
        }

        private void recordNoteGeometry()
        {
            GameplaySkinSceneRuntimeHost runtime = renderer.GameplaySkinSceneRuntime!;
            GameplaySkinOptionValues options = runtime.Publication.Snapshot.Context.OptionValues;
            double noteScale = options.Values["notes"].StringValue == "n11"
                ? options.Values["note-size"].StringValue switch
                {
                    "long" => 1.25,
                    "short" => 0.75,
                    "veryshort" => 0.5,
                    _ => 1,
                } : 1;

            foreach (DrawableNote note in renderer.ChildrenOfType<DrawableNote>().Where(note => ((PoolableDrawable)note).IsInUse))
            {
                GameplaySkinSpecialisedSceneVisual? visual = note.ChildrenOfType<GameplaySkinSpecialisedSceneVisual>().SingleOrDefault();
                if (visual?.IsApplied != true)
                    continue;

                var scroller = (ScrollingHitObjectContainer)renderer.Playfield.Stages.SelectMany(stage => stage.Columns)
                    .ElementAt(note.HitObject.Column).HitObjectContainer;
                var position = scroller.ScreenSpacePositionAtTime(note.HitObject.StartTime);
                var viewport = scroller.ScreenSpaceDrawQuad.AABBFloat;
                // A leased hold may preload its off-screen tail without updating its culled Sprite subtree yet.
                // Pick objects inside the engine's scrolling viewport independently of the artwork's own size.
                if (position.Y <= viewport.Top + 30 || position.Y >= viewport.Bottom - 30)
                    continue;

                Sprite sprite = visual.RuntimeNodes.Select(node => node.ContentDrawable).OfType<Sprite>().Single(sprite => sprite.Texture != null);
                Container canvas = runtime.Layers.Get(visual.RuntimeNodes.Single().PreparedNode.Layer);
                var quad = sprite.ScreenSpaceDrawQuad;
                var topLeft = canvas.ToLocalSpace(quad.TopLeft);
                var bottomRight = canvas.ToLocalSpace(quad.BottomRight);
                double width = (bottomRight.X - topLeft.X) / canvas.DrawWidth * windowWidth;
                double height = (bottomRight.Y - topLeft.Y) / canvas.DrawHeight * 1080;
                double expectedHeight = sprite.Texture!.DisplayHeight * (visual.Key.Slot == GameplaySkinSlotCatalog.Note ? noteScale : 1);
                string key = visual.Key.Target.LaneId!.Value + "/" + visual.Key.Slot.Id;
                var geometry = new
                {
                    width,
                    height,
                    expectedHeight,
                    nativeHeight = note.DrawHeight,
                    spriteHeight = sprite.DrawHeight,
                    source = visual.RuntimeNodes.Single().PreparedNode.Source.Id,
                    startTime = note.HitObject.StartTime,
                    currentTime = renderer.GameplaySkinEventRuntime!.AuthoritativeGameplayTime,
                    positionY = position.Y,
                    viewportTop = viewport.Top,
                    viewportBottom = viewport.Bottom,
                };
                File.WriteAllText(Path.Combine(output, "note-current-sample.json"), JsonSerializer.Serialize(new { key, geometry }));
                Assert.Multiple(() =>
                {
                    Assert.That(note.DrawHeight, Is.GreaterThan(0), key + " native layout height");
                    Assert.That(width, Is.GreaterThan(0), key + " screen width");
                    Assert.That(height, Is.EqualTo(expectedHeight).Within(0.05), key + " original PNG height at 1080p");
                    Assert.That(visual.Alpha, Is.GreaterThan(0), key + " author scene visibility");
                });
                noteGeometry[key] = geometry;
            }
        }

        private void recordBeamLayer(bool verify)
        {
            GameplaySkinSceneRuntimeHost runtime = renderer.GameplaySkinSceneRuntime!;
            GameplaySkinSceneHostedSlot[] beams = [.. runtime.HostedSlots.Where(slot => slot.RoutedNodes.Any(node =>
                node.Source.Id.StartsWith("b.b", StringComparison.Ordinal)))];
            File.WriteAllText(Path.Combine(output, "beam-layer.json"), JsonSerializer.Serialize(beams.Select(beam => new
            {
                lane = beam.Key.Target.LaneId?.Value,
                slot = beam.Key.Slot.Id,
                layer = beam.Layer.ToString(),
            })));
            if (!verify)
                return;
            Assert.That(beams.Length, Is.EqualTo(runtime.Publication.Snapshot.LanesInLogicalOrder.Count));
            foreach (GameplaySkinSceneHostedSlot beam in beams)
            {
                Assert.That(beam.Key.Slot, Is.SameAs(GameplaySkinSlotCatalog.LaneSurface));
                Assert.That(beam.Layer, Is.EqualTo(GameplaySkinSceneLayer.Underlay));
                Assert.That(runtime.TryGetHostedDrawable(beam.Key, out Drawable? drawable), Is.True);
                Assert.That(drawable!.Parent, Is.SameAs(runtime.Layers.Underlay));
            }
        }

        private async Task save(int time)
        {
            if (renderer != null)
                recordRgbEvidence($"mania-{time:00000}.png");
            using Image<Rgba32> image = await host.TakeScreenshotAsync().ConfigureAwait(false);
            await image.SaveAsPngAsync(Path.Combine(output, $"mania-{time:00000}.png")).ConfigureAwait(false);
        }

        private ManiaBeatmap createChart(ManiaRuleset ruleset, bool finishWithChord)
        {
            var chart = new StringBuilder(FormattableString.Invariant(
                $"osu file format v14\n[General]\nMode:3\n[Difficulty]\nCircleSize:{totalColumns}\n[TimingPoints]\n0,500,4,2,0,100,1,0\n[HitObjects]\n"));
            for (int row = 0; row < 8; row++)
            {
                for (int lane = 0; lane < totalColumns; lane++)
                {
                    int x = (2 * lane + 1) * 256 / totalColumns;
                    int start = 2000 + row * 1500 + lane * 30;
                    chart.AppendLine(row % 2 == 0
                        ? FormattableString.Invariant($"{x},192,{start},1,0,0:0:0:0:")
                        : FormattableString.Invariant($"{x},192,{start},128,0,{start + 700}:0:0:0:0:"));
                }
            }

            if (finishWithChord)
            {
                for (int lane = 0; lane < totalColumns; lane++)
                    chart.AppendLine(FormattableString.Invariant($"{(2 * lane + 1) * 256 / totalColumns},192,14000,1,0,0:0:0:0:"));
                // Keep gameplay visible while the simultaneous flash is captured.
                chart.AppendLine("256,192,15500,1,0,0:0:0:0:");
            }

            using var reader = new LineBufferedReader(new MemoryStream(Encoding.UTF8.GetBytes(chart.ToString())));
            var decoded = new LegacyBeatmapDecoder(14) { ApplyOffsets = false }.Decode(reader);
            decoded.BeatmapInfo.Ruleset = ruleset.RulesetInfo;
            var beatmap = (ManiaBeatmap)new ManiaBeatmapConverter(decoded, ruleset).Convert();
            Assert.That(beatmap.HitObjects.OfType<Note>().Select(note => note.Column).Distinct().Count(), Is.EqualTo(totalColumns));
            Assert.That(beatmap.HitObjects.OfType<HoldNote>().Select(note => note.Column).Distinct().Count(), Is.EqualTo(totalColumns));
            return beatmap;
        }
    }
}
