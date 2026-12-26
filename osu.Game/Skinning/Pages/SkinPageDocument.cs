// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public const int MAX_TEXT_ELEMENTS = 32;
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
        internal bool Matches(SkinResultsPageData data)
            => Literal == null ? data.GetBoolean(Source) == Value : data.GetText(Source) == Literal;
    }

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

    public sealed class SkinPageElement
    {
        public string Id { get; }
        public SkinPageElementType Type { get; }
        public SkinPageRectangle Rectangle { get; }
        public string? Resource { get; }
        public string? Source { get; }
        public double FontSize { get; }
        public uint Colour { get; }
        public double Opacity { get; }
        public SkinPageTextAlignment Alignment { get; }
        public SkinPageVisibilityCondition? VisibilityCondition { get; }
        public string? Literal { get; }
        public IReadOnlyList<string>? Digits { get; }
        public bool KeepAspect { get; }

        internal SkinPageElement(string id, SkinPageElementType type, SkinPageRectangle rectangle, string? resource,
                                 string? source, double fontSize, uint colour, double opacity, SkinPageTextAlignment alignment, SkinPageVisibilityCondition? visibilityCondition,
                                 string? literal = null, IReadOnlyList<string>? digits = null, bool keepAspect = false)
        {
            Id = id;
            Type = type;
            Rectangle = rectangle;
            Resource = resource;
            Source = source;
            FontSize = fontSize;
            Colour = colour;
            Opacity = opacity;
            Alignment = alignment;
            VisibilityCondition = visibilityCondition;
            Literal = literal;
            Digits = digits;
            KeepAspect = keepAspect;
        }
    }

    public sealed class SkinResultsPageDefinition
    {
        public double Width { get; }
        public double Height { get; }
        public IReadOnlyList<SkinPageResource> Resources { get; }
        public IReadOnlyList<SkinPageElement> Elements { get; }
        public string? ChoiceOption { get; }

        internal SkinResultsPageDefinition(double width, double height, IEnumerable<SkinPageResource> resources, IEnumerable<SkinPageElement> elements, string? choiceOption = null)
        {
            Width = width;
            Height = height;
            Resources = Array.AsReadOnly(resources.ToArray());
            Elements = Array.AsReadOnly(elements.ToArray());
            ChoiceOption = choiceOption;
        }

        internal void ValidateChoice(IReadOnlyList<GameplaySkinOptionDefinition>? options)
        {
            var option = options?.SingleOrDefault(o => o.Id == ChoiceOption && o.Kind == GameplaySkinOptionKind.Choice);
            if (ChoiceOption != null && option == null)
                throw new InvalidDataException("OMS-SKIN-PAGE-choice-option");

            var conditions = Resources.SelectMany(r => r.Variants).SelectMany(v => v.Conditions)
                                      .Concat(Elements.Select(e => e.VisibilityCondition).OfType<SkinPageVisibilityCondition>());
            if (conditions.Any(c => c.Source == "skin.choice" && (option == null || !option.Choices.Any(item => item.Value == c.Literal)))
                || (option == null && Elements.Any(e => e.Source is "skin.choice" or "skin.choice.label")))
                throw new InvalidDataException("OMS-SKIN-PAGE-choice-value");
        }

        internal (GameplaySkinOptionChoice? Choice, bool PlayerTwo) ResolveOptions(IReadOnlyList<GameplaySkinOptionDefinition> options,
                                                                                  SkinSelectionScope scope, IReadOnlyDictionary<string, string>? overrides)
        {
            GameplaySkinOptionChoice? resolve(GameplaySkinOptionDefinition? option)
            {
                if (option == null || !option.AppliesTo(scope))
                    return null;

                string value = overrides != null && overrides.TryGetValue(option.Id, out string? saved) && option.TryValidateValue(saved, out var validated)
                    ? validated.CanonicalValue
                    : option.DefaultValue;
                return option.Choices.Single(item => item.Value == value);
            }

            var choice = resolve(options.SingleOrDefault(o => o.Id == ChoiceOption));
            // A skin may declare separate presentation options for disjoint rulesets and key counts.
            var presentation = resolve(options.LastOrDefault(o => o.Effect == GameplaySkinOptionEffect.Presentation && o.AppliesTo(scope)));
            return (choice, presentation?.Value is "p2" or "center-p2");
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

        internal SkinPagePreparedPackage(SkinPageDocument document, string contentRevision, IEnumerable<GameplaySkinCapturedSceneResource> resources,
                                         IReadOnlyDictionary<string, Func<byte[]>>? variants = null)
        {
            Document = document;
            ContentRevision = contentRevision;
            Resources = Array.AsReadOnly(resources.ToArray());
            this.variants = variants ?? new Dictionary<string, Func<byte[]>>();
        }

        internal GameplaySkinCapturedSceneResource Select(SkinPageResource resource, SkinResultsPageData data)
        {
            if (resource.Variants.Count == 0)
                return Resources.Single(r => r.Source.Id == resource.Id);

            string path = resource.SelectPath(data);
            return SkinPageCodec.DecodeTexture(resource, path, variants[path]());
        }
    }
}
