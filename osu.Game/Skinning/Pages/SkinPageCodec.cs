// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using osu.Game.Graphics;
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
                if (document.Resources.Count > (resultsV2 == null ? SkinPageContracts.MAX_RESOURCES : SkinPageContracts.MAX_RESULTS_RESOURCES)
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

        private static string resourcePath(string path, bool animation = false)
        {
            if (!SkinPackageResourceNameValidator.TryNormalise(path, out string normalised, out _)
                || !string.Equals(path, normalised, StringComparison.Ordinal)
                || path.Length > 240
                || (animation ? !path.EndsWith(".json.br", StringComparison.Ordinal)
                              : Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".webp")))
                throw invalid("resource");
            return path;
        }

        private static SkinPageVisibilityCondition condition(string source, JsonElement value, bool extended)
        {
            if (source is "score.passed" or "score.cleared"
                || (extended && source is "score.has-health" or "score.has-grade" or "score.has-clear" or "score.has-gauge" or "score.has-combo-break"
                                or "score.full-combo" or "score.has-timing" or "score.has-death" or "score.has-dead-measure" or "score.has-miss-count" or "score.double" or "score.auto-scratch"
                                or "best.exists" or "best.has-lamp" or "best.has-miss-count" or "best.improved" or "best.improved-grade" or "best.improved-lamp"
                                or "best.improved-miss-count" or "skin.p2" or "target.enabled" or "target.available"))
            {
                if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    throw invalid("visibility");
                return new SkinPageVisibilityCondition(source, value.GetBoolean());
            }

            if (extended && value.ValueKind == JsonValueKind.Array
                         && source is "skin.choice" or "score.grade" or "score.clear-type" or "best.clear-type" or "beatmap.difficulty")
            {
                if (value.GetArrayLength() is 0 or > 32)
                    throw invalid("visibility");
                var choices = value.EnumerateArray().Select(stringValue).ToArray();
                if (choices.Any(name => name.Length > GameplaySkinOptionBudgets.MAX_LABEL_LENGTH)
                    || choices.Length != choices.Distinct(SkinPageVisibilityCondition.ComparerFor(source)).Count())
                    throw invalid("visibility");
                return new SkinPageVisibilityCondition(source, false) { Choices = Array.AsReadOnly(choices) };
            }

            if (extended && source is "skin.choice" or "score.grade" or "score.clear-type" or "score.ruleset" or "score.gauge-threshold" or "score.gauge-type"
                                or "best.grade" or "best.clear-type" or "target.kind" or "beatmap.version" or "beatmap.difficulty" or "target.sign")
            {
                string literal = stringValue(value);
                if (literal.Length > GameplaySkinOptionBudgets.MAX_LABEL_LENGTH || (source == "score.ruleset" && literal is not ("bms" or "mania")))
                    throw invalid("visibility");
                return new SkinPageVisibilityCondition(source, false, literal);
            }
            throw invalid("visibility");
        }

        private static IReadOnlyList<SkinPageVisibilityCondition> decodeConditions(JsonElement when)
        {
            if (when.ValueKind != JsonValueKind.Object)
                throw invalid("visibility");
            var names = new HashSet<string>(StringComparer.Ordinal);
            var conditions = new List<SkinPageVisibilityCondition>();
            foreach (var item in when.EnumerateObject())
            {
                if (!names.Add(item.Name))
                    throw invalid("visibility");
                conditions.Add(condition(item.Name, item.Value, true));
            }
            if (conditions.Count == 0)
                throw invalid("variant");
            return conditions.AsReadOnly();
        }

        private static IReadOnlyList<SkinPageVariant> decodeVariants(JsonElement resource)
        {
            var variants = new List<SkinPageVariant>();
            foreach (var variant in array(resource, "variants", SkinPageContracts.MAX_VARIANT_FILES).EnumerateArray())
            {
                properties(variant, "when", "paths");
                var conditions = decodeConditions(variant.GetProperty("when"));
                var paths = array(variant, "paths", SkinPageContracts.MAX_VARIANT_FILES).EnumerateArray().Select(p => resourcePath(stringValue(p))).ToArray();
                if (paths.Length == 0 || paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != paths.Length)
                    throw invalid("variant");
                variants.Add(new SkinPageVariant(conditions, Array.AsReadOnly(paths)));
            }
            if (variants.Count == 0)
                throw invalid("variant");
            return variants.AsReadOnly();
        }

        private static IReadOnlyList<SkinPageResource> decodeResources(JsonElement page, bool extended = false)
        {
            JsonElement resources = array(page, "resources", extended ? SkinPageContracts.MAX_RESULTS_RESOURCES : SkinPageContracts.MAX_RESOURCES);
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
                string path = resourcePath(text(resource, "path"));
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

        private static Dictionary<string, SkinPageEntrance> decodeEntrances(JsonElement page, double width, double height)
        {
            var result = new Dictionary<string, SkinPageEntrance>(StringComparer.Ordinal);
            if (!page.TryGetProperty("entrances", out _))
                return result;
            foreach (JsonElement entry in array(page, "entrances", 16).EnumerateArray())
            {
                properties(entry, "id", "fps", "frames");
                var frames = new List<SkinPageTransform>();
                foreach (var frame in array(entry, "frames", 240).EnumerateArray())
                {
                    if (frame.ValueKind != JsonValueKind.Array || frame.GetArrayLength() != 3)
                        throw invalid("entrance");
                    frames.Add(new SkinPageTransform(numberValue(frame[0], -width, width), numberValue(frame[1], -height, height),
                        numberValue(frame[2], 0, 1)));
                }

                // Numeric and text overlays finish at the declared layout position.
                if (frames.Count == 0 || frames[^1] != new SkinPageTransform(0, 0, 1)
                    || !result.TryAdd(identifier(entry), new SkinPageEntrance(number(entry, "fps", 1, 240), frames.AsReadOnly())))
                    throw invalid("entrance");
            }

            return result;
        }

        private static SkinResultsTargetDefinition decodeTarget(JsonElement element)
        {
            properties(element, "option", "visibleOption", "percentOption", "fallbackOption", "policies");
            string? optional(string key) => element.TryGetProperty(key, out var item) ? stringValue(item) : null;

            var policies = new Dictionary<string, string>(StringComparer.Ordinal);
            var entries = element.GetProperty("policies");
            if (entries.ValueKind != JsonValueKind.Object)
                throw invalid("target-policy");

            foreach (var entry in entries.EnumerateObject())
            {
                string policy = stringValue(entry.Value);
                if (policy is not ("none" or "maximum" or "personal-best" or "a" or "aa" or "aaa" or "percentage" or "floor-percent"
                    or "next" or "next-midpoint" or "next-increment") || !policies.TryAdd(entry.Name, policy))
                    throw invalid("target-policy");
            }

            string? percent = optional("percentOption");
            if (policies.Count == 0 || policies.Values.Any(p => p is "percentage" or "floor-percent") != (percent != null))
                throw invalid("target-policy");
            return new SkinResultsTargetDefinition(text(element, "option"), optional("visibleOption"), percent, optional("fallbackOption"), policies);
        }

        private static SkinPageTextAlignment decodeAlignment(JsonElement value) => stringValue(value) switch
        {
            "left" => SkinPageTextAlignment.Left,
            "centre" => SkinPageTextAlignment.Centre,
            "right" => SkinPageTextAlignment.Right,
            _ => throw invalid("alignment"),
        };

        private static IReadOnlyList<SkinPageArrangement> decodeArrangements(JsonElement page, double width, double height,
                                                                              IReadOnlyList<SkinPageElement> elements)
        {
            if (!page.TryGetProperty("arrangements", out _))
                return [];

            var output = new List<SkinPageArrangement>();
            var byId = elements.ToDictionary(e => e.Id, StringComparer.Ordinal);
            foreach (var item in array(page, "arrangements", 16).EnumerateArray())
            {
                properties(item, "when", "bounds");
                var conditions = decodeConditions(item.GetProperty("when"));
                var positions = item.GetProperty("bounds");
                if (conditions.Any(c => c.Source is not ("skin.choice" or "score.ruleset")) || positions.ValueKind != JsonValueKind.Object)
                    throw invalid("arrangement");

                var bounds = new Dictionary<string, SkinPageRectangle?>(StringComparer.Ordinal);
                foreach (var entry in positions.EnumerateObject())
                {
                    if (!byId.TryGetValue(entry.Name, out var element) || !bounds.TryAdd(entry.Name, null))
                        throw invalid("arrangement");
                    var rect = entry.Value;
                    if (rect.ValueKind == JsonValueKind.Null)
                        continue;

                    if (element.Cover || rect.ValueKind != JsonValueKind.Array || rect.GetArrayLength() is not (4 or 5))
                        throw invalid("arrangement");
                    bounds[entry.Name] = checkedRectangle(new SkinPageRectangle(
                        numberValue(rect[0], 0, width), numberValue(rect[1], 0, height),
                        numberValue(rect[2], 1, width), numberValue(rect[3], 1, height),
                        rect.GetArrayLength() == 5 ? numberValue(rect[4], 0, width) : null), width, height);
                }

                if (bounds.Count == 0)
                    throw invalid("arrangement");
                output.Add(new SkinPageArrangement(conditions, bounds));
            }
            return output;
        }

        private static SkinPageRectangle decodeCrop(JsonElement rect)
        {
            if (rect.ValueKind != JsonValueKind.Array || rect.GetArrayLength() != 4)
                throw invalid("crop");
            // Relative coordinates work for every resolution of the same atlas.
            return checkedRectangle(new SkinPageRectangle(numberValue(rect[0], 0, 1), numberValue(rect[1], 0, 1),
                numberValue(rect[2], 1d / 8192, 1), numberValue(rect[3], 1d / 8192, 1)), 1, 1);
        }

        private static SkinPageRectangle checkedRectangle(SkinPageRectangle rectangle, double width, double height)
        {
            if (Math.Max(rectangle.X, rectangle.PlayerTwoX ?? 0) + rectangle.Width > width || rectangle.Y + rectangle.Height > height)
                throw invalid("rectangle");
            return rectangle;
        }

        private static SkinResultsPageDefinition decodeResults(JsonElement page, bool extended = false)
        {
            if (extended)
                properties(page, "width", "height", "resources", "elements", "choiceOption", "entrances", "scoreTarget", "arrangements");
            else
                properties(page, "width", "height", "resources", "elements");
            string? choiceOption = page.TryGetProperty("choiceOption", out _) ? text(page, "choiceOption") : null;
            double width = number(page, "width", 320, 3840);
            double height = number(page, "height", 240, 2160);
            JsonElement elements = array(page, "elements", extended ? SkinPageContracts.MAX_RESULTS_ELEMENTS : SkinPageContracts.MAX_ELEMENTS);
            if (elements.GetArrayLength() == 0)
                throw invalid("empty-page");

            var resourceDefinitions = decodeResources(page, extended);
            var resourceIds = resourceDefinitions.Select(resource => resource.Id).ToHashSet(StringComparer.Ordinal);

            var entrances = decodeEntrances(page, width, height);
            var moviePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var elementDefinitions = new List<SkinPageElement>();
            var elementIds = new HashSet<string>(StringComparer.Ordinal);
            var usedResources = new HashSet<string>(StringComparer.Ordinal);
            int textElements = 0;
            int digitStrips = 0;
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
                    "animation" when extended => SkinPageElementType.Animation,
                    "box" when extended => SkinPageElementType.Box,
                    "health-graph" when extended => SkinPageElementType.HealthGraph,
                    "timing-bar" when extended => SkinPageElementType.TimingBar,
                    "judgement-chart" when extended => SkinPageElementType.JudgementChart,
                    _ => throw invalid("element-type"),
                };
                string[] extra = type switch
                {
                    SkinPageElementType.Sprite when extended => ["resource", "keepAspect", "crop"],
                    SkinPageElementType.Sprite => ["resource"],
                    SkinPageElementType.TimingBar => ["resource", "source", "fullAtNoteRatio"],
                    SkinPageElementType.HealthGraph => ["aboveThresholdColour", "gaugeColours"],
                    SkinPageElementType.JudgementChart => ["colours"],
                    SkinPageElementType.Text when extended => ["source", "literal", "fontSize", "align", "p2Align", "font", "images"],
                    SkinPageElementType.Text => ["source", "fontSize", "align"],
                    SkinPageElementType.Digits => ["source", "digits", "minimumDigits", "advance"],
                    SkinPageElementType.Animation => ["path", "textures", "cover"],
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
                        extra = [.. extra, "p2X", "when", "entrance"];
                    properties(element, ["id", "type", "x", "y", "width", "height", "opacity", "colour", "visibleWhen", .. extra]);
                }

                string id = identifier(element);
                if (!elementIds.Add(id))
                    throw invalid("element-id");
                var rectangle = checkedRectangle(new SkinPageRectangle(number(element, "x", 0, width), number(element, "y", 0, height),
                    number(element, "width", 1, width), number(element, "height", 1, height),
                    element.TryGetProperty("p2X", out _) ? number(element, "p2X", 0, width) : null), width, height);
                double opacity = element.TryGetProperty("opacity", out _) ? number(element, "opacity", 0, 1) : 1;
                uint colour = element.TryGetProperty("colour", out var baseColour) ? decodeColour(baseColour) : 0xffffffff;

                string? resource = null;
                string? source = null;
                string? literal = null;
                IReadOnlyList<string>? digits = null;
                Dictionary<string, string>? images = null;
                bool keepAspect = false;
                bool cover = false;
                double fontSize = 16;
                Typeface font = Typeface.Torus;
                SkinPageTextAlignment alignment = SkinPageTextAlignment.Left;
                int minimumDigits = 1;
                SkinPageEntrance? entrance = null;
                if (element.TryGetProperty("entrance", out _) && !entrances.TryGetValue(text(element, "entrance"), out entrance))
                    throw invalid("entrance");
                IReadOnlyList<SkinPageVisibilityCondition> conditions = Array.Empty<SkinPageVisibilityCondition>();
                GameplaySkinRecordedAnimationDefinition? animation = null;
                if (element.TryGetProperty("visibleWhen", out JsonElement visibleWhen))
                {
                    properties(visibleWhen, "source", "value");
                    if (!visibleWhen.TryGetProperty("value", out JsonElement expected))
                        throw invalid("visibility");
                    if (element.TryGetProperty("when", out _))
                        throw invalid("visibility");
                    conditions = [condition(text(visibleWhen, "source"), expected, extended)];
                }
                else if (element.TryGetProperty("when", out var when))
                    conditions = decodeConditions(when);

                if (type == SkinPageElementType.Animation)
                {
                    if (element.TryGetProperty("cover", out var coverValue))
                    {
                        if (coverValue.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                            || rectangle != new SkinPageRectangle(0, 0, width, height))
                            throw invalid("animation-cover");
                        cover = coverValue.GetBoolean();
                    }
                    var path = resourcePath(text(element, "path"), true);
                    var textures = array(element, "textures", SkinPageContracts.MAX_RESULTS_RESOURCES).EnumerateArray().Select(stringValue).ToArray();
                    if (!moviePaths.Add(path) || moviePaths.Count > GameplaySkinRecordedAnimationBudgets.MAX_PROGRAMS
                        || textures.Length != textures.Distinct(StringComparer.Ordinal).Count() || !textures.All(resourceIds.Contains))
                        throw invalid("animation");
                    animation = new GameplaySkinRecordedAnimationDefinition(id, path, textures);
                    usedResources.UnionWith(textures);
                }
                else if (type is SkinPageElementType.Sprite or SkinPageElementType.TimingBar)
                {
                    if (type == SkinPageElementType.TimingBar)
                    {
                        source = text(element, "source");
                        if (source is not ("score.fast" or "score.slow"))
                            throw invalid("timing-source");
                    }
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
                    if (source is not ("beatmap.level" or "score.value" or "score.max-combo" or "score.miss-count" or "score.fast" or "score.slow" or "score.notes"
                                       or "score.dead-note" or "score.dead-measure" or "score.combo-break-notes" or "best.value" or "best.miss-count" or "score.poor" or "target.value" or "target.distance")
                        && !SkinResultsPageData.IsJudgementSource(source))
                        throw invalid("text-source");

                    var ids = array(element, "digits", 10).EnumerateArray().Select(stringValue).ToArray();
                    if (ids.Length != 10 || ids.Distinct(StringComparer.Ordinal).Count() != 10 || !ids.All(resourceIds.Contains))
                        throw invalid("resource-reference");
                    if (element.TryGetProperty("minimumDigits", out var padded)
                        && (padded.ValueKind != JsonValueKind.Number || !padded.TryGetInt32(out minimumDigits) || minimumDigits is < 1 or > 8))
                        throw invalid("digits");
                    digits = Array.AsReadOnly(ids);
                    usedResources.UnionWith(ids);
                    if (++digitStrips > SkinPageContracts.MAX_DIGIT_STRIPS)
                        throw invalid("digits-budget");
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
                    if (element.TryGetProperty("images", out var labels))
                    {
                        if (source is not ("beatmap.version" or "beatmap.difficulty" or "score.grade" or "best.grade") || labels.ValueKind != JsonValueKind.Object)
                            throw invalid("label-images");
                        images = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var item in labels.EnumerateObject())
                        {
                            string image = stringValue(item.Value);
                            if (item.Name.Length is 0 or > SkinPageContracts.MAX_TEXT_CHARACTERS || item.Name.Any(char.IsControl)
                                || !resourceIds.Contains(image) || !images.TryAdd(item.Name, image))
                                throw invalid("label-images");
                            usedResources.Add(image);
                        }

                        if (images.Count is 0 or > SkinPageContracts.MAX_RESULTS_RESOURCES)
                            throw invalid("label-images");
                    }
                    fontSize = number(element, "fontSize", 1, 128);
                    if (element.TryGetProperty("font", out JsonElement family))
                        font = stringValue(family) switch
                        {
                            "torus" => Typeface.Torus,
                            "inter" => Typeface.Inter,
                            "venera" => Typeface.Venera,
                            _ => throw invalid("font"),
                        };
                    if (element.TryGetProperty("align", out JsonElement align))
                        alignment = decodeAlignment(align);
                    glyphPixels += SkinPageContracts.MAX_TEXT_CHARACTERS * (long)Math.Pow(Math.Ceiling(fontSize) + 16, 2);
                    if (++textElements > (extended ? SkinPageContracts.MAX_RESULTS_LABELS : SkinPageContracts.MAX_TEXT_ELEMENTS)
                        || glyphPixels > SkinPageContracts.MAX_TEXT_GLYPH_PIXELS)
                        throw invalid("text-budget");
                }
                elementDefinitions.Add(new SkinPageElement(id, type, rectangle, resource, source, font, fontSize, colour, opacity, alignment, conditions,
                    literal, digits, keepAspect, cover, minimumDigits, entrance, animation, images)
                {
                    PlayerTwoAlignment = element.TryGetProperty("p2Align", out var p2Align) ? decodeAlignment(p2Align) : null,
                    Crop = element.TryGetProperty("crop", out var crop) ? decodeCrop(crop) : null,
                    DigitAdvance = element.TryGetProperty("advance", out var advance) ? numberValue(advance, 1, rectangle.Width) : null,
                    FullAtNoteRatio = element.TryGetProperty("fullAtNoteRatio", out var ratio) ? numberValue(ratio, 0.01, 1) : null,
                    AboveThresholdColour = element.TryGetProperty("aboveThresholdColour", out var above) ? decodeColour(above) : null,
                    GaugeColours = decodePalette(element, "gaugeColours"),
                    JudgementColours = decodePalette(element, "colours"),
                });
            }
            if (usedResources.Count != resourceIds.Count)
                throw invalid("unused-resource");
            if (elementDefinitions.Count(e => e.Type == SkinPageElementType.HealthGraph) > 1
                || elementDefinitions.Count(e => e.Type == SkinPageElementType.JudgementChart) > 1)
                throw invalid("statistics-count");
            var target = page.TryGetProperty("scoreTarget", out var definition) ? decodeTarget(definition) : null;
            return new SkinResultsPageDefinition(width, height, resourceDefinitions, elementDefinitions, choiceOption, target,
                decodeArrangements(page, width, height, elementDefinitions));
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
            long motionPixels = 0;
            long alternativeBytes = 0;
            foreach (SkinPageResource resource in document.Resources)
            {
                bool motionOnly = document.ResultsV2?.MotionOnly.Contains(resource.Id) == true;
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
                        || (motionOnly ? motionPixels + largestArea > SkinPageContracts.MAX_MOTION_PIXELS
                                       : pixels + largestArea > SkinPageContracts.MAX_TOTAL_TEXTURE_PIXELS))
                        throw invalid("texture-budget");

                    if (!motionOnly && resource.Variants.Count == 0)
                        identified.Add((resource, imageBytes, info));
                    else
                    {
                        if (resource.Variants.Count > 0)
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
                if (motionOnly)
                    motionPixels += largestArea;
                else
                    pixels += largestArea;
            }

            var captured = new List<GameplaySkinCapturedSceneResource>();
            foreach (var item in identified)
            {
                cancellationToken.ThrowIfCancellationRequested();
                captured.Add(DecodeTexture(item.Source, item.Source.Path, item.Bytes, item.Info));
            }

            cancellationToken.ThrowIfCancellationRequested();
            var movies = document.ResultsV2?.Animations;
            if (movies == null || movies.Count == 0)
                return new SkinPagePreparedPackage(document, revision, captured, variants);

            try
            {
                // Share the gameplay decoder, including mesh, frame and aggregate limits. No game scripts
                // are evaluated on a results page. Each animation starts on entry with its own frame rate.
                var programs = GameplaySkinRecordedAnimationCodec.PrepareAnimations(movies, read, cancellationToken);
                if (programs.Values.Sum(m => m.MaximumFramePieces) > SkinPageContracts.MAX_MOTION_PIECES)
                    throw invalid("animation-budget");
                foreach (var movie in movies)
                {
                    var program = programs[movie.Id];
                    if (program.Trigger != "gameplay.attach"
                        || !movie.Resources.ToHashSet(StringComparer.Ordinal).SetEquals(program.Geometries.Select(g => g.Resource).OfType<string>()))
                        throw invalid("animation");
                }
                return new SkinPagePreparedPackage(document, revision, captured, variants, programs);
            }
            catch (GameplaySkinScenePreparationException ex)
            {
                throw new InvalidDataException("OMS-SKIN-PAGE-animation", ex);
            }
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

        private static IReadOnlyDictionary<string, uint>? decodePalette(JsonElement element, string property)
        {
            if (!element.TryGetProperty(property, out var palette))
                return null;
            if (palette.ValueKind != JsonValueKind.Object)
                throw invalid(property);

            var colours = new Dictionary<string, uint>(StringComparer.Ordinal);
            foreach (var item in palette.EnumerateObject())
            {
                bool valid = property == "gaugeColours"
                    ? colours.Count < 32 && item.Name.Length is > 0 and <= GameplaySkinOptionBudgets.MAX_LABEL_LENGTH && !item.Name.Any(char.IsControl)
                    : SkinResultsPageData.IsJudgementSource(item.Name);
                if (!valid || !colours.TryAdd(item.Name, decodeColour(item.Value)))
                    throw invalid(property);
            }

            if (colours.Count == 0)
                throw invalid(property);
            return colours.AsReadOnly();
        }

        private static uint decodeColour(JsonElement element)
        {
            string hex = stringValue(element);
            if (hex.Length != 8 || !uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint colour))
                throw invalid("colour");
            return colour;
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
            return numberValue(element.GetProperty(property), minimum, maximum);
        }

        private static double numberValue(JsonElement value, double minimum, double maximum)
        {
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
