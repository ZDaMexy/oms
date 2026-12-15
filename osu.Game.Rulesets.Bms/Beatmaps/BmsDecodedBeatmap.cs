// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Threading;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;

namespace osu.Game.Rulesets.Bms.Beatmaps
{
    /// <summary>
    /// Lightweight wrapper used to pass decoded BMS chart data through the ruleset conversion pipeline.
    /// </summary>
    public class BmsDecodedBeatmap : Beatmap, ICachedModlessPlayableBeatmapSource
    {
        private static readonly BmsRuleset native_ruleset = new BmsRuleset();

        private readonly Dictionary<string, IBeatmap> cachedModlessPlayableBeatmaps = new Dictionary<string, IBeatmap>(StringComparer.Ordinal);

        public BmsDecodedChart DecodedChart { get; }

        public BmsDecodedBeatmap(BmsDecodedChart decodedChart)
        {
            DecodedChart = decodedChart ?? throw new ArgumentNullException(nameof(decodedChart));
        }

        internal BmsBeatmap GetNativePlayableBeatmap(CancellationToken cancellationToken)
        {
            if (TryGetCachedModlessPlayableBeatmap(native_ruleset.RulesetInfo, out var cached))
                return (BmsBeatmap)cached;

            // The native converter has already built the hold heads, tails and ticks.
            var playable = (BmsBeatmap)native_ruleset.CreateBeatmapConverter(this).Convert(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            CacheModlessPlayableBeatmap(native_ruleset.RulesetInfo, playable);
            return playable;
        }

        public bool TryGetCachedModlessPlayableBeatmap(IRulesetInfo ruleset, out IBeatmap beatmap)
        {
            ArgumentNullException.ThrowIfNull(ruleset);

            lock (cachedModlessPlayableBeatmaps)
                return cachedModlessPlayableBeatmaps.TryGetValue(ruleset.ShortName, out beatmap!);
        }

        public void CacheModlessPlayableBeatmap(IRulesetInfo ruleset, IBeatmap beatmap)
        {
            ArgumentNullException.ThrowIfNull(ruleset);
            ArgumentNullException.ThrowIfNull(beatmap);

            // Selection and background difficulty calculation can share a decoded chart.
            lock (cachedModlessPlayableBeatmaps)
                cachedModlessPlayableBeatmaps[ruleset.ShortName] = beatmap;
        }
    }
}
