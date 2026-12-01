// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Framework.IO.Stores;
using osu.Game.Rulesets;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Overlays.Toolbar
{
    public partial class ToolbarRulesetSelector : TabControl<ToolbarPlayMode>
    {
        protected Drawable ModeButtonLine { get; private set; }

        [Resolved]
        private MusicController musicController { get; set; }

        [Resolved]
        private OmsPlayModeSelection playModes { get; set; }

        [Resolved]
        private Bindable<RulesetInfo> ruleset { get; set; }

        private readonly Dictionary<RulesetInfo, Sample> rulesetSelectionSample = new Dictionary<RulesetInfo, Sample>();
        private readonly Dictionary<RulesetInfo, SampleChannel> rulesetSelectionChannel = new Dictionary<RulesetInfo, SampleChannel>();
        private Sample defaultSelectSample;

        private ISampleStore samples;
        private bool synchronising;

        public ToolbarRulesetSelector()
        {
            RelativeSizeAxes = Axes.Y;
            AutoSizeAxes = Axes.X;
        }

        [BackgroundDependencyLoader]
        private void load(AudioManager audio, OsuGameBase game, RulesetStore rulesets)
        {
            AddRangeInternal(new[]
            {
                new OpaqueBackground
                {
                    Depth = 1,
                    Masking = true,
                },
                ModeButtonLine = new Container
                {
                    Size = new Vector2(Toolbar.HEIGHT, 3),
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomLeft,
                    Y = -1,
                    Children = new Drawable[]
                    {
                        new Circle
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Size = new Vector2(18, 3),
                        }
                    }
                },
            });

            var store = new ResourceStore<byte[]>(game.Resources);
            samples = audio.GetSampleStore(new NamespacedResourceStore<byte[]>(store, "Samples"), audio.SampleMixer);

            foreach (var mode in Enum.GetValues<OmsPlayMode>())
            {
                var engine = rulesets.GetRuleset(mode.RulesetShortName());
                if (engine != null)
                    AddItem(new ToolbarPlayMode(engine, mode));
            }

            foreach (var engine in rulesets.AvailableRulesets)
            {
                try
                {
                    store.AddStore(engine.CreateInstance().CreateResourceStore());
                    rulesetSelectionSample[engine] = samples.Get($@"UI/ruleset-select-{engine.ShortName}");
                    if (engine.ShortName is not ("mania" or "bms"))
                        AddItem(new ToolbarPlayMode(engine, null));
                }
                catch (Exception e)
                {
                    RulesetStore.LogRulesetFailure(engine, e);
                }
            }

            defaultSelectSample = audio.Samples.Get(@"UI/default-select");
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            ruleset.BindDisabledChanged(_ => Scheduler.AddOnce(currentDisabledChanged));
            currentDisabledChanged();

            Current.BindValueChanged(change =>
            {
                if (!synchronising)
                    applyMode(change.NewValue);

                playRulesetSelectionSample(change);
                moveLineToCurrent();
            });

            ruleset.BindValueChanged(_ => Scheduler.AddOnce(syncSelection));
            playModes.Current.BindValueChanged(_ => Scheduler.AddOnce(syncSelection));
            syncSelection();
            // Scheduled to allow the button flow layout to be computed before the line position is updated
            ScheduleAfterChildren(moveLineToCurrent);
        }

        private void currentDisabledChanged()
        {
            Current.Disabled = ruleset.Disabled;
            this.FadeColour(Current.Disabled ? Color4.Gray : Color4.White, 300);
            if (!Current.Disabled)
                syncSelection();
        }

        private void applyMode(ToolbarPlayMode selection)
        {
            if (ruleset.Disabled)
                return;

            if (selection.Mode is OmsPlayMode mode)
                playModes.Select(mode);
            else if (selection.Ruleset != null)
                ruleset.Value = selection.Ruleset;
        }

        private void syncSelection()
        {
            if (Current.Disabled || ruleset.Value == null)
                return;

            foreach (var tab in Items)
            {
                if (!tab.Ruleset.Equals(ruleset.Value) || (tab.Mode != null && tab.Mode != playModes.Current.Value))
                    continue;

                synchronising = true;
                try
                {
                    SelectItem(tab);
                }
                finally
                {
                    synchronising = false;
                }

                break;
            }
        }

        private bool hasInitialPosition;

        private void moveLineToCurrent()
        {
            if (SelectedTab != null)
            {
                float x = SelectedTab.DrawPosition.X + (SelectedTab.DrawWidth - ModeButtonLine.DrawWidth) / 2;
                ModeButtonLine.MoveToX(x, !hasInitialPosition ? 0 : 500, Easing.OutElasticQuarter);
                hasInitialPosition = true;
            }
        }

        private void playRulesetSelectionSample(ValueChangedEvent<ToolbarPlayMode> r)
        {
            if (!hasInitialPosition || r.NewValue.Ruleset == null)
                return;

            var rulesetInfo = r.NewValue.Ruleset;
            var channel = r.OldValue.Ruleset?.Equals(rulesetInfo) == true ? null : rulesetSelectionSample.GetValueOrDefault(rulesetInfo)?.GetChannel();

            // Skip sample choking and ducking for the default/fallback sample
            if (channel == null)
            {
                defaultSelectSample.Play();
                return;
            }

            foreach (var pair in rulesetSelectionChannel)
                pair.Value?.Stop();

            rulesetSelectionChannel[rulesetInfo] = channel;
            channel.Play();

            // Longer unduck delay for Mania sample
            int unduckDelay = rulesetInfo.OnlineID == 3 ? 750 : 500;
            musicController?.DuckMomentarily(unduckDelay, new DuckParameters { DuckDuration = 0 });
        }

        public override bool HandleNonPositionalInput => !Current.Disabled && base.HandleNonPositionalInput;

        public override bool HandlePositionalInput => !Current.Disabled && base.HandlePositionalInput;

        public override bool PropagatePositionalInputSubTree => !Current.Disabled && base.PropagatePositionalInputSubTree;

        protected override Dropdown<ToolbarPlayMode> CreateDropdown() => null;

        protected override TabItem<ToolbarPlayMode> CreateTabItem(ToolbarPlayMode value) => new ToolbarRulesetTabButton(value);

        protected override TabFillFlowContainer CreateTabFlow() => new TabFillFlowContainer
        {
            RelativeSizeAxes = Axes.Y,
            AutoSizeAxes = Axes.X,
            Direction = FillDirection.Horizontal,
        };

        protected override bool OnKeyDown(KeyDownEvent e)
        {
            base.OnKeyDown(e);

            if (e.ControlPressed && !e.Repeat && e.Key >= Key.Number1 && e.Key <= Key.Number9)
            {
                int requested = e.Key - Key.Number1;

                if (requested < Items.Count)
                {
                    applyMode(Items.ElementAt(requested));
                    syncSelection();
                    return true;
                }
            }

            return false;
        }

        protected override void Dispose(bool isDisposing)
        {
            samples?.Dispose();

            base.Dispose(isDisposing);
        }
    }

    public readonly record struct ToolbarPlayMode(RulesetInfo Ruleset, OmsPlayMode? Mode);
}
