// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Difficulty;
using osu.Game.Rulesets.Bms.Skinning;
using osu.Game.Rulesets.Bms.UI;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Rulesets.Bms.Tests
{
    [TestFixture]
    public class BmsGameplayLayoutSolverTest
    {
        [TestCase(BmsPlayfieldStyle.P1, 71)]
        [TestCase(BmsPlayfieldStyle.P2, 1409)]
        public void TestAuthoredSideInsetPlacesActualSevenKeySnapshotAtReferencePixels(BmsPlayfieldStyle style, float expectedLeft)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot layout = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration
            {
                PlayfieldWidth = 440f / 1920,
                PlayfieldHeight = 728f / 1080,
                PlayfieldSideInset = 71f / 1920,
            });

            Assert.Multiple(() =>
            {
                Assert.That(layout.PlayfieldRect.Left * 1920, Is.EqualTo(expectedLeft).Within(0.001));
                Assert.That(layout.PlayfieldRect.Top * 1080, Is.Zero);
                Assert.That(layout.PlayfieldRect.Width * 1920, Is.EqualTo(440).Within(0.001));
                Assert.That(layout.PlayfieldRect.Height * 1080, Is.EqualTo(728).Within(0.001));
                Assert.That(layout.Profile.HitTargetVerticalOffset, Is.Zero);
                Assert.That(layout.LanesInLogicalOrder.Min(lane => lane.NeutralLane.Rect.Left), Is.EqualTo(layout.PlayfieldRect.Left));
                Assert.That(layout.LanesInLogicalOrder.Max(lane => lane.NeutralLane.Rect.Right), Is.EqualTo(layout.PlayfieldRect.Right).Within(0.00001));
                Assert.That(layout.BgaViewports.All(rect => !rect.Intersects(layout.PlayfieldRect) && !rect.Intersects(layout.GaugeRect)), Is.True);
            });
            assertCompleteAndBounded(layout);
        }

        [TestCase(null)]
        [TestCase(-0.001f)]
        [TestCase(0.501f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TestMissingOrInvalidSideInsetRetainsExistingFivePercentDock(float? inset)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var layout = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration { PlayfieldSideInset = inset });
            Assert.That(layout.PlayfieldRect.Left, Is.EqualTo(0.05f));
            assertCompleteAndBounded(layout);
        }

        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.Center)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.CenterRightScratch)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center)]
        public void TestAuthoredSideInsetDoesNotMoveCenteredOrDoubleDeckLayouts(BmsKeymode keymode, BmsPlayfieldStyle style)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var baseline = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration());
            var authored = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration { PlayfieldSideInset = 0.4f });
            Assert.Multiple(() =>
            {
                Assert.That(authored.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
                Assert.That(authored.KeyAreaRect, Is.EqualTo(baseline.KeyAreaRect));
                Assert.That(authored.GaugeRect, Is.EqualTo(baseline.GaugeRect));
                Assert.That(authored.BgaViewports, Is.EqualTo(baseline.BgaViewports));
                Assert.That(authored.LanesInLogicalOrder.Select(lane => lane.Action), Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.Action)));
                Assert.That(authored.Profile.HitTargetVerticalOffset, Is.Zero);
            });
        }

        [TestCase(BmsPlayfieldStyle.P1, 16f / 9)]
        [TestCase(BmsPlayfieldStyle.P2, 16f / 9)]
        [TestCase(BmsPlayfieldStyle.P1, 4f / 3)]
        [TestCase(BmsPlayfieldStyle.P2, 4f / 3)]
        public void TestAuthoredSideInsetClampsToAvailableSpaceForWidePlayfields(BmsPlayfieldStyle style, float aspect)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var bounds = GameplaySkinLayoutRect.Create(0, 0, 1, 1);
            var layout = provider.PublishForTesting(style,
                new BmsGameplayLayoutConfiguration { PlayfieldWidth = 0.95f, PlayfieldSideInset = 0.4f },
                new BmsGameplayLayoutEnvironment(bounds, bounds, aspect, 1));
            Assert.That(layout.PlayfieldRect.Left, Is.EqualTo((1 - layout.PlayfieldRect.Width) / 2).Within(0.00001));
            assertCompleteAndBounded(layout);
        }

        [TestCase(BmsPlayfieldStyle.P1)]
        [TestCase(BmsPlayfieldStyle.P2)]
        public void TestLaneSidePaddingPlacesExactReferenceNotesInsideUnchangedOuterStage(BmsPlayfieldStyle style)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var layout = provider.PublishForTesting(style, referenceLaneGeometry(4f / 440));
            float[] starts = style == BmsPlayfieldStyle.P1
                ? [75, 167, 221, 263, 317, 359, 413, 455]
                : [1755, 1413, 1467, 1509, 1563, 1605, 1659, 1701];
            float[] widths = [90, 52, 40, 52, 40, 52, 40, 52];
            Assert.That(layout.PlayfieldRect.Width * 1920, Is.EqualTo(440).Within(0.001));
            GameplaySkinLayoutRect groupRect = layout.Neutral.GroupsInLogicalOrder.Single().Rect;
            Assert.That(groupRect.Left, Is.EqualTo(layout.PlayfieldRect.Left).Within(0.000001));
            Assert.That(groupRect.Top, Is.EqualTo(layout.PlayfieldRect.Top).Within(0.000001));
            Assert.That(groupRect.Width, Is.EqualTo(layout.PlayfieldRect.Width).Within(0.000001));
            Assert.That(groupRect.Height, Is.EqualTo(layout.PlayfieldRect.Height).Within(0.000001));

            foreach (BmsGameplayLayoutLane lane in layout.LanesInLogicalOrder)
            {
                Assert.That(lane.NeutralLane.Rect.Left * 1920, Is.EqualTo(starts[lane.LogicalIndex]).Within(0.001));
                Assert.That(lane.NeutralLane.Rect.Width * 1920, Is.EqualTo(widths[lane.LogicalIndex]).Within(0.001));
                Assert.That(lane.NeutralLane.Rect.Top, Is.Zero);
                Assert.That(lane.NeutralLane.Rect.Height * 1080, Is.EqualTo(728).Within(0.001));
            }
            assertCompleteAndBounded(layout);
        }

        [TestCase(null)]
        [TestCase(0f)]
        [TestCase(-0.001f)]
        [TestCase(0.251f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TestMissingOrInvalidLaneSidePaddingKeepsExistingLaneEdges(float? padding)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var baseline = provider.PublishForTesting(BmsPlayfieldStyle.P1, referenceLaneGeometry(null));
            var authored = provider.PublishForTesting(BmsPlayfieldStyle.P1, referenceLaneGeometry(padding));
            Assert.That(authored.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
            Assert.That(authored.LanesInLogicalOrder.Select(lane => lane.NeutralLane.Rect),
                Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.NeutralLane.Rect)));
            bool invalid = padding.HasValue && (!float.IsFinite(padding.Value) || padding.Value < 0 || padding.Value > 0.25f);
            Assert.That(authored.Neutral.Diagnostics.Any(diagnostic => diagnostic.Code == "bms.layout.invalid-lane-side-padding"), Is.EqualTo(invalid));
        }

        [Test]
        public void TestDoubleDeckPaddingIsIndependentInsideEachUnchangedStage()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key14K));
            var baseline = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration());
            var padded = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration { LaneSidePadding = 0.02f });
            Assert.Multiple(() =>
            {
                Assert.That(padded.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
                Assert.That(padded.Neutral.GroupsInLogicalOrder.Select(group => group.Rect), Is.EqualTo(baseline.Neutral.GroupsInLogicalOrder.Select(group => group.Rect)));
                Assert.That(padded.BgaViewports, Is.EqualTo(baseline.BgaViewports));
                Assert.That(padded.GaugeRect, Is.EqualTo(baseline.GaugeRect));
                Assert.That(padded.LanesInLogicalOrder.Select(lane => lane.Action), Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.Action)));
                Assert.That(padded.Profile.HitTargetVerticalOffset, Is.Zero);
            });

            foreach (GameplaySkinLayoutGroup group in padded.Neutral.GroupsInLogicalOrder)
            {
                var lanes = group.TopologyGroup.LanesInLogicalOrder.Select(lane => padded.GetLane(lane.Identity.Id)).ToArray();
                Assert.That(lanes.Min(lane => lane.NeutralLane.Rect.Left), Is.EqualTo(group.Rect.Left + group.Rect.Width * 0.02f).Within(0.00001));
                Assert.That(lanes.Max(lane => lane.NeutralLane.Rect.Right), Is.EqualTo(group.Rect.Right - group.Rect.Width * 0.02f).Within(0.00001));
                Assert.That(lanes.Select(lane => lane.NeutralLane.Rect.Top), Is.All.EqualTo(group.Rect.Top));
                Assert.That(lanes.Select(lane => lane.NeutralLane.Rect.Height), Is.All.EqualTo(group.Rect.Height));
            }
            assertCompleteAndBounded(padded);
        }

        [Test]
        public void TestAuthoredDualStageGapPlacesBothReferenceDecksAndNotes()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key14K));
            var layout = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration
            {
                PlayfieldWidth = 1010f / 1920,
                PlayfieldHeight = 728f / 1080,
                DualStageGap = 130f / 1010,
                LaneSidePadding = 4f / 440,
                NormalLaneRelativeWidth = 1,
                BlackLaneRelativeWidth = 40f / 52,
                ScratchLaneRelativeWidth = 90f / 52,
                NormalLaneRelativeSpacing = 2f / 52,
                ScratchLaneRelativeSpacing = 2f / 52,
            });
            float[] starts = [459, 551, 605, 647, 701, 743, 797, 839, 1029, 1083, 1125, 1179, 1221, 1275, 1317, 1371];
            float[] widths = [90, 52, 40, 52, 40, 52, 40, 52, 52, 40, 52, 40, 52, 40, 52, 90];
            Assert.That(layout.PlayfieldRect.Left * 1920, Is.EqualTo(455).Within(0.001));
            Assert.That(layout.Neutral.GroupsInLogicalOrder.Select(group => group.Rect.Width * 1920), Is.All.EqualTo(440).Within(0.001));
            Assert.That((layout.Neutral.GroupsInLogicalOrder[1].Rect.Left - layout.Neutral.GroupsInLogicalOrder[0].Rect.Right) * 1920,
                Is.EqualTo(130).Within(0.001));
            foreach (BmsGameplayLayoutLane lane in layout.LanesInLogicalOrder)
            {
                Assert.That(lane.NeutralLane.Rect.Left * 1920, Is.EqualTo(starts[lane.LogicalIndex]).Within(0.001));
                Assert.That(lane.NeutralLane.Rect.Width * 1920, Is.EqualTo(widths[lane.LogicalIndex]).Within(0.001));
                Assert.That(lane.NeutralLane.Rect.Height * 1080, Is.EqualTo(728).Within(0.001));
            }
            Assert.That(layout.Profile.HitTargetVerticalOffset, Is.Zero);
            assertCompleteAndBounded(layout);
        }

        [TestCase(null)]
        [TestCase(-0.001f)]
        [TestCase(0.501f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void TestMissingOrInvalidDualStageGapRetainsExistingDoubleDeckGeometry(float? gap)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key14K));
            var baseline = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration());
            var authored = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration { DualStageGap = gap });
            Assert.That(authored.LanesInLogicalOrder.Select(lane => lane.NeutralLane.Rect),
                Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.NeutralLane.Rect)));
            Assert.That(authored.Neutral.GroupsInLogicalOrder.Select(group => group.Rect),
                Is.EqualTo(baseline.Neutral.GroupsInLogicalOrder.Select(group => group.Rect)));
            Assert.That(authored.Neutral.Diagnostics.Any(diagnostic => diagnostic.Code == "bms.layout.invalid-dual-stage-gap"), Is.EqualTo(gap.HasValue));
        }

        [Test]
        public void TestDualStageGapDoesNotMoveSingleDeckNotes()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var baseline = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration());
            var authored = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration { DualStageGap = 0.13f });
            Assert.That(authored.LanesInLogicalOrder.Select(lane => lane.NeutralLane.Rect),
                Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.NeutralLane.Rect)));
        }

        private static BmsGameplayLayoutConfiguration referenceLaneGeometry(float? padding) => new()
        {
            PlayfieldWidth = 440f / 1920,
            PlayfieldHeight = 728f / 1080,
            PlayfieldSideInset = 71f / 1920,
            LaneSidePadding = padding,
            NormalLaneRelativeWidth = 1,
            BlackLaneRelativeWidth = 40f / 52,
            ScratchLaneRelativeWidth = 90f / 52,
            NormalLaneRelativeSpacing = 2f / 52,
            ScratchLaneRelativeSpacing = 2f / 52,
        };

        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.P1, new[] { 2, 4 })]
        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.P2, new[] { 2, 4 })]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1, new[] { 2, 4, 6 })]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P2, new[] { 2, 4, 6 })]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, new[] { 2, 4, 6, 9, 11, 13 })]
        [TestCase(BmsKeymode.Key9K_Bms, BmsPlayfieldStyle.Center, new int[] { })]
        [TestCase(BmsKeymode.Key9K_Pms, BmsPlayfieldStyle.Center, new int[] { })]
        public void TestBlackWidthUsesPhysicalKeysWithoutChangingVerticalGeometry(BmsKeymode keymode, BmsPlayfieldStyle style, int[] blackKeys)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var baseline = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration());
            var layout = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration { BlackLaneRelativeWidth = 7f / 9f });
            foreach (BmsLaneLayout.Lane lane in layout.LaneLayout.Lanes)
            {
                float expected = lane.IsScratch ? 1.5f : blackKeys.Contains(lane.LaneIndex) ? 7f / 9f : 1f;
                Assert.That(lane.RelativeWidth, Is.EqualTo(expected).Within(0.000001), $"Canonical lane {lane.LaneIndex}");
            }
            Assert.That(layout.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
            Assert.That(layout.HitTargetRect, Is.EqualTo(baseline.HitTargetRect));
            Assert.That(layout.LaneCoverRect, Is.EqualTo(baseline.LaneCoverRect));
            Assert.That(layout.Profile.HitTargetVerticalOffset, Is.EqualTo(baseline.Profile.HitTargetVerticalOffset));
            Assert.That(layout.LanesInLogicalOrder.Select(lane => lane.Action), Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.Action)));
            assertCompleteAndBounded(layout);
        }

        [TestCase(null)]
        [TestCase(0.24f)]
        [TestCase(4.01f)]
        [TestCase(float.NaN)]
        public void TestMissingOrInvalidBlackWidthUsesResolvedNormalWidth(float? width)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var layout = provider.PublishForTesting(BmsPlayfieldStyle.P2,
                new BmsGameplayLayoutConfiguration { NormalLaneRelativeWidth = 1.25f, BlackLaneRelativeWidth = width });
            Assert.That(layout.LaneLayout.Lanes.Where(lane => !lane.IsScratch).Select(lane => lane.RelativeWidth), Is.All.EqualTo(1.25f));
        }

        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.P1)]
        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.P2)]
        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.Center)]
        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.CenterRightScratch)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P2)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.Center)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.CenterRightScratch)]
        [TestCase(BmsKeymode.Key9K_Bms, BmsPlayfieldStyle.Center)]
        [TestCase(BmsKeymode.Key9K_Pms, BmsPlayfieldStyle.Center)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center)]
        public void TestCanonicalMatrixProducesOneCompleteSnapshot(BmsKeymode keymode, BmsPlayfieldStyle style)
        {
            BmsBeatmap beatmap = createBeatmap(keymode);
            var provider = new BmsGameplayLayoutProvider(beatmap);
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration());

            Assert.Multiple(() =>
            {
                Assert.That(snapshot.Keymode, Is.EqualTo(keymode));
                Assert.That(snapshot.Style, Is.EqualTo(style.GetAppliedStyle(keymode)));
                Assert.That(snapshot.LanesInLogicalOrder, Has.Count.EqualTo(BmsRuleset.GetLaneCount(keymode)));
                Assert.That(snapshot.Neutral.LanesInLogicalOrder.Select(lane => lane.TopologyEntry.GlobalLogicalIndex), Is.EqualTo(Enumerable.Range(0, BmsRuleset.GetLaneCount(keymode))));
                Assert.That(snapshot.Neutral.LanesInLogicalOrder.Select(lane => lane.TopologyEntry.GlobalVisualIndex), Is.EquivalentTo(Enumerable.Range(0, BmsRuleset.GetLaneCount(keymode))));
                Assert.That(snapshot.Neutral.Surfaces.Select(surface => surface.Id), Does.Contain(BmsGameplayLayoutSurfaceIds.Playfield));
                Assert.That(snapshot.Neutral.Surfaces.Select(surface => surface.Id), Does.Contain(BmsGameplayLayoutSurfaceIds.Gauge));
                Assert.That(snapshot.Neutral.Surfaces.Select(surface => surface.Id), Does.Contain(BmsGameplayLayoutSurfaceIds.Combo));
                Assert.That(snapshot.Neutral.Surfaces.Select(surface => surface.Id), Does.Contain(BmsGameplayLayoutSurfaceIds.Judgement));
                Assert.That(snapshot.BgaViewports, Is.Not.Empty);
                Assert.That(snapshot.LanesInLogicalOrder.Select(lane => lane.LaneId.Value), Is.Unique);
                Assert.That(snapshot.KeymodeResolution, Is.SameAs(beatmap.BmsInfo.KeymodeResolution));
                Assert.That(snapshot.KeymodeDiagnostic, Does.StartWith("bms.keymode."));
            });

            assertCompleteAndBounded(snapshot);
        }

        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1, 1.7777778f)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P2, 1.7777778f)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.Center, 1.3333333f)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, 1.7777778f)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, 1f)]
        public void TestScratchKeyExpansionPreservesLanesAndStaysOutsideKeysAndBga(BmsKeymode keymode, BmsPlayfieldStyle style, float aspect)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var environment = new BmsGameplayLayoutEnvironment(
                GameplaySkinLayoutRect.Create(0, 0, 1, 1), GameplaySkinLayoutRect.Create(0.02f, 0.03f, 0.96f, 0.94f), aspect, 1);
            BmsGameplayLayoutSnapshot baseline = provider.PublishForTesting(style, configuration(1), environment);
            BmsGameplayLayoutSnapshot expanded = provider.PublishForTesting(style, configuration(4), environment);
            Assert.That(expanded.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
            Assert.That(expanded.HitTargetRect, Is.EqualTo(baseline.HitTargetRect));
            Assert.That(expanded.BgaViewports, Is.EqualTo(baseline.BgaViewports));
            foreach (BmsGameplayLayoutLane lane in expanded.LanesInLogicalOrder)
            {
                BmsGameplayLayoutLane previous = baseline.GetLane(lane.LaneId);
                Assert.That(lane.NeutralLane.Rect, Is.EqualTo(previous.NeutralLane.Rect));
                Assert.That(lane.Action, Is.EqualTo(previous.Action));
                Assert.That(environment.SafeBounds.Contains(lane.KeyVisualRect), Is.True);
                Assert.That(expanded.BgaViewports.All(bga => !bga.Intersects(lane.KeyVisualRect)), Is.True);
                if (!lane.IsScratch)
                {
                    Assert.That(lane.KeyVisualRect, Is.EqualTo(previous.KeyVisualRect));
                    continue;
                }
                Assert.That(lane.KeyVisualRect.Width, Is.GreaterThan(previous.KeyVisualRect.Width));
                Assert.That(lane.KeyVisualRect.Width, Is.LessThanOrEqualTo(previous.KeyVisualRect.Width * 4 + 0.00001f));
                Assert.That(expanded.LanesInLogicalOrder.Where(other => !other.IsScratch).All(other => !other.KeyVisualRect.Intersects(lane.KeyVisualRect)), Is.True);
                var group = expanded.Neutral.GetGroup(lane.NeutralLane.TopologyEntry.Identity.Group.Id).Rect;
                bool left = lane.NeutralLane.Rect.Left < group.Left + group.Width / 2;
                Assert.That(left ? lane.KeyVisualRect.Right : lane.KeyVisualRect.Left,
                    Is.EqualTo(left ? previous.KeyVisualRect.Right : previous.KeyVisualRect.Left).Within(0.00001f));
            }

            BmsGameplayLayoutConfiguration configuration(float width) => new()
            {
                PlayfieldWidth = keymode == BmsKeymode.Key14K ? 0.5f : 0.25f,
                PlayfieldHeight = 0.70f,
                KeyAreaHeight = 0.12f,
                ScratchKeyWidth = width,
            };
        }

        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1, 1.7777778f, 0.25f)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P2, 1.7777778f, 0.25f)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.Center, 1.3333333f, 0.25f)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, 1.7777778f, 0.5f)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, 1f, 0.9f)]
        public void TestAuthoredInformationRegionsAvoidPlayingAndVideoSurfaces(BmsKeymode keymode, BmsPlayfieldStyle style, float aspect, float width)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var environment = new BmsGameplayLayoutEnvironment(
                GameplaySkinLayoutRect.Create(0, 0, 1, 1), GameplaySkinLayoutRect.Create(0.02f, 0.03f, 0.96f, 0.94f), aspect, 1);
            BmsGameplayLayoutSnapshot layout = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration
            {
                PlayfieldWidth = width,
                PlayfieldHeight = 0.70f,
                KeyAreaHeight = 0.12f,
                GaugeHeight = 0.07f,
                BgaWidth = 0.60f,
                BgaHeight = 0.76f,
                BgaVerticalPosition = 0.45f,
                BgaInformationHeight = 0.18f,
            }, environment);
            GameplaySkinLayoutSurface[] information = [.. layout.Neutral.Surfaces.Where(surface => surface.Id.StartsWith("information.", StringComparison.Ordinal))];
            Assert.That(information, Has.Length.EqualTo(4));
            foreach (GameplaySkinLayoutSurface surface in information)
            {
                Assert.That(environment.SafeBounds.Contains(surface.Rect), Is.True, surface.Id);
                Assert.That(surface.Rect.Intersects(layout.PlayfieldRect), Is.False, surface.Id);
                Assert.That(surface.Rect.Intersects(layout.KeyAreaRect), Is.False, surface.Id);
                Assert.That(surface.Rect.Intersects(layout.GaugeRect), Is.False, surface.Id);
                Assert.That(layout.BgaViewports.Any(bga => bga.Intersects(surface.Rect)), Is.False, surface.Id);
                Assert.That(information.Where(other => other != surface).Any(other => other.Rect.Intersects(surface.Rect)), Is.False, surface.Id);
            }
            Assert.That(information.Single(surface => surface.Id == "information.song").Rect.Bottom,
                Is.EqualTo(layout.BgaViewports[0].Top).Within(0.00001f));
            Assert.That(information.Single(surface => surface.Id == "information.player").Rect.Width,
                Is.EqualTo(layout.PlayfieldRect.Width));
        }

        [TestCase(null)]
        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(0.31f)]
        [TestCase(float.NaN)]
        public void TestUnrequestedInformationDoesNotChangeExistingLayout(float? informationHeight)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot baseline = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration());
            BmsGameplayLayoutSnapshot actual = provider.PublishForTesting(BmsPlayfieldStyle.P1,
                new BmsGameplayLayoutConfiguration { BgaInformationHeight = informationHeight });
            Assert.That(actual.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
            Assert.That(actual.BgaViewports, Is.EqualTo(baseline.BgaViewports));
            Assert.That(actual.Neutral.Surfaces.Any(surface => surface.Id.StartsWith("information.", StringComparison.Ordinal)), Is.False);
        }

        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.P1, 4f / 3f, false)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1, 16f / 9f, false)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P2, 16f / 9f, true)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.CenterRightScratch, 4f / 3f, true)]
        [TestCase(BmsKeymode.Key9K_Pms, BmsPlayfieldStyle.Center, 4f / 3f, false)]
        public void TestSidePanelJoinsBgaAndInformationBesideTheDeck(BmsKeymode keymode, BmsPlayfieldStyle style, float aspect, bool left)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var environment = new BmsGameplayLayoutEnvironment(
                GameplaySkinLayoutRect.Create(0, 0, 1, 1), GameplaySkinLayoutRect.Create(0.02f, 0.03f, 0.96f, 0.94f), aspect, 1.25f);
            var layout = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration
            {
                PlayfieldWidth = 0.25f,
                BgaSidePanel = true,
                BgaWidth = 1,
                BgaHeight = 0.76f,
                BgaInformationHeight = 0.18f,
            }, environment);

            var viewport = layout.BgaViewports.Single();
            var song = layout.Neutral.GetSurface("information.song").Rect;
            var footer = GameplaySkinLayoutRect.Union(new[] { layout.Neutral.GetSurface("information.judgements").Rect, layout.Neutral.GetSurface("information.tempo").Rect });
            float innerGap = left ? layout.PlayfieldRect.Left - viewport.Right : viewport.Left - layout.PlayfieldRect.Right;
            float outerGap = left ? viewport.Left - environment.SafeBounds.Left : environment.SafeBounds.Right - viewport.Right;

            Assert.Multiple(() =>
            {
                Assert.That(innerGap, Is.GreaterThan(0).And.LessThan(0.01f));
                Assert.That(outerGap, Is.EqualTo(innerGap).Within(0.00001f));
                Assert.That(song.Left, Is.EqualTo(viewport.Left).Within(0.00001f));
                Assert.That(song.Right, Is.EqualTo(viewport.Right).Within(0.00001f));
                Assert.That(song.Bottom, Is.EqualTo(viewport.Top).Within(0.00001f));
                Assert.That(footer.Left, Is.EqualTo(viewport.Left).Within(0.00001f));
                Assert.That(footer.Right, Is.EqualTo(viewport.Right).Within(0.00001f));
                Assert.That(footer.Top, Is.EqualTo(viewport.Bottom).Within(0.00001f));
                Assert.That(layout.BgaViewportScaleModes.Single(), Is.EqualTo(GameplaySkinBgaScaleMode.Fit));
            });
        }

        [TestCase(null)]
        [TestCase(0f)]
        [TestCase(5f)]
        [TestCase(float.NaN)]
        public void TestMissingOrInvalidScratchKeyWidthRetainsExistingSize(float? width)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.P1,
                new BmsGameplayLayoutConfiguration { KeyAreaHeight = 0.12f, ScratchKeyWidth = width });
            Assert.That(snapshot.LanesInLogicalOrder.All(lane => Math.Abs(lane.KeyVisualRect.Width - lane.NeutralLane.Rect.Width) < 0.00001f), Is.True);
            BmsGameplayLayoutSnapshot legacy = provider.PublishForTesting(BmsPlayfieldStyle.P1,
                new BmsGameplayLayoutConfiguration { ScratchKeyWidth = 4 });
            Assert.That(legacy.KeyAreaRect, Is.EqualTo(legacy.HitTargetRect));
            Assert.That(legacy.LanesInLogicalOrder.All(lane => Math.Abs(lane.KeyVisualRect.Width - lane.NeutralLane.Rect.Width) < 0.00001f), Is.True);
        }

        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1, 1.7777778f)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P2, 1.7777778f)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, 1f)]
        public void TestAuthoredGaugeReservesItsFullHeightAcrossLayouts(BmsKeymode keymode, BmsPlayfieldStyle style, float aspect)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var environment = new BmsGameplayLayoutEnvironment(
                GameplaySkinLayoutRect.Create(0, 0, 1, 1), GameplaySkinLayoutRect.Create(0, 0, 1, 1), aspect, 1);
            var layout = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration
            {
                PlayfieldWidth = keymode == BmsKeymode.Key14K ? 0.8f : 0.25f,
                PlayfieldHeight = 0.70f,
                KeyAreaHeight = 0.12f,
                GaugeHeight = 0.07f,
            }, environment);
            Assert.That(layout.GaugeRect.Height, Is.EqualTo(0.07f).Within(0.00001f));
            Assert.That(layout.KeyAreaRect.Bottom, Is.LessThanOrEqualTo(layout.GaugeRect.Top));
            Assert.That(layout.GaugeRect.Bottom, Is.LessThanOrEqualTo(layout.HudRect.Top));
            Assert.That(layout.BgaViewports.All(rect => !rect.Intersects(layout.GaugeRect)), Is.True);
            if (keymode == BmsKeymode.Key7K)
                Assert.That(layout.PlayfieldRect.Height, Is.EqualTo(0.70f));
            assertCompleteAndBounded(layout);
        }

        [TestCase(null, 0.036f)]
        [TestCase(0.019f, 0.036f)]
        [TestCase(0.121f, 0.036f)]
        [TestCase(float.NaN, 0.036f)]
        [TestCase(0.12f, 0.12f)]
        public void TestGaugeHeightDefaultAndAuthorMaximum(float? height, float expected)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var layout = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration { GaugeHeight = height });
            Assert.That(layout.GaugeRect.Height, Is.EqualTo(expected).Within(0.00001f));
            assertCompleteAndBounded(layout);
        }

        [Test]
        public void TestDpiDoesNotReduceAuthoredGaugeToOldCap()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            var environment = new BmsGameplayLayoutEnvironment(
                GameplaySkinLayoutRect.Create(0, 0, 1, 1), GameplaySkinLayoutRect.Create(0, 0, 1, 1), 16f / 9, 2);
            var layout = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration { GaugeHeight = 0.12f }, environment);
            Assert.That(layout.GaugeRect.Height, Is.EqualTo(0.12f).Within(0.00001f));
            assertCompleteAndBounded(layout);
        }

        [TestCase(BmsPlayfieldStyle.P1)]
        [TestCase(BmsPlayfieldStyle.P2)]
        public void TestSeparateKeysReserveSpaceWithoutMovingJudgementOrChangingLaneOrder(BmsPlayfieldStyle style)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot baseline = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration { PlayfieldHeight = 0.70f });
            BmsGameplayLayoutSnapshot layout = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration
            {
                PlayfieldHeight = 0.70f,
                KeyAreaHeight = 0.12f,
            });
            Assert.That(layout.PlayfieldRect, Is.EqualTo(baseline.PlayfieldRect));
            Assert.That(layout.JudgementLineRect, Is.EqualTo(baseline.JudgementLineRect));
            Assert.That(layout.HitTargetRect, Is.EqualTo(baseline.HitTargetRect));
            Assert.That(layout.LanesInLogicalOrder.Select(lane => lane.LaneId), Is.EqualTo(baseline.LanesInLogicalOrder.Select(lane => lane.LaneId)));
            Assert.That(layout.KeyAreaRect.Top, Is.EqualTo(layout.PlayfieldRect.Bottom));
            Assert.That(layout.KeyAreaRect.Bottom, Is.LessThanOrEqualTo(layout.GaugeRect.Top));
            Assert.That(layout.GaugeRect.Bottom, Is.LessThanOrEqualTo(layout.HudRect.Top));
            Assert.That(layout.BgaViewports.All(rect => !rect.Intersects(layout.KeyAreaRect)), Is.True);
            Assert.That(baseline.KeyAreaRect, Is.EqualTo(baseline.HitTargetRect), "Old packages retain their existing key visual position.");
        }

        [TestCase(BmsPlayfieldStyle.P1)]
        [TestCase(BmsPlayfieldStyle.P2)]
        public void TestAuthoredBgaUsesLargeSideAreaWithoutCoveringPlayfield(BmsPlayfieldStyle style)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot baseline = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration());
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(style, new BmsGameplayLayoutConfiguration
            {
                PlayfieldWidth = 0.25f,
                PlayfieldHeight = 0.72f,
                BgaWidth = 0.62f,
                BgaHeight = 0.78f,
                BgaVerticalPosition = 0.5f,
            });
            GameplaySkinLayoutRect viewport = snapshot.BgaViewports.Single();
            Assert.Multiple(() =>
            {
                Assert.That(viewport.Width, Is.GreaterThan(baseline.BgaViewports.Single().Width));
                Assert.That(viewport.Height, Is.LessThanOrEqualTo(0.78f));
                Assert.That(viewport.Width * snapshot.Context.AspectRatio / viewport.Height, Is.EqualTo(4f / 3f).Within(0.0001f));
                Assert.That(viewport.Top, Is.EqualTo((0.92f - viewport.Height) / 2).Within(0.0001f));
                Assert.That(style == BmsPlayfieldStyle.P1 ? viewport.Left >= snapshot.PlayfieldRect.Right : viewport.Right <= snapshot.PlayfieldRect.Left, Is.True);
            });
            GameplaySkinLayoutRect hud = snapshot.Neutral.Surfaces.Single(surface => surface.Id == BmsGameplayLayoutSurfaceIds.Hud).Rect;
            Assert.That(hud.Top, Is.EqualTo(0.92f).Within(0.0001f));
            Assert.That(hud.Intersects(snapshot.PlayfieldRect), Is.False);
            Assert.That(hud.Intersects(snapshot.GaugeRect), Is.False);
            Assert.That(hud.Intersects(viewport), Is.False);
            assertCompleteAndBounded(snapshot);
        }

        [TestCase(BmsKeymode.Key7K, 0.62f)]
        [TestCase(BmsKeymode.Key14K, 0.62f)]
        [TestCase(BmsKeymode.Key14K, 16f / 9f)]
        public void TestAuthoredBgaRemainsBoundedOnNarrowAndDualDeckLayouts(BmsKeymode keymode, float aspect)
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(keymode));
            var environment = new BmsGameplayLayoutEnvironment(GameplaySkinLayoutRect.Create(0, 0, 1, 1), GameplaySkinLayoutRect.Create(0, 0, 1, 1), aspect, 1);
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration
            {
                BgaWidth = 1,
                BgaHeight = 1,
                BgaVerticalPosition = 1,
            }, environment);
            assertCompleteAndBounded(snapshot);
            foreach (GameplaySkinLayoutRect viewport in snapshot.BgaViewports)
            {
                Assert.That(viewport.Intersects(snapshot.PlayfieldRect), Is.False);
                Assert.That(viewport.Intersects(snapshot.GaugeRect), Is.False);
                Assert.That(viewport.Width * aspect / viewport.Height, Is.EqualTo(4f / 3f).Within(0.0001f));
            }
        }

        [Test]
        public void TestInvalidBgaFieldsRetainDefaultViewportAndReportEachField()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot baseline = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration());
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration
            {
                BgaWidth = float.NaN,
                BgaHeight = 2,
                BgaVerticalPosition = -1,
            });
            Assert.That(snapshot.BgaViewports, Is.EqualTo(baseline.BgaViewports));
            Assert.That(snapshot.Neutral.Diagnostics.Select(diagnostic => diagnostic.Code), Is.EquivalentTo(new[]
            {
                "bms.layout.invalid-bga-width", "bms.layout.invalid-bga-height", "bms.layout.invalid-bga-vertical-position",
            }));
        }

        [Test]
        public void TestFourteenKeyDeckScratchGapAndBgaMatrix()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key14K));
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration());
            GameplaySkinLayoutGroup first = snapshot.Neutral.GroupsInLogicalOrder[0];
            GameplaySkinLayoutGroup second = snapshot.Neutral.GroupsInLogicalOrder[1];

            Assert.Multiple(() =>
            {
                Assert.That(snapshot.Neutral.GroupsInLogicalOrder, Has.Count.EqualTo(2));
                Assert.That(first.TopologyGroup.LanesInLogicalOrder, Has.Count.EqualTo(8));
                Assert.That(second.TopologyGroup.LanesInLogicalOrder, Has.Count.EqualTo(8));
                Assert.That(snapshot.GetLaneByLogicalIndex(0).LaneId.Value, Is.EqualTo("bms.lane.scratch-1"));
                Assert.That(snapshot.GetLaneByLogicalIndex(15).LaneId.Value, Is.EqualTo("bms.lane.scratch-2"));
                Assert.That(snapshot.GetLaneByLogicalIndex(14).LaneId.Value, Is.EqualTo("bms.lane.key-14"));
                Assert.That(second.Rect.Left - first.Rect.Right, Is.GreaterThan(0));
                Assert.That(snapshot.BgaViewports, Has.Count.EqualTo(4));
                Assert.That(snapshot.BgaViewports.All(viewport => !viewport.Intersects(snapshot.PlayfieldRect)), Is.True);
            });
        }

        [TestCase(BmsKeymode.Key5K, BmsPlayfieldStyle.P1, 103)]
        [TestCase(BmsKeymode.Key7K, BmsPlayfieldStyle.P1, 129)]
        [TestCase(BmsKeymode.Key9K_Bms, BmsPlayfieldStyle.Center, 140)]
        [TestCase(BmsKeymode.Key9K_Pms, BmsPlayfieldStyle.Center, 140)]
        [TestCase(BmsKeymode.Key14K, BmsPlayfieldStyle.Center, 251)]
        public void TestEveryPublicSlotExpandsToExactApplicableBmsTargets(
            BmsKeymode keymode,
            BmsPlayfieldStyle style,
            int expectedEntryCount)
        {
            BmsGameplayLayoutSnapshot layout = new BmsGameplayLayoutProvider(createBeatmap(keymode))
                                                       .PublishForTesting(style, new BmsGameplayLayoutConfiguration());
            GameplaySkinResolvedMaterialKey[] keys = [.. GameplaySkinSlotCatalog.All
                                                                          .SelectMany(descriptor =>
                                                                              GameplaySkinPublicSlotMaterialTargets.Enumerate(descriptor, layout.Neutral)
                                                                                                                   .Select(target => new GameplaySkinResolvedMaterialKey(descriptor, target)))];

            Assert.Multiple(() =>
            {
                Assert.That(BmsGameplayResolvedNoteMaterialPreparer.RuntimeCapabilities.Support, Has.Count.EqualTo(33));
                Assert.That(keys, Has.Length.EqualTo(expectedEntryCount));
                Assert.That(keys, Is.Unique);
                Assert.That(keys.Where(key => ReferenceEquals(key.Slot, GameplaySkinSlotCatalog.LongNoteEffect))
                                .Select(key => key.Target.LaneId),
                    Is.EquivalentTo(layout.Neutral.Context.Topology.LanesInLogicalOrder.Select(lane => lane.Identity.Id)));
                Assert.That(keys.Select(key => key.Slot).Distinct(), Is.EquivalentTo(
                    keymode is BmsKeymode.Key9K_Bms or BmsKeymode.Key9K_Pms
                        ? GameplaySkinSlotCatalog.All.Where(descriptor => !ReferenceEquals(descriptor, GameplaySkinSlotCatalog.Turntable)
                                                                         && !ReferenceEquals(descriptor, GameplaySkinSlotCatalog.Laser))
                        : GameplaySkinSlotCatalog.All));
                Assert.That(keys.Where(key => key.Target.Kind == GameplaySkinResolvedMaterialTargetKind.Lane)
                                .All(key => key.Target.GroupId != null
                                            && key.Target.LaneId != null
                                            && key.Target.GroupLogicalIndex.HasValue
                                            && key.Target.GroupVisualIndex.HasValue
                                            && key.Target.GlobalLogicalIndex.HasValue
                                            && key.Target.GlobalVisualIndex.HasValue
                                            && key.Target.GroupLocalLogicalIndex.HasValue
                                            && key.Target.GroupLocalVisualIndex.HasValue), Is.True);
            });

            GameplaySkinResolvedMaterialKey[] scratchExtension = [.. keys.Where(key =>
                ReferenceEquals(key.Slot, GameplaySkinSlotCatalog.Turntable)
                || ReferenceEquals(key.Slot, GameplaySkinSlotCatalog.Laser))];
            int expectedScratchExtensionCount = keymode is BmsKeymode.Key9K_Bms or BmsKeymode.Key9K_Pms
                ? 0
                : keymode == BmsKeymode.Key14K ? 4 : 2;
            Assert.That(scratchExtension, Has.Length.EqualTo(expectedScratchExtensionCount));

            if (keymode == BmsKeymode.Key14K)
            {
                GameplaySkinLaneTopologyGroup[] groups = [.. layout.Neutral.Context.Topology.GroupsInLogicalOrder];

                Assert.Multiple(() =>
                {
                    Assert.That(groups, Has.Length.EqualTo(2));
                    Assert.That(keys.Count(key => ReferenceEquals(key.Slot, GameplaySkinSlotCatalog.StageBackground)
                                                  && key.Target.Kind == GameplaySkinResolvedMaterialTargetKind.Stage), Is.EqualTo(2));
                    Assert.That(keys.Count(key => ReferenceEquals(key.Slot, GameplaySkinSlotCatalog.StageBackground)
                                                  && key.Target.Kind == GameplaySkinResolvedMaterialTargetKind.Global), Is.EqualTo(1));
                    Assert.That(keys.Count(key => ReferenceEquals(key.Slot, GameplaySkinSlotCatalog.BarLine)), Is.EqualTo(2));
                    Assert.That(scratchExtension.Select(key => key.Target.LaneId!.Value),
                        Is.EquivalentTo(new[]
                        {
                            "bms.lane.scratch-1", "bms.lane.scratch-1",
                            "bms.lane.scratch-2", "bms.lane.scratch-2",
                        }));
                    Assert.That(groups.Select(group => group.Identity.Id.Value),
                        Is.EqualTo(new[] { "bms.group.deck-1", "bms.group.deck-2" }));
                });
            }
        }

        [Test]
        public void TestStableIdsSurviveStyleGeometryAndLayoutRevision()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot first = provider.PublishForTesting(BmsPlayfieldStyle.P1, new BmsGameplayLayoutConfiguration());
            BmsGameplayLayoutSnapshot second = provider.PublishForTesting(BmsPlayfieldStyle.P2, new BmsGameplayLayoutConfiguration { PlayfieldWidth = 0.61f });
            BmsGameplayLayoutSnapshot third = provider.PublishForTesting(BmsPlayfieldStyle.CenterRightScratch, new BmsGameplayLayoutConfiguration { NormalLaneRelativeSpacing = 0.2f });

            Assert.Multiple(() =>
            {
                Assert.That(second.Context.LayoutRevision, Is.EqualTo(first.Context.LayoutRevision + 1));
                Assert.That(third.Context.LayoutRevision, Is.EqualTo(second.Context.LayoutRevision + 1));
                Assert.That(second.LanesInLogicalOrder.Select(lane => lane.LaneId.Value), Is.EqualTo(first.LanesInLogicalOrder.Select(lane => lane.LaneId.Value)));
                Assert.That(third.LanesInLogicalOrder.Select(lane => lane.LaneId.Value), Is.EqualTo(first.LanesInLogicalOrder.Select(lane => lane.LaneId.Value)));
                Assert.That(second.Neutral.GroupsInLogicalOrder.Select(group => group.GroupId.Value), Is.EqualTo(first.Neutral.GroupsInLogicalOrder.Select(group => group.GroupId.Value)));
                Assert.That(first.GetLaneByLogicalIndex(0).VisualIndex, Is.EqualTo(0));
                Assert.That(second.GetLaneByLogicalIndex(0).VisualIndex, Is.EqualTo(7));
                Assert.That(third.GetLaneByLogicalIndex(0).VisualIndex, Is.EqualTo(7));
            });
        }

        [TestCase(0.62f, 1f, 0f, 0f, 1f, 1f)]
        [TestCase(1f, 1.25f, 0.03f, 0.04f, 0.94f, 0.91f)]
        [TestCase(16f / 9f, 1.5f, 0.08f, 0.02f, 0.84f, 0.95f)]
        [TestCase(3.55f, 2f, 0.02f, 0.07f, 0.96f, 0.86f)]
        public void TestAspectDpiAndSafeAreaMatrix(float aspect, float dpi, float safeX, float safeY, float safeWidth, float safeHeight)
        {
            var environment = new BmsGameplayLayoutEnvironment(
                GameplaySkinLayoutRect.Create(0, 0, 1, 1),
                GameplaySkinLayoutRect.Create(safeX, safeY, safeWidth, safeHeight),
                aspect,
                dpi);
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key14K));
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration(), environment);

            assertCompleteAndBounded(snapshot);
            Assert.Multiple(() =>
            {
                Assert.That(snapshot.Context.AspectRatio, Is.EqualTo(aspect));
                Assert.That(snapshot.Context.DpiScale, Is.EqualTo(dpi));
                Assert.That(snapshot.Context.SafeBounds, Is.EqualTo(environment.SafeBounds));
                Assert.That(snapshot.BgaViewports.All(viewport => !viewport.Intersects(snapshot.PlayfieldRect)), Is.True);
                Assert.That(snapshot.BgaViewports.All(viewport => !viewport.Intersects(snapshot.GaugeRect)), Is.True);
            });
        }

        [Test]
        public void TestEveryInvalidGeometryFieldFallsBackIndependently()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key7K));
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration
            {
                NormalLaneRelativeWidth = 0,
                ScratchLaneRelativeWidth = float.NegativeInfinity,
                NormalLaneRelativeSpacing = -1,
                ScratchLaneRelativeSpacing = float.PositiveInfinity,
                PlayfieldWidth = float.NaN,
                PlayfieldHeight = -2,
                HitTargetHeight = -1,
                HitTargetBarHeight = float.PositiveInfinity,
                HitTargetLineHeight = -5,
                HitTargetGlowRadius = -1,
                BarLineHeight = 0,
            });

            string[] diagnostics = [.. snapshot.Neutral.Diagnostics.Select(diagnostic => diagnostic.Code)];

            Assert.Multiple(() =>
            {
                Assert.That(diagnostics, Has.Length.EqualTo(11));
                Assert.That(diagnostics, Is.Unique);
                Assert.That(diagnostics.All(code => code.StartsWith("bms.layout.invalid-", StringComparison.Ordinal)), Is.True);
                Assert.That(snapshot.Profile.NormalLaneRelativeWidth, Is.EqualTo(1));
                Assert.That(snapshot.Profile.ScratchLaneRelativeWidth, Is.EqualTo(1.5f));
                Assert.That(snapshot.Profile.NormalLaneRelativeSpacing, Is.Zero);
                Assert.That(snapshot.Profile.ScratchLaneRelativeSpacing, Is.EqualTo(0.12f));
                Assert.That(snapshot.Profile.PlayfieldWidth, Is.EqualTo(0.396f).Within(0.0001f));
                Assert.That(snapshot.Profile.PlayfieldHeight, Is.EqualTo(BmsPlayfieldLayoutProfile.DEFAULT_PLAYFIELD_HEIGHT));
                Assert.That(snapshot.Profile.HitTargetHeight, Is.EqualTo(16));
                Assert.That(snapshot.Profile.HitTargetBarHeight, Is.EqualTo(12));
                Assert.That(snapshot.Profile.HitTargetLineHeight, Is.EqualTo(3));
                Assert.That(snapshot.Profile.HitTargetGlowRadius, Is.EqualTo(6));
                Assert.That(snapshot.Profile.BarLineHeight, Is.EqualTo(2));
            });

            assertCompleteAndBounded(snapshot);
        }

        [Test]
        public void TestPlayfieldStageLaneAndTargetRetainSameSnapshot()
        {
            var playfield = BmsPlayfield.CreateCompatibility(createBeatmap(BmsKeymode.Key14K));
            BmsGameplayLayoutSnapshot snapshot = playfield.LayoutSnapshot;

            Assert.Multiple(() =>
            {
                Assert.That(playfield.GroupContainers.All(group => ReferenceEquals(group.LayoutSnapshot, snapshot)), Is.True);
                Assert.That(playfield.Lanes.All(lane => ReferenceEquals(lane.LayoutSnapshot, snapshot)), Is.True);
                Assert.That(playfield.Lanes.All(lane => ReferenceEquals(lane.HitTarget.LayoutSnapshot, snapshot)), Is.True);
                Assert.That(playfield.Lanes.Select(lane => lane.LayoutSnapshotLane!.LaneId.Value), Is.EqualTo(snapshot.LanesInLogicalOrder.Select(lane => lane.LaneId.Value)));
            });
        }

        [Test]
        public void TestTypedLaneLayoutIsDefensivelyImmutable()
        {
            var provider = new BmsGameplayLayoutProvider(createBeatmap(BmsKeymode.Key14K));
            BmsGameplayLayoutSnapshot snapshot = provider.PublishForTesting(BmsPlayfieldStyle.Center, new BmsGameplayLayoutConfiguration());
            BmsLaneLayout.Lane original = snapshot.LaneLayout.Lanes[0];
            BmsGameplayLayoutLane typedOriginal = snapshot.GetLaneByLogicalIndex(0);
            GameplaySkinLayoutRect geometryOriginal = typedOriginal.NeutralLane.Rect;

            Assert.Multiple(() =>
            {
                Assert.That(snapshot.LaneLayout.Lanes, Is.Not.InstanceOf<BmsLaneLayout.Lane[]>());
                Assert.That(() => ((IList<BmsLaneLayout.Lane>)snapshot.LaneLayout.Lanes)[0] = default, Throws.TypeOf<NotSupportedException>());
                Assert.That(snapshot.LaneLayout.Lanes[0].LaneIndex, Is.EqualTo(original.LaneIndex));
                Assert.That(snapshot.LaneLayout.Lanes[0].Action, Is.EqualTo(original.Action));
                Assert.That(snapshot.LaneLayout.Lanes[0].RelativeStart, Is.EqualTo(original.RelativeStart));
                Assert.That(snapshot.GetLaneByLogicalIndex(0), Is.SameAs(typedOriginal));
                Assert.That(snapshot.GetLaneByLogicalIndex(0).Action, Is.EqualTo(original.Action));
                Assert.That(snapshot.GetLaneByLogicalIndex(0).NeutralLane.Rect, Is.EqualTo(geometryOriginal));
            });
        }

        private static BmsBeatmap createBeatmap(BmsKeymode keymode)
            => new()
            {
                BmsInfo = new BmsBeatmapInfo { Keymode = keymode },
            };

        private static void assertCompleteAndBounded(BmsGameplayLayoutSnapshot snapshot)
        {
            GameplaySkinLayoutRect safe = snapshot.Context.SafeBounds;

            Assert.Multiple(() =>
            {
                Assert.That(safe.Contains(snapshot.PlayfieldRect), Is.True);
                Assert.That(safe.Contains(snapshot.GaugeRect), Is.True);
                Assert.That(safe.Contains(snapshot.ComboRect), Is.True);
                Assert.That(safe.Contains(snapshot.HudRect), Is.True);
                Assert.That(snapshot.Neutral.LanesInLogicalOrder.All(lane => safe.Contains(lane.Rect)), Is.True);
                Assert.That(snapshot.Neutral.GroupsInLogicalOrder.All(group => safe.Contains(group.Rect)), Is.True);
                Assert.That(snapshot.Neutral.Surfaces.All(surface => safe.Contains(surface.Rect)), Is.True);
                Assert.That(snapshot.Neutral.Surfaces.All(surface =>
                    float.IsFinite(surface.Rect.X)
                    && float.IsFinite(surface.Rect.Y)
                    && float.IsFinite(surface.Rect.Width)
                    && float.IsFinite(surface.Rect.Height)
                    && surface.Rect.Width > 0
                    && surface.Rect.Height > 0), Is.True);
                Assert.That(snapshot.PlayfieldRect.Intersects(snapshot.GaugeRect), Is.False);
            });
        }
    }
}
