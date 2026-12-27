// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Mania;
using osu.Game.Scoring;
using osu.Game.Skinning;
using osu.Game.Skinning.Gameplay;
using osu.Game.Skinning.Pages;
using osu.Game.Tests.Resources;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace osu.Game.Tests.NonVisual.Skinning
{
    [TestFixture]
    public sealed class SkinPageCodecTest
    {
        internal static JObject PageJson() => JObject.Parse("""
            {"contract":"oms-skin-pages.v1","results":{"width":1920,"height":1080,
             "resources":[{"id":"frame","path":"pages/result.png","filtering":"nearest"}],
             "elements":[
              {"id":"frame","type":"sprite","x":0,"y":0,"width":1920,"height":1080,"resource":"frame"},
              {"id":"title","type":"text","x":80,"y":40,"width":1000,"height":80,"source":"beatmap.title","fontSize":36},
              {"id":"score","type":"text","x":80,"y":150,"width":500,"height":80,"source":"score.value","fontSize":48,"align":"right","colour":"ffeeddff"},
              {"id":"count","type":"text","x":80,"y":250,"width":500,"height":60,"source":"hit.perfect","fontSize":24}
             ]}}
            """);

        internal static byte[] DocumentBytes(JObject? document = null) => Encoding.UTF8.GetBytes((document ?? PageJson()).ToString(Formatting.None));

        internal static Dictionary<string, byte[]> PageFiles(JObject? document = null)
        {
            using var image = new Image<Rgba32>(4, 3, new Rgba32(23, 77, 131, 255));
            using var encoded = new MemoryStream();
            image.SaveAsPng(encoded);
            return new Dictionary<string, byte[]>(StringComparer.Ordinal)
            {
                [SkinPageContracts.FILE_NAME] = DocumentBytes(document),
                ["pages/result.png"] = encoded.ToArray(),
            };
        }

        [Test]
        public void TestClosedPageRetainsOrderedImmutableGeometryAndTypedSources()
        {
            JObject source = PageJson();
            SkinPageDocument document = SkinPageCodec.Decode(DocumentBytes(source));
            source["results"]!["width"] = 500;
            Assert.Multiple(() =>
            {
                Assert.That(document.Results!.Width, Is.EqualTo(1920));
                Assert.That(document.Results!.Elements.Select(element => element.Id), Is.EqualTo(new[] { "frame", "title", "score", "count" }));
                Assert.That(document.Results!.Elements[2].Alignment, Is.EqualTo(SkinPageTextAlignment.Right));
                Assert.That(document.Results!.Elements[2].Colour, Is.EqualTo(0xffeeddff));
                Assert.That(document.Results!.Resources[0].Nearest, Is.True);
                Assert.Throws<NotSupportedException>(() => ((IList<SkinPageElement>)document.Results!.Elements).Clear());
                Assert.Throws<NotSupportedException>(() => ((IList<SkinPageResource>)document.Results!.Resources).Clear());
            });
        }

        [TestCase("../result.png")]
        [TestCase("pages\\result.png")]
        [TestCase("C:/result.png")]
        [TestCase("/result.png")]
        [TestCase("pages/CON.png")]
        [TestCase("pages/result.dll")]
        public void TestResourcePathsStayInsideTheDeclaredPackage(string path)
        {
            JObject json = PageJson();
            json["results"]!["resources"]![0]!["path"] = path;
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(json)));
        }

        [TestCase("option.layout")]
        [TestCase("object.note")]
        [TestCase("score.fake")]
        [TestCase("hit.ignore_hit")]
        [TestCase("hit.unknown")]
        [TestCase("file.pages/result.png")]
        public void TestTextCannotReadGameplayOrUndeclaredSources(string source)
        {
            JObject json = PageJson();
            json["results"]!["elements"]![1]!["source"] = source;
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(json)));
        }

        [TestCase("contract")]
        [TestCase("unknown-field")]
        [TestCase("duplicate-id")]
        [TestCase("unknown-resource")]
        [TestCase("outside-canvas")]
        [TestCase("negative-opacity")]
        [TestCase("numeric-source")]
        [TestCase("text-budget")]
        [TestCase("element-type")]
        [TestCase("duplicate-statistics")]
        public void TestInvalidPageIsRejectedBeforeAnyResourceRead(string failure)
        {
            JObject json = PageJson();
            var elements = (JArray)json["results"]!["elements"]!;
            switch (failure)
            {
                case "contract": json["contract"] = "future"; break;
                case "unknown-field": json["results"]!["script"] = "arbitrary"; break;
                case "duplicate-id": elements[1]!["id"] = "frame"; break;
                case "unknown-resource": elements[0]!["resource"] = "missing"; break;
                case "outside-canvas": elements[0]!["x"] = 1; break;
                case "negative-opacity": elements[0]!["opacity"] = -1; break;
                case "numeric-source": elements[1]!["source"] = 42; break;
                case "element-type": elements.Add(42); break;
                case "duplicate-statistics":
                    var statistics = JObject.Parse("""{"id":"stats","type":"native-statistics","x":0,"y":0,"width":500,"height":500}""");
                    elements.Add(statistics);
                    JObject second = (JObject)statistics.DeepClone();
                    second["id"] = "stats2";
                    elements.Add(second);
                    break;
                case "text-budget":
                    for (int index = 0; index < 20; index++)
                    {
                        JObject text = (JObject)elements[1]!.DeepClone();
                        text["id"] = "large" + index;
                        text["fontSize"] = 128;
                        elements.Add(text);
                    }
                    break;
            }
            int resourceReads = 0;
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Prepare((path, _) =>
            {
                if (path == SkinPageContracts.FILE_NAME)
                    return DocumentBytes(json);
                resourceReads++;
                return null;
            }, "revision", CancellationToken.None));
            Assert.That(resourceReads, Is.Zero);
        }

        [Test]
        public void TestDuplicatePropertiesAreRejected()
            => Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(Encoding.UTF8.GetBytes(
                """{"contract":"oms-skin-pages.v1","contract":"oms-skin-pages.v1","results":{}}""")));

        [TestCase("score.passed", true)]
        [TestCase("score.passed", false)]
        [TestCase("score.cleared", true)]
        [TestCase("score.cleared", false)]
        public void TestOutcomeVisibilityIsAnExactBooleanCondition(string source, bool expected)
        {
            JObject json = PageJson();
            json["results"]!["elements"]![0]!["visibleWhen"] = new JObject { ["source"] = source, ["value"] = expected };
            Assert.That(SkinPageCodec.Decode(DocumentBytes(json)).Results!.Elements[0].VisibilityCondition, Is.EqualTo(new SkinPageVisibilityCondition(source, expected)));
        }

        [TestCase("score.rank", true)]
        [TestCase("score.passed", "true")]
        [TestCase("score.passed", 1)]
        public void TestVisibilityCannotBecomeAnExpressionOrAnUntypedValue(string source, object expected)
        {
            JObject json = PageJson();
            json["results"]!["elements"]![0]!["visibleWhen"] = new JObject { ["source"] = source, ["value"] = JToken.FromObject(expected) };
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(json)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestWholePackageCapturesPagesEvenWithoutGameplayDeclarationAndOutlivesItsCapsule(bool retained)
        {
            Dictionary<string, byte[]> files = PageFiles();
            var capture = SkinPackageRevisionCapsuleFactory.Create(files.Select(file => SkinPackageCapturedEntry.CreateFile(file.Key, file.Value)).ToArray());
            Assert.That(capture.IsSuccess, Is.True);
            GameplaySkinPreparedPackage prepared;
            string revision;
            using (var capsule = capture.Capsule!)
            using (var view = capsule.CreateResourceView())
            {
                revision = capsule.ContentRevision;
                prepared = GameplaySkinPreparedPackage.Prepare((path, _) =>
                {
                    if (retained)
                        Assert.That(path, Is.EqualTo(GameplaySkinSceneContracts.MANIFEST_FILE_NAME), "Page declarations and images must use the retained capsule.");
                    return view.Get(path);
                }, revision, Guid.NewGuid(), null, CancellationToken.None, retained ? capsule.CaptureResourceReference : null);
            }
            Array.Clear(files["pages/result.png"]);
            files.Clear();
            Assert.That(prepared.Manifest, Is.Null);
            Assert.That(prepared.Pages!.ContentRevision, Is.EqualTo(revision));
            using Image<Rgba32> image = prepared.Pages.Resources.Single().CreateImage();
            Assert.That((image.Width, image.Height), Is.EqualTo((4, 3)));
            Assert.That(image[0, 0], Is.EqualTo(new Rgba32(23, 77, 131, 255)));
        }

        [Test]
        public void TestRetainedPageSourceDoesNotFallBackForAnAbsentDeclarationOrImage()
        {
            Dictionary<string, byte[]> files = PageFiles();
            files.Remove(SkinPageContracts.FILE_NAME);
            var capture = SkinPackageRevisionCapsuleFactory.Create(files.Select(file => SkinPackageCapturedEntry.CreateFile(file.Key, file.Value)).ToArray());
            using (var capsule = capture.Capsule!)
            {
                GameplaySkinPreparedPackage absent = GameplaySkinPreparedPackage.Prepare((path, _) =>
                {
                    Assert.That(path, Is.EqualTo(GameplaySkinSceneContracts.MANIFEST_FILE_NAME));
                    return null;
                }, capsule.ContentRevision, Guid.NewGuid(), null, CancellationToken.None, capsule.CaptureResourceReference);
                Assert.That(absent.Pages, Is.Null);
            }
            files = PageFiles();
            files.Remove("pages/result.png");
            capture = SkinPackageRevisionCapsuleFactory.Create(files.Select(file => SkinPackageCapturedEntry.CreateFile(file.Key, file.Value)).ToArray());
            using (var capsule = capture.Capsule!)
            {
                Assert.Throws<InvalidDataException>(() => GameplaySkinPreparedPackage.Prepare((path, _) =>
                {
                    Assert.Fail("An incomplete retained page cannot fetch its image through another reader.");
                    return null;
                }, capsule.ContentRevision, Guid.NewGuid(), null, CancellationToken.None, capsule.CaptureResourceReference));
            }
        }

        [Test]
        public void TestRetiringAnIdenticalCapsuleCannotRetireTheActivePagesOrItsDecodedPixels()
        {
            Dictionary<string, byte[]> files = PageFiles();
            var entries = files.Select(file => SkinPackageCapturedEntry.CreateFile(file.Key, file.Value)).ToArray();
            using var first = SkinPackageRevisionCapsuleFactory.Create(entries).Capsule!;
            using var second = SkinPackageRevisionCapsuleFactory.Create(entries).Capsule!;
            Assert.That(first.ContentRevision, Is.EqualTo(second.ContentRevision));
            GameplaySkinPreparedPackage prepare(SkinPackageRevisionCapsule capsule) => GameplaySkinPreparedPackage.Prepare((path, _) =>
            {
                Assert.That(path, Is.EqualTo(GameplaySkinSceneContracts.MANIFEST_FILE_NAME));
                return null;
            }, capsule.ContentRevision, Guid.NewGuid(), null, CancellationToken.None, capsule.CaptureResourceReference);
            GameplaySkinPreparedPackage active = prepare(first);
            GameplaySkinPreparedPackage retired = prepare(second);
            second.Dispose();
            foreach (byte[] bytes in files.Values)
                Array.Clear(bytes);
            using Image<Rgba32> activePixels = active.Pages!.Resources.Single().CreateImage();
            using Image<Rgba32> retiredPixels = retired.Pages!.Resources.Single().CreateImage();
            Assert.That(activePixels[0, 0], Is.EqualTo(new Rgba32(23, 77, 131, 255)));
            Assert.That(retiredPixels[0, 0], Is.EqualTo(activePixels[0, 0]), "Decoded page pixels have independent ownership after their captured source retires.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestMissingOrInvalidDeclaredImageCannotProduceAPartialPage(bool corrupt)
        {
            Dictionary<string, byte[]> files = PageFiles();
            if (corrupt)
                files["pages/result.png"] = Encoding.UTF8.GetBytes("not image pixels");
            else
                files.Remove("pages/result.png");
            Assert.Throws<InvalidDataException>(() => GameplaySkinPreparedPackage.Prepare((path, _) => files.GetValueOrDefault(path),
                "revision", Guid.NewGuid(), null, CancellationToken.None));
        }

        private static JObject animatedPage() => JObject.Parse("""
            {"contract":"oms-skin-pages.v1","resultsV2":{"width":1920,"height":1080,
             "resources":[{"id":"texture","path":"pages/result.png","filtering":"nearest"}],
             "entrances":[{"id":"into","fps":50,"frames":[[-120,0,0],[-20,3,0.8],[0,0,1]]}],
             "elements":[
              {"id":"panel","type":"animation","path":"pages/panel.json.br","textures":["texture"],
               "x":0,"y":0,"width":1920,"height":1080,"when":{"skin.p2":true,"score.cleared":false}},
              {"id":"previous","type":"text","x":20,"y":30,"width":300,"height":40,"fontSize":24,"source":"best.value",
               "entrance":"into","when":{"best.exists":true}}
             ]}}
            """);

        private static byte[] movieBytes(JObject clip)
        {
            using var output = new MemoryStream();
            using (var encoder = new BrotliStream(output, CompressionLevel.Fastest, leaveOpen: true))
                encoder.Write(DocumentBytes(clip));
            return output.ToArray();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TestNativeResultsCaptureIntroAndMotionFromOnePackage(bool retained)
        {
            var files = PageFiles(animatedPage());
            files["pages/panel.json.br"] = movieBytes(GameplaySkinRecordedAnimationTest.CreateTestClip());
            var capture = SkinPackageRevisionCapsuleFactory.Create(files.Select(file => SkinPackageCapturedEntry.CreateFile(file.Key, file.Value)).ToArray());
            using var capsule = capture.Capsule!;
            using var view = capsule.CreateResourceView();
            var prepared = GameplaySkinPreparedPackage.Prepare((path, _) => view.Get(path), capsule.ContentRevision, Guid.NewGuid(), null,
                CancellationToken.None, retained ? capsule.CaptureResourceReference : null).Pages!;
            var page = prepared.Document.ResultsV2!;
            files.Clear();
            Assert.That(prepared.Animations["panel"].FrameAt(0), Is.Zero);
            Assert.That(page.UsesBest, Is.True);
            Assert.That(page.MotionOnly, Does.Contain("texture"));
            Assert.That(prepared.Resources, Is.Empty);
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.Passed = false;
            var left = SkinResultsPageData.FromScore(score, 0);
            var right = SkinResultsPageData.FromScore(score, 0, playerTwo: true);
            Assert.That(page.Elements[0].Matches(left), Is.False);
            Assert.That(page.Elements[0].Matches(right), Is.True);
            score.Passed = true;
            Assert.That(page.Elements[0].Matches(SkinResultsPageData.FromScore(score, 0, playerTwo: true)), Is.False);
            using Image<Rgba32> image = prepared.Select(page.Resources.Single(), right).CreateImage();
            Assert.That(image[0, 0], Is.EqualTo(new Rgba32(23, 77, 131, 255)));
            var intro = page.Elements[1].Entrance!;
            Assert.That(intro.At(19.99), Is.EqualTo(new SkinPageTransform(-120, 0, 0)));
            Assert.That(intro.At(20), Is.EqualTo(new SkinPageTransform(-20, 3, .8)));
            Assert.That(intro.At(3000), Is.EqualTo(new SkinPageTransform(0, 0, 1)));
        }

        [TestCase("path")]
        [TestCase("missing")]
        [TestCase("damaged")]
        [TestCase("unknown-texture")]
        [TestCase("trigger")]
        [TestCase("undeclared")]
        [TestCase("duplicate")]
        [TestCase("unsettled")]
        [TestCase("outside")]
        [TestCase("bad-alpha")]
        [TestCase("no-entrance")]
        [TestCase("condition")]
        [TestCase("ambiguous")]
        [TestCase("script")]
        public void TestMotionAndEveryBranchAreValidatedBeforeDrawing(string error)
        {
            var document = animatedPage();
            var page = (JObject)document["resultsV2"]!;
            var element = (JObject)page["elements"]![0]!;
            var positions = (JArray)page["entrances"]![0]!["frames"]!;
            var clip = GameplaySkinRecordedAnimationTest.CreateTestClip();
            switch (error)
            {
                case "path": element["path"] = "../pages/panel.json.br"; break;
                case "unknown-texture": element["textures"] = new JArray("unknown"); break;
                case "trigger": clip["trigger"] = "gameplay.fail"; break;
                case "undeclared": clip["geometries"]![0]!["resource"] = "elsewhere"; break;
                case "duplicate": element["textures"] = new JArray("texture", "texture"); break;
                case "unsettled": positions[2]![1] = 1; break;
                case "outside": positions[0]![0] = -1921; break;
                case "bad-alpha": positions[1]![2] = 1.1; break;
                case "no-entrance": element["entrance"] = "other"; break;
                case "condition": element["when"]!["skin.p2"] = "true"; break;
                case "ambiguous": element["visibleWhen"] = JObject.Parse("""{"source":"score.cleared","value":true}"""); break;
                case "script": element["script"] = "hidden"; break;
            }
            var files = PageFiles(document);
            if (error != "missing")
                files["pages/panel.json.br"] = error == "damaged" ? [1, 2, 3] : movieBytes(clip);
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Prepare((path, _) => files.GetValueOrDefault(path), "fixture", CancellationToken.None));
        }

        private static JObject scorecard() => JObject.Parse("""
            {"contract":"oms-skin-pages.v1","resultsV2":{"width":1920,"height":1080,
             "resources":[{"id":"art","path":"pages/result.png","variants":[
               {"when":{"score.ruleset":"mania","score.cleared":true,"score.grade":"SS"},"paths":["pages/top.png","pages/top2.png"]},
               {"when":{"score.cleared":true},"paths":["pages/pass.png"]}]}],
             "elements":[
               {"id":"art","type":"sprite","x":0,"y":0,"width":1920,"height":1080,"resource":"art","keepAspect":true},
               {"id":"grade","type":"text","x":0,"y":0,"width":230,"height":83,"fontSize":38,"p2X":1690,"source":"score.grade"},
               {"id":"label","type":"text","x":100,"y":150,"width":500,"height":80,"fontSize":24,"literal":"RANK","visibleWhen":{"source":"score.ruleset","value":"mania"}},
               {"id":"graph","type":"health-graph","x":20,"y":30,"width":500,"height":260,"visibleWhen":{"source":"score.has-health","value":true}},
               {"id":"pie","type":"judgement-chart","x":30,"y":750,"width":160,"height":160}
             ]}}
            """);

        [Test]
        public void TestTargetAmountCanUseDigitsButItsSignedDeltaNeedsText()
        {
            var source = scorecard();
            var page = source["resultsV2"]!;
            var digits = new JArray();
            for (int i = 0; i < 10; i++)
            {
                ((JArray)page["resources"]!).Add(new JObject { ["id"] = $"d{i}", ["path"] = $"pages/d{i}.png" });
                digits.Add($"d{i}");
            }

            var strip = page["elements"]![4]!;
            strip["type"] = "digits";
            strip["digits"] = digits;
            strip["source"] = "target.value";
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].Source, Is.EqualTo("target.value"));
            strip["source"] = "score.combo-break-notes";
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].Source, Is.EqualTo("score.combo-break-notes"));
            strip["source"] = "score.dead-measure";
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].Source, Is.EqualTo("score.dead-measure"));
            strip["source"] = "beatmap.level";
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].Source, Is.EqualTo("beatmap.level"));
            strip["source"] = "target.distance";
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].Source, Is.EqualTo("target.distance"));
            strip["advance"] = 16;
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].DigitAdvance, Is.EqualTo(16));
            foreach (int invalid in new[] { -1, 0, 161 })
            {
                strip["advance"] = invalid;
                Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
            }

            strip["advance"] = 16;
            strip["source"] = "target.sign";
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
            strip["source"] = "target.difference";
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [Test]
        public void TestResultSpriteCanSelectPartOfItsTexture()
        {
            var source = scorecard();
            var sprite = source["resultsV2"]!["elements"]![0]!;
            sprite["crop"] = new JArray(0.25, 0.125, 0.75, 0.5);
            var element = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[0];
            Assert.That(element.Crop, Is.EqualTo(new SkinPageRectangle(0.25, 0.125, 0.75, 0.5)));
            Assert.That(element.KeepAspect, Is.True);
        }

        [TestCase(0, "crop", "[0,0,1]")]
        [TestCase(0, "crop", "[0,0,1,1,0]")]
        [TestCase(0, "crop", "[0,0,1,0]")]
        [TestCase(0, "crop", "[-0.1,0,1,1]")]
        [TestCase(0, "crop", "[0,0.2,1,0.81]")]
        [TestCase(0, "crop", "[0.2,0,0.81,1]")]
        [TestCase(0, "crop", "[0,0,1,\"1\"]")]
        [TestCase(1, "crop", "[0,0,1,1]")]
        [TestCase(3, "crop", "[0,0,1,1]")]
        public void TestRejectInvalidCrop(int index, string key, string value)
        {
            var source = scorecard();
            source["resultsV2"]!["elements"]![index]![key] = JToken.Parse(value);
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [Test]
        public void TestDigitAdvanceKeepsLetterSpacingAndFitsLongerNumbers()
        {
            Assert.That(SkinResultsPageDisplay.FitDigits(142, 34, 4, 36), Is.EqualTo((34f, 36f)));
            Assert.That(SkinResultsPageDisplay.FitDigits(66, 18, 4, 16), Is.EqualTo((18f, 16f)));
            Assert.That(SkinResultsPageDisplay.FitDigits(142, 34, 6, null), Is.EqualTo((142f / 6, 142f / 6)));
            var (width, step) = SkinResultsPageDisplay.FitDigits(142, 34, 6, 36);
            Assert.That(width + 5 * step, Is.EqualTo(142).Within(0.001));
            Assert.That(step / width, Is.EqualTo(36f / 34).Within(0.001));
        }

        [Test]
        public void TestTextCanFollowTheOutsideEdgeOnEitherSide()
        {
            var source = scorecard();
            var text = source["resultsV2"]!["elements"]![1]!;
            text["p2Align"] = "right";
            var page = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!;
            Assert.That(page.Elements[1].Alignment, Is.EqualTo(SkinPageTextAlignment.Left));
            Assert.That(page.Elements[1].PlayerTwoAlignment, Is.EqualTo(SkinPageTextAlignment.Right));
            Assert.That(page.Elements[2].PlayerTwoAlignment, Is.Null);
        }

        [TestCase("beatmap.version")]
        [TestCase("beatmap.difficulty")]
        public void TestChartConditionMatchesTheSameLabelAsImageLookup(string field)
        {
            var source = scorecard();
            var label = source["resultsV2"]!["elements"]![1]!;
            label["source"] = field;
            label["images"] = new JObject { ["NORMAL 4"] = "art" };
            label["when"] = new JObject { [field] = "NORMAL 4" };
            var element = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[1];
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.BeatmapInfo!.DifficultyName = "Normal 4";
            var data = SkinResultsPageData.FromScore(score, 0);
            Assert.That(element.LabelImage(data), Is.EqualTo("art"));
            Assert.That(element.Matches(data), Is.True);
            score.BeatmapInfo.DifficultyName = "NORMAL 40";
            Assert.That(element.Matches(SkinResultsPageData.FromScore(score, 0)), Is.False);
        }

        [Test]
        public void TestSharedLevelColourAndBestLampUseTheirOwnComparisons()
        {
            var source = scorecard();
            var results = source["resultsV2"]!;
            var counter = results["elements"]![1]!;
            counter["when"] = new JObject { ["beatmap.difficulty"] = new JArray("NORMAL", "Insane") };
            var lamp = results["resources"]![0]!["variants"]![0]!;
            lamp["when"] = new JObject { ["best.clear-type"] = new JArray("NORMAL CLEAR", "CLEAR") };
            var page = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!;
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.BeatmapInfo!.DifficultyName = "Normal";
            score.Passed = false;
            var previous = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            previous.Passed = true;

            var resource = page.Resources.Single();
            var data = SkinResultsPageData.FromScore(score, 0, previousBest: previous);
            Assert.That(page.Elements[1].Matches(data), Is.True);
            Assert.That(resource.SelectPath(data), Is.AnyOf("pages/top.png", "pages/top2.png"));
            Assert.That(resource.SelectPath(SkinResultsPageData.FromScore(score, 0)), Is.EqualTo("pages/result.png"));
            score.BeatmapInfo.DifficultyName = "Normal 4";
            Assert.That(page.Elements[1].Matches(SkinResultsPageData.FromScore(score, 0)), Is.False);

            lamp["when"]!["best.clear-type"]![1] = "clear";
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Resources.Single().SelectPath(data), Is.EqualTo("pages/result.png"));
            counter["when"]!["beatmap.difficulty"]![1] = "normal";
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [Test]
        public void TestGraphPaletteAndGradeConditionsAreScopedToTheirSources()
        {
            var source = scorecard();
            var page = source["resultsV2"]!;
            var items = page["elements"]!;
            items[3]!["aboveThresholdColour"] = "ff100fff";
            items[3]!["gaugeColours"] = new JObject { ["HARD"] = "ff100fff", ["EX-HARD"] = "fff520ff" };
            items[4]!["colours"] = new JObject { ["hit.perfect"] = "00b4ffff", ["hit.miss"] = "ff0000ff" };
            items[1]!["when"] = new JObject
            {
                ["score.grade"] = new JArray("B", "C"),
                ["score.clear-type"] = new JArray("CLEAR", "HARD"),
                ["target.sign"] = "+",
                ["score.auto-scratch"] = true,
                ["beatmap.version"] = "NORMAL 4",
            };
            var elements = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements;
            Assert.That(elements[3].AboveThresholdColour, Is.EqualTo(0xff100fff));
            Assert.That(elements[3].GaugeColours!["EX-HARD"], Is.EqualTo(0xfff520ff));
            Assert.That(elements[3].GaugeColours!.ContainsKey("ex-hard"), Is.False);
            Assert.That(elements[4].JudgementColours!["hit.perfect"], Is.EqualTo(0x00b4ffff));
            Assert.That(elements[1].Conditions[0].Choices, Is.EqualTo(new[] { "B", "C" }));
            items[1]!["when"]!["score.grade"] = new JArray("A", "A");
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [TestCase(3, "aboveThresholdColour", "\"abcd\"")]
        [TestCase(4, "aboveThresholdColour", "\"ff0000ff\"")]
        [TestCase(3, "gaugeColours", "{}")]
        [TestCase(3, "gaugeColours", "[]")]
        [TestCase(3, "gaugeColours", "{\"\":\"ff0000ff\"}")]
        [TestCase(3, "gaugeColours", "{\"HARD\":\"abc\"}")]
        [TestCase(4, "gaugeColours", "{\"HARD\":\"ff0000ff\"}")]
        [TestCase(4, "colours", "{}")]
        [TestCase(4, "colours", "[]")]
        [TestCase(4, "colours", "{\"hit.miss.label\":\"ff0000ff\"}")]
        [TestCase(4, "colours", "{\"score.value\":\"ff0000ff\"}")]
        [TestCase(4, "colours", "{\"hit.unknown\":\"ff0000ff\"}")]
        [TestCase(4, "colours", "{\"hit.great\":\"zz0000ff\"}")]
        [TestCase(3, "colours", "{\"hit.great\":\"ff0000ff\"}")]
        [TestCase(0, "advance", "12")]
        [TestCase(4, "fullAtNoteRatio", "0.5")]
        public void TestRejectInvalidGraphAndDigitOptions(int index, string key, string value)
        {
            var source = scorecard();
            source["resultsV2"]!["elements"]![index]![key] = JToken.Parse(value);
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [Test]
        public void TestGaugePaletteHasBoundedKeysAndCount()
        {
            var source = scorecard();
            var graph = source["resultsV2"]!["elements"]![3]!;
            var palette = new JObject();
            graph["gaugeColours"] = palette;

            for (int i = 0; i < 32; i++)
                palette.Add($"mode-{i}", "ff0000ff");
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[3].GaugeColours, Has.Count.EqualTo(32));
            palette.Add("one-more", "ff0000ff");
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));

            graph["gaugeColours"] = new JObject { [new string('x', GameplaySkinOptionBudgets.MAX_LABEL_LENGTH + 1)] = "ff0000ff" };
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [Test]
        public void TestTimingBarCanUseAFractionOfNoteCount()
        {
            var source = scorecard();
            var bar = source["resultsV2"]!["elements"]![4]!;
            bar["type"] = "timing-bar";
            bar["resource"] = "art";
            bar["source"] = "score.fast";
            bar["fullAtNoteRatio"] = 0.5;
            Assert.That(SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[4].FullAtNoteRatio, Is.EqualTo(0.5));
            foreach (double invalid in new[] { 0, 0.001, 1.1, double.NaN })
            {
                bar["fullAtNoteRatio"] = invalid;
                Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
            }
        }

        [Test]
        public void TestFirstMatchingArrangementCanMoveAndHideBindingsWithoutChangingTheBasePage()
        {
            var source = scorecard();
            var page = source["resultsV2"]!;
            page["choiceOption"] = "frame";
            page["arrangements"] = JArray.Parse("""
                [{"when":{"skin.choice":["red","blue"],"score.ruleset":"mania"},"bounds":{"grade":[10,20,300,70,1500],"label":null}},
                 {"when":{"skin.choice":"red"},"bounds":{"grade":null}}]
                """);
            var definition = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!;
            var red = new GameplaySkinOptionChoice("red", "Red");
            var blue = new GameplaySkinOptionChoice("blue", "Blue");
            var choice = new GameplaySkinOptionDefinition("frame", "Frame", GameplaySkinOptionKind.Choice, "red",
                [red, blue], 0, 0, 0, [], [], GameplaySkinOptionEffect.None);
            definition.ValidateChoice([choice]);

            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            foreach (var frame in choice.Choices)
            {
                var layout = definition.Arrange(SkinResultsPageData.FromScore(score, 0, frame, true)).ToArray();
                Assert.That(layout.Select(item => item.Element.Id), Is.EqualTo(new[] { "art", "grade", "graph", "pie" }));
                Assert.That(layout[1].Bounds, Is.EqualTo(new SkinPageRectangle(10, 20, 300, 70, 1500)));
            }

            var fallback = definition.Arrange(SkinResultsPageData.FromScore(score, 0)).ToArray();
            Assert.That(fallback.Length, Is.EqualTo(5));
            Assert.That(fallback[1].Bounds, Is.EqualTo(new SkinPageRectangle(0, 0, 230, 83, 1690)));

            page["arrangements"]![0]!["when"]!["skin.choice"]![1] = "unknown";
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.ValidateChoice([choice]));
        }

        [TestCase("""{"when":{"skin.choice":[]},"bounds":{"grade":null}}""")]
        [TestCase("""{"when":{"skin.choice":["red","red"]},"bounds":{"grade":null}}""")]
        [TestCase("""{"when":{"skin.choice":["red",false]},"bounds":{"grade":null}}""")]
        [TestCase("""{"when":{"score.cleared":true},"bounds":{"grade":null}}""")]
        [TestCase("""{"when":{"score.ruleset":"mania"},"bounds":{}}""")]
        [TestCase("""{"when":{"score.ruleset":"mania"},"bounds":{"other":null}}""")]
        [TestCase("""{"when":{"score.ruleset":"mania"},"bounds":{"grade":[0,0,20,20,1901]}}""")]
        [TestCase("""{"when":{"score.ruleset":"mania"},"bounds":{"grade":[0,0,20,20,-1]}}""")]
        [TestCase("""{"when":{"score.ruleset":"mania"},"bounds":{"grade":[0,0,20]}}""")]
        [TestCase("""{"when":{"score.ruleset":"mania"},"bounds":{"grade":[0,0,20,true]}}""")]
        public void TestInvalidArrangementRejectedEvenWhenItWouldNotMatch(string item)
        {
            var source = scorecard();
            source["resultsV2"]!["arrangements"] = new JArray(JObject.Parse(item));
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestScorecardChoosesAnExactRetainedImageAndStableGradeBeforeGenericPass(bool retained)
        {
            var files = PageFiles(scorecard());
            foreach (string suffix in new[] { "top", "top2", "pass" })
                files["pages/" + suffix + ".png"] = files["pages/result.png"].ToArray();

            var capture = SkinPackageRevisionCapsuleFactory.Create(files.Select(file => SkinPackageCapturedEntry.CreateFile(file.Key, file.Value)).ToArray());
            using var capsule = capture.Capsule!;
            using var view = capsule.CreateResourceView();
            var prepared = GameplaySkinPreparedPackage.Prepare((path, _) => view.Get(path), capsule.ContentRevision, Guid.NewGuid(), null,
                CancellationToken.None, retained ? capsule.CaptureResourceReference : null).Pages!;
            var page = prepared.Document.ResultsV2!;
            Assert.That(prepared.Document.Results, Is.Null);
            Assert.That(page.Elements[1].Rectangle.PlayerTwoX, Is.EqualTo(1690));
            Assert.That(prepared.Resources, Is.Empty, "Only selected full-resolution alternatives should be decoded for display.");
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.Passed = true;
            score.Rank = ScoreRank.X;
            var data = SkinResultsPageData.FromScore(score, 0);
            var resource = page.Resources.Single();
            string path = resource.SelectPath(data);
            Assert.That(path, Is.AnyOf("pages/top.png", "pages/top2.png"));
            Assert.That(resource.SelectPath(SkinResultsPageData.FromScore(score, 123)), Is.EqualTo(path));
            files.Clear();
            using Image<Rgba32> image = prepared.Select(resource, data).CreateImage();
            Assert.That(image[0, 0], Is.EqualTo(new Rgba32(23, 77, 131, 255)));
            score.Rank = ScoreRank.B;
            Assert.That(resource.SelectPath(SkinResultsPageData.FromScore(score, 0)), Is.EqualTo("pages/pass.png"));
            score.Passed = false;
            Assert.That(resource.SelectPath(SkinResultsPageData.FromScore(score, 0)), Is.EqualTo("pages/result.png"));
        }

        [Test]
        public void TestPresentationComesFromTheApplicableOptionOnly()
        {
            var page = SkinPageCodec.Decode(DocumentBytes(scorecard())).ResultsV2!;
            var bms = new GameplaySkinOptionDefinition("left", "BMS", GameplaySkinOptionKind.Choice, "p1",
                [new GameplaySkinOptionChoice("p1", "Left"), new GameplaySkinOptionChoice("center-p2", "Right")],
                0, 0, 0, ["bms"], ["7k"], GameplaySkinOptionEffect.Presentation);
            var mania = new GameplaySkinOptionDefinition("right", "Mania", GameplaySkinOptionKind.Choice, "p2",
                [new GameplaySkinOptionChoice("p2", "Right")], 0, 0, 0, ["mania"], ["8k"], GameplaySkinOptionEffect.Presentation);
            var right = new Dictionary<string, string> { ["left"] = "center-p2" };
            Assert.That(page.ResolveOptions([bms, mania], new SkinSelectionScope("bms", 7), null).PlayerTwo, Is.False);
            Assert.That(page.ResolveOptions([bms, mania], new SkinSelectionScope("bms", 7), right).PlayerTwo, Is.True);
            Assert.That(page.ResolveOptions([bms, mania], new SkinSelectionScope("bms", 14), right).PlayerTwo, Is.False);
            Assert.That(page.ResolveOptions([bms, mania], new SkinSelectionScope("mania", 8), null).PlayerTwo, Is.True);
        }

        [TestCase("missing")]
        [TestCase("unknown")]
        public void TestScorecardChoiceMustMatchAnActualDeclaredOption(string error)
        {
            var source = scorecard();
            var page = source["resultsV2"]!;
            page["choiceOption"] = "frame";
            page["resources"]![0]!["variants"]![0]!["when"]!["skin.choice"] = "blue";
            var definition = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!;
            var choice = new GameplaySkinOptionDefinition("frame", "Frame", GameplaySkinOptionKind.Choice, "red",
                [new GameplaySkinOptionChoice("red", "Red")], 0, 0, 0, [], [], GameplaySkinOptionEffect.None);
            Assert.Throws<InvalidDataException>(() => definition.ValidateChoice(error == "missing" ? null : [choice]));
            page["resources"]![0]!["variants"]![0]!["when"]!["skin.choice"] = "red";
            SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.ValidateChoice([choice]);
        }

        [Test]
        public void TestScorecardUsesExactLabelArtAndFallsBackForUnrecognisedDifficulties()
        {
            var source = scorecard();
            var element = source["resultsV2"]!["elements"]![1]!;
            element["source"] = "beatmap.version";
            element["images"] = new JObject { ["HYPER 10"] = "art" };
            var definition = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[1];
            var score = TestResources.CreateTestScoreInfo(new ManiaRuleset().RulesetInfo);
            score.BeatmapInfo!.DifficultyName = "Hyper 10";
            Assert.That(definition.LabelImage(SkinResultsPageData.FromScore(score, 0)), Is.EqualTo("art"));
            element["source"] = "beatmap.difficulty";
            definition = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!.Elements[1];
            Assert.That(definition.LabelImage(SkinResultsPageData.FromScore(score, 0)), Is.EqualTo("art"));
            Assert.That(SkinResultsPageData.FromScore(score, 0).GetText("beatmap.level"), Is.Empty);
            score.BeatmapInfo.DifficultyName = "Hyper 10 EX";
            Assert.That(definition.LabelImage(SkinResultsPageData.FromScore(score, 0)), Is.Null);
        }

        [Test]
        public void TestScoreTargetOnlyUsesValidatedOptionsApplicableToTheCurrentScore()
        {
            var source = scorecard();
            source["resultsV2"]!["scoreTarget"] = JObject.Parse("""
                {"option":"goal","visibleOption":"show","percentOption":"percentage","policies":{"letter":"aaa","rate":"floor-percent"}}
                """);
            var page = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!;
            var goal = new GameplaySkinOptionDefinition("goal", "Goal", GameplaySkinOptionKind.Choice, "letter",
                [new GameplaySkinOptionChoice("letter", "AAA"), new GameplaySkinOptionChoice("rate", "%")],
                0, 0, 0, ["bms"], [], GameplaySkinOptionEffect.None);
            var show = new GameplaySkinOptionDefinition("show", "Show", GameplaySkinOptionKind.Toggle, "true", [],
                0, 0, 0, [], [], GameplaySkinOptionEffect.None);
            var rate = new GameplaySkinOptionDefinition("percentage", "Percent", GameplaySkinOptionKind.Number, "80", [],
                0, 100, 1, [], [], GameplaySkinOptionEffect.None);
            var overrides = new Dictionary<string, string> { ["goal"] = "rate", ["percentage"] = "67" };
            var scope = new SkinSelectionScope("bms", 7);
            page.ValidateChoice([goal, show, rate]);
            Assert.That(page.ResolveOptions([goal, show, rate], scope, overrides).Target, Is.EqualTo(new SkinResultsTarget("floor-percent", null, 67)));
            Assert.That(page.ResolveOptions([goal, show, rate], new SkinSelectionScope("mania", 8), overrides).Target.Primary, Is.Null);
            overrides["percentage"] = "101";
            Assert.That(page.ResolveOptions([goal, show, rate], scope, overrides).Target.Percent, Is.EqualTo(80));
            overrides["show"] = "false";
            Assert.That(page.ResolveOptions([goal, show, rate], scope, overrides).Target.Primary, Is.Null);
            Assert.Throws<InvalidDataException>(() => page.ValidateChoice([goal, show]));
            source["resultsV2"]!["scoreTarget"]!["policies"]!["missing"] = "none";
            var unknown = SkinPageCodec.Decode(DocumentBytes(source)).ResultsV2!;
            Assert.Throws<InvalidDataException>(() => unknown.ValidateChoice([goal, show, rate]));
        }

        [TestCase("path")]
        [TestCase("no-condition")]
        [TestCase("bad-outcome")]
        [TestCase("too-many")]
        [TestCase("bad-side")]
        [TestCase("bad-side-align")]
        [TestCase("sprite-side-align")]
        [TestCase("duplicate-graph")]
        [TestCase("old-statistics")]
        [TestCase("literal-and-source")]
        [TestCase("digits")]
        [TestCase("legacy-page")]
        [TestCase("unknown-font")]
        [TestCase("cover-sprite")]
        [TestCase("cover-partial")]
        [TestCase("timing-source")]
        [TestCase("missing-label")]
        [TestCase("duplicate-label")]
        [TestCase("target-policy")]
        public void TestScorecardVariantsAndGeometryAreClosed(string error)
        {
            var source = scorecard();
            var page = source["resultsV2"]!;
            var choice = page["resources"]![0]!["variants"]![0]!;
            var elements = (JArray)page["elements"]!;
            switch (error)
            {
                case "unknown-font": elements[1]!["font"] = "system"; break;
                case "cover-sprite": elements[0]!["cover"] = true; break;
                case "cover-partial":
                    elements[4]!["type"] = "animation";
                    elements[4]!["path"] = "pages/motion.json.br";
                    elements[4]!["textures"] = new JArray("art");
                    elements[4]!["cover"] = true;
                    break;
                case "timing-source":
                    elements[4]!["type"] = "timing-bar";
                    elements[4]!["resource"] = "art";
                    elements[4]!["source"] = "score.value";
                    break;
                case "missing-label": elements[1]!["images"] = new JObject { ["AAA"] = "unknown" }; break;
                case "duplicate-label": elements[1]!["images"] = new JObject { ["AA"] = "art", ["aa"] = "art" }; break;
                case "target-policy": page["scoreTarget"] = new JObject { ["option"] = "x", ["policies"] = new JObject { ["a"] = "arbitrary" } }; break;
                case "path": choice["paths"]![1] = "../escape.png"; break;
                case "no-condition": choice["when"] = new JObject(); break;
                case "bad-outcome": choice["when"]!["score.cleared"] = "true"; break;
                case "too-many": choice["paths"] = new JArray(Enumerable.Range(0, 129).Select(i => $"{i}.png")); break;
                case "bad-side": elements[1]!["p2X"] = 1691; break;
                case "bad-side-align": elements[1]!["p2Align"] = "edge"; break;
                case "sprite-side-align": elements[0]!["p2Align"] = "left"; break;
                case "duplicate-graph": elements[4]!["type"] = "health-graph"; break;
                case "old-statistics": elements[4]!["type"] = "native-statistics"; break;
                case "literal-and-source": elements[1]!["literal"] = "fixed"; break;
                case "digits":
                    elements[4]!["type"] = "digits";
                    elements[4]!["digits"] = new JArray(Enumerable.Repeat("art", 10));
                    elements[4]!["source"] = "score.value";
                    break;
                case "legacy-page":
                    source["results"] = page;
                    source.Remove("resultsV2");
                    break;
            }
            Assert.Throws<InvalidDataException>(() => SkinPageCodec.Decode(DocumentBytes(source)));
        }

        [Test]
        public void TestUnusedAlternativeStillRequiresPixelsAtTheAuthorBoundary()
        {
            var files = PageFiles(scorecard());
            files["pages/top.png"] = files["pages/top2.png"] = files["pages/result.png"];
            Assert.Throws<InvalidDataException>(() => GameplaySkinPreparedPackage.Prepare((path, _) => files.GetValueOrDefault(path),
                "test", Guid.NewGuid(), null, CancellationToken.None));
        }

        [Test]
        public void TestAbsentPagesDoNotReadAnyPageImage()
        {
            var reads = new List<string>();
            GameplaySkinPreparedPackage prepared = GameplaySkinPreparedPackage.Prepare((path, _) =>
            {
                reads.Add(path);
                return null;
            }, "revision", Guid.NewGuid(), null, CancellationToken.None);
            Assert.That(prepared.Pages, Is.Null);
            Assert.That(reads, Is.EqualTo(new[] { SkinPageContracts.FILE_NAME, GameplaySkinSceneContracts.MANIFEST_FILE_NAME }));
        }
    }
}
