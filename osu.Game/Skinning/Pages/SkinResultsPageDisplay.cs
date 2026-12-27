// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Logging;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Rulesets.Scoring;
using osu.Game.Skinning.Gameplay;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Skinning.Pages
{
    /// <summary>A fixed results canvas rendered exclusively from the owner's prepared declaration and pixels.</summary>
    internal partial class SkinResultsPageDisplay : CompositeDrawable
    {
        private readonly Skin owner;
        private readonly SkinPagePreparedPackage package;
        private readonly Func<Drawable>? createStatistics;
        private readonly List<Texture> textures = new List<Texture>();
        private readonly List<(SkinPageElement Element, OsuSpriteText Text)> textNodes = new List<(SkinPageElement, OsuSpriteText)>();
        private readonly List<(SkinPageElement Element, Container Container)> visibilityNodes = new List<(SkinPageElement, Container)>();
        private readonly List<DigitStrip> digitNodes = new List<DigitStrip>();
        private readonly List<GameplaySkinRecordedAnimationDrawable> animations = new List<GameplaySkinRecordedAnimationDrawable>();
        private readonly List<(SkinPageElement Element, Container Container, Vector2 Position)> moving = [];
        private double? startedAt;
        private readonly Container canvas;
        private readonly Container? backdrop;
        private readonly bool playerTwo;
        private SkinResultsPageData data;
        private SkinRevisionParticipantRegistration? revisionParticipant;

        internal SkinResultsPageDefinition Definition { get; }

        public SkinResultsPageDisplay(Skin owner, SkinPagePreparedPackage package, SkinResultsPageData data, Func<Drawable>? createStatistics = null, bool playerTwo = false)
        {
            Definition = createStatistics != null ? package.Document.Results! : package.Document.ResultsV2!;
            this.owner = owner;
            this.playerTwo = playerTwo;
            this.package = package;
            this.data = data;
            this.createStatistics = createStatistics;
            RelativeSizeAxes = Axes.Both;
            if (createStatistics == null)
            {
                // The toolbar and footer change the available aspect ratio. Only continuous full-page
                // background layers may extend past the canvas. The score and controls always fit.
                Masking = true;
                AddInternal(backdrop = new Container
                {
                    Size = new Vector2((float)Definition.Width, (float)Definition.Height),
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Depth = 1,
                });
            }
            AddInternal(canvas = new Container
            {
                Size = new Vector2((float)Definition.Width, (float)Definition.Height),
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Masking = true,
            });
        }

        [BackgroundDependencyLoader]
        private void load(SkinManager skinManager)
        {
            if (!string.Equals(owner.GetCurrentRevisionContentIdentity(), package.ContentRevision, StringComparison.Ordinal))
                throw new InvalidOperationException("A results page cannot mix package revisions.");
            revisionParticipant = skinManager.RegisterRevisionParticipant(SkinRevisionParticipantKind.LifecycleHolder,
                nameof(SkinResultsPageDisplay), blocksRevisionPublication: true);
            var byId = new Dictionary<string, Texture>(StringComparer.Ordinal);
            // A chart can have dozens of alternate difficulty labels. Upload only the selected
            // label and active movie textures, together with the static layers and number fonts.
            var layout = Definition.Arrange(data).ToArray();
            var required = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (element, _) in layout)
            {
                if (element.Resource is string sprite)
                    required.Add(sprite);
                if (element.LabelImage(data) is string label)
                    required.Add(label);
                if (element.Digits != null)
                    required.UnionWith(element.Digits);
                if (element.Animation != null && element.Matches(data))
                    required.UnionWith(element.Animation.Resources);
            }

            foreach (var definition in Definition.Resources)
            {
                if (!required.Contains(definition.Id))
                    continue;

                Texture texture;
                try
                {
                    texture = owner.PrepareGameplaySkinTexture(package.Select(definition, data));
                }
                catch (InvalidDataException error) when (definition.Variants.Count > 0 || Definition.MotionOnly.Contains(definition.Id))
                {
                    // A malformed optional variant cannot take away the score, footer or original details.
                    Logger.Error(error, "此皮肤的结算图片无法读取，已保留成绩和操作。");
                    continue;
                }
                textures.Add(texture);
                byId.Add(definition.Id, texture);
            }

            foreach (var (element, rectangle) in layout)
            {
                // These conditions depend on the score and selected frame, not the display score conversion.
                if (element.Animation != null && !element.Matches(data))
                    continue;
                var container = new Container
                {
                    Name = element.Id,
                    Position = new Vector2((float)(playerTwo ? rectangle.PlayerTwoX ?? rectangle.X : rectangle.X), (float)rectangle.Y),
                    Size = new Vector2((float)rectangle.Width, (float)rectangle.Height),
                    Masking = true,
                    Alpha = opacity(element, data),
                    Colour = rgba(element.Colour),
                };
                visibilityNodes.Add((element, container));
                if (element.Entrance != null)
                    moving.Add((element, container, container.Position));
                switch (element.Type)
                {
                    case SkinPageElementType.Animation:
                        if (element.Animation!.Resources.All(byId.ContainsKey))
                        {
                            var animation = new GameplaySkinRecordedAnimationDrawable(package.Animations[element.Id], byId);
                            container.Add(animation);
                            animations.Add(animation);
                        }
                        break;

                    case SkinPageElementType.TimingBar:
                        if (byId.TryGetValue(element.Resource!, out Texture? bar))
                            container.Add(new Sprite { RelativeSizeAxes = Axes.Both, Texture = bar, Width = data.TimingFraction(element.Source!, element.FullAtNoteRatio) });
                        break;

                    case SkinPageElementType.Sprite:
                        if (byId.TryGetValue(element.Resource!, out Texture? texture))
                        {
                            if (element.Crop is SkinPageRectangle crop)
                            {
                                texture = texture.Crop(new RectangleF((float)(crop.X * texture.Width), (float)(crop.Y * texture.Height),
                                    (float)(crop.Width * texture.Width), (float)(crop.Height * texture.Height)));
                                textures.Add(texture);
                            }
                            container.Add(new Sprite
                            {
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                                RelativeSizeAxes = Axes.Both,
                                Texture = texture,
                                FillMode = element.KeepAspect ? FillMode.Fit : FillMode.Stretch,
                            });
                        }
                        break;

                    case SkinPageElementType.Box:
                        container.Add(new Box { RelativeSizeAxes = Axes.Both });
                        break;

                    case SkinPageElementType.HealthGraph:
                        addHealthGraph(container, element);
                        break;

                    case SkinPageElementType.JudgementChart:
                        addJudgements(container, element);
                        break;

                    case SkinPageElementType.Digits:
                        if (element.Digits!.All(byId.ContainsKey))
                        {
                            var digits = new DigitStrip(element.Source!, element.Digits!.Select(id => byId[id]).ToArray(), container.Size, element.MinimumDigits, element.DigitAdvance);
                            container.Add(digits);
                            digitNodes.Add(digits);
                            digits.SetData(data);
                            break;
                        }
                        // If a variant is damaged the figure must still be legible.
                        goto case SkinPageElementType.Text;

                    case SkinPageElementType.Text:
                        if (element.LabelImage(data) is string label && byId.TryGetValue(label, out var image))
                        {
                            container.Add(new Sprite
                            {
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                                RelativeSizeAxes = Axes.Both,
                                Texture = image,
                                FillMode = FillMode.Fit,
                            });
                            break;
                        }

                        var alignment = playerTwo ? element.PlayerTwoAlignment ?? element.Alignment : element.Alignment;
                        Anchor anchor = alignment switch
                        {
                            SkinPageTextAlignment.Centre => Anchor.Centre,
                            SkinPageTextAlignment.Right => Anchor.CentreRight,
                            _ => Anchor.CentreLeft,
                        };
                        var text = new TruncatingSpriteText
                        {
                            Anchor = anchor,
                            Origin = anchor,
                            Font = createStatistics == null
                                ? OsuFont.GetFont(element.Font, size: (float)element.FontSize, weight: FontWeight.Bold)
                                : OsuFont.GetFont(size: (float)element.FontSize),
                            Shadow = createStatistics == null,
                            MaxWidth = (float)rectangle.Width,
                            Text = element.Literal ?? data.GetText(element.Source!),
                        };
                        textNodes.Add((element, text));
                        container.Add(text);
                        break;

                    case SkinPageElementType.NativeStatistics:
                        container.Add(createStatistics!());
                        break;
                }
                // Negative depth keeps authored array order: later elements draw in front of earlier ones.
                bool initialBackground = canvas.Count == 0 && element.Type is SkinPageElementType.Box or SkinPageElementType.Sprite
                                         && rectangle == new SkinPageRectangle(0, 0, Definition.Width, Definition.Height) && !element.KeepAspect;
                var layer = backdrop != null && (initialBackground || element.Cover) ? backdrop : canvas;
                container.Depth = -layer.Count;
                layer.Add(container);
            }
        }

        // A score can change with the user's scoring display setting. Bitmap figures use only
        // the supplied ten glyphs, fitting even the longest valid total inside the author's box.
        private partial class DigitStrip : CompositeDrawable
        {
            private readonly string source;
            private readonly Texture[] digits;
            private readonly int minimumDigits;
            private readonly double? advance;
            private string? previous;

            public DigitStrip(string source, Texture[] digits, Vector2 size, int minimumDigits, double? advance)
            {
                this.source = source;
                this.digits = digits;
                this.minimumDigits = minimumDigits;
                this.advance = advance;
                Size = size;
            }

            public void SetData(SkinResultsPageData value)
            {
                string number = value.GetText(source);
                if (number == previous)
                    return;

                previous = number;
                ClearInternal();
                string raw = number.Replace(",", string.Empty, StringComparison.Ordinal);
                if (raw.Length == 0 || !raw.All(char.IsAsciiDigit))
                    return;

                int padding = minimumDigits - raw.Length;
                raw = raw.PadLeft(minimumDigits, '0');
                var (width, step) = FitDigits(Width, Height * digits[0].Width / digits[0].Height, raw.Length, advance);
                for (int i = 0; i < raw.Length; ++i)
                {
                    AddInternal(new Sprite
                    {
                        Anchor = Anchor.CentreRight,
                        Origin = Anchor.CentreRight,
                        Size = new Vector2(width, Height),
                        X = -(raw.Length - i - 1) * step,
                        Alpha = i < padding ? 0.35f : 1,
                        Texture = digits[raw[i] - '0'],
                    });
                }
            }
        }

        internal static (float Width, float Step) FitDigits(float available, float glyphWidth, int count, double? advance)
        {
            if (!advance.HasValue)
            {
                float width = Math.Min(available / count, glyphWidth);
                return (width, width);
            }

            float step = (float)advance.Value;
            float scale = Math.Min(1, available / (glyphWidth + (count - 1) * step));
            return (glyphWidth * scale, step * scale);
        }

        private static Color4 rgba(uint colour)
            => new Color4(((colour >> 24) & 255) / 255f, ((colour >> 16) & 255) / 255f,
                ((colour >> 8) & 255) / 255f, (colour & 255) / 255f);

        private void addHealthGraph(Container container, SkinPageElement element)
        {
            if (data.Health.Count < 2)
                return;

            float inset = Math.Min(2, container.Height / 2);
            double start = data.Health[0].Time;
            double span = data.Health[^1].Time - start;
            // PMS gauges can exceed 100%. Preserve those peaks on the unbanded graph.
            double maximum = Math.Max(1, data.Health.Max(point => point.Health));
            float yAt(double health) => inset + (1 - (float)(Math.Max(0, health) / maximum)) * (container.Height - 2 * inset);

            SmoothPath trace()
            {
                var path = new SmoothPath { PathRadius = 1.65f };
                foreach (var point in data.Health)
                {
                    float x = (float)((point.Time - start) / span) * container.Width;
                    path.AddVertex(new Vector2(x, yAt(point.Health)));
                }

                path.OriginPosition = path.PositionInBoundingBox(Vector2.Zero);
                return path;
            }

            if (element.GaugeColours?.TryGetValue(data.GetText("score.gauge-type"), out uint gaugeColour) == true)
            {
                container.Colour = rgba(gaugeColour);
                container.Add(trace());
                return;
            }

            if (element.AboveThresholdColour is not uint above || data.GaugeThreshold is not (> 0 and < 1))
            {
                container.Add(trace());
                return;
            }

            // Clip the same bounded trace at the gauge boundary so a segment crossing it changes colour at the crossing.
            container.Colour = Colour4.White;
            float split = yAt(data.GaugeThreshold.Value);
            addBand(0, split, above);
            addBand(split, container.Height - split, element.Colour);

            void addBand(float y, float height, uint colour)
            {
                var path = trace();
                path.Y = -y;
                container.Add(new Container
                {
                    Y = y,
                    Size = new Vector2(container.Width, height),
                    Masking = true,
                    Colour = rgba(colour),
                    Child = path,
                });
            }
        }

        private void addJudgements(Container container, SkinPageElement element)
        {
            double total = data.Judgements.Sum(hit => (double)hit.Count);
            double offset = 0;
            foreach (var (result, count) in data.Judgements)
            {
                double fraction = count / total;
                container.Add(new CircularProgress
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Progress = fraction,
                    Rotation = (float)(360 * offset),
                    Colour = element.JudgementColours?.TryGetValue(SkinResultsPageData.SourceFor(result), out uint colour) == true ? rgba(colour) : Colour4.FromHex(result switch
                    {
                        HitResult.Perfect => "F182F4",
                        HitResult.Great => "FFEB4B",
                        HitResult.Good => "FFB22B",
                        HitResult.Ok => data.GetText("score.poor").Length > 0 ? "F3060A" : "91D6FB",
                        HitResult.Meh => "FF822F",
                        _ => "F3060A",
                    }),
                });
                offset += fraction;
            }
        }

        public void SetData(SkinResultsPageData value)
        {
            data = value;
            if (LoadState < LoadState.Ready)
                return;
            applyData();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            applyData();
        }

        private void applyData()
        {
            foreach (var digits in digitNodes)
                digits.SetData(data);
            foreach (var (element, text) in textNodes)
                text.Text = element.Literal ?? data.GetText(element.Source!);
            foreach (var (element, container) in visibilityNodes)
                container.Alpha = opacity(element, data);
        }

        private static float opacity(SkinPageElement element, SkinResultsPageData value)
            => element.Matches(value) ? (float)element.Opacity : 0;

        protected override void Update()
        {
            base.Update();
            startedAt ??= Time.Current;
            double elapsed = Math.Max(0, Time.Current - startedAt.Value);
            foreach (var animation in animations)
                animation.ApplyTime(elapsed);
            for (int i = moving.Count - 1; i >= 0; i--)
            {
                var (element, container, position) = moving[i];
                var frame = element.Entrance!.At(elapsed);
                container.Position = position + new Vector2((float)(playerTwo ? -frame.X : frame.X), (float)frame.Y);
                container.Alpha = opacity(element, data) * (float)frame.Alpha;
                if (elapsed * element.Entrance.FramesPerSecond >= (element.Entrance.Frames.Count - 1) * 1000)
                    moving.RemoveAt(i);
            }
            float x = DrawWidth / (float)Definition.Width;
            float y = DrawHeight / (float)Definition.Height;
            canvas.Scale = new Vector2(Math.Min(x, y));
            if (backdrop != null)
                backdrop.Scale = new Vector2(Math.Max(x, y));
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            foreach (Texture texture in textures)
                texture.Dispose();
            textures.Clear();
            revisionParticipant?.Dispose();
            revisionParticipant = null;
        }
    }
}
