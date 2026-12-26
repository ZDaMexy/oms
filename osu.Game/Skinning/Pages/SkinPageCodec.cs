// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using osu.Game.Skinning.Gameplay;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace osu.Game.Skinning.Pages
{
    /// <summary>One strict decoder shared by package preparation, rendering and the public author CLI.</summary>
    public static class SkinPageCodec
    {
        public static SkinPageDocument Decode(ReadOnlyMemory<byte> bytes)
        {
            if (bytes.Length == 0 || bytes.Length > SkinPageContracts.MAX_DOCUMENT_BYTES)
                throw invalid("document-budget");

            try
            {
                using var json = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
                JsonElement root = json.RootElement;
                properties(root, "contract", "results", "resultsV2", "songSelect");
                if (text(root, "contract") != SkinPageContracts.CONTRACT)
                    throw invalid("contract");
                SkinResultsPageDefinition? results = root.TryGetProperty("results", out JsonElement page) ? decodeResults(page) : null;
                SkinSongSelectPageDefinition? songSelect = root.TryGetProperty("songSelect", out JsonElement songPage) ? decodeSongSelect(songPage) : null;
                SkinResultsPageDefinition? resultsV2 = root.TryGetProperty("resultsV2", out JsonElement scorecard) ? decodeResults(scorecard, true) : null;
                if (results == null && songSelect == null && resultsV2 == null)
                    throw invalid("empty-document");
                var document = new SkinPageDocument(results, songSelect, resultsV2);
                var paths = document.Resources.SelectMany(r => r.Paths).ToArray();
                if (document.Resources.Count > SkinPageContracts.MAX_RESOURCES
                    || document.Resources.Select(resource => resource.Id).Distinct(StringComparer.Ordinal).Count() != document.Resources.Count
                    || paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Length
                    || paths.Length - document.Resources.Count > SkinPageContracts.MAX_VARIANT_FILES)
                    throw invalid("resource");
                return document;
            }
            catch (JsonException error)
            {
                throw new InvalidDataException("OMS-SKIN-PAGE-json", error);
            }
            catch (KeyNotFoundException error)
            {
                throw new InvalidDataException("OMS-SKIN-PAGE-required-property", error);
            }
        }

        private static string imagePath(string path)
        {
            if (!SkinPackageResourceNameValidator.TryNormalise(path, out string normalised, out _)
                || !string.Equals(path, normalised, StringComparison.Ordinal)
                || path.Length > 240
                || Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".webp"))
                throw invalid("resource");
            return path;
        }

        private static SkinPageVisibilityCondition condition(string source, JsonElement value, bool extended)
        {
            if (source is "score.passed" or "score.cleared"
                || (extended && source is "score.has-health" or "score.has-grade" or "score.has-clear" or "score.has-gauge" or "score.has-combo-break"))
            {
                if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    throw invalid("visibility");
                return new SkinPageVisibilityCondition(source, value.GetBoolean());
            }

            if (extended && source is "skin.choice" or "score.grade" or "score.clear-type" or "score.ruleset" or "score.gauge-threshold")
            {
                string literal = stringValue(value);
                if (literal.Length > GameplaySkinOptionBudgets.MAX_LABEL_LENGTH || (source == "score.ruleset" && literal is not ("bms" or "mania")))
                    throw invalid("visibility");
                return new SkinPageVisibilityCondition(source, false, literal);
            }
            throw invalid("visibility");
        }

        private static IReadOnlyList<SkinPageVariant> decodeVariants(JsonElement resource)
        {
            var variants = new List<SkinPageVariant>();
            foreach (var variant in array(resource, "variants", SkinPageContracts.MAX_VARIANT_FILES).EnumerateArray())
            {
                properties(variant, "when", "paths");
                var when = variant.GetProperty("when");
                properties(when, "skin.choice", "score.grade", "score.cleared", "score.clear-type", "score.ruleset", "score.gauge-threshold");
                var conditions = when.EnumerateObject().Select(p => condition(p.Name, p.Value, true)).ToArray();
                var paths = array(variant, "paths", SkinPageContracts.MAX_VARIANT_FILES).EnumerateArray().Select(p => imagePath(stringValue(p))).ToArray();
                if (conditions.Length == 0 || paths.Length == 0 || paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Length)
                    throw invalid("variant");
                variants.Add(new SkinPageVariant(Array.AsReadOnly(conditions), Array.AsReadOnly(paths)));
            }
            if (variants.Count == 0)
                throw invalid("variant");
            return variants.AsReadOnly();
        }

        private static IReadOnlyList<SkinPageResource> decodeResources(JsonElement page, bool extended = false)
        {
            JsonElement resources = array(page, "resources", SkinPageContracts.MAX_RESOURCES);
            var definitions = new List<SkinPageResource>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonElement resource in resources.EnumerateArray())
            {
                if (extended)
                    properties(resource, "id", "path", "filtering", "variants");
                else
                    properties(resource, "id", "path", "filtering");
                string id = identifier(resource);
                string path = imagePath(text(resource, "path"));
                if (!ids.Add(id) || !paths.Add(path))
                    throw invalid("resource");
                string filtering = resource.TryGetProperty("filtering", out JsonElement filter) ? stringValue(filter) : "linear";
                if (filtering is not ("linear" or "nearest"))
                    throw invalid("filtering");
                definitions.Add(new SkinPageResource(id, path, filtering == "nearest", resource.TryGetProperty("variants", out _) ? decodeVariants(resource) : null));
            }
            return definitions;
        }

        private static SkinSongSelectPageDefinition decodeSongSelect(JsonElement page)
        {
            properties(page, "resources", "background", "listEdge", "row", "selectedRow", "brand");
            var resources = decodeResources(page);
            var used = new HashSet<string>(StringComparer.Ordinal);
            string reference(string name)
            {
                string id = text(page, name);
                if (!resources.Any(resource => resource.Id == id))
                    throw invalid("resource-reference");
                used.Add(id);
                return id;
            }
            string background = reference("background");
            string edge = reference("listEdge");
            string row = reference("row");
            string selected = reference("selectedRow");
            string? brand = page.TryGetProperty("brand", out _) ? reference("brand") : null;
            if (used.Count != resources.Count)
                throw invalid("unused-resource");
            return new SkinSongSelectPageDefinition(resources, background, edge, row, selected, brand);
        }

        private static SkinResultsPageDefinition decodeResults(JsonElement page, bool extended = false)
        {
            if (extended)
                properties(page, "width", "height", "resources", "elements", "choiceOption");
            else
                properties(page, "width", "height", "resources", "elements");
            string? choiceOption = page.TryGetProperty("choiceOption", out _) ? text(page, "choiceOption") : null;
            double width = number(page, "width", 320, 3840);
            double height = number(page, "height", 240, 2160);
            JsonElement elements = array(page, "elements", SkinPageContracts.MAX_ELEMENTS);
            if (elements.GetArrayLength() == 0)
                throw invalid("empty-page");

            var resourceDefinitions = decodeResources(page, extended);
            var resourceIds = resourceDefinitions.Select(resource => resource.Id).ToHashSet(StringComparer.Ordinal);

            var elementDefinitions = new List<SkinPageElement>();
            var elementIds = new HashSet<string>(StringComparer.Ordinal);
            var usedResources = new HashSet<string>(StringComparer.Ordinal);
            int textElements = 0;
            int nativeStatistics = 0;
            long glyphPixels = 0;
            foreach (JsonElement element in elements.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.Object)
                    throw invalid("object");
                SkinPageElementType type = text(element, "type") switch
                {
                    "sprite" => SkinPageElementType.Sprite,
                    "text" => SkinPageElementType.Text,
                    "native-statistics" when !extended => SkinPageElementType.NativeStatistics,
                    "digits" when extended => SkinPageElementType.Digits,
                    "box" when extended => SkinPageElementType.Box,
                    "health-graph" when extended => SkinPageElementType.HealthGraph,
                    "judgement-chart" when extended => SkinPageElementType.JudgementChart,
                    _ => throw invalid("element-type"),
                };
                string[] extra = type switch
                {
                    SkinPageElementType.Sprite when extended => ["resource", "keepAspect"],
                    SkinPageElementType.Sprite => ["resource"],
                    SkinPageElementType.Text when extended => ["source", "literal", "fontSize", "align"],
                    SkinPageElementType.Text => ["source", "fontSize", "align"],
                    SkinPageElementType.Digits => ["source", "digits"],
                    _ => [],
                };
                if (type == SkinPageElementType.NativeStatistics)
                {
                    properties(element, "id", "type", "x", "y", "width", "height", "visibleWhen");
                    if (++nativeStatistics > 1)
                        throw invalid("statistics-count");
                }
                else
                {
                    if (extended)
                        extra = [.. extra, "p2X"];
                    properties(element, ["id", "type", "x", "y", "width", "height", "opacity", "colour", "visibleWhen", .. extra]);
                }

                string id = identifier(element);
                if (!elementIds.Add(id))
                    throw invalid("element-id");
                var rectangle = new SkinPageRectangle(number(element, "x", 0, width), number(element, "y", 0, height),
                    number(element, "width", 1, width), number(element, "height", 1, height),
                    element.TryGetProperty("p2X", out _) ? number(element, "p2X", 0, width) : null);
                if (Math.Max(rectangle.X, rectangle.PlayerTwoX ?? 0) + rectangle.Width > width || rectangle.Y + rectangle.Height > height)
                    throw invalid("rectangle");
                double opacity = element.TryGetProperty("opacity", out _) ? number(element, "opacity", 0, 1) : 1;
                uint colour = 0xffffffff;
                if (element.TryGetProperty("colour", out JsonElement colourElement))
                {
                    string hex = stringValue(colourElement);
                    if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out colour))
                        throw invalid("colour");
                }

                string? resource = null;
                string? source = null;
                string? literal = null;
                IReadOnlyList<string>? digits = null;
                bool keepAspect = false;
                double fontSize = 16;
                SkinPageTextAlignment alignment = SkinPageTextAlignment.Left;
                SkinPageVisibilityCondition? visibilityCondition = null;
                if (element.TryGetProperty("visibleWhen", out JsonElement visibleWhen))
                {
                    properties(visibleWhen, "source", "value");
                    if (!visibleWhen.TryGetProperty("value", out JsonElement expected))
                        throw invalid("visibility");
                    visibilityCondition = condition(text(visibleWhen, "source"), expected, extended);
                }
                if (type == SkinPageElementType.Sprite)
                {
                    resource = text(element, "resource");
                    if (!resourceIds.Contains(resource))
                        throw invalid("resource-reference");
                    usedResources.Add(resource);
                    if (element.TryGetProperty("keepAspect", out var fit))
                    {
                        if (fit.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                            throw invalid("aspect");
                        keepAspect = fit.GetBoolean();
                    }
                }
                else if (type == SkinPageElementType.Digits)
                {
                    source = text(element, "source");
                    if (source is not ("score.value" or "score.max-combo")
                        && !(source.StartsWith("hit.", StringComparison.Ordinal) && !source.EndsWith(".label", StringComparison.Ordinal)
                             && SkinResultsPageData.IsAllowedSource(source)))
                        throw invalid("text-source");

                    var ids = array(element, "digits", 10).EnumerateArray().Select(stringValue).ToArray();
                    if (ids.Length != 10 || ids.Distinct(StringComparer.Ordinal).Count() != 10 || !ids.All(resourceIds.Contains))
                        throw invalid("resource-reference");
                    digits = Array.AsReadOnly(ids);
                    usedResources.UnionWith(ids);
                    if (++textElements > SkinPageContracts.MAX_TEXT_ELEMENTS)
                        throw invalid("text-budget");
                }
                else if (type == SkinPageElementType.Text)
                {
                    if (element.TryGetProperty("literal", out JsonElement label))
                    {
                        literal = stringValue(label);
                        if (literal.Length > SkinPageContracts.MAX_TEXT_CHARACTERS || element.TryGetProperty("source", out _))
                            throw invalid("text-source");
                    }
                    else
                    {
                        source = text(element, "source");
                        if (!SkinResultsPageData.IsAllowedSource(source))
                            throw invalid("text-source");
                    }
                    fontSize = number(element, "fontSize", 1, 128);
                    string align = element.TryGetProperty("align", out JsonElement alignElement) ? stringValue(alignElement) : "left";
                    alignment = align switch
                    {
                        "left" => SkinPageTextAlignment.Left,
                        "centre" => SkinPageTextAlignment.Centre,
                        "right" => SkinPageTextAlignment.Right,
                        _ => throw invalid("alignment"),
                    };
                    glyphPixels += SkinPageContracts.MAX_TEXT_CHARACTERS * (long)Math.Pow(Math.Ceiling(fontSize) + 16, 2);
                    if (++textElements > SkinPageContracts.MAX_TEXT_ELEMENTS || glyphPixels > SkinPageContracts.MAX_TEXT_GLYPH_PIXELS)
                        throw invalid("text-budget");
                }
                elementDefinitions.Add(new SkinPageElement(id, type, rectangle, resource, source, fontSize, colour, opacity, alignment, visibilityCondition, literal, digits, keepAspect));
            }
            if (usedResources.Count != resourceIds.Count)
                throw invalid("unused-resource");
            if (elementDefinitions.Count(e => e.Type == SkinPageElementType.HealthGraph) > 1
                || elementDefinitions.Count(e => e.Type == SkinPageElementType.JudgementChart) > 1)
                throw invalid("statistics-count");
            return new SkinResultsPageDefinition(width, height, resourceDefinitions, elementDefinitions, choiceOption);
        }

        internal static SkinPagePreparedPackage? Prepare(Func<string, int, byte[]?> read, string revision, CancellationToken cancellationToken,
                                                         Func<string, SkinPackageRevisionCapsule.ResourceReference?>? retainResource = null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            byte[]? bytes = read(SkinPageContracts.FILE_NAME, SkinPageContracts.MAX_DOCUMENT_BYTES);
            if (bytes == null)
                return null;
            SkinPageDocument document = Decode(bytes);
            var identified = new List<(SkinPageResource Source, byte[] Bytes, ImageInfo Info)>();
            var variants = new Dictionary<string, Func<byte[]>>(StringComparer.OrdinalIgnoreCase);
            long encoded = 0;
            long pixels = 0;
            long alternativeBytes = 0;
            foreach (SkinPageResource resource in document.Resources)
            {
                long largestFile = 0;
                long largestArea = 0;
                foreach (string path in resource.Paths)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    byte[] imageBytes = read(path, SkinPageContracts.MAX_RESOURCE_BYTES) ?? throw invalid("missing-resource");
                    if (imageBytes.Length > SkinPageContracts.MAX_RESOURCE_BYTES)
                        throw invalid("resource-budget");

                    ImageInfo info = identify(imageBytes);
                    largestFile = Math.Max(largestFile, imageBytes.Length);
                    largestArea = Math.Max(largestArea, (long)info.Width * info.Height);
                    if (encoded + largestFile > SkinPageContracts.MAX_TOTAL_RESOURCE_BYTES
                        || pixels + largestArea > SkinPageContracts.MAX_TOTAL_TEXTURE_PIXELS)
                        throw invalid("texture-budget");

                    if (resource.Variants.Count == 0)
                        identified.Add((resource, imageBytes, info));
                    else
                    {
                        alternativeBytes += imageBytes.Length;
                        if (alternativeBytes > SkinPageContracts.MAX_VARIANT_BYTES)
                            throw invalid("variant-budget");

                        // The runtime retains only the exact capsule entry. A standalone reader (including the
                        // author tool) has no capsule and must fully verify and own every alternate before returning.
                        if (retainResource != null)
                        {
                            var reference = retainResource(path) ?? throw invalid("missing-resource");
                            variants.Add(path, reference.ReadOwnedBytes);
                        }
                        else
                        {
                            byte[] capturedBytes = [.. imageBytes];
                            decodeImage(capturedBytes, info).Dispose();
                            variants.Add(path, () => capturedBytes);
                        }
                    }
                }

                encoded += largestFile;
                pixels += largestArea;
            }

            var captured = new List<GameplaySkinCapturedSceneResource>();
            foreach (var item in identified)
            {
                cancellationToken.ThrowIfCancellationRequested();
                captured.Add(DecodeTexture(item.Source, item.Source.Path, item.Bytes, item.Info));
            }

            cancellationToken.ThrowIfCancellationRequested();
            return new SkinPagePreparedPackage(document, revision, captured, variants);
        }

        private static ImageInfo identify(byte[] bytes)
        {
            try
            {
                var info = Image.Identify(new DecoderOptions { MaxFrames = 1 }, bytes) ?? throw invalid("texture");
                if (info.Width <= 0 || info.Height <= 0 || info.Width > 8192 || info.Height > 8192
                    || (long)info.Width * info.Height > SkinPageContracts.MAX_TOTAL_TEXTURE_PIXELS)
                    throw invalid("texture-budget");
                return info;
            }
            catch (ImageFormatException error)
            {
                throw new InvalidDataException("OMS-SKIN-PAGE-texture", error);
            }
        }

        private static Image<Rgba32> decodeImage(byte[] bytes, ImageInfo info)
        {
            try
            {
                Image<Rgba32> image = Image.Load<Rgba32>(new DecoderOptions { MaxFrames = 1 }, bytes);
                if (image.Width == info.Width && image.Height == info.Height)
                    return image;

                image.Dispose();
                throw invalid("texture-dimensions");
            }
            catch (ImageFormatException error)
            {
                throw new InvalidDataException("OMS-SKIN-PAGE-texture", error);
            }
        }

        internal static GameplaySkinCapturedSceneResource DecodeTexture(SkinPageResource resource, string path, byte[] bytes, ImageInfo? info = null)
        {
            using var image = decodeImage(bytes, info ?? identify(bytes));
            byte[] rgba = new byte[checked(image.Width * image.Height * 4)];
            image.CopyPixelDataTo(rgba);
            var source = new GameplaySkinSceneResource(resource.Id, GameplaySkinSceneResourceType.Texture, path,
                resource.Nearest ? GameplaySkinSceneTextureFiltering.Nearest : GameplaySkinSceneTextureFiltering.Linear);
            return new GameplaySkinCapturedSceneResource(source, bytes.Length,
                Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(), image.Width, image.Height, rgba);
        }

        private static void properties(JsonElement element, params string[] allowed)
        {
            if (element.ValueKind != JsonValueKind.Object)
                throw invalid("object");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (JsonProperty property in element.EnumerateObject())
                if (!names.Add(property.Name) || !allowed.Contains(property.Name, StringComparer.Ordinal))
                    throw invalid("property");
        }

        private static string identifier(JsonElement element)
        {
            string id = text(element, "id");
            if (id.Length > 64 || id.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_' or '-')))
                throw invalid("identifier");
            return id;
        }

        private static string text(JsonElement element, string property) => stringValue(element.GetProperty(property));

        private static string stringValue(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.String)
                throw invalid("string");
            string value = element.GetString()!;
            if (value.Length == 0 || value.Any(char.IsControl))
                throw invalid("string");
            return value;
        }

        private static double number(JsonElement element, string property, double minimum, double maximum)
        {
            JsonElement value = element.GetProperty(property);
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out double number)
                || !double.IsFinite(number) || number < minimum || number > maximum)
                throw invalid("number");
            return number;
        }

        private static JsonElement array(JsonElement element, string property, int maximum)
        {
            JsonElement value = element.GetProperty(property);
            if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > maximum)
                throw invalid("array-budget");
            return value;
        }

        private static InvalidDataException invalid(string code) => new InvalidDataException($"OMS-SKIN-PAGE-{code}");
    }
}
