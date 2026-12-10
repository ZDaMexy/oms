// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Bms;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Objects;
using osu.Game.Rulesets.Bms.UI;
using osu.Game.Rulesets.Scoring;
using osu.Game.Skinning;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Bms.Tests
{
    [HeadlessTest]
    [TestFixture]
    public partial class TestSceneBmsAutoplayReplayPlayback : PlayerTestScene
    {
        private static readonly RulesetInfo bms_ruleset_info = new BmsRuleset().RulesetInfo;

        private readonly BmsBeatmapDecoder decoder = new BmsBeatmapDecoder();

        private SkinManager skins = null!;

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
        {
            var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));
            dependencies.Cache(skins = new SkinManager(LocalStorage, Realm, parent.Get<GameHost>(), Resources, parent.Get<AudioManager>(), Scheduler));
            dependencies.CacheAs<ISkinSource>(skins);
            return dependencies;
        }

        protected override bool UseFreshStoragePerRun => true;

        protected override void Dispose(bool isDisposing)
        {
            if (isDisposing)
                skins?.ShutdownManagedFolderMutations();
            base.Dispose(isDisposing);
        }

        protected override bool HasCustomSteps => true;

        protected override bool Autoplay => true;

        protected override Ruleset CreatePlayerRuleset() => new BmsRuleset();

        protected override IBeatmap CreateBeatmap(RulesetInfo ruleset) => createBeatmap();

        [Test]
        public void TestAutoplayReplayCompletesWithPerfectResults()
        {
            CreateTest();

            AddUntilStep("replay handler loaded", () => Player.DrawableRuleset != null && Player.DrawableRuleset.HasReplayLoaded.Value);
            AddUntilStep("autoplay completes", () => Player.ScoreProcessor.HasCompleted.Value);
            AddAssert("non-ignored judgements are perfect", () => Player.Results.Where(result => result.Type != HitResult.IgnoreHit).All(result => result.Type == HitResult.Perfect));
        }

        [Test]
        public void TestAutoplayReplayStillFeedsInputCounter()
        {
            CreateTest();

            AddUntilStep("replay handler loaded", () => Player.DrawableRuleset != null && Player.DrawableRuleset.HasReplayLoaded.Value);
            AddUntilStep("key counter receives replay input", () => Player.HUDOverlay != null && Player.HUDOverlay.InputCountController.Triggers.Any(trigger => trigger.ActivationCount.Value > 0));
        }

        [Test]
        public void TestAutoplayRetainsScoredJudgementAndNativeHitExplosion()
        {
            DrawableBmsRuleset renderer = null!;
            Task<Live<SkinInfo>> import = null!;
            AddStep("import skin showing key hits and suppressing scratch hits", () => import = skins.Import(createExplosionSkin()));
            AddUntilStep("skin imported", () => import.IsCompleted);
            Guid skinId = default;
            AddStep("select hit-effect skin", () =>
            {
                var candidate = import.GetAwaiter().GetResult();
                skinId = candidate.ID;
                skins.CurrentSkinInfo.Value = candidate;
            });
            AddUntilStep("skin selected", () => skins.CurrentRevision.Owner.SkinInfo.ID == skinId);

            CreateTest();
            AddUntilStep("autoplay renderer loaded", () =>
            {
                if (Player.DrawableRuleset is not DrawableBmsRuleset loaded || !loaded.HasReplayLoaded.Value)
                    return false;
                renderer = loaded;
                return true;
            });
            bool keyHitShown = false;
            bool scratchHitSuppressed = false;
            AddStep("observe real autoplay judgements", () => renderer.Playfield.NewResult += (drawable, result) =>
            {
                if (!drawable.DisplayResult || !result.IsHit || result.HitObject is not BmsHitObject hit)
                    return;

                var lane = renderer.Playfield.Lanes[renderer.Playfield.LayoutProvider.GetLaneForObject(hit).LogicalIndex];
                long id = renderer.GetGameplaySkinObjectId(hit);
                if (hit.IsScratch)
                    scratchHitSuppressed = lane.HitExplosionPoolCapacity == 0 && !lane.ActiveHitExplosions.Any() && lane.HitExplosionCapacityDropCount == 0;
                else
                    keyHitShown = lane.ActiveHitExplosions.Any(effect => effect.BoundObjectId == id);
            });
            AddUntilStep("same autoplay chart completes", () => Player.ScoreProcessor.HasCompleted.Value);
            AddAssert("scored key hit produced its native explosion", () => keyHitShown);
            AddAssert("scored scratch hit respected suppression without a capacity drop", () => scratchHitSuppressed);
        }

        private static ImportTask createExplosionSkin()
        {
            var archive = new MemoryStream();
            using (var canonical = ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "Skins", "Canonical", "oms-simple.osk")))
            using (var package = new ZipArchive(archive, ZipArchiveMode.Create, true))
            {
                foreach (var entry in canonical.Entries)
                {
                    using var source = entry.Open();
                    using var destination = package.CreateEntry(entry.FullName).Open();
                    if (entry.FullName != "skin.ini")
                    {
                        source.CopyTo(destination);
                        continue;
                    }

                    using var reader = new StreamReader(source);
                    using var writer = new StreamWriter(destination);
                    bool firstKey = false;
                    while (reader.ReadLine() is string line)
                    {
                        if (line.StartsWith("Target:", StringComparison.Ordinal))
                            firstKey = line.Contains("lane=bms.lane.key-1 ", StringComparison.Ordinal);
                        if (line.StartsWith("effect.hit-explosion:", StringComparison.Ordinal))
                            line = firstKey ? "effect.hit-explosion: resource Provide \"bms/mine\"" : "effect.hit-explosion: resource Suppress";
                        writer.WriteLine(line);
                    }
                }
            }
            archive.Position = 0;
            return new ImportTask(archive, "autoplay-hit.osk");
        }

        private IBeatmap createBeatmap()
        {
            var beatmap = new BmsDecodedBeatmap(decoder.DecodeText(@"
#TITLE Autoplay Replay Stub
#BPM 120
#RANK 2
#LNTYPE 1
#WAVAA hold-head.wav
#WAVBB hold-tail.wav
#WAVCC scratch.wav
#00151:AA00BB00
#00216:CC00
", "autoplay-replay-stub.bme"))
            {
                BeatmapInfo =
                {
                    Ruleset = bms_ruleset_info,
                }
            };

            return beatmap;
        }
    }
}
