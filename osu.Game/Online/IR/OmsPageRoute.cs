// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using osu.Game.Online.Bms;
using osu.Game.Online.Sayobot;
using osu.Game.Rulesets;

namespace osu.Game.Online.IR
{
    public enum OmsPageKind { Home, Rankings, Profile, Chart, Board, Library, Account, Community, Topic, News, Article, Help }

    /// <summary>OMS identities and the selected public scope, independent of ppy online IDs.</summary>
    public sealed record OmsPageRoute
    {
        public OmsPageKind Kind { get; init; }
        public long UserId { get; init; }
        public long PostId { get; init; }
        public long? ReplyId { get; init; }
        public int ReplyLimit { get; init; } = 20;
        public string? Slug { get; init; }
        public string? Md5 { get; init; }
        public string? Title { get; init; }
        public string Ruleset { get; init; } = "bms";
        public int? TotalScoreVersion { get; init; }
        public string? Keymode { get; init; }
        public string? Sources { get; init; }
        public string? Condition { get; init; }
        public string? Metric { get; init; }
        public int Page { get; init; } = 1;
        public int ScopePage { get; init; } = 1;
        public bool Recent { get; init; }
        public float BoardScroll { get; init; }
        public string? HelpAnchor { get; init; }
        public string? Group { get; init; }
        public string Mode { get; init; } = "reference";
        public string? Category { get; init; }
        public string Query { get; init; } = string.Empty;

        public BmsDownloadSource BmsSource { get; init; }
        public int BrowserKeys { get; init; }

        // Local filters and the number of loaded pages belong to the native browser.
        public int BrowserPage { get; init; }
        public string? BrowserTable { get; init; }
        public string? BrowserLevel { get; init; }
        public int BrowserStars { get; init; }
        public SayobotCategory BrowserCategory { get; init; }

        internal string? LibraryMd5
        {
            get
            {
                if (Ruleset != "bms" || BrowserTable != null || BrowserLevel != null) return null;
                string value = Query.Trim();
                return value.Length == 32 && value.All(Uri.IsHexDigit) ? value.ToLowerInvariant() : null;
            }
        }

        private static string? libraryKeymode(string ruleset, int keys) => ruleset == "mania"
            ? $"mania_{keys}k"
            : OmsWebsite.BmsKeymode(OmsPlayModeExtensions.FromBmsKeyCount(keys));

        public string WebsiteUrl(string origin)
        {
            if (Kind is OmsPageKind.Chart or OmsPageKind.Board)
                return OmsWebsite.ChartBoard(origin, Md5!, Ruleset, Ruleset == "bms" ? Mode : null,
                    Ruleset == "bms" ? Condition : null, Sources?.Split(',', StringSplitOptions.RemoveEmptyEntries), Group, Page, totalScoreVersion: TotalScoreVersion)!;
            string path = Kind switch
            {
                OmsPageKind.Profile => "users/" + UserId.ToString(CultureInfo.InvariantCulture),
                OmsPageKind.Rankings => "rankings",
                OmsPageKind.Library => "beatmapsets",
                OmsPageKind.Account => "account",
                OmsPageKind.Community => "community",
                OmsPageKind.Topic => "community/" + PostId.ToString(CultureInfo.InvariantCulture),
                OmsPageKind.News => "news",
                OmsPageKind.Article => "news/" + Slug,
                OmsPageKind.Help => "help",
                _ => string.Empty,
            };
            var values = new List<(string Key, string? Value)>();
            if (Kind is OmsPageKind.Profile or OmsPageKind.Rankings)
                values.AddRange(new[] { ("ruleset", (string?)Ruleset), ("keymode", Keymode), ("total_score_version", TotalScoreVersion?.ToString(CultureInfo.InvariantCulture)), (Kind == OmsPageKind.Rankings ? "source" : "sources", Sources), ("condition", Condition), ("metric", Metric) });
            if (Kind == OmsPageKind.Profile && Recent) values.Add(("section", "recent"));
            if (Kind == OmsPageKind.Rankings && ScopePage != 1) values.Add(("scope_page", ScopePage.ToString(CultureInfo.InvariantCulture)));
            if (Kind == OmsPageKind.Community)
                values.AddRange(new[] { ("category", Category), ("q", Query.Length == 0 ? null : Query) });
            if (Kind == OmsPageKind.Library)
            {
                string source = Ruleset == "mania" ? "sayobot" : BmsSource == BmsDownloadSource.Konmai ? "616" : "ginger";
                if (LibraryMd5 is string hash) return OmsWebsite.ChartBoard(origin, hash, Ruleset, downloadSource: source)!;
                values.Add(("ruleset", Ruleset));
                values.Add(("source", source));
                // 616 lists charts without key metadata. A website key filter excludes every such chart.
                if (BrowserKeys != 0 && source != "616") values.Add(("keys", libraryKeymode(Ruleset, BrowserKeys)));
                if (Query.Length != 0) values.Add(("q", Query));
            }
            if (Page != 1) values.Add(("page", Page.ToString(CultureInfo.InvariantCulture)));
            if (Kind == OmsPageKind.Topic && ReplyLimit != 20) values.Add(("limit", ReplyLimit.ToString(CultureInfo.InvariantCulture)));
            string query = string.Join("&", values.Where(v => v.Value != null).Select(v => Uri.EscapeDataString(v.Key) + "=" + Uri.EscapeDataString(v.Value!)));
            string fragment = Kind switch
            {
                OmsPageKind.Help when HelpAnchor != null => "#" + Uri.EscapeDataString(HelpAnchor),
                OmsPageKind.Topic when ReplyId.HasValue => "#reply-" + ReplyId.Value.ToString(CultureInfo.InvariantCulture),
                _ => string.Empty,
            };
            return new Uri(new Uri(origin), path).AbsoluteUri + (query.Length == 0 ? string.Empty : "?" + query) + fragment;
        }

