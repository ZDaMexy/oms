// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Logging;
using osu.Game.Rulesets.Bms.Scoring;
using osu.Game.Rulesets.Bms.SongSelect;
using osu.Game.Rulesets.Bms.UI;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens.Play.HUD;
using osu.Game.Screens.Play.HUD.HitErrorMeters;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Rulesets.Bms.Skinning
{
    public class BmsSkinTransformer : SkinTransformer
    {
        private readonly bool providesBuiltInFallbacks;
        private readonly BmsManagedPackageNoteCompatibilityProvider? managedPackageNoteCompatibilityProvider;
        private readonly ConcurrentDictionary<string, byte> emittedGameplaySkinDiagnostics = new ConcurrentDictionary<string, byte>();

        public BmsSkinTransformer(ISkin skin)
            : base(skin)
        {
            providesBuiltInFallbacks = skin is OmsSkin;

            if (skin is BmsLegacySkin bmsLegacySkin)
                managedPackageNoteCompatibilityProvider = new BmsManagedPackageNoteCompatibilityProvider(bmsLegacySkin);
        }

        public override Drawable? GetDrawableComponent(ISkinComponentLookup lookup)
        {
            // A committed C4 Note/LN lookup is already final. Do not even ask the wrapped legacy source for a
            // component: doing so would repeat resource lookup and fallback selection after the atomic publication.
            if (lookup is BmsNoteSkinLookup
                {
                    UsesResolvedMaterial: true,
                    Element: BmsNoteSkinElements.Note
                    or BmsNoteSkinElements.LongNoteHead
                    or BmsNoteSkinElements.LongNoteBody
                    or BmsNoteSkinElements.LongNoteTail
                } publishedLookup)
            {
                return createPublishedNoteComponent(publishedLookup);
            }

            Drawable? skinnedComponent = base.GetDrawableComponent(lookup);

            switch (lookup)
            {
                case SkinComponentLookup<HitResult> resultComponent when BmsHitResultDisplayNames.TryGetCustomDisplayName(resultComponent.Component, out _):
                    return GetDrawableComponent(new BmsJudgementSkinLookup(resultComponent.Component))
                           ?? new BmsJudgementPiece(resultComponent.Component);

                case BmsJudgementSkinLookup judgementLookup:
                    if (skinnedComponent is IAnimatableJudgement)
                        return skinnedComponent;

                    if (!BmsHitResultDisplayNames.TryGetCustomDisplayName(judgementLookup.Result, out _))
                    {
                        Drawable? wrappedJudgement = Skin.GetDrawableComponent(new SkinComponentLookup<HitResult>(judgementLookup.Result));

                        if (wrappedJudgement != null)
                            return wrappedJudgement;
                    }

                    return providesBuiltInFallbacks ? new BmsJudgementPiece(judgementLookup.Result) : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.HudLayout }:
                    return skinnedComponent is IBmsHudLayoutDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsHudLayoutDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.GaugeBar }:
                    return skinnedComponent ?? createBuiltInFallback(() => new BmsGaugeBar());

                case BmsSkinComponentLookup { Component: BmsSkinComponents.ComboCounter }:
                    return skinnedComponent is ComboCounter ? skinnedComponent : providesBuiltInFallbacks ? new BmsComboCounter() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.ClearLamp }:
                    return skinnedComponent is IBmsClearLampDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsClearLampDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.GaugeHistoryPanel }:
                    return skinnedComponent is IBmsGaugeHistoryPanelDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsGaugeHistoryPanelDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.GaugeHistory }:
                    return skinnedComponent is IBmsGaugeHistoryDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsGaugeHistoryDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.ResultsSummaryPanel }:
                    return skinnedComponent is IBmsResultsSummaryPanelDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsResultsSummaryPanelDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.ResultsSummary }:
                    return skinnedComponent is IBmsResultsSummaryDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsResultsSummaryDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.NoteDistributionPanel }:
                    return skinnedComponent is IBmsNoteDistributionPanelDisplay
                        ? skinnedComponent
                        : providesBuiltInFallbacks ? new DefaultBmsNoteDistributionPanelDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.NoteDistribution }:
                    return skinnedComponent is IBmsNoteDistributionDisplay
                        ? skinnedComponent
                        : providesBuiltInFallbacks ? new DefaultBmsNoteDistributionDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.StaticBackgroundLayer }:
                    return skinnedComponent is IBmsBackgroundLayerDisplay ? skinnedComponent : providesBuiltInFallbacks ? new DefaultBmsBackgroundLayerDisplay() : null;

                case BmsSkinComponentLookup { Component: BmsSkinComponents.BgaPanel }:
                    if (skinnedComponent is IBmsBgaPanelDisplay)
                    {
                        if (skinnedComponent is not IBmsBgaPanelLayoutDisplay)
                            throw new System.InvalidOperationException("bms.layout.bga-display-missing-snapshot-carrier");

                        return skinnedComponent;
                    }

                    return providesBuiltInFallbacks ? new DefaultBmsBgaPanelDisplay() : null;

                case BmsPlayfieldSkinLookup playfieldLookup:
                    return skinnedComponent ?? createBuiltInFallback(() => createDefaultPlayfieldComponent(playfieldLookup));

                case BmsLaneSkinLookup laneLookup:
                    return skinnedComponent ?? createBuiltInFallback(() => createDefaultLaneComponent(laneLookup));

                case BmsNoteSkinLookup
                {
                    Element: BmsNoteSkinElements.Note
                    or BmsNoteSkinElements.LongNoteHead
                    or BmsNoteSkinElements.LongNoteBody
                    or BmsNoteSkinElements.LongNoteTail
                } noteLookup:
                    if (managedPackageNoteCompatibilityProvider != null
                        && noteLookup.LayoutSnapshot == null
                        && noteLookup.MaterialSet == null)
                    {
                        if (managedPackageNoteCompatibilityProvider.ClaimsCompatibilityDeclaration(noteLookup))
                        {
                            GameplaySkinSlotResolution<IBmsResolvedNoteMaterial> resolution = managedPackageNoteCompatibilityProvider.ResolveCompatibility(noteLookup);
                            emitDiagnosticsOnce(resolution.Diagnostics, noteLookup);

                            if (resolution.Result.Kind == SkinSlotResultKind.Provide)
                                return resolution.Result.Value.CreateDrawable();

                            // This detached compatibility declaration has already exhausted the selected package's
                            // BMS/mania candidate chain. Do not run a second direct lookup inside the same source;
                            // returning null advances the legacy aggregate without mixing two resolution results.
                            return null;
                        }
                    }

                    if (skinnedComponent != null)
                        return skinnedComponent;

                    BmsSkinConfigurationLookups exactSourceImageLookup = noteLookup.Element switch
                    {
                        BmsNoteSkinElements.Note => BmsSkinConfigurationLookups.NoteImage,
                        BmsNoteSkinElements.LongNoteHead => BmsSkinConfigurationLookups.HoldNoteHeadImage,
                        BmsNoteSkinElements.LongNoteBody => BmsSkinConfigurationLookups.HoldNoteBodyImage,
                        BmsNoteSkinElements.LongNoteTail => BmsSkinConfigurationLookups.HoldNoteTailImage,
                        _ => throw new System.ArgumentOutOfRangeException(nameof(noteLookup), noteLookup.Element, "Unsupported exact-source BMS note element."),
                    };
                    string? exactSourceImage = Skin.GetBmsSkinConfig<string>(
                        exactSourceImageLookup,
                        noteLookup.Keymode,
                        noteLookup.LaneIndex,
                        noteLookup.IsScratch)?.Value;

                    if (!string.IsNullOrEmpty(exactSourceImage))
                    {
                        var texture = Skin.GetTexture(exactSourceImage);

                        if (texture != null)
                        {
                            return new Sprite
                            {
                                RelativeSizeAxes = Axes.Both,
                                Texture = texture,
                            };
                        }
                    }

                    return createBuiltInFallback(() => createDefaultNoteComponent(noteLookup, allowAggregateTextureOverride: false));

                case BmsNoteSkinLookup noteLookup:
                    return skinnedComponent ?? createBuiltInFallback(() => createDefaultNoteComponent(noteLookup, allowAggregateTextureOverride: true));

                case BmsLaneCoverSkinLookup laneCoverLookup:
                    return skinnedComponent is IBmsLaneCoverDisplay ? skinnedComponent : createBuiltInFallback(() => new DefaultBmsLaneCoverDisplay(laneCoverLookup.Position));

                case GlobalSkinnableContainerLookup containerLookup when containerLookup.Lookup == GlobalSkinnableContainers.MainHUDComponents && containerLookup.Ruleset?.ShortName == BmsRuleset.SHORT_NAME:
                    if (!hasBmsHudLayer(skinnedComponent))
                        return null;

                    // Remove the upstream default combo counter and gameplay leaderboard from the wrapped HUD so they are
                    // not part of the BMS default-skin configuration at all (BMS shows its own combo; OMS is offline-first).
                    stripDefaultHudElements(skinnedComponent);

                    // Lazer now places hit meters in the ruleset HUD. The shared skinnable
                    // container must receive them directly for stage-specific replacement.
                    // BmsHudLayoutPanel supplies the gameplay gauge and combo. A skin
                    // with its own BMS HUD still needs the exact layout carrier below.
                    if (skinnedComponent is DefaultSkinComponentsContainer defaults && defaults.OfType<HitErrorMeter>().Any()
                        && !hasBmsHudLayer(null))
                        return defaults;

                    Drawable gaugeBar = GetDrawableComponent(new BmsSkinComponentLookup(BmsSkinComponents.GaugeBar)) ?? new BmsGaugeBar();
                    ComboCounter comboCounter = (ComboCounter)(GetDrawableComponent(new BmsSkinComponentLookup(BmsSkinComponents.ComboCounter)) ?? new BmsComboCounter());
                    Drawable hudLayout = GetDrawableComponent(new BmsSkinComponentLookup(BmsSkinComponents.HudLayout)) ?? new DefaultBmsHudLayoutDisplay();

                    if (hudLayout is not IBmsHudLayoutDisplay hudLayoutDisplay)
                        throw new System.InvalidOperationException("bms.layout.hud-display-missing-snapshot-carrier");

                    // The carrier resolves the one committed publication from gameplay dependencies in its own BDL.
                    // The transformer remains stateless and cannot become a second snapshot exchange.
                    var carrier = new BmsHudLayoutSnapshotCarrier(hudLayout, hudLayoutDisplay);
                    carrier.SetComponents(skinnedComponent, gaugeBar, comboCounter);
                    return carrier;
            }

            return skinnedComponent;
        }

        private static Drawable? createPublishedNoteComponent(BmsNoteSkinLookup lookup)
        {
            GameplaySkinResolvedMaterialSet materialSet = lookup.MaterialSet!;

            if (!BmsManagedPackageNoteCompatibilityProvider.TryGetDescriptor(lookup.Element, out GameplaySkinSlotDescriptor descriptor))
                throw new System.InvalidOperationException("The published BMS Note/LN lookup uses an unknown catalog slot.");

            BmsGameplayLayoutLane lane = BmsGameplayNoteMaterialTarget.ValidateLookup(lookup);
            GameplaySkinResolvedMaterialTarget target = BmsGameplayNoteMaterialTarget.Create(lookup.LayoutSnapshot!, lane);
            var key = new GameplaySkinResolvedMaterialKey(descriptor, target);

            if (!materialSet.TryGet(key, out GameplaySkinResolvedMaterialEntry? entry))
                throw new System.InvalidOperationException("The committed BMS Note/LN material set is incomplete for its exact layout.");

            if (entry.State == GameplaySkinResolvedMaterialState.Suppress)
                return new BmsSuppressedNoteDrawable(lookup.Element);

            IBmsResolvedNoteMaterial material = entry.GetMaterial<IBmsResolvedNoteMaterial>();

            if (material.Element != lookup.Element || material.FrameCount <= 0)
                throw new System.InvalidOperationException("The committed BMS Note/LN material payload does not match its catalog slot.");

            return material.CreateDrawable();
        }

        // Strips the wrapped global HUD's default combo counter (duplicates the BMS combo) and gameplay leaderboard
        // (offline-first) so neither is ever part of the BMS HUD configuration. NOTE the legacy default combo is
        // `LegacyDefaultComboCounter` (a CompositeDrawable, NOT a ComboCounter) — both are matched. The BMS combo is added
        // separately and is not inside the wrapped HUD, so removing every combo here is safe. Graceful for skins without them.
        private static void stripDefaultHudElements(Drawable? wrappedHud)
        {
            if (wrappedHud is not Container container)
                return;

            foreach (var drawable in container.Children.Where(child => child is ComboCounter or LegacyDefaultComboCounter or DrawableGameplayLeaderboard).ToArray())
                container.Remove(drawable, true);
        }

        private bool hasBmsHudLayer(Drawable? wrappedHud)
            => wrappedHud != null
               || providesBuiltInFallbacks
               || Skin.GetDrawableComponent(new BmsSkinComponentLookup(BmsSkinComponents.HudLayout)) is IBmsHudLayoutDisplay
               || Skin.GetDrawableComponent(new BmsSkinComponentLookup(BmsSkinComponents.GaugeBar)) != null
               || Skin.GetDrawableComponent(new BmsSkinComponentLookup(BmsSkinComponents.ComboCounter)) is ComboCounter;

        private Drawable? createBuiltInFallback(System.Func<Drawable> createDrawable)
            => providesBuiltInFallbacks ? createDrawable() : null;

        private void emitDiagnosticsOnce(IReadOnlyList<GameplaySkinSlotDiagnostic> diagnostics, BmsNoteSkinLookup lookup)
        {
            foreach (GameplaySkinSlotDiagnostic diagnostic in diagnostics)
            {
                string context = $"{lookup.Keymode}:{lookup.LaneIndex}:{lookup.IsScratch}";
                string key = $"{diagnostic.Code}:{diagnostic.SlotId}:{diagnostic.ProviderName}:{context}";

                if (!emittedGameplaySkinDiagnostics.TryAdd(key, 0))
                    continue;

                Logger.Log(
                    $"Gameplay skin component fallback: code={diagnostic.Code}; slot={diagnostic.SlotId ?? "unknown"}; provider={diagnostic.ProviderName}; context={context}.",
                    LoggingTarget.Runtime,
                    LogLevel.Verbose);
            }
        }

        private static Drawable createDefaultPlayfieldComponent(BmsPlayfieldSkinLookup lookup)
            => lookup.Element switch
            {
                BmsPlayfieldSkinElements.Backdrop => new DefaultBmsPlayfieldBackdropDisplay(lookup.Keymode),
                BmsPlayfieldSkinElements.Baseplate => new DefaultBmsPlayfieldBaseplateDisplay(lookup.Keymode),
                _ => new Box
                {
                    RelativeSizeAxes = Axes.Both,
                }
            };

        private static Drawable createDefaultLaneComponent(BmsLaneSkinLookup lookup)
            => lookup.Element switch
            {
                BmsLaneSkinElements.Background => new DefaultBmsLaneBackgroundDisplay(lookup.LaneIndex, lookup.IsScratch, lookup.Keymode),
                BmsLaneSkinElements.Divider => new DefaultBmsLaneDividerDisplay(lookup.LaneIndex, lookup.IsScratch, lookup.Keymode),
                BmsLaneSkinElements.HitTarget when lookup.LayoutProfile != null => new DefaultBmsHitTargetDisplay(
                    lookup.IsScratch,
                    lookup.Keymode,
                    lookup.LayoutProfile,
                    lookup.LayoutSnapshot),
                // A detached component lookup has no exact gameplay snapshot. Disable the layout-bearing fallback
                // instead of inventing a default profile; the owning BmsHitTarget supplies its protected exact fallback.
                BmsLaneSkinElements.HitTarget => new Box { RelativeSizeAxes = Axes.Both },
                BmsLaneSkinElements.BarLine => new DefaultBmsBarLineDisplay(lookup.IsMajorBarLine, lookup.Keymode),
                _ => new Box
                {
                    RelativeSizeAxes = Axes.Both,
                }
            };

        private static Drawable createDefaultNoteComponent(BmsNoteSkinLookup lookup, bool allowAggregateTextureOverride)
            => lookup.Element switch
            {
                BmsNoteSkinElements.Note => new DefaultBmsNoteDisplay(lookup.LaneIndex, lookup.IsScratch, lookup.Keymode, allowAggregateTextureOverride),
                BmsNoteSkinElements.LongNoteHead => new DefaultBmsLongNoteHeadDisplay(lookup.LaneIndex, lookup.IsScratch, lookup.Keymode, allowAggregateTextureOverride),
                BmsNoteSkinElements.LongNoteBody => new DefaultBmsLongNoteBodyDisplay(
                    lookup.LaneIndex,
                    lookup.IsScratch,
                    lookup.Keymode,
                    allowAggregateResourceAndGeometryOverride: allowAggregateTextureOverride),
                BmsNoteSkinElements.LongNoteTail => new DefaultBmsLongNoteTailDisplay(lookup.LaneIndex, lookup.IsScratch, lookup.Keymode, allowAggregateTextureOverride),
                _ => new Box
                {
                    RelativeSizeAxes = Axes.Both,
                }
            };
    }
}
