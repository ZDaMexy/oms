// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using osu.Framework.Graphics.Sprites;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Bms.UI;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Rulesets.Bms.Tests.Skinning
{
    public partial class TestSceneBmsAuthorSkinCapture
    {
        private void recordGaugeStateEvidence(string filename)
        {
            GameplaySkinSceneRuntimeHost runtime = renderer.GameplaySkinSceneRuntime!;
            var native = (BmsGaugeProcessor)player.GameplayState.HealthProcessor;
            GameplaySkinGaugeStateSnapshot snapshot = lightingState().Score.GaugeState;
            string layout = doublePlay ? "dp" : style == BmsPlayfieldStyle.P2 ? "p2" : "p1";
            var gaugeIds = runtime.PreparedScene.Roots.SelectMany(lightingTree)
                                  .Where(root => ReferenceEquals(root.Slot, GameplaySkinSlotCatalog.GaugeVisual))
                                  .SelectMany(lightingTree).Select(node => node.InstanceId).ToHashSet(StringComparer.Ordinal);
            GameplaySkinSceneRuntimeNode[] nodes = lightingNodes().Where(node => gaugeIds.Contains(node.InstanceId)).ToArray();
            File.WriteAllText(Path.Combine(outputDirectory, filename + ".gauge-ready.json"), JsonSerializer.Serialize(new
            {
                layout,
                native = new
                {
                    type = native.GaugeType.ToString(),
                    rules = native.GaugeRulesFamily.ToString(),
                    native.Health.Value,
                    native.CurrentMaximumGauge,
                    native.CurrentClearThreshold,
                    native.IsClear
                },
                snapshot,
                nodes = nodes.Select(node => new
                {
                    node.InstanceId,
                    id = node.PreparedNode.Source.Id,
                    scope = node.RuntimeScopeId,
                    node.TransformDrawable.X,
                    alpha = lightingAlpha(node.ContentDrawable),
                    node.ContentDrawable.IsLoaded,
                    geometry = lightingGeometry(node.ContentDrawable)
                }).ToArray(),
                faults = runtime.RuntimeFaults.Select(fault => fault.Code.ToString()).ToArray(),
            }));
            string[] thresholdTargets = runtime.PreparedScene.Program.Bindings.Where(binding =>
                binding.Source == GameplaySkinSceneBindingSource.GaugeClearThreshold && binding.Property == GameplaySkinSceneProperty.X)
                .Select(binding => binding.TargetNodeId).ToArray();
            Assert.That(thresholdTargets, Is.Empty, "The Omni gauge must not draw a clear-threshold marker.");
            Assert.That(runtime.RuntimeFaults, Is.Empty);
            Assert.That(snapshot.ClearThreshold, Is.EqualTo(native.CurrentClearThreshold).Within(0.000001));
            Assert.That(snapshot.IsClear, Is.EqualTo(native.IsClear));

            var visibility = runtime.PreparedScene.Program.Variants.Where(variant => variant.Property == GameplaySkinSceneProperty.Visible).ToArray();
            var statusIds = visibility.Where(variant => variant.Source == GameplaySkinSceneBindingSource.GaugeClearState)
                                      .Select(variant => variant.TargetNodeId).ToHashSet(StringComparer.Ordinal);
            var hazardIds = visibility.Where(variant => variant.Source == GameplaySkinSceneBindingSource.GaugeType)
                                      .Select(variant => variant.TargetNodeId).ToHashSet(StringComparer.Ordinal);
            var scopes = nodes.Where(node => node.ContentDrawable is SpriteText && statusIds.Contains(node.PreparedNode.Source.Id))
                              .GroupBy(node => node.RuntimeScopeId).ToArray();
            Assert.That(scopes, Is.Not.Empty, "Expected BMS gauge status labels in the selected Frame.");
            var evidence = scopes.Select(scope =>
            {
                GameplaySkinSceneRuntimeNode[] statuses = scope.ToArray();
                Assert.That(statuses, Has.Length.EqualTo(2));
                Assert.That(statuses.Select(node => ((SpriteText)node.ContentDrawable).Text.ToString()),
                    Is.EquivalentTo(new[] { "CLEAR", "NOT CLEAR" }));
                GameplaySkinSceneRuntimeNode[] visible = statuses.Where(node => lightingAlpha(node.ContentDrawable) > 0).ToArray();
                Assert.That(visible, Has.Length.EqualTo(1));
                Assert.That(visible[0].ContentDrawable.IsLoaded, Is.True);
                string text = ((SpriteText)visible[0].ContentDrawable).Text.ToString();
                Assert.That(text, Is.EqualTo(snapshot.IsClear ? "CLEAR" : "NOT CLEAR"));
                GameplaySkinSceneRuntimeNode hazard = nodes.Single(node => node.RuntimeScopeId == scope.Key
                    && hazardIds.Contains(node.PreparedNode.Source.Id) && node.ContentDrawable is SpriteText label
                    && label.Text.ToString() == "HAZARD / SURVIVAL");
                float hazardAlpha = lightingAlpha(hazard.ContentDrawable);
                Assert.That(hazardAlpha > 0, Is.EqualTo(native.GaugeType == BmsGaugeType.Hazard));
                string? hazardText = null;
                if (hazardAlpha > 0)
                {
                    Assert.That(hazard.ContentDrawable.IsLoaded, Is.True);
                    hazardText = ((SpriteText)hazard.ContentDrawable).Text.ToString();
                    Assert.That(hazardText, Is.EqualTo("HAZARD / SURVIVAL"));
                }
                return new
                {
                    visible[0].InstanceId,
                    scope = scope.Key,
                    text,
                    hazardAlpha,
                    hazardText,
                    status = lightingGeometry(visible[0].ContentDrawable),
                };
            }).ToArray();

            File.WriteAllText(Path.Combine(outputDirectory, filename + ".gauge.json"), JsonSerializer.Serialize(new
            {
                boundary = "Actual isolated Player, real Mods and natural autoplay results; no health/score injection or seek.",
                time = renderer.GameplaySkinEventRuntime!.AuthoritativeGameplayTime,
                layout,
                native = new
                {
                    type = native.GaugeType.ToString(),
                    rules = native.GaugeRulesFamily.ToString(),
                    native.Health.Value,
                    native.CurrentMaximumGauge,
                    native.CurrentClearThreshold,
                    native.IsClear
                },
                snapshot,
                thresholdTargets,
                statuses = evidence,
                faults = runtime.RuntimeFaults.Select(fault => fault.Code.ToString()).ToArray(),
            }));
        }
    }
}
