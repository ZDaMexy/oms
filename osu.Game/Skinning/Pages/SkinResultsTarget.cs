// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Skinning.Pages
{
    /// <summary>Local option IDs and their declared meanings. No target is inferred from the name of a skin or a label.</summary>
    internal sealed record SkinResultsTargetDefinition(string Option, string? VisibleOption, string? PercentOption, string? FallbackOption,
                                                       IReadOnlyDictionary<string, string> Policies)
    {
        public void Validate(IReadOnlyList<GameplaySkinOptionDefinition>? options)
        {
            GameplaySkinOptionDefinition require(string id, GameplaySkinOptionKind kind)
                => options?.SingleOrDefault(o => o.Id == id && o.Kind == kind) ?? throw new InvalidDataException("OMS-SKIN-PAGE-target-option");

            var choices = require(Option, GameplaySkinOptionKind.Choice).Choices.AsEnumerable();
            if (FallbackOption != null)
                choices = choices.Concat(require(FallbackOption, GameplaySkinOptionKind.Choice).Choices);
            if (!choices.Select(c => c.Value).ToHashSet(StringComparer.Ordinal).SetEquals(Policies.Keys))
                throw new InvalidDataException("OMS-SKIN-PAGE-target-choice");
            if (VisibleOption != null)
                require(VisibleOption, GameplaySkinOptionKind.Toggle);
            if (PercentOption != null)
            {
                var percent = require(PercentOption, GameplaySkinOptionKind.Number);
                if (percent.Minimum < 0 || percent.Maximum > 100 || percent.Step != 1 || percent.Minimum != Math.Truncate(percent.Minimum))
                    throw new InvalidDataException("OMS-SKIN-PAGE-target-percent");
            }
        }

        public SkinResultsTarget Resolve(Func<string?, string?> read)
        {
            if ((VisibleOption != null && read(VisibleOption) != "true") || read(Option) is not string primary)
                return default;

            var fallback = read(FallbackOption);
            int? percent = int.TryParse(read(PercentOption), NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : null;
            return new SkinResultsTarget(Policies[primary], fallback == null ? null : Policies[fallback], percent);
        }
    }

    /// <summary>Compare a completed total to the selected full-chart target, using the pre-play PB.</summary>
    internal readonly record struct SkinResultsTarget(string? Primary, string? Fallback, int? Percent)
    {
        public void Populate(Dictionary<string, string> values, bool exScore, long? maximum, long score, long? best)
        {
            if (Primary == null)
                return;

            values["target.kind"] = "unavailable";
            values["target.label"] = "NO DATA";
            if (score < 0)
                return;

            var result = resolve(Primary, exScore, maximum, best) ?? resolve(Fallback, exScore, maximum, best);
            if (result is not { } target)
                return;

            values["target.kind"] = target.Kind;
            values["target.label"] = target.Label;
            if (target.Kind is "percentage" or "floor-percent")
                values["target.percent"] = FormattableString.Invariant($"{Percent}%");
            if (target.Total is long total)
            {
                values["target.value"] = total.ToString(CultureInfo.InvariantCulture);
                long difference = score - total;
                values["target.difference"] = difference.ToString("+0;-0;0", CultureInfo.InvariantCulture);
                // Ten-glyph strips can only draw the magnitude. A tie gets an explicit plus on a signed counter.
                values["target.sign"] = difference < 0 ? "-" : "+";
                values["target.distance"] = Math.Abs(difference).ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                // The percentage graph displays a proportion, not a rounded EX threshold.
                double delta = score * 100d / maximum!.Value - Percent!.Value;
                values["target.difference"] = delta.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + "%";
            }
        }

        private (string Kind, string Label, long? Total)? resolve(string? policy, bool exScore, long? maximum, long? best)
        {
            if (policy == "personal-best" && best is >= 0)
                return (policy, "MY BEST", best);
            if (maximum is not > 0)
                return null;
            long max = maximum.Value;
            switch (policy)
            {
                case "maximum":
                    return (policy, "MAXIMUM", max);

                case "percentage" when Percent.HasValue:
                case "floor-percent" when Percent.HasValue:
                    int rate = Percent.Value;
                    return (policy, FormattableString.Invariant($"PACEMAKER {rate}%"),
                        policy == "percentage" ? null : max / 100 * rate + max % 100 * rate / 100);

                case "a" or "aa" or "aaa" when exScore:
                    return (policy, "PACEMAKER " + policy.ToUpperInvariant(), GameplaySkinChartPresentation.RankThreshold(max, 5 + policy.Length));

                case "next" when exScore:
                    var next = GameplaySkinPacemakerNext.Calculate(true, max, best);
                    return next.Available ? (policy, "PACEMAKER NEXT", next.Value) : null;

                case "next-midpoint" when exScore:
                    // This graph halves *rounded* rank brackets. Its absent-PB numeric input is zero.
                    long lower = GameplaySkinChartPresentation.RankThreshold(max, 6);
                    long prior = best ?? 0;
                    if (prior < lower)
                        return (policy, "PACEMAKER NEXT", lower);
                    for (int n = 7; n <= 9; ++n)
                    {
                        long upper = GameplaySkinChartPresentation.RankThreshold(max, n);
                        long middle = lower + (upper - lower) / 2;
                        if (prior < upper)
                            return (policy, "PACEMAKER NEXT", prior < middle ? middle : upper);
                        lower = upper;
                    }
                    return (policy, "PACEMAKER NEXT", max);

                case "next-increment" when exScore:
                    // Preserve the single-precision rounding at each step of the live NEXT+ graph.
                    long minimum = GameplaySkinChartPresentation.RankThreshold(max, 6);
                    long pb = Math.Clamp(best ?? 0, 0, max);
                    float ratio = Math.Min(0.005f, (max - pb) * 0.005f / Math.Max(1, max - minimum));
                    long increment = Math.Min(max - pb, Math.Max(1, (long)(ratio * max)));
                    return (policy, "PACEMAKER NEXT+", Math.Max(minimum, pb + increment));

                default:
                    return null;
            }
        }
    }
}
