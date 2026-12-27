// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using osu.Game.Graphics;
using osu.Game.Skinning.Gameplay;

namespace osu.Game.Skinning.Pages
{
    /// <summary>Closed, optional author contract for non-gameplay pages in the same skin package.</summary>
    public static class SkinPageContracts
    {
        public const string FILE_NAME = "skin-pages.json";
        public const string CONTRACT = "oms-skin-pages.v1";
        public const int MAX_DOCUMENT_BYTES = 64 * 1024;
        public const int MAX_ELEMENTS = 128;
        public const int MAX_RESOURCES = 32;
        // Recorded scenes address individual pieces and font sheets. File count is independent
        // of the image budgets. Only textures exclusively used by recordings use the latter pool.
        public const int MAX_RESULTS_ELEMENTS = 192;
        public const int MAX_RESULTS_RESOURCES = 256;
        public const long MAX_MOTION_PIXELS = 24 * 1024 * 1024;
        public const int MAX_MOTION_PIECES = 512;
        public const int MAX_TEXT_ELEMENTS = 32;
        // A dual panel labels both players even with only one active score.
        public const int MAX_RESULTS_LABELS = 56;
        public const int MAX_DIGIT_STRIPS = 32;
        public const int MAX_TEXT_CHARACTERS = 256;
        public const int MAX_RESOURCE_BYTES = 8 * 1024 * 1024;
        public const int MAX_TOTAL_RESOURCE_BYTES = 32 * 1024 * 1024;
        public const long MAX_TOTAL_TEXTURE_PIXELS = 16 * 1024 * 1024;
        public const long MAX_TEXT_GLYPH_PIXELS = 64 * 1024 * 1024;
        // Alternative artwork is retained encoded. Only one image per resource can enter the page.
        public const int MAX_VARIANT_FILES = 128;
        public const long MAX_VARIANT_BYTES = 128L * 1024 * 1024;
    }

    public enum SkinPageElementType
    {
        Sprite,
        Text,
        NativeStatistics,
        Box,
        Digits,
        HealthGraph,
        JudgementChart,
        TimingBar,
        Animation,
    }

    public enum SkinPageTextAlignment
    {
        Left,
        Centre,
        Right,
    }

    public readonly record struct SkinPageRectangle(double X, double Y, double Width, double Height, double? PlayerTwoX = null);

    public readonly record struct SkinPageVisibilityCondition(string Source, bool Value, string? Literal = null)
    {
        internal IReadOnlyList<string>? Choices { get; init; }

        internal static StringComparer ComparerFor(string source)
            => source is "beatmap.version" or "beatmap.difficulty" ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        internal bool Matches(SkinResultsPageData data)
            => Choices != null ? Choices.Contains(data.GetText(Source), ComparerFor(Source))
                : Literal == null ? data.GetBoolean(Source) == Value
                : ComparerFor(Source).Equals(data.GetText(Source), Literal);
    }

    internal sealed record SkinPageArrangement(IReadOnlyList<SkinPageVisibilityCondition> Conditions, IReadOnlyDictionary<string, SkinPageRectangle?> Bounds);

    internal sealed record SkinPageVariant(IReadOnlyList<SkinPageVisibilityCondition> Conditions, IReadOnlyList<string> Paths);

    public sealed class SkinPageResource
    {
        public string Id { get; }
        public string Path { get; }
        public bool Nearest { get; }
        internal IReadOnlyList<SkinPageVariant> Variants { get; }
        public IEnumerable<string> Paths => Variants.SelectMany(v => v.Paths).Prepend(Path).Distinct(StringComparer.Ordinal);

        internal SkinPageResource(string id, string path, bool nearest, IReadOnlyList<SkinPageVariant>? variants = null)
        {
            Id = id;
            Path = path;
            Nearest = nearest;
            Variants = variants ?? Array.Empty<SkinPageVariant>();
        }