        public static bool TryParse(string origin, string url, out OmsPageRoute route)
        {
            route = new OmsPageRoute();
            if (OmsWebsite.ParseLink(new Uri(origin), url) is not (Uri uri, var query))
                return false;

            string? read(string name) => query.GetValueOrDefault(name);
            string ruleset = read("ruleset") ?? "bms";
            int page = 1;
            int scopePage = 1;
            string? version = read("total_score_version");
            if (version != null && (ruleset != "mania" || version is not ("30000016" or "30000019")))
                return false;
            if (ruleset is not ("bms" or "mania") || (read("page") is string pageText
                && (!int.TryParse(pageText, NumberStyles.None, CultureInfo.InvariantCulture, out page) || page is < 1 or > 1000000))
                || (read("scope_page") is string scopeText && (!int.TryParse(scopeText, NumberStyles.None, CultureInfo.InvariantCulture, out scopePage) || scopePage is < 1 or > 1000000)))
                return false;
            route = route with
            {
                Ruleset = ruleset,
                Keymode = read("keymode"),
                TotalScoreVersion = version == null ? null : int.Parse(version, CultureInfo.InvariantCulture),
                Sources = read("sources"),
                Condition = read("condition"),
                Metric = read("metric"),
                Page = page,
                ScopePage = scopePage,
                Recent = read("section") == "recent",
                Group = read("group"),
                Mode = read("mode") ?? "reference",
                Category = read("category"),
                Query = read("q") ?? string.Empty
            };
            string[] parts = uri.AbsolutePath.Trim('/').Split('/');
            if (parts.Length == 1)
            {
                OmsPageKind? kind = parts[0] switch
                {
                    "" => OmsPageKind.Home,
                    "rankings" => OmsPageKind.Rankings,
                    "community" => OmsPageKind.Community,
                    "news" => OmsPageKind.News,
                    "help" => OmsPageKind.Help,
                    "account" => OmsPageKind.Account,
                    "beatmapsets" => OmsPageKind.Library,
                    _ => null
                };
                if (parts[0] is "beatmaps" or "ir" && read("md5") is string md5 && md5.Length == 32 && md5.All(Uri.IsHexDigit)
                    && route.Mode is "reference" or "comparable")
                {
                    // Native chart details resolve by MD5 alone. Keep more specific lookups on the website.
                    if (read("sha256") != null || read("download_source") != null || read("sid") != null || read("bid") != null)
                        return false;

                    route = route with { Kind = OmsPageKind.Chart, Md5 = md5.ToLowerInvariant() };
                    return true;
                }
                if (kind != null)
                {
                    if (kind == OmsPageKind.Library)
                    {
                        string? source = read("source");
                        if (read("cursor") is not (null or "0")
                            || ruleset == "bms" && source is not (null or "ginger" or "616")
                            || ruleset == "mania" && source is not (null or "sayobot"))
                            return false;

                        int keys = 0;
                        if (read("keys") is string keymode)
                        {
                            keys = Enumerable.Range(1, 18).FirstOrDefault(k => libraryKeymode(ruleset, k) == keymode);
                            if (source == "616" || keys == 0) return false;
                        }
                        route = route with
                        {
                            BmsSource = source == "616" ? BmsDownloadSource.Konmai : BmsDownloadSource.Ginger,
                            BrowserKeys = keys,
                        };
                    }
                    if (kind == OmsPageKind.Rankings)
                    {
                        if (read("source") != null && read("sources") != null && read("source") != read("sources")) return false;
                        route = route with { Sources = read("source") ?? read("sources") };
                    }
                    route = route with { Kind = kind.Value, HelpAnchor = uri.Fragment.Length > 1 ? Uri.UnescapeDataString(uri.Fragment[1..]) : null };
                    return true;
                }
            }
            if (parts.Length == 2 && parts[0] == "news" && parts[1].Length is > 0 and <= 100 && parts[1].All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            { route = route with { Kind = OmsPageKind.Article, Slug = parts[1] }; return true; }
            if (parts.Length == 2 && long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out long id) && id > 0)
            {
                if (parts[0] == "users") { route = route with { Kind = OmsPageKind.Profile, UserId = id }; return true; }
                if (parts[0] == "community")
                {
                    if (!int.TryParse(read("limit") ?? "20", NumberStyles.None, CultureInfo.InvariantCulture, out int limit) || limit is < 1 or > 20)
                        return false;

                    route = route with { Kind = OmsPageKind.Topic, PostId = id, ReplyLimit = limit };
                    const string prefix = "#reply-";
                    if (uri.Fragment.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        if (!long.TryParse(uri.Fragment.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out long replyId) || replyId <= 0)
                            return false;
                        route = route with { ReplyId = replyId };
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
