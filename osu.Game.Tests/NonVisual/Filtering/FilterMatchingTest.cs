// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using osu.Framework.Bindables;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics.Carousel;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Filter;
using osu.Game.Rulesets.Mods;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;

namespace osu.Game.Tests.NonVisual.Filtering
{
    [TestFixture]
    public class FilterMatchingTest
    {
        private const string web_chart = "https://oms.zdamexy.work/beatmaps?";
        private const string chart_md5 = "0123456789abcdef0123456789abcdef";
        private const string chart_sha256 = chart_md5 + chart_md5;

        [TestCase("Precise", 2, 1)]
        [TestCase("Missing", 0, 0)]
        [TestCase(web_chart + "ruleset=bms&md5=" + chart_md5, 1, 1)]
        public async Task TestStarLookupOnlyReadsMatchingVisibleCharts(string query, int lookups, int count)
        {
            var target = bmsConvertBeatmap();
            target.Metadata.Title = "Precise";
            target.MD5Hash = chart_md5;
            var easy = bmsConvertBeatmap();
            easy.Metadata.Title = "Precise";
            var hidden = bmsConvertBeatmap();
            hidden.Metadata.Title = "Precise";
            hidden.Hidden = true;
            var items = new[] { bmsConvertBeatmap(), hidden, easy, target }.Select(b => new CarouselItem(b)).ToList();
            var criteria = new FilterCriteria { Ruleset = nativeManiaBeatmap().Ruleset, AllowConvertedBeatmaps = true, SearchText = query };
            criteria.UserStarDifficulty.Min = 2;
            var reads = new List<BeatmapInfo>();
            var matching = new BeatmapCarouselFilterMatching(() => criteria, (charts, _, _) =>
            {
                reads.AddRange(charts);
                return Task.FromResult<IReadOnlyDictionary<Guid, double>>(reads.ToDictionary(b => b.ID, b => b == target ? 3.2 : 1.2));
            });

            var results = await matching.Run(items, CancellationToken.None);
            Assert.That(reads, Has.Count.EqualTo(lookups));
            Assert.That(results.Select(item => item.Model), Is.EqualTo(new[] { target }.Take(count)));
            Assert.That(matching.BeatmapItemsCount, Is.EqualTo(count));
        }

        [TestCase("BF1C987A", true)]
        [TestCase("bf1c987a7d0f511d5d5ad8deea7844a1 bpm<200", true)]
        [TestCase("BF1C987A bpm>200", false)]
        [TestCase("bf1c987", false)]
        [TestCase("7d0f511d", false)]
        public void TestFindChartByOriginalMd5(string query, bool matches)
        {
            var chart = bmsConvertBeatmap();
            chart.MD5Hash = "bf1c987a7d0f511d5d5ad8deea7844a1";
            chart.BPM = 172;
            var criteria = new FilterCriteria();
            FilterQueryParser.ApplyQueries(criteria, query);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.EqualTo(matches));
        }