        internal string SelectPath(SkinResultsPageData data)
        {
            foreach (var variant in Variants)
            {
                if (variant.Conditions.All(condition => condition.Matches(data)))
                    return variant.Paths[(int)(data.ArtworkIndex % variant.Paths.Count)];
            }

            return Path;
        }
    }

    internal readonly record struct SkinPageTransform(double X, double Y, double Alpha);

    internal sealed record SkinPageEntrance(double FramesPerSecond, IReadOnlyList<SkinPageTransform> Frames)
    {
        internal SkinPageTransform At(double elapsed)
            => Frames[(int)Math.Clamp(Math.Floor(elapsed * FramesPerSecond / 1000), 0, Frames.Count - 1)];
    }

    public sealed class SkinPageElement
    {
        public string Id { get; }
        public SkinPageElementType Type { get; }
        public SkinPageRectangle Rectangle { get; }
        public string? Resource { get; }
        public string? Source { get; }
        public Typeface Font { get; }
        public double FontSize { get; }
        public uint Colour { get; }
        public double Opacity { get; }
        public SkinPageTextAlignment Alignment { get; }
        internal SkinPageTextAlignment? PlayerTwoAlignment { get; init; }
        public SkinPageVisibilityCondition? VisibilityCondition => Conditions.Count == 1 ? Conditions[0] : null;
        internal IReadOnlyList<SkinPageVisibilityCondition> Conditions { get; }
        internal SkinPageEntrance? Entrance { get; }
        internal GameplaySkinRecordedAnimationDefinition? Animation { get; }
        internal int MinimumDigits { get; }
        internal SkinPageRectangle? Crop { get; init; }
        internal double? DigitAdvance { get; init; }
        internal double? FullAtNoteRatio { get; init; }
        internal uint? AboveThresholdColour { get; init; }
        internal IReadOnlyDictionary<string, uint>? GaugeColours { get; init; }
        internal IReadOnlyDictionary<string, uint>? JudgementColours { get; init; }
        public string? Literal { get; }
        public IReadOnlyList<string>? Digits { get; }
        public bool KeepAspect { get; }
        internal bool Cover { get; }
        internal IReadOnlyDictionary<string, string>? Images { get; }

        internal string? LabelImage(SkinResultsPageData data) => Images?.GetValueOrDefault(data.GetText(Source!));

        internal SkinPageElement(string id, SkinPageElementType type, SkinPageRectangle rectangle, string? resource,
                                 string? source, Typeface font, double fontSize, uint colour, double opacity, SkinPageTextAlignment alignment, IReadOnlyList<SkinPageVisibilityCondition> conditions,
                                 string? literal, IReadOnlyList<string>? digits, bool keepAspect, bool cover, int minimumDigits,
                                 SkinPageEntrance? entrance, GameplaySkinRecordedAnimationDefinition? animation, IReadOnlyDictionary<string, string>? images)
        {
            Id = id;
            Type = type;
            Rectangle = rectangle;
            Resource = resource;
            Source = source;
            Font = font;
            FontSize = fontSize;
            Colour = colour;
            Opacity = opacity;
            Alignment = alignment;
            Conditions = conditions;
            Entrance = entrance;
            Animation = animation;
            Images = images;
            MinimumDigits = minimumDigits;
            Literal = literal;
            Digits = digits;
            KeepAspect = keepAspect;
            Cover = cover;
        }

        internal bool Matches(SkinResultsPageData data)
        {
            for (int i = 0; i < Conditions.Count; i++)
                if (!Conditions[i].Matches(data))
                    return false;
            return true;
        }
    }

    public sealed class SkinResultsPageDefinition
    {
        public double Width { get; }
        public double Height { get; }
        public IReadOnlyList<SkinPageResource> Resources { get; }
        public IReadOnlyList<SkinPageElement> Elements { get; }
        public string? ChoiceOption { get; }
        public IReadOnlyList<GameplaySkinRecordedAnimationDefinition> Animations { get; }
        internal IReadOnlySet<string> MotionOnly { get; }
        internal bool UsesBest { get; }
        private readonly SkinResultsTargetDefinition? target;
        private readonly IReadOnlyList<SkinPageArrangement> arrangements;

