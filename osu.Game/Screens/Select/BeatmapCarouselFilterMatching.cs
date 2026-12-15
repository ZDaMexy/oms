// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics.Carousel;
using osu.Game.Rulesets;
using osu.Game.Utils;

namespace osu.Game.Screens.Select
{
    public class BeatmapCarouselFilterMatching : ICarouselFilter
    {
        private static readonly IReadOnlyDictionary<Guid, double> empty_star_ratings = new Dictionary<Guid, double>();

        private readonly Func<FilterCriteria> getCriteria;
        private readonly Func<IEnumerable<BeatmapInfo>, FilterCriteria, CancellationToken, Task<IReadOnlyDictionary<Guid, double>>> getStarRatings;

        public int BeatmapItemsCount { get; private set; }
        internal OmsPlayMode? ExactChartMode { get; private set; }

        public BeatmapCarouselFilterMatching(Func<FilterCriteria> getCriteria)
            : this(getCriteria, static (_, _, _) => Task.FromResult(empty_star_ratings))
        {
        }

        public BeatmapCarouselFilterMatching(Func<FilterCriteria> getCriteria,
                                             Func<IEnumerable<BeatmapInfo>, FilterCriteria, CancellationToken, Task<IReadOnlyDictionary<Guid, double>>> getStarRatings)
        {
            this.getCriteria = getCriteria;
            this.getStarRatings = getStarRatings;
        }

        public async Task<List<CarouselItem>> Run(IEnumerable<CarouselItem> items, CancellationToken cancellationToken)
        {
            var criteria = getCriteria();
            OmsPlayMode? exactChartMode = null;

            // Run on the carousel's filtering worker and discard unrelated charts before
            // requesting converted ratings, which can require loading the original files.
            var matched = items.Where(item =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var beatmap = (BeatmapInfo)item.Model;
                if (beatmap.Hidden)
                    return false;

                // A pasted identity can be installed but outside the current play mode.
                if (criteria.ChartFilter is { } matchesChart)
                {
                    if (!matchesChart(beatmap))
                        return false;

                    exactChartMode ??= beatmap.GetNativeMode();
                }

                return matchesMetadata(beatmap, criteria);
            }).ToList();

            if (matched.Count > 0 && hasStarFilter(criteria))
            {
                var ratings = criteria.Ruleset != null && criteria.AllowConvertedBeatmaps
                    ? await getStarRatings(matched.Select(item => (BeatmapInfo)item.Model), criteria, cancellationToken).ConfigureAwait(false)
                    : null;
                cancellationToken.ThrowIfCancellationRequested();
                matched.RemoveAll(item => !matchesStars((BeatmapInfo)item.Model, criteria, ratings));
            }

            ExactChartMode = exactChartMode;
            BeatmapItemsCount = matched.Count;
            return matched;
        }

        public static bool CheckCriteriaMatch(BeatmapInfo beatmap, FilterCriteria criteria, IReadOnlyDictionary<Guid, double>? starRatings = null)
            => criteria.ChartFilter?.Invoke(beatmap) != false
               && matchesMetadata(beatmap, criteria)
               && (!hasStarFilter(criteria) || matchesStars(beatmap, criteria, starRatings));

