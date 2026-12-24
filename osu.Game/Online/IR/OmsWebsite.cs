// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Rulesets;

namespace osu.Game.Online.IR
{
    /// <summary>Public pages on the configured OMS origin. Web authentication stays in the browser.</summary>
    public static class OmsWebsite
    {
        internal static (Uri Url, Dictionary<string, string> Query)? ParseLink(Uri origin, string url)
        {
            if (url.Length > 4096 || !Uri.TryCreate(origin, url, out Uri? uri) || uri.UserInfo.Length != 0
                                  || uri.GetLeftPart(UriPartial.Authority) != origin.GetLeftPart(UriPartial.Authority))
                return null;

            var query = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string value in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = value.Split('=', 2);
                if (!query.TryAdd(Uri.UnescapeDataString(pair[0]), pair.Length == 2 ? Uri.UnescapeDataString(pair[1].Replace('+', ' ')) : string.Empty))
                    return null;
            }

            return (uri, query);
        }

        /// <summary>Match a pasted public chart or catalogue URL using only the imported chart's identity.</summary>
        internal static Predicate<BeatmapInfo>? ChartFilter(string text)
        {
            if (!text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || text.Any(char.IsWhiteSpace)
                || ParseLink(OmsIrService.ServiceOrigin, text) is not (Uri uri, var query)
                || uri.AbsolutePath is not ("/beatmaps" or "/beatmaps/"))
                return null;

            string? ruleset = query.GetValueOrDefault("ruleset");
            if (ruleset is not ("bms" or "mania")) return null;

            string? sha256 = query.GetValueOrDefault("sha256");
            if (query.TryGetValue("md5", out string? md5))
            {
                if (query.ContainsKey("sid") || query.ContainsKey("bid") || md5.Length != 32 || !md5.All(Uri.IsHexDigit)
                    || (sha256 != null && (sha256.Length != 64 || !sha256.All(Uri.IsHexDigit))))
                    return null;

                return chart => chart.Ruleset.ShortName == ruleset && string.Equals(chart.MD5Hash, md5, StringComparison.OrdinalIgnoreCase)
                                && (sha256 == null || string.Equals(chart.Hash, sha256, StringComparison.OrdinalIgnoreCase));
            }

            if (ruleset != "mania" || sha256 != null
                || !int.TryParse(query.GetValueOrDefault("sid"), NumberStyles.None, CultureInfo.InvariantCulture, out int sid) || sid <= 0
                || !int.TryParse(query.GetValueOrDefault("bid"), NumberStyles.None, CultureInfo.InvariantCulture, out int bid) || bid <= 0)
                return null;

            // ManiaFolderImporter keeps the difficulty ID but leaves the set ID unknown.
            return chart => chart.Ruleset.ShortName == "mania" && chart.OnlineID == bid
                            && chart.BeatmapSet is { OnlineID: var localSid } && (localSid <= 0 || localSid == sid);
        }

        public static bool HasChart(IBeatmapInfo beatmap) => beatmap.Ruleset.ShortName is "bms" or "mania"
                                                           && beatmap.MD5Hash.Length == 32 && beatmap.MD5Hash.All(Uri.IsHexDigit);

        public static string? Chart(string origin, IBeatmapInfo beatmap) => HasChart(beatmap)
            ? ChartBoard(origin, beatmap.MD5Hash, beatmap.Ruleset.ShortName) : null;

        public static string? ChartBoard(string origin, string md5, string ruleset, string? mode = null, string? condition = null,
                                        IEnumerable<string>? sources = null, string? group = null, int page = 1, string? downloadSource = null, int? totalScoreVersion = null)
        {
            var query = new List<(string, string)>
            {
                ("ruleset", ruleset), ("md5", md5.ToLowerInvariant()),
            };
            if (mode != null) query.Add(("mode", mode));
            if (condition != null) query.Add(("condition", condition));
            if (sources != null) query.Add(("sources", string.Join(",", sources.OrderBy(source => source, StringComparer.Ordinal))));
            if (group != null) query.Add(("group", group));
            if (ruleset == "mania" && totalScoreVersion.HasValue) query.Add(("total_score_version", totalScoreVersion.Value.ToString(CultureInfo.InvariantCulture)));
            if (page != 1) query.Add(("page", page.ToString(CultureInfo.InvariantCulture)));
            if (downloadSource != null) query.Add(("download_source", downloadSource));
            return link(origin, "beatmaps", query);
        }

        public static string? Profile(string origin, long userId, string ruleset, string? keymode = null) => userId > 0
            ? link(origin, "users/" + userId.ToString(CultureInfo.InvariantCulture), scope(ruleset, keymode)) : null;

        public static string? Rankings(string origin, string ruleset, string? keymode = null) => link(origin, "rankings", scope(ruleset, keymode));

        internal static string? BmsKeymode(OmsPlayMode? mode) => mode switch
        {
            OmsPlayMode.Bms5K => "bms_5k",
            OmsPlayMode.Bms7K => "bms_7k",
            OmsPlayMode.Bms14K => "bms_14k",
            OmsPlayMode.Pms9K => "pms_9k",
            _ => null,
        };

        /// <summary>Use the chart's keymode when it belongs to the current selection, otherwise use the selected BMS play mode.</summary>
        public static (string Ruleset, string? Keymode) CurrentScope(IBeatmapInfo beatmap, RulesetInfo ruleset, OmsPlayMode? playMode = null,
                                                                    ConvertedBeatmapsDisplay convertedBeatmapsDisplay = ConvertedBeatmapsDisplay.Shown)
        {
            string? selectedKeymode = ruleset.ShortName == "bms" ? BmsKeymode(playMode) : null;

            if (!HasChart(beatmap) || (selectedKeymode != null && beatmap.GetNativeMode() is OmsPlayMode chartMode && chartMode != playMode))
                return (ruleset.ShortName, selectedKeymode);

            if (ruleset.ShortName == "mania")
            {
                bool native = beatmap.Ruleset.ShortName == "mania";
                if (native ? convertedBeatmapsDisplay == ConvertedBeatmapsDisplay.ConvertedOnly : convertedBeatmapsDisplay == ConvertedBeatmapsDisplay.Hidden)
                    return (ruleset.ShortName, null);
            }

            return (ruleset.ShortName, ruleset.CreateInstance()?.GetOmsWebsiteKeymode(beatmap));
        }

        private static IEnumerable<(string, string)> scope(string ruleset, string? keymode)
        {
            yield return ("ruleset", ruleset);
            if (keymode != null) yield return ("keymode", keymode);
        }

        private static string? link(string origin, string path, IEnumerable<(string Key, string Value)> query) => origin.Length == 0 ? null
            : new Uri(new Uri(origin), path).AbsoluteUri + "?" + string.Join("&", query.Select(value => Uri.EscapeDataString(value.Key) + "=" + Uri.EscapeDataString(value.Value)));
    }
}