        internal SkinResultsPageDefinition(double width, double height, IEnumerable<SkinPageResource> resources, IEnumerable<SkinPageElement> elements,
                                           string? choiceOption = null, SkinResultsTargetDefinition? target = null,
                                           IReadOnlyList<SkinPageArrangement>? arrangements = null)
        {
            Width = width;
            Height = height;
            Resources = Array.AsReadOnly(resources.ToArray());
            Elements = Array.AsReadOnly(elements.ToArray());
            ChoiceOption = choiceOption;
            Animations = Array.AsReadOnly(Elements.Select(e => e.Animation).OfType<GameplaySkinRecordedAnimationDefinition>().ToArray());
            var motion = Animations.SelectMany(a => a.Resources).ToHashSet(StringComparer.Ordinal);
            motion.ExceptWith(Elements.Select(e => e.Resource).OfType<string>());
            motion.ExceptWith(Elements.SelectMany(e => e.Digits ?? Array.Empty<string>()));
            motion.ExceptWith(Elements.SelectMany(e => e.Images?.Values ?? Array.Empty<string>()));
            MotionOnly = motion;
            this.target = target;
            this.arrangements = arrangements ?? [];
            UsesBest = target?.Policies.Values.Any(p => p is "personal-best" or "next" or "next-midpoint" or "next-increment") == true
                       || Elements.Any(e => e.Source?.StartsWith("best.", StringComparison.Ordinal) == true)
                       || allConditions().Any(c => c.Source.StartsWith("best.", StringComparison.Ordinal));
        }

        private IEnumerable<SkinPageVisibilityCondition> allConditions()
            => Resources.SelectMany(r => r.Variants).SelectMany(v => v.Conditions).Concat(Elements.SelectMany(e => e.Conditions))
                        .Concat(arrangements.SelectMany(a => a.Conditions));

        // Placement depends solely on the chart and saved skin option, both fixed for this display.
        // It cannot add elements, change their source or increase the validated rendering budgets.
        internal IEnumerable<(SkinPageElement Element, SkinPageRectangle Bounds)> Arrange(SkinResultsPageData data)
        {
            var layout = arrangements.FirstOrDefault(a => a.Conditions.All(c => c.Matches(data)));
            foreach (var element in Elements)
            {
                if (layout != null && layout.Bounds.TryGetValue(element.Id, out var replacement))
                {
                    if (replacement.HasValue)
                        yield return (element, replacement.Value);
                }
                else
                    yield return (element, element.Rectangle);
            }
        }

        internal void ValidateChoice(IReadOnlyList<GameplaySkinOptionDefinition>? options)
        {
            target?.Validate(options);
            var option = options?.SingleOrDefault(o => o.Id == ChoiceOption && o.Kind == GameplaySkinOptionKind.Choice);
            if (ChoiceOption != null && option == null)
                throw new InvalidDataException("OMS-SKIN-PAGE-choice-option");

            bool unknown(string? value) => option == null || !option.Choices.Any(item => item.Value == value);

            if (allConditions().Any(c => c.Source == "skin.choice" && (c.Choices?.Any(unknown) ?? unknown(c.Literal)))
                || (option == null && Elements.Any(e => e.Source is "skin.choice" or "skin.choice.label")))
                throw new InvalidDataException("OMS-SKIN-PAGE-choice-value");
        }

