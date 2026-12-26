// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Logging;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Rulesets.Scoring;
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
            foreach (var definition in Definition.Resources)
            {
                Texture texture;
                try
                {
                    texture = owner.PrepareGameplaySkinTexture(package.Select(definition, data));
                }
                catch (InvalidDataException error) when (definition.Variants.Count > 0)
                {
                    // A malformed optional variant cannot take away the score, footer or original details.
                    Logger.Error(error, "此皮肤的结算图片无法读取，已保留成绩和操作。");
                    continue;
                }
                textures.Add(texture);
                byId.Add(definition.Id, texture);
            }

            foreach (SkinPageElement element in Definition.Elements)
            {
                var rectangle = element.Rectangle;
                var container = new Container
                {
                    Name = element.Id,
                    Position = new Vector2((float)(playerTwo ? rectangle.PlayerTwoX ?? rectangle.X : rectangle.X), (float)rectangle.Y),
                    Size = new Vector2((float)rectangle.Width, (float)rectangle.Height),
                    Masking = true,
                    Alpha = opacity(element, data),
                    Colour = new Color4(((element.Colour >> 24) & 255) / 255f, ((element.Colour >> 16) & 255) / 255f,
                        ((element.Colour >> 8) & 255) / 255f, (element.Colour & 255) / 255f),
                };
                visibilityNodes.Add((element, container));
                switch (element.Type)
                {
                    case SkinPageElementType.Sprite:
                        if (byId.TryGetValue(element.Resource!, out Texture? texture))
                        {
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
                        addHealthGraph(container);
                        break;

                    case SkinPageElementType.JudgementChart:
                        addJudgements(container);
                        break;

                    case SkinPageElementType.Digits:
                        if (element.Digits!.All(byId.ContainsKey))
                        {
                            var digits = new DigitStrip(element.Source!, element.Digits!.Select(id => byId[id]).ToArray(), container.Size);
                            container.Add(digits);
                            digitNodes.Add(digits);
                            digits.SetData(data);
                            break;
                        }
                        // If a variant is damaged the figure must still be legible.
                        goto case SkinPageElementType.Text;

                    case SkinPageElementType.Text:
                        Anchor anchor = element.Alignment switch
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
                                ? OsuFont.GetFont(size: (float)element.FontSize, weight: FontWeight.Bold)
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
                var layer = backdrop != null && canvas.Count == 0 && element.Type is SkinPageElementType.Box or SkinPageElementType.Sprite
                            && rectangle == new SkinPageRectangle(0, 0, Definition.Width, Definition.Height) && !element.KeepAspect
                    ? backdrop
                    : canvas;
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
            private string? previous;

            public DigitStrip(string source, Texture[] digits, Vector2 size)
            {
                this.source = source;
                this.digits = digits;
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

                float width = Math.Min(Width / raw.Length, Height * digits[0].Width / digits[0].Height);
                for (int i = 0; i < raw.Length; ++i)
                {
                    AddInternal(new Sprite
                    {
                        Anchor = Anchor.CentreRight,
                        Origin = Anchor.CentreRight,
                        Size = new Vector2(width, Height),
                        X = -(raw.Length - i - 1) * width,
                        Texture = digits[raw[i] - '0'],
                    });
                }
            }
        }

        private void addHealthGraph(Container container)
        {
            if (data.Health.Count < 2)
                return;

            var path = new SmoothPath { PathRadius = 2 };
            double start = data.Health[0].Time;
            double span = data.Health[^1].Time - start;
            // PMS gauges can exceed 100%. Preserve those peaks on the unbanded graph.
            double maximum = Math.Max(1, data.Health.Max(point => point.Health));
            foreach (var point in data.Health)
                path.AddVertex(new Vector2((float)((point.Time - start) / span), 1 - (float)(Math.Max(0, point.Health) / maximum)) * container.Size);

            path.OriginPosition = path.PositionInBoundingBox(Vector2.Zero);
            container.Add(path);
        }

        private void addJudgements(Container container)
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
                    Colour = Colour4.FromHex(result switch
                    {
                        HitResult.Perfect => "F182F4",
                        HitResult.Great => "FFEB4B",
                        HitResult.Good => "FFB22B",
                        HitResult.Ok => "91D6FB",
                        HitResult.Meh => "FF822F",
                        _ => "EE3A40",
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
            => element.VisibilityCondition is not SkinPageVisibilityCondition condition
               || condition.Matches(value) ? (float)element.Opacity : 0;

        protected override void Update()
        {
            base.Update();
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