        private static bool matchesMetadata(BeatmapInfo beatmap, FilterCriteria criteria)
        {

            if (!MatchesBmsPlayMode(beatmap, criteria.BmsPlayMode) || !matchesConvertedBeatmapsDisplay(beatmap, criteria))
                return false;

            if (criteria.SelectedBeatmapSet != null)
                return beatmap.BeatmapSet?.Equals(criteria.SelectedBeatmapSet) == true;

            bool match = true;
            if (criteria.SearchTerms.Length > 0)
            {
                match = beatmap.Match(criteria.SearchTerms)
                        || (criteria.SearchMd5 != null && beatmap.MD5Hash.StartsWith(criteria.SearchMd5, StringComparison.OrdinalIgnoreCase));

                // if a match wasn't found via text matching of terms, do a second catch-all check matching against online IDs.
                // this should be done after text matching so we can prioritise matching numbers in metadata.
                if (!match && criteria.SearchNumber.HasValue)
                {
                    match = (beatmap.OnlineID == criteria.SearchNumber.Value) ||
                            (beatmap.BeatmapSet?.OnlineID == criteria.SearchNumber.Value);
                }
            }

            if (!match) return false;

            match &= !criteria.ApproachRate.HasFilter || criteria.ApproachRate.IsInRange(beatmap.Difficulty.ApproachRate);
            match &= !criteria.DrainRate.HasFilter || criteria.DrainRate.IsInRange(beatmap.Difficulty.DrainRate);
            match &= !criteria.CircleSize.HasFilter || criteria.CircleSize.IsInRange(beatmap.Difficulty.CircleSize);
            match &= !criteria.OverallDifficulty.HasFilter || criteria.OverallDifficulty.IsInRange(beatmap.Difficulty.OverallDifficulty);
            match &= !criteria.Length.HasFilter || criteria.Length.IsInRange(beatmap.Length);
            match &= !criteria.LastPlayed.HasFilter || criteria.LastPlayed.IsInRange(beatmap.LastPlayed ?? DateTimeOffset.MinValue);
            match &= !criteria.DateRanked.HasFilter || (beatmap.BeatmapSet?.DateRanked != null && criteria.DateRanked.IsInRange(beatmap.BeatmapSet.DateRanked.Value));
            match &= !criteria.DateSubmitted.HasFilter || (beatmap.BeatmapSet?.DateSubmitted != null && criteria.DateSubmitted.IsInRange(beatmap.BeatmapSet.DateSubmitted.Value));
            match &= !criteria.BPM.HasFilter || criteria.BPM.IsInRange(beatmap.BPM);

            match &= !criteria.BeatDivisor.HasFilter || criteria.BeatDivisor.IsInRange(beatmap.BeatDivisor);
            match &= !criteria.OnlineStatus.HasFilter || criteria.OnlineStatus.IsInRange(beatmap.Status);

            if (!match) return false;

            match &= !criteria.Creator.HasFilter || criteria.Creator.Matches(BeatmapLocalMetadataDisplayResolver.GetDisplayCreator(beatmap));

            if (criteria.Artist.HasFilter)
            {
                string displayArtist = BeatmapLocalMetadataDisplayResolver.GetDisplayArtist(beatmap);
                string displayArtistUnicode = BeatmapLocalMetadataDisplayResolver.GetDisplayArtistUnicode(beatmap);

                if (criteria.Artist.ExcludeTerm)
                    match &= criteria.Artist.Matches(displayArtist) && criteria.Artist.Matches(displayArtistUnicode);
                else
                    match &= criteria.Artist.Matches(displayArtist) || criteria.Artist.Matches(displayArtistUnicode);
            }

            if (criteria.Title.HasFilter)
            {
                if (criteria.Title.ExcludeTerm)
                    match &= criteria.Title.Matches(beatmap.Metadata.Title) && criteria.Title.Matches(beatmap.Metadata.TitleUnicode);
                else
                    match &= criteria.Title.Matches(beatmap.Metadata.Title) || criteria.Title.Matches(beatmap.Metadata.TitleUnicode);
            }

            match &= !criteria.DifficultyName.HasFilter || criteria.DifficultyName.Matches(beatmap.DifficultyName);
            match &= !criteria.Source.HasFilter || criteria.Source.Matches(beatmap.Metadata.Source);

            if (criteria.UserTags.Any())
            {
                foreach (var tagFilter in criteria.UserTags)
                {
                    if (tagFilter.ExcludeTerm)
                    {
                        // if `ExcludeTerm` is true, `Matches()` will return true if a user tag *doesn't match* the excluded term.
                        // thus, every user tag must pass this filter.
                        foreach (string tag in beatmap.Metadata.UserTags)
                            match &= tagFilter.Matches(tag);
                    }
                    else
                    {
                        // if `ExcludeTerm` is false, `Matches()` will return true if a user tag *matches* the expected term.
                        // the expected behaviour is that a beatmap should be displayed if at least one of the user tags passes the filter.
                        bool anyTagMatched = false;

                        foreach (string tag in beatmap.Metadata.UserTags)
                            anyTagMatched |= tagFilter.Matches(tag);

                        match &= anyTagMatched;
                    }
                }
            }

            if (!match) return false;

            match &= criteria.CollectionBeatmapMD5Hashes?.Contains(beatmap.MD5Hash) ?? true;
            if (match && criteria.RulesetCriteria != null)
                match &= criteria.RulesetCriteria.Matches(beatmap, criteria);

            if (match && criteria.HasOnlineID == true)
                match &= beatmap.OnlineID >= 0;

            if (match && criteria.BeatmapSetId != null)
                match &= criteria.BeatmapSetId == beatmap.BeatmapSet?.OnlineID;

            return match;
        }

        private static bool hasStarFilter(FilterCriteria criteria)
            => criteria.SelectedBeatmapSet == null && (criteria.StarDifficulty.HasFilter || criteria.UserStarDifficulty.HasFilter);

        private static bool matchesStars(BeatmapInfo beatmap, FilterCriteria criteria, IReadOnlyDictionary<Guid, double>? starRatings)
        {
            double stars = beatmap.GetResolvedStarRating(criteria.Ruleset, starRatings);
            return stars >= 0 && criteria.StarDifficulty.IsInRange(stars.FloorToDecimalDigits(2)) && criteria.UserStarDifficulty.IsInRange(stars);
        }

        internal static bool MatchesBmsPlayMode(IBeatmapInfo beatmap, OmsPlayMode? mode)
            => mode == null || beatmap.GetNativeMode() == mode;

        /// <summary>
        /// Whether the beatmap passes the ruleset + converted-beatmaps display selection:
        /// <list type="bullet">
        /// <item><see cref="ConvertedBeatmapsDisplay.Hidden"/>: only charts native to the current ruleset.</item>
        /// <item><see cref="ConvertedBeatmapsDisplay.Shown"/>: native charts and converts.</item>
        /// <item><see cref="ConvertedBeatmapsDisplay.ConvertedOnly"/>: only converts; native charts are excluded.</item>
        /// </list>
        /// (For a ruleset that cannot have converts, "converts only" is clamped to "shown" upstream in
        /// <see cref="FilterControl.CreateCriteria"/> so the list is never emptied.)
        /// </summary>
        private static bool matchesConvertedBeatmapsDisplay(BeatmapInfo beatmap, FilterCriteria criteria)
        {
            if (criteria.Ruleset == null)
                return true;

            switch (criteria.ConvertedBeatmaps)
            {
                case ConvertedBeatmapsDisplay.Hidden:
                    return beatmap.AllowGameplayWithRuleset(criteria.Ruleset, allowConversion: false);

                case ConvertedBeatmapsDisplay.ConvertedOnly:
                    return beatmap.Ruleset.ShortName != criteria.Ruleset.ShortName
                           && beatmap.AllowGameplayWithRuleset(criteria.Ruleset, allowConversion: true);

                default:
                    return beatmap.AllowGameplayWithRuleset(criteria.Ruleset, allowConversion: true);
            }
        }
    }
}