        internal (GameplaySkinOptionChoice? Choice, bool PlayerTwo, SkinResultsTarget Target) ResolveOptions(
            IReadOnlyList<GameplaySkinOptionDefinition> options, SkinSelectionScope scope, IReadOnlyDictionary<string, string>? overrides)
        {
            string? resolve(GameplaySkinOptionDefinition? option)
            {
                if (option == null || !option.AppliesTo(scope))
                    return null;

                return overrides != null && overrides.TryGetValue(option.Id, out string? saved) && option.TryValidateValue(saved, out var validated)
                    ? validated.CanonicalValue
                    : option.DefaultValue;
            }

            var frame = options.SingleOrDefault(o => o.Id == ChoiceOption);
            var value = resolve(frame);
            var choice = frame?.Choices.SingleOrDefault(item => item.Value == value);
            // A skin may declare separate presentation options for disjoint rulesets and key counts.
            var presentation = resolve(options.LastOrDefault(o => o.Effect == GameplaySkinOptionEffect.Presentation && o.AppliesTo(scope)));
            var selectedTarget = target?.Resolve(id => id == null ? null : resolve(options.SingleOrDefault(o => o.Id == id))) ?? default;
            return (choice, presentation is "p2" or "center-p2", selectedTarget);
        }
    }

    /// <summary>Art for existing native hosts only. No list, metadata, action or layout replacement.</summary>
    public sealed class SkinSongSelectPageDefinition
    {
        public IReadOnlyList<SkinPageResource> Resources { get; }
        public string Background { get; }
        public string ListEdge { get; }
        public string Row { get; }
        public string SelectedRow { get; }
        public string? Brand { get; }

        internal SkinSongSelectPageDefinition(IEnumerable<SkinPageResource> resources, string background, string listEdge,
                                             string row, string selectedRow, string? brand)
        {
            Resources = Array.AsReadOnly(resources.ToArray());
            Background = background;
            ListEdge = listEdge;
            Row = row;
            SelectedRow = selectedRow;
            Brand = brand;
        }
    }

    public sealed class SkinPageDocument
    {
        public SkinResultsPageDefinition? Results { get; }
        public SkinResultsPageDefinition? ResultsV2 { get; }
        public SkinSongSelectPageDefinition? SongSelect { get; }
        public IReadOnlyList<SkinPageResource> Resources { get; }

        internal SkinPageDocument(SkinResultsPageDefinition? results, SkinSongSelectPageDefinition? songSelect = null, SkinResultsPageDefinition? resultsV2 = null)
        {
            Results = results;
            ResultsV2 = resultsV2;
            SongSelect = songSelect;
            Resources = Array.AsReadOnly((results?.Resources ?? Array.Empty<SkinPageResource>())
                .Concat(songSelect?.Resources ?? Array.Empty<SkinPageResource>())
                .Concat(resultsV2?.Resources ?? Array.Empty<SkinPageResource>()).ToArray());
        }
    }

    /// <summary>The page declaration, pixels and encoded choices belong to one immutable package revision.</summary>
    internal sealed class SkinPagePreparedPackage
    {
        public SkinPageDocument Document { get; }
        public string ContentRevision { get; }
        public IReadOnlyList<GameplaySkinCapturedSceneResource> Resources { get; }
        private readonly IReadOnlyDictionary<string, Func<byte[]>> variants;
        internal IReadOnlyDictionary<string, GameplaySkinRecordedAnimationProgram> Animations { get; }

        internal SkinPagePreparedPackage(SkinPageDocument document, string contentRevision, IEnumerable<GameplaySkinCapturedSceneResource> resources,
                                         IReadOnlyDictionary<string, Func<byte[]>>? variants = null,
                                         IReadOnlyDictionary<string, GameplaySkinRecordedAnimationProgram>? animations = null)
        {
            Document = document;
            ContentRevision = contentRevision;
            Resources = Array.AsReadOnly(resources.ToArray());
            this.variants = variants ?? new Dictionary<string, Func<byte[]>>();
            Animations = animations ?? new Dictionary<string, GameplaySkinRecordedAnimationProgram>();
        }

        internal GameplaySkinCapturedSceneResource Select(SkinPageResource resource, SkinResultsPageData data)
        {
            if (!variants.ContainsKey(resource.Path))
                return Resources.Single(r => r.Source.Id == resource.Id);

            string path = resource.SelectPath(data);
            return SkinPageCodec.DecodeTexture(resource, path, variants[path]());
        }
    }
}