        [Test]
        public void TestShortHashAlsoFindsTitlesAndOnlineIds()
        {
            var chart = nativeManiaBeatmap();
            chart.MD5Hash = chart_md5;
            chart.Metadata.Title = "Deadbeef";
            chart.OnlineID = 12345678;
            var criteria = new FilterCriteria { SearchText = chart_md5 };
            criteria.SearchText = "deadbeef";
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.True);
            criteria.SearchText = "12345678";
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.True);
            chart.Metadata.Title = new string('e', 32);
            criteria.SearchText = chart.Metadata.Title;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
        }

        [Test]
        public void TestOmsBmsLinkUsesBothHashesWithinTheSelectedModeAndSet()
        {
            var chart = bmsConvertBeatmap();
            chart.MD5Hash = chart_md5;
            chart.Hash = chart_sha256;
            chart.Difficulty = new BeatmapDifficulty { CircleSize = 9 };
            chart.LocalFilePath = "hyper.pms";
            chart.BeatmapSet = new BeatmapSetInfo();

            var criteria = new FilterCriteria { BmsPlayMode = OmsPlayMode.Pms9K };
            FilterQueryParser.ApplyQueries(criteria, $"  {web_chart}ruleset=bms&md5={chart_md5.ToUpperInvariant()}&sha256={chart_sha256}  ");
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.True);
            criteria.BmsPlayMode = OmsPlayMode.Bms7K;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
            criteria.BmsPlayMode = OmsPlayMode.Pms9K;
            criteria.SelectedBeatmapSet = chart.BeatmapSet;
            chart.Hash = new string('f', 64);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
            chart.Hash = chart_sha256;
            chart.MD5Hash = new string('e', 32);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
        }

        [TestCase(2609797, 5843600, true)]
        [TestCase(-1, 5843600, true)] // The native folder importer keeps the difficulty ID only.
        [TestCase(2609798, 5843600, false)]
        [TestCase(2609797, 5843601, false)]
        [TestCase(2609797, -1, false)]
        public void TestOmsManiaLinkSelectsOneDifficulty(int sid, int bid, bool matches)
        {
            var chart = nativeManiaBeatmap();
            chart.BeatmapSet = new BeatmapSetInfo { OnlineID = sid };
            chart.OnlineID = bid;
            var criteria = new FilterCriteria();
            FilterQueryParser.ApplyQueries(criteria, web_chart + "ruleset=mania&sid=2609797&bid=5843600");
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.EqualTo(matches));
        }

        [Test]
        public void TestOmsBoardLinkRespectsOtherFiltersAndClearsOnNewSearch()
        {
            var chart = nativeManiaBeatmap();
            chart.MD5Hash = chart_md5;
            chart.OnlineID = 123;
            chart.BPM = 140;
            var criteria = new FilterCriteria { SearchText = "456" };
            const string url = web_chart + "ruleset=mania&md5=" + chart_md5 + "&group=original%2B4k&page=2";
            FilterQueryParser.ApplyQueries(criteria, url + " bpm>=160");
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
            chart.BPM = 160;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.True);
            criteria.SearchText = "123";
            chart.MD5Hash = string.Empty;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.True);
            criteria.SearchText = "different";
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
            criteria.SearchText = string.Empty;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.True);
        }

        [TestCase("https://oms.zdamexy.work.example/beatmaps?ruleset=mania&sid=2&bid=3")]
        [TestCase("http://oms.zdamexy.work/beatmaps?ruleset=mania&sid=2&bid=3")]
        [TestCase("https://oms.zdamexy.work:8443/beatmaps?ruleset=mania&sid=2&bid=3")]
        [TestCase("https://someone@oms.zdamexy.work/beatmaps?ruleset=mania&sid=2&bid=3")]
        [TestCase("https://oms.zdamexy.work/beatmapsets?ruleset=mania&sid=2&bid=3")]
        [TestCase(web_chart + "ruleset=mania&sid=2&bid=3&%62id=3")]
        [TestCase(web_chart + "ruleset=mania&sid=2")]
        [TestCase(web_chart + "ruleset=mania&bid=3")]
        [TestCase(web_chart + "ruleset=mania&sid=0&bid=3")]
        [TestCase(web_chart + "ruleset=mania&sid=2&bid=3&md5=" + chart_md5)]
        [TestCase(web_chart + "ruleset=mania&md5=" + chart_md5 + "&sha256=bad")]
        [TestCase(web_chart + "ruleset=bms&md5=" + chart_md5)]
        [TestCase(web_chart + "ruleset=bms&sid=2&bid=3")]
        public void TestUnrelatedOrAmbiguousLinkDoesNotSelectDifficulty(string query)
        {
            var chart = nativeManiaBeatmap();
            chart.OnlineID = 3;
            chart.MD5Hash = chart_md5;
            chart.Hash = chart_sha256;
            chart.BeatmapSet = new BeatmapSetInfo { OnlineID = 2 };
            var criteria = new FilterCriteria();
            FilterQueryParser.ApplyQueries(criteria, query);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
        }

        [TestCase("song (Extended Mix)", "\"Extended Mix\"", true)]
        [TestCase("song Extended Mixer", "\"Extended Mix\"", false)]
        [TestCase("song (+PLUS) mix", "\"+PLUS\"", true)]
        [TestCase("song Extended Mix", "\"Extended Mix\"!", false)]
        public void TestQuotedPhraseAtPunctuation(string title, string search, bool matches)
        {
            var beatmap = getExampleBeatmap();
            beatmap.Metadata.Title = title;

            var criteria = new FilterCriteria { SearchText = search };
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(beatmap, criteria), Is.EqualTo(matches));
        }

        private BeatmapInfo getExampleBeatmap() => new BeatmapInfo
        {
            Ruleset = new RulesetInfo
            {
                ShortName = "osu",
                OnlineID = 0
            },
            StarRating = 4.0d,
            Difficulty = new BeatmapDifficulty
            {
                ApproachRate = 5.0f,
                DrainRate = 3.0f,
                CircleSize = 2.0f,
            },
            Metadata = new BeatmapMetadata
            {
                Artist = "The Artist",
                ArtistUnicode = "check unicode too",
                Title = "Title goes here",
                TitleUnicode = "TitleUnicode goes here",
                Author = { Username = "The Author" },
                Source = "unit tests",
                Tags = "look for tags too",
                UserTags =
                {
                    "song representation/simple",
                    "style/clean",
                }
            },
            DifficultyName = "version as well",
            Length = 2500,
            BPM = 160,
            BeatDivisor = 12,
            Status = BeatmapOnlineStatus.Loved
        };

        [Test]
        public void TestCriteriaMatchingNoRuleset()
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria();
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.False(carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingSpecificRuleset()
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { ShortName = "catch" }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.True(carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingConvertedBeatmaps()
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.False(carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingConvertedBeatmapsForCustomRulesets()
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = -1 },
                AllowConvertedBeatmaps = true
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.False(carouselItem.Filtered.Value);
        }

        private static BeatmapInfo nativeManiaBeatmap() => new BeatmapInfo
        {
            Ruleset = new RulesetInfo { ShortName = "mania", OnlineID = 3 },
            Metadata = new BeatmapMetadata(),
        };

        private static BeatmapInfo bmsConvertBeatmap() => new BeatmapInfo
        {
            Ruleset = new RulesetInfo { ShortName = "bms", OnlineID = -1 },
            Metadata = new BeatmapMetadata(),
        };

        [TestCase(OmsPlayMode.Bms5K, 5)]
        [TestCase(OmsPlayMode.Bms7K, 7)]
        [TestCase(OmsPlayMode.Bms14K, 14)]
        [TestCase(OmsPlayMode.Pms9K, 9)]
        public void TestBmsPlayModeFiltersMixedSetDifficulties(OmsPlayMode mode, int expectedKeys)
        {
            var set = new BeatmapSetInfo();
            var charts = new[]
            {
                makeChart(5, "five.bms"),
                makeChart(7, "seven.bme"),
                makeChart(14, "fourteen.bms"),
                makeChart(9, "legacy-nine.bms"),
                makeChart(9, "popn.pms"),
                nativeManiaBeatmap(),
            };

            foreach (var chart in charts)
                chart.BeatmapSet = set;

            var criteria = new FilterCriteria
            {
                Ruleset = charts[0].Ruleset,
                BmsPlayMode = mode,
                ConvertedBeatmaps = ConvertedBeatmapsDisplay.Shown,
            };

            var expected = charts.Where(chart => chart.Ruleset.ShortName == "bms" && chart.Difficulty.CircleSize == expectedKeys).ToArray();
            Assert.That(charts.Where(chart => BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria)), Is.EquivalentTo(expected));

            criteria.SelectedBeatmapSet = set;
            criteria.SearchText = "a search that would otherwise exclude all of the charts";
            Assert.That(charts.Where(chart => BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria)), Is.EquivalentTo(expected));

            static BeatmapInfo makeChart(int keys, string fileName)
            {
                var chart = bmsConvertBeatmap();
                chart.Difficulty = new BeatmapDifficulty { CircleSize = keys };
                chart.LocalFilePath = fileName;
                return chart;
            }
        }

        [Test]
        public void TestConvertedBeatmapsHiddenShowsOnlyNative()
        {
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { ShortName = "mania", OnlineID = 3 },
                ConvertedBeatmaps = ConvertedBeatmapsDisplay.Hidden,
            };

            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(nativeManiaBeatmap(), criteria), Is.True);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(bmsConvertBeatmap(), criteria), Is.False);
        }

        [Test]
        public void TestConvertedBeatmapsShownShowsNativeAndConverts()
        {
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { ShortName = "mania", OnlineID = 3 },
                ConvertedBeatmaps = ConvertedBeatmapsDisplay.Shown,
            };

            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(nativeManiaBeatmap(), criteria), Is.True);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(bmsConvertBeatmap(), criteria), Is.True);
        }

        [Test]
        public void TestConvertedBeatmapsConvertedOnlyHidesNative()
        {
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { ShortName = "mania", OnlineID = 3 },
                ConvertedBeatmaps = ConvertedBeatmapsDisplay.ConvertedOnly,
            };

            // Native mania charts are hidden; only the BMS convert remains.
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(nativeManiaBeatmap(), criteria), Is.False);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(bmsConvertBeatmap(), criteria), Is.True);
        }

        [Test]
        public void TestAllowConvertedBeatmapsProjection()
        {
            // The boolean projection (used by star-rating lookup gating) is true whenever converts aren't hidden.
            Assert.That(new FilterCriteria { ConvertedBeatmaps = ConvertedBeatmapsDisplay.Hidden }.AllowConvertedBeatmaps, Is.False);
            Assert.That(new FilterCriteria { ConvertedBeatmaps = ConvertedBeatmapsDisplay.Shown }.AllowConvertedBeatmaps, Is.True);
            Assert.That(new FilterCriteria { ConvertedBeatmaps = ConvertedBeatmapsDisplay.ConvertedOnly }.AllowConvertedBeatmaps, Is.True);

            // Assigning the boolean maps back onto the tri-state (cannot express ConvertedOnly).
            var criteria = new FilterCriteria { ConvertedBeatmaps = ConvertedBeatmapsDisplay.ConvertedOnly };
            criteria.AllowConvertedBeatmaps = false;
            Assert.That(criteria.ConvertedBeatmaps, Is.EqualTo(ConvertedBeatmapsDisplay.Hidden));
            criteria.AllowConvertedBeatmaps = true;
            Assert.That(criteria.ConvertedBeatmaps, Is.EqualTo(ConvertedBeatmapsDisplay.Shown));
        }

        [Test]
        public void TestUnratedConversionRequiresAnActualRatingForStarFilters()
        {
            var chart = getExampleBeatmap();
            chart.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            chart.StarRating = 46;
            var criteria = new FilterCriteria { Ruleset = new RulesetInfo { ShortName = "mania" }, AllowConvertedBeatmaps = true };
            var failed = new Dictionary<Guid, double> { [chart.ID] = -1 };

            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria, failed), Is.True);
            criteria.StarDifficulty.Min = 30;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria), Is.False);
            criteria.StarDifficulty = new FilterCriteria.OptionalRange<double> { Max = 5 };
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria, failed), Is.False);
            criteria.StarDifficulty = default;
            criteria.UserStarDifficulty.Max = 5;
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria, failed), Is.False);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(chart, criteria, new Dictionary<Guid, double> { [chart.ID] = 0 }), Is.True);
        }

        [Test]
        public void TestCriteriaMatchingUsesResolvedConvertedStarRating()
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            exampleBeatmapInfo.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            exampleBeatmapInfo.StarRating = 1.0d;

            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { ShortName = "mania" },
                AllowConvertedBeatmaps = true,
                UserStarDifficulty = new FilterCriteria.OptionalRange<double>
                {
                    Min = 3.0d,
                    Max = 4.0d,
                    IsLowerInclusive = true,
                    IsUpperInclusive = true,
                }
            };

            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(exampleBeatmapInfo, criteria), Is.False);
            Assert.That(BeatmapCarouselFilterMatching.CheckCriteriaMatch(exampleBeatmapInfo, criteria, new Dictionary<Guid, double>
            {
                [exampleBeatmapInfo.ID] = 3.5d,
            }), Is.True);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void TestCriteriaMatchingRangeMin(bool inclusive)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true,
                ApproachRate = new FilterCriteria.OptionalRange<float>
                {
                    IsLowerInclusive = inclusive,
                    Min = 5.0f
                }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(!inclusive, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public void TestCriteriaMatchingRangeMax(bool inclusive)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true,
                BPM = new FilterCriteria.OptionalRange<double>
                {
                    IsUpperInclusive = inclusive,
                    Max = 160d
                }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(!inclusive, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("artist", false)]
        [TestCase("artist title author", false)]
        [TestCase("an artist", true)]
        [TestCase("tags too", false)]
        [TestCase("version", false)]
        [TestCase("an auteur", true)]
        [TestCase("unit", false)]
        public void TestCriteriaMatchingTerms(string terms, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true,
                SearchText = terms
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("\"artist\"", false)]
        [TestCase("\"arti\"", true)]
        [TestCase("\"artist title author\"", true)]
        [TestCase("\"artist\" \"title\" \"author\"", false)]
        [TestCase("\"an artist\"", true)]
        [TestCase("\"tags too\"", false)]
        [TestCase("\"tags to\"", true)]
        [TestCase("\"version\"", false)]
        [TestCase("\"an auteur\"", true)]
        [TestCase("\"Artist\"!", true)]
        [TestCase("\"The Artist\"!", false)]
        [TestCase("\"the artist\"!", false)]
        [TestCase("\"unit tests\"!", false)]
        [TestCase("\"\\\"", true)] // nasty case, covers properly escaping user input in underlying regex.
        public void TestCriteriaMatchingExactTerms(string terms, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true,
                SearchText = terms
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("", false)]
        [TestCase("The", false)]
        [TestCase("THE", false)]
        [TestCase("author", false)]
        [TestCase("the author", false)]
        [TestCase("the author AND then something else", true)]
        [TestCase("unknown", true)]
        public void TestCriteriaMatchingCreator(string creatorName, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Creator = new FilterCriteria.OptionalTextFilter { SearchTerm = creatorName }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("\"quoted words\"", false)]
        [TestCase("\"the artist\"", false)]
        [TestCase("the artist \"quoted words\"", false)]
        [TestCase("\"unknown\"", true)]
        public void TestCriteriaMatchingTermsAdjacentToPunctuation(string terms, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            exampleBeatmapInfo.Metadata.Title = "the artist \"quoted words\"";
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true,
                SearchText = terms
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("~quoted words~", false)]
        [TestCase("the artist", false)]
        [TestCase("the artist ~quoted words~", false)]
        [TestCase("~unknown~", true)]
        public void TestCriteriaMatchingTermsAdjacentToMathSymbols(string terms, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            exampleBeatmapInfo.Metadata.Title = "the artist ~quoted words~";
            var criteria = new FilterCriteria
            {
                Ruleset = new RulesetInfo { OnlineID = 6 },
                AllowConvertedBeatmaps = true,
                SearchText = terms
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingCreatorUsesBmsDisplayCreatorFallback()
        {
            var beatmap = getExampleBeatmap();
            beatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            beatmap.Metadata.Author.Username = string.Empty;
            beatmap.Metadata.RulesetDataJson = "{\"chart_metadata\":{\"sub_artist\":\"obj: Test Charter\"}}";

            var criteria = new FilterCriteria
            {
                Creator = new FilterCriteria.OptionalTextFilter { SearchTerm = "Test Charter" }
            };

            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            Assert.IsFalse(carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingArtistDoesNotMatchBmsCreatorSuffix()
        {
            var beatmap = getExampleBeatmap();
            beatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            beatmap.Metadata.Artist = "Test Artist /obj: Test Charter";
            beatmap.Metadata.ArtistUnicode = "Test Artist /obj: Test Charter";

            var criteria = new FilterCriteria
            {
                Artist = new FilterCriteria.OptionalTextFilter { SearchTerm = "Test Charter" }
            };

            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            Assert.IsTrue(carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("", false)]
        [TestCase("Goes", false)]
        [TestCase("GOES", false)]
        [TestCase("goes", false)]
        [TestCase("title goes", false)]
        [TestCase("title goes AND then something else", true)]
        [TestCase("titleunicode", false)]
        [TestCase("unknown", true)]
        public void TestCriteriaMatchingTitle(string titleName, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Title = new FilterCriteria.OptionalTextFilter { SearchTerm = titleName }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("", false)]
        [TestCase("The", false)]
        [TestCase("THE", false)]
        [TestCase("artist", false)]
        [TestCase("the artist", false)]
        [TestCase("the artist AND then something else", true)]
        [TestCase("unicode too", false)]
        [TestCase("unknown", true)]
        [TestCase("\"Artist\"!", true)]
        [TestCase("\"The Artist\"!", false)]
        [TestCase("\"the artist\"!", false)]
        public void TestCriteriaMatchingArtist(string artistName, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Artist = new FilterCriteria.OptionalTextFilter { SearchTerm = artistName }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("", false)]
        [TestCase("artist", false)]
        [TestCase("unknown", true)]
        public void TestCriteriaMatchingArtistWithNullUnicodeName(string artistName, bool filtered)
        {
            var exampleBeatmapInfo = getExampleBeatmap();
            exampleBeatmapInfo.Metadata.ArtistUnicode = string.Empty;

            var criteria = new FilterCriteria
            {
                Artist = new FilterCriteria.OptionalTextFilter { SearchTerm = artistName }
            };
            var carouselItem = new CarouselBeatmap(exampleBeatmapInfo);
            carouselItem.Filter(criteria);
            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [TestCase("202010", true)]
        [TestCase("20201010", false)]
        [TestCase("153", true)]
        [TestCase("1535", false)]
        public void TestCriteriaMatchingBeatmapIDs(string query, bool filtered)
        {
            var beatmap = getExampleBeatmap();
            beatmap.OnlineID = 20201010;
            beatmap.BeatmapSet = new BeatmapSetInfo { OnlineID = 1535 };

            var criteria = new FilterCriteria { SearchText = query };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        [TestCase("artist")]
        [TestCase("unicode")]
        public void TestCriteriaNotMatchingArtist(string excludedTerm)
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                Artist = new FilterCriteria.OptionalTextFilter { SearchTerm = excludedTerm, ExcludeTerm = true }
            };

            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.True(carouselItem.Filtered.Value);
        }

        [TestCase("simple", false)]
        [TestCase("\"style/clean\"", false)]
        [TestCase("\"style/clean\"!", false)]
        [TestCase("iNiS-style", true)]
        [TestCase("\"reading/visually dense\"!", true)]
        public void TestCriteriaMatchingUserTags(string query, bool filtered)
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria { UserTags = [new FilterCriteria.OptionalTextFilter { SearchTerm = query }] };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(filtered, carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingMultipleTagsAtOnce()
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                UserTags =
                [
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"song representation/simple\"!" },
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"style/clean\"!" }
                ]
            };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(false, carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaAllTagFiltersMustMatch()
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                UserTags =
                [
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"song representation/simple\"!" },
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"style/dirty\"!" }
                ]
            };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(true, carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaMatchingTagExcluded()
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                UserTags =
                [
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"song representation/simple\"!", ExcludeTerm = true },
                ]
            };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(true, carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCriteriaOneTagIncludedAndOneTagExcluded()
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria
            {
                UserTags =
                [
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"song representation/simple\"!" },
                    new FilterCriteria.OptionalTextFilter { SearchTerm = "\"style/clean\"!", ExcludeTerm = true }
                ]
            };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(true, carouselItem.Filtered.Value);
        }

        [Test]
        public void TestBeatmapMustHaveAtLeastOneTagIfUserTagFilterActive()
        {
            var beatmap = getExampleBeatmap();
            var criteria = new FilterCriteria { UserTags = [new FilterCriteria.OptionalTextFilter { SearchTerm = "simple" }] };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.BeatmapInfo.Metadata.UserTags.Clear();
            carouselItem.Filter(criteria);

            ClassicAssert.True(carouselItem.Filtered.Value);
        }

        [Test]
        public void TestCustomRulesetCriteria([Values(null, true, false)] bool? matchCustomCriteria)
        {
            var beatmap = getExampleBeatmap();

            var customCriteria = matchCustomCriteria is bool match ? new CustomCriteria(match) : null;
            var criteria = new FilterCriteria { RulesetCriteria = customCriteria };
            var carouselItem = new CarouselBeatmap(beatmap);
            carouselItem.Filter(criteria);

            ClassicAssert.AreEqual(matchCustomCriteria == false, carouselItem.Filtered.Value);
        }

        [TestCase("title!=Title", new[] { 2, 4, 6 })]
        [TestCase("title!=\"Title1\"", new[] { 2, 3, 4, 5, 6 })]
        [TestCase("title!=\"Title1\"!", new[] { 2, 3, 4, 5, 6 })]
        public void TestNotEqualSearchForTextFilters(string query, int[] expectedBeatmapIndexes)
        {
            string[] titles =
            [
                "Title1",
                "Title1",
                "My[Favourite]Song",
                "Title",
                "Another One",
                "Diff in title",
                "a",
            ];

            var carouselBeatmaps = titles.Select(title => new CarouselBeatmap(new BeatmapInfo
            {
                Metadata = new BeatmapMetadata
                {
                    Title = title,
                },
            })).ToList();

            var criteria = new FilterCriteria();
            FilterQueryParser.ApplyQueries(criteria, query);
            carouselBeatmaps.ForEach(b => b.Filter(criteria));

            int[] visibleBeatmaps = carouselBeatmaps
                                    .Where(b => !b.Filtered.Value)
                                    .Select(b => carouselBeatmaps.IndexOf(b)).ToArray();
            Assert.That(visibleBeatmaps, Is.EqualTo(expectedBeatmapIndexes));
        }

        [Test]
        public void TestNotEqualSearchForNumberFilters()
        {
            double[] starRatings =
            [
                2.78,
                1.78,
                1.55,
                3.78,
                1.78,
                1.55,
                2.78
            ];

            var carouselBeatmaps = starRatings.Select(starRating => new CarouselBeatmap(new BeatmapInfo
            {
                StarRating = starRating,
            })).ToList();

            var criteria = new FilterCriteria();

            FilterQueryParser.ApplyQueries(criteria, "star!=1.78");
            carouselBeatmaps.ForEach(b => b.Filter(criteria));

            int[] visibleBeatmaps = carouselBeatmaps
                                    .Where(b => !b.Filtered.Value)
                                    .Select(b => carouselBeatmaps.IndexOf(b)).ToArray();

            Assert.That(visibleBeatmaps, Is.EqualTo(new[] { 0, 2, 3, 5, 6 }));
        }

        [TestCase("status!=ranked", new[] { 1, 2, 4, 5 })]
        [TestCase("status!=r", new[] { 1, 2, 4, 5 })]
        [TestCase("status!=loved", new[] { 0, 1, 2, 3, 4, 6 })]
        [TestCase("status!=l", new[] { 0, 1, 2, 3, 4, 6 })]
        [TestCase("status!=r,l", new[] { 1, 2, 4 })]
        public void TestNotEqualSearchForEnumFilter(string query, int[] expectedBeatmapIndexes)
        {
            var carouselBeatmaps = new[]
            {
                BeatmapOnlineStatus.Ranked,
                BeatmapOnlineStatus.Qualified,
                BeatmapOnlineStatus.Approved,
                BeatmapOnlineStatus.Ranked,
                BeatmapOnlineStatus.Approved,
                BeatmapOnlineStatus.Loved,
                BeatmapOnlineStatus.Ranked
            }.Select(info => new CarouselBeatmap(new BeatmapInfo
            {
                Status = info
            })).ToList();

            var criteria = new FilterCriteria();
            FilterQueryParser.ApplyQueries(criteria, query);
            carouselBeatmaps.ForEach(b => b.Filter(criteria));

            int[] visibleBeatmaps = carouselBeatmaps
                                    .Where(b => !b.Filtered.Value)
                                    .Select(b => carouselBeatmaps.IndexOf(b)).ToArray();

            Assert.That(visibleBeatmaps, Is.EqualTo(expectedBeatmapIndexes));
        }

        [TestCase("played!=1", new[] { 1, 4, 5 })]
        [TestCase("played!=0", new[] { 0, 2, 3, 6, 7 })]
        public void TestNotEqualSearchForBooleanFilter(string query, int[] expectedBeatmapIndexes)
        {
            var carouselBeatmaps = (new DateTimeOffset?[]
            {
                new DateTimeOffset(2012, 10, 21, 12, 13, 24, TimeSpan.Zero),
                null,
                new DateTimeOffset(2012, 11, 12, 23, 10, 13, TimeSpan.Zero),
                new DateTimeOffset(2013, 2, 13, 11, 43, 23, TimeSpan.Zero),
                null,
                null,
                new DateTimeOffset(2014, 1, 15, 20, 13, 24, TimeSpan.Zero),
                new DateTimeOffset(2014, 11, 16, 0, 13, 23, TimeSpan.Zero),
            }).Select(lastPlayed => new CarouselBeatmap(new BeatmapInfo
            {
                LastPlayed = lastPlayed
            })).ToList();

            var criteria = new FilterCriteria();

            FilterQueryParser.ApplyQueries(criteria, query);
            carouselBeatmaps.ForEach(b => b.Filter(criteria));

            int[] visibleBeatmaps = carouselBeatmaps
                                    .Where(b => !b.Filtered.Value)
                                    .Select(b => carouselBeatmaps.IndexOf(b)).ToArray();

            Assert.That(visibleBeatmaps, Is.EqualTo(expectedBeatmapIndexes));
        }

        [TestCase("ranked!=2012", new[] { 3, 4, 5, 6, 7 })]
        [TestCase("ranked!=2012.11", new[] { 0, 1, 3, 4, 5, 6, 7 })]
        [TestCase("ranked!=2012.10.21", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        public void TestNotEqualSearchForDateFilter(string query, int[] expectedBeatmapIndexes)
        {
            var carouselBeatmaps = new[]
            {
                new DateTimeOffset(2012, 10, 21, 13, 42, 13, TimeSpan.Zero),
                new DateTimeOffset(2012, 10, 11, 2, 33, 43, TimeSpan.Zero),
                new DateTimeOffset(2012, 11, 12, 10, 22, 32, TimeSpan.Zero),
                new DateTimeOffset(2013, 2, 13, 5, 19, 0, TimeSpan.Zero),
                new DateTimeOffset(2013, 2, 13, 11, 23, 35, TimeSpan.Zero),
                new DateTimeOffset(2013, 3, 14, 9, 9, 1, TimeSpan.Zero),
                new DateTimeOffset(2014, 1, 15, 10, 5, 0, TimeSpan.Zero),
                new DateTimeOffset(2014, 11, 16, 23, 27, 0, TimeSpan.Zero),
            }.Select(dateRanked => new CarouselBeatmap(new BeatmapInfo
            {
                BeatmapSet = new BeatmapSetInfo
                {
                    DateRanked = dateRanked,
                }
            })).ToList();
            var criteria = new FilterCriteria();
            FilterQueryParser.ApplyQueries(criteria, query);
            carouselBeatmaps.ForEach(b => b.Filter(criteria));

            int[] visibleBeatmaps = carouselBeatmaps
                                    .Where(b => !b.Filtered.Value)
                                    .Select(b => carouselBeatmaps.IndexOf(b)).ToArray();

            Assert.That(visibleBeatmaps, Is.EqualTo(expectedBeatmapIndexes));
        }

        // This is a temporary class that emulates what these tests originally used from song select v1.
        // If anyone ever ends up tidying up these test, here's a starting point:
        // https://gist.github.com/peppy/67fda38f6483fd1dd01ef845ed5bf932
        public class CarouselBeatmap
        {
            public readonly BeatmapInfo BeatmapInfo;

            public BindableBool Filtered = new BindableBool();

            public CarouselBeatmap(BeatmapInfo beatmapInfo)
            {
                BeatmapInfo = beatmapInfo;
            }

            public void Filter(FilterCriteria criteria)
            {
                Filtered.Value = !BeatmapCarouselFilterMatching.CheckCriteriaMatch(BeatmapInfo, criteria);
            }
        }

        private class CustomCriteria : IRulesetFilterCriteria
        {
            private readonly bool match;

            public CustomCriteria(bool shouldMatch)
            {
                match = shouldMatch;
            }

            public bool Matches(BeatmapInfo beatmapInfo, FilterCriteria criteria) => match;
            public bool TryParseCustomKeywordCriteria(string key, Operator op, string value) => false;

            public bool FilterMayChangeFromMods(FilterCriteria criteria, ValueChangedEvent<IReadOnlyList<Mod>> mods) => false;
        }
    }
}
