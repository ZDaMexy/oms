// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Moq;
using NUnit.Framework;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Textures;
using osu.Framework.IO.Stores;
using osu.Game.Audio;
using osu.Game.IO;
using osu.Game.IO.Archives;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Play.HUD.HitErrorMeters;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Skinning;
using osu.Game.Skinning.Components;
using osu.Game.Skinning.Triangles;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Skins
{
    /// <summary>
    /// Test that the main components (which are serialised based on namespace/class name)
    /// remain compatible with any changes.
    /// </summary>
    /// <remarks>
    /// If this test breaks, check any naming or class structure changes.
    /// Migration rules may need to be added to <see cref="Skin"/>.
    /// </remarks>
    [TestFixture]
    public class SkinDeserialisationTest
    {
        private static readonly string[] available_skins =
        {
            // Covers song progress before namespace changes, and most other components.
            "Archives/modified-default-20220723.osk",
            "Archives/modified-classic-20220723.osk",
            // Covers legacy song progress, UR counter, colour hit error metre.
            "Archives/modified-classic-20220801.osk",
            // Covers clicks/s counter
            "Archives/modified-default-20220818.osk",
            // Covers longest combo counter
            "Archives/modified-default-20221012.osk",
            // Covers Argon variant of song progress bar
            "Archives/modified-argon-20221024.osk",
            // Covers TextElement and BeatmapInfoDrawable
            "Archives/modified-default-20221102.osk",
            // Covers BPM counter.
            "Archives/modified-default-20221205.osk",
            // Covers judgement counter.
            "Archives/modified-default-20230117.osk",
            // Covers player avatar and flag.
            "Archives/modified-argon-20230305.osk",
            // Covers key counters
            "Archives/modified-argon-pro-20230618.osk",
            // Covers "Argon" health display
            "Archives/modified-argon-pro-20231001.osk",
            // Covers player name text component.
            "Archives/modified-argon-20231106.osk",
            // Covers "Argon" accuracy/score/combo counters, and wedges
            "Archives/modified-argon-20231108.osk",
            // Covers "Argon" performance points counter
            "Archives/modified-argon-20240305.osk",
            // Covers default rank display
            "Archives/modified-default-20230809.osk",
            // Covers legacy rank display
            "Archives/modified-classic-20230809.osk",
            // Covers legacy key counter
            "Archives/modified-classic-20240724.osk",
            // Covers skinnable mod display
            "Archives/modified-default-20241207.osk",
            // Covers skinnable spectator list
            "Archives/modified-argon-20250116.osk",
            // Covers player team flag
            "Archives/modified-argon-20250214.osk",
            // Covers skinnable leaderboard
            "Archives/modified-argon-20250424.osk",
            // Covers "Argon" unstable rate counter
            "Archives/modified-argon-20250809.osk",
            // Covers legacy style performance points counter
            "Archives/modified-classic-20250827.osk",
            // Covers "Argon" judgement counter
            "Archives/modified-argon-20250308.osk",
            // Covers legacy bar hit error meter
            "Archives/modified-classic-20260806.osk",
            // Covers flow key counter display
            "Archives/modified-argon-20260904.osk",
            // Covers results screen components
            "Archives/modified-argon-20261109.osk",
            "Archives/modified-classic-20261028.osk",
        };

        /// <summary>
        /// If this test fails, new test resources should be added to include new components.
        /// </summary>
        [Test]
        public void TestSkinnableComponentsCoveredByDeserialisationTests()
        {
            HashSet<Type> instantiatedTypes = new HashSet<Type>();

            foreach (string oskFile in available_skins)
            {
                using (var stream = TestResources.OpenResource(oskFile))
                using (var storage = new ZipArchiveReader(stream))
                {
                    var skin = new TestSkin(new SkinInfo(), null, storage);

                    foreach (var target in skin.LayoutInfos)
                    {
                        foreach (var info in target.Value.AllDrawables)
                            instantiatedTypes.Add(info.Type);
                    }
                }
            }

            var availableTypes = SerialisedDrawableInfo.GetAllAvailableDrawables();

            Assert.That(instantiatedTypes, Is.EquivalentTo(availableTypes));
        }

        [Test]
        public void TestDeserialiseModifiedDefault()
        {
            using (var stream = TestResources.OpenResource("Archives/modified-default-20220723.osk"))
            using (var storage = new ZipArchiveReader(stream))
            {
                var skin = new TestSkin(new SkinInfo(), null, storage);

                Assert.That(skin.LayoutInfos, Has.Count.EqualTo(2));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.ToArray(), Has.Length.EqualTo(9));
            }
        }

        [Test]
        public void TestDeserialiseModifiedArgon()
        {
            using (var stream = TestResources.OpenResource("Archives/modified-argon-20231106.osk"))
            using (var storage = new ZipArchiveReader(stream))
            {
                var skin = new TestSkin(new SkinInfo(), null, storage);

                Assert.That(skin.LayoutInfos, Has.Count.EqualTo(2));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.ToArray(), Has.Length.EqualTo(10));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.Select(i => i.Type), Contains.Item(typeof(PlayerName)));
            }
        }

        [Test]
        public void TestDeserialiseInvalidDrawables()
        {
            using (var stream = TestResources.OpenResource("Archives/argon-invalid-drawable.osk"))
            using (var storage = new ZipArchiveReader(stream))
            {
                var skin = new TestSkin(new SkinInfo(), null, storage);

                Assert.That(skin.LayoutInfos.Any(kvp => kvp.Value.AllDrawables.Any(d => d.Type == typeof(StarFountain))), Is.False);
            }
        }

        [Test]
        public void TestDeserialiseModifiedClassic()
        {
            using (var stream = TestResources.OpenResource("Archives/modified-classic-20220723.osk"))
            using (var storage = new ZipArchiveReader(stream))
            {
                var skin = new TestSkin(new SkinInfo(), null, storage);

                Assert.That(skin.LayoutInfos, Has.Count.EqualTo(2));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.ToArray(), Has.Length.EqualTo(6));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.SongSelect].AllDrawables.ToArray(), Has.Length.EqualTo(1));

                var skinnableInfo = skin.LayoutInfos[GlobalSkinnableContainers.SongSelect].AllDrawables.First();

                Assert.That(skinnableInfo.Type, Is.EqualTo(typeof(SkinnableSprite)));
                Assert.That(skinnableInfo.Settings.First().Key, Is.EqualTo("sprite_name"));
                Assert.That(skinnableInfo.Settings.First().Value, Is.EqualTo("ppy_logo-2.png"));
            }

            using (var stream = TestResources.OpenResource("Archives/modified-classic-20220801.osk"))
            using (var storage = new ZipArchiveReader(stream))
            {
                var skin = new TestSkin(new SkinInfo(), null, storage);
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.ToArray(), Has.Length.EqualTo(8));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.Select(i => i.Type), Contains.Item(typeof(TrianglesUnstableRateCounter)));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.Select(i => i.Type), Contains.Item(typeof(ColourHitErrorMeter)));
                Assert.That(skin.LayoutInfos[GlobalSkinnableContainers.MainHUDComponents].AllDrawables.Select(i => i.Type), Contains.Item(typeof(LegacySongProgress)));
            }
        }

        private const string upstream_results = """
            { "Version": 1, "DrawableInfo": { "global": [
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonBeatmapInfoPanel, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonPlayerInfoPanel, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonResultsFooter, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonScoreRankDisplay, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonScoreStatisticsGrid, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonTotalScorePanel, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyOnlineRankingButton, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingBackgroundOverlay, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingGrade, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingHealthGraph, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingPanel, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingPerfectIndicator, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingRetryButton, osu.Game" },
                { "Type": "osu.Game.Screens.RankingV2.Legacy.LegacyRankingWatchReplayButton, osu.Game" },
                { "Type": "osu.Game.Skinning.Components.ScoreAttributeText, osu.Game" }
            ] } }
            """;

        private const string original_overlay = """
            { "Version": 1, "DrawableInfo": { "global": [
                { "Type": "osu.Game.Skinning.Components.BoxElement, osu.Game" }
            ] } }
            """;

        private const string edited_results = """
            { "Version": 1, "DrawableInfo": { "global": [
                { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonPlayerInfoPanel, osu.Game" }
            ] } }
            """;

        [Test]
        public void TestGameplayLayoutRejectsAllInvalidAndResultsOnlyComponents()
        {
            const string hud = """
                { "Version": 1, "DrawableInfo": { "global": [
                    { "Type": "osu.Game.Screens.Menu.StarFountain, osu.Game" },
                    { "Type": "osu.Game.Screens.RankingV2.Argon.ArgonTotalScorePanel, osu.Game" },
                    { "Type": "osu.Game.Skinning.Components.BoxElement, osu.Game" }
                ] } }
                """;

            var files = new Mock<IResourceStore<byte[]>>();
            files.Setup(store => store.Get("MainHUDComponents.json")).Returns(Encoding.UTF8.GetBytes(hud));
            using var skin = new ResultsSkin(files.Object);
            using var layout = getLayout(skin, GlobalSkinnableContainers.MainHUDComponents);
            Assert.That(layout!.Single(), Is.TypeOf<BoxElement>());
        }

        [Test]
        public void TestUpstreamResultsUseOnlyTheNewLayer()
        {
            using var skin = createResultsSkin(upstream_results);
            Assert.That(skin.LayoutInfos.ContainsKey(GlobalSkinnableContainers.Results), Is.False);
            var components = skin.LayoutInfos[GlobalSkinnableContainers.ResultsV2].AllDrawables.Select(i => i.Type).ToArray();
            Assert.That(components, Does.Contain(typeof(ArgonTotalScorePanel)));
            Assert.That(components, Does.Contain(typeof(LegacyRankingGrade)));
            Assert.That(components, Is.All.Matches<Type>(type => typeof(IResultsSkinComponent).IsAssignableFrom(type)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestSavedResultsTakePriorityAndPreserveOriginalOverlay(bool upstream)
        {
            using var skin = createResultsSkin(upstream ? upstream_results : original_overlay, edited_results);
            using var original = getLayout(skin, GlobalSkinnableContainers.Results);
            using var current = getLayout(skin, GlobalSkinnableContainers.ResultsV2);

            if (upstream)
                Assert.That(original, Is.Null);
            else
                Assert.That(original!.Single(), Is.TypeOf<BoxElement>());
            Assert.That(current!.Single(), Is.TypeOf<ArgonPlayerInfoPanel>());
        }

        [Test]
        public void TestEmptyOriginalOverlayLeavesTheNewLayoutAtDefault()
        {
            using var skin = createResultsSkin("""{ "Version": 1, "DrawableInfo": { "global": [] } }""");
            using var original = getLayout(skin, GlobalSkinnableContainers.Results);
            using var current = getLayout(skin, GlobalSkinnableContainers.ResultsV2);
            using var fallback = skin.GetDrawableComponent(new GlobalSkinnableContainerLookup(GlobalSkinnableContainers.ResultsV2)) as Container;

            Assert.That(original, Is.Empty);
            Assert.That(current, Is.Null);
            Assert.That(fallback!.OfType<ArgonTotalScorePanel>().Count(), Is.EqualTo(1));
        }

        private static Container? getLayout(Skin skin, GlobalSkinnableContainers layer)
            => skin.GetDrawableComponent(new UserSkinComponentLookup(new GlobalSkinnableContainerLookup(layer))) as Container;

        private static Skin createResultsSkin(string original, string? current = null)
        {
            var files = new Mock<IResourceStore<byte[]>>();
            files.Setup(store => store.Get("Results.json")).Returns(Encoding.UTF8.GetBytes(original));
            if (current != null)
                files.Setup(store => store.Get("ResultsV2.json")).Returns(Encoding.UTF8.GetBytes(current));
            return new ResultsSkin(files.Object);
        }

        private sealed class ResultsSkin : LegacySkin
        {
            public ResultsSkin(IResourceStore<byte[]> files)
                : base(new SkinInfo(), null, files)
            {
            }
        }

        private class TestSkin : Skin
        {
            public TestSkin(SkinInfo skin, IStorageResourceProvider? resources, IResourceStore<byte[]>? fallbackStore = null, string configurationFilename = "skin.ini")
                : base(skin, resources, fallbackStore, configurationFilename)
            {
            }

            public override Texture GetTexture(string componentName, WrapMode wrapModeS, WrapMode wrapModeT) => throw new NotImplementedException();

            public override IBindable<TValue> GetConfig<TLookup, TValue>(TLookup lookup) => throw new NotImplementedException();

            public override ISample GetSample(ISampleInfo sampleInfo) => throw new NotImplementedException();
        }
    }
}
