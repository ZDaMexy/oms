// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using osu.Framework.Extensions.IEnumerableExtensions;
using osu.Game.Beatmaps;
using osu.Game.Graphics.Carousel;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mania;
using osu.Game.Scoring;
using osu.Game.Screens.Select;
using osu.Game.Screens.Select.Filter;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.SongSelect
{
    [TestFixture]
    public partial class BeatmapCarouselFilterSortingTest
    {
        [Test]
        public async Task TestSorting()
        {
            List<BeatmapSetInfo> beatmapSets = new List<BeatmapSetInfo>();

            const string zzz_lowercase = "zzzzz";
            const string zzz_uppercase = "ZZZZZ";
            const int diff_count = 5;

            for (int i = 0; i < 20; i++)
            {
                var set = TestResources.CreateTestBeatmapSetInfo(diff_count);

                if (i == 4)
                    set.Beatmaps.ForEach(b => b.Metadata.Artist = zzz_uppercase);

                if (i == 8)
                    set.Beatmaps.ForEach(b => b.Metadata.Artist = zzz_lowercase);

                if (i == 12)
                    set.Beatmaps.ForEach(b => b.Metadata.Author.Username = zzz_uppercase);

                if (i == 16)
                    set.Beatmaps.ForEach(b => b.Metadata.Author.Username = zzz_lowercase);

                beatmapSets.Add(set);
            }

            var results = await runSorting(SortMode.Author, beatmapSets);

            Assert.That(results.Last().Metadata.Author.Username, Is.EqualTo(zzz_uppercase));
            Assert.That(results.SkipLast(diff_count).Last().Metadata.Author.Username, Is.EqualTo(zzz_lowercase));

            results = await runSorting(SortMode.Artist, beatmapSets);

            Assert.That(results.Last().Metadata.Artist, Is.EqualTo(zzz_uppercase));
            Assert.That(results.SkipLast(diff_count).Last().Metadata.Artist, Is.EqualTo(zzz_lowercase));
        }

        [Test]
        public async Task TestSortingByAuthorUsesBmsDisplayCreatorFallback()
        {
            var beatmapSets = new List<BeatmapSetInfo>();

            var plainSet = TestResources.CreateTestBeatmapSetInfo();
            plainSet.Beatmaps[0].Metadata.Author.Username = "AAAAA";
            beatmapSets.Add(plainSet);

            var bmsSet = TestResources.CreateTestBeatmapSetInfo();
            var bmsBeatmap = bmsSet.Beatmaps[0];
            bmsBeatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            bmsBeatmap.Metadata.Author.Username = string.Empty;
            bmsBeatmap.Metadata.RulesetDataJson = "{\"chart_metadata\":{\"sub_artist\":\"obj: ZZZZZ\"}}";
            beatmapSets.Add(bmsSet);

            var results = (await runSorting(SortMode.Author, beatmapSets)).ToList();

            Assert.That(results.Last(), Is.EqualTo(bmsBeatmap));
        }

        [Test]
        public async Task TestSortingByArtistUsesBmsDisplayArtistFallback()
        {
            var beatmapSets = new List<BeatmapSetInfo>();

            var plainSet = TestResources.CreateTestBeatmapSetInfo();
            plainSet.Beatmaps.ForEach(beatmap =>
            {
                beatmap.Metadata.Artist = "Song Artist";
                beatmap.Metadata.Title = "ZZZZZ";
            });
            beatmapSets.Add(plainSet);

            var bmsSet = TestResources.CreateTestBeatmapSetInfo();
            var bmsBeatmap = bmsSet.Beatmaps[0];
            bmsSet.Beatmaps.ForEach(beatmap =>
            {
                beatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
                beatmap.Metadata.Artist = "Song Artist /obj: Test Charter";
                beatmap.Metadata.Title = "AAAAA";
            });
            beatmapSets.Add(bmsSet);

            var results = (await runSorting(SortMode.Artist, beatmapSets)).ToList();

            Assert.That(results.First().BeatmapSet, Is.EqualTo(bmsBeatmap.BeatmapSet));
        }

        [Test]
        public async Task TestSortingDateSubmitted()
        {
            List<BeatmapSetInfo> beatmapSets = new List<BeatmapSetInfo>();

            const string zzz_string = "zzzzz";

            for (int i = 0; i < 10; i++)
            {
                var set = TestResources.CreateTestBeatmapSetInfo(5);

                // A total of 6 sets have date submitted (4 don't)
                // A total of 5 sets have artist string (3 of which also have date submitted)

                if (i >= 2 && i < 8) // i = 2, 3, 4, 5, 6, 7 have submitted date
                    set.DateSubmitted = DateTimeOffset.Now.AddMinutes(i);
                if (i < 5) // i = 0, 1, 2, 3, 4 have matching string
                    set.Beatmaps.ForEach(b => b.Metadata.Artist = zzz_string);

                set.Beatmaps.ForEach(b => b.Metadata.Title = $"submitted: {set.DateSubmitted}");

                beatmapSets.Add(set);
            }

            var results = await runSorting(SortMode.DateSubmitted, beatmapSets);

            Assert.That(results.Count(), Is.EqualTo(50));

            Assert.That(results.Reverse().TakeWhile(b => b.BeatmapSet!.DateSubmitted == null).Count(), Is.EqualTo(20), () => "missing dates should be at the end");
            Assert.That(results.TakeWhile(b => b.BeatmapSet!.DateSubmitted != null).Count(), Is.EqualTo(30), () => "non-missing dates should be at the start");
        }

        [Test]
        public async Task TestSortByBpmUsesTitleAsTiebreaker()
        {
            List<BeatmapSetInfo> beatmapSets = [];

            // 2 sets with same BPM but different titles
            const int diff_count = 1;
            {
                var set = TestResources.CreateTestBeatmapSetInfo(diff_count);
                set.DateAdded = new DateTimeOffset(2025, 6, 11, 10, 0, 0, TimeSpan.Zero);
                set.Beatmaps.ForEach(b =>
                {
                    b.ID = Guid.Parse("00000000-0000-0000-0000-000000000000");
                    b.BPM = 175;
                    b.Metadata.Title = "ZZZ";
                });
                beatmapSets.Add(set);
            }
            {
                var set = TestResources.CreateTestBeatmapSetInfo(diff_count);
                set.DateAdded = new DateTimeOffset(2025, 6, 10, 10, 0, 0, TimeSpan.Zero);
                set.Beatmaps.ForEach(b =>
                {
                    b.ID = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
                    b.BPM = 175;
                    b.Metadata.Title = "AAA";
                });
                beatmapSets.Add(set);
            }

            var results = (await runSorting(SortMode.BPM, beatmapSets)).ToList();

            Assert.That(results[0].Metadata.Title, Is.EqualTo("AAA"));
            Assert.That(results[1].Metadata.Title, Is.EqualTo("ZZZ"));
        }

        [Test]
        public async Task TestSortByArtistUsesTitleAsTiebreaker()
        {
            List<BeatmapSetInfo> beatmapSets = new List<BeatmapSetInfo>();

            const int diff_count = 5;

            for (int i = 0; i < 20; i++)
            {
                var set = TestResources.CreateTestBeatmapSetInfo(diff_count);

                if (i == 4)
                {
                    set.Beatmaps.ForEach(b =>
                    {
                        b.Metadata.Artist = "ZZZ";
                        b.Metadata.Title = "AAA";
                    });
                }

                if (i == 8)
                {
                    set.Beatmaps.ForEach(b =>
                    {
                        b.Metadata.Artist = "ZZZ";
                        b.Metadata.Title = "ZZZ";
                    });
                }

                beatmapSets.Add(set);
            }

            var results = await runSorting(SortMode.Artist, beatmapSets);

            Assert.That(() =>
            {
                var lastItem = results.Last();
                return lastItem.Metadata.Artist == "ZZZ" && lastItem.Metadata.Title == "ZZZ";
            });

            Assert.That(() =>
            {
                var secondLastItem = results.SkipLast(diff_count).Last();
                return secondLastItem.Metadata.Artist == "ZZZ" && secondLastItem.Metadata.Title == "AAA";
            });
        }

        /// <summary>
        /// Ensures stability is maintained on different sort modes for items with equal properties.
        /// </summary>
        [Test]
        public async Task TestSortingStabilityDateAdded()
        {
            List<BeatmapSetInfo> beatmapSets = new List<BeatmapSetInfo>();

            for (int i = 0; i < 10; i++)
            {
                var set = TestResources.CreateTestBeatmapSetInfo();

                set.DateAdded = DateTimeOffset.FromUnixTimeSeconds(i);

                set.Beatmaps.ForEach(beatmap =>
                {
                    beatmap.Metadata.Artist = "a";
                    beatmap.Metadata.Title = "b";
                });

                beatmapSets.Add(set);
            }

            var results = await runSorting(SortMode.Title, beatmapSets);

            Assert.That(results.Select(b => b.BeatmapSet!.DateAdded), Is.Ordered.Descending);

            results = await runSorting(SortMode.Artist, beatmapSets);

            Assert.That(results.Select(b => b.BeatmapSet!.DateAdded), Is.Ordered.Descending);
        }

        [Test]
        public async Task TestSortingByDifficultyUsesResolvedConvertedStarRating()
        {
            var maniaRuleset = new ManiaRuleset().RulesetInfo;

            var maniaBeatmapSet = TestResources.CreateTestBeatmapSetInfo(1);
            var maniaBeatmap = maniaBeatmapSet.Beatmaps[0];
            maniaBeatmap.Ruleset = maniaRuleset;
            maniaBeatmap.StarRating = 5;

            var bmsBeatmapSet = TestResources.CreateTestBeatmapSetInfo(1);
            var bmsBeatmap = bmsBeatmapSet.Beatmaps[0];
            bmsBeatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            bmsBeatmap.StarRating = 1;

            var results = (await runSorting(new FilterCriteria
            {
                Sort = SortMode.Difficulty,
                Ruleset = maniaRuleset,
                AllowConvertedBeatmaps = true,
            }, new List<BeatmapSetInfo> { maniaBeatmapSet, bmsBeatmapSet }, new Dictionary<Guid, double>
            {
                [bmsBeatmap.ID] = 9,
            })).ToList();

            Assert.That(results.Last(), Is.EqualTo(bmsBeatmap));
        }

        [Test]
        public async Task TestNonDifficultySortDoesNotRequestResolvedConvertedStarRating()
        {
            var maniaRuleset = new ManiaRuleset().RulesetInfo;
            int lookupCount = 0;

            var beatmapSet = TestResources.CreateTestBeatmapSetInfo(2);
            var easierBeatmap = beatmapSet.Beatmaps[0];
            var harderBeatmap = beatmapSet.Beatmaps[1];

            easierBeatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            easierBeatmap.StarRating = 1;
            harderBeatmap.Ruleset = new RulesetInfo { ShortName = BmsStarRatingResolver.RulesetShortName };
            harderBeatmap.StarRating = 2;
            BmsPersistedMetadataResolver.SetConvertedStarRating(easierBeatmap.Metadata, maniaRuleset, 8, maniaRuleset.LastAppliedDifficultyVersion);
            BmsPersistedMetadataResolver.SetConvertedStarRating(harderBeatmap.Metadata, maniaRuleset, 3, maniaRuleset.LastAppliedDifficultyVersion);

            var results = (await runSorting(new FilterCriteria
            {
                Sort = SortMode.Title,
                Ruleset = maniaRuleset,
                AllowConvertedBeatmaps = true,
            }, new List<BeatmapSetInfo> { beatmapSet }, (_, _, _) =>
            {
                lookupCount++;
                return Task.FromResult<IReadOnlyDictionary<Guid, double>>(new Dictionary<Guid, double>
                {
                    [easierBeatmap.ID] = 8,
                    [harderBeatmap.ID] = 3,
                });
            })).ToList();

            Assert.That(lookupCount, Is.Zero);
            Assert.That(results.Select(beatmap => beatmap.ID), Is.EqualTo(new[] { harderBeatmap.ID, easierBeatmap.ID }));
        }

        private static async Task<IEnumerable<BeatmapInfo>> runSorting(SortMode sort, List<BeatmapSetInfo> beatmapSets)
            => await runSorting(new FilterCriteria { Sort = sort }, beatmapSets).ConfigureAwait(false);

        private static async Task<IEnumerable<BeatmapInfo>> runSorting(FilterCriteria criteria, List<BeatmapSetInfo> beatmapSets,
                                                                       IReadOnlyDictionary<Guid, double>? resolvedStarRatings = null)
            => await runSorting(criteria, beatmapSets, (_, _, _) => Task.FromResult(resolvedStarRatings ?? new Dictionary<Guid, double>())).ConfigureAwait(false);

        private static async Task<IEnumerable<BeatmapInfo>> runSorting(FilterCriteria criteria, List<BeatmapSetInfo> beatmapSets,
                                                                       Func<IEnumerable<BeatmapInfo>, FilterCriteria, CancellationToken, Task<IReadOnlyDictionary<Guid, double>>> getStarRatings)
        {
            var sorter = new BeatmapCarouselFilterSorting(() => criteria, _ => new Dictionary<Guid, ScoreInfo>(), getStarRatings);
            var carouselItems = await sorter.Run(beatmapSets.SelectMany(s => s.Beatmaps.Select(b => new CarouselItem(b))), CancellationToken.None);
            return carouselItems.Select(ci => ci.Model).OfType<BeatmapInfo>();
        }
    }
}
