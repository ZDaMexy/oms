// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Rulesets;

namespace osu.Game.Overlays.Toolbar
{
    public partial class ToolbarRulesetTabButton : TabItem<ToolbarPlayMode>
    {
        private readonly RulesetButton ruleset;

        public ToolbarRulesetTabButton(ToolbarPlayMode value)
            : base(value)
        {
            AutoSizeAxes = Axes.X;
            RelativeSizeAxes = Axes.Y;
            Child = ruleset = new RulesetButton
            {
                Active = false,
            };

            var rInstance = value.Ruleset.CreateInstance();
            var title = value.Mode?.DisplayName() ?? rInstance.Description;

            ruleset.TooltipMain = title;
            ruleset.TooltipSub = ToolbarStrings.PlaySomeRuleset(title);
            if (value.Mode is OmsPlayMode mode)
                ruleset.SetLabel(mode);
            else
                ruleset.SetIcon(rInstance.CreateIcon());
        }

        protected override void OnActivated() => ruleset.Active = true;

        protected override void OnDeactivated() => ruleset.Active = false;

        private partial class RulesetButton : ToolbarButton
        {
            protected override HoverSounds CreateHoverSounds(HoverSampleSet sampleSet) => new HoverSounds();

            [Resolved]
            private OsuColour colours { get; set; } = null!;

            private SpriteText? label;

            public RulesetButton()
            {
                ButtonContent.Padding = new MarginPadding(PADDING)
                {
                    Bottom = 5
                };
            }

            public bool Active
            {
                set => Scheduler.AddOnce(() =>
                {
                    IconContainer.Colour = value ? Color4Extensions.FromHex("#00FFAA") : colours.GrayF;
                    if (label != null)
                        label.Colour = IconContainer.Colour;
                });
            }

            public void SetLabel(OmsPlayMode mode)
            {
                ButtonContent.Width = mode == OmsPlayMode.Mania ? 48 : 58;
                ButtonContent.Add(label = new OsuSpriteText
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Font = OsuFont.GetFont(size: 12, weight: FontWeight.Bold),
                    Text = mode == OmsPlayMode.Mania ? "mania" : mode.DisplayName().Replace("(", string.Empty).Replace(")", string.Empty),
                });
            }

            protected override bool OnClick(ClickEvent e)
            {
                Parent!.TriggerClick();
                return base.OnClick(e);
            }
        }
    }
}
