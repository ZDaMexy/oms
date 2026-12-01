// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Rulesets;

namespace osu.Game.Overlays.BeatmapListing
{
    public partial class BeatmapBrowserModeSelector : BeatmapSearchFilterRow<OmsPlayMode>
    {
        public BeatmapBrowserModeSelector() : base(BeatmapDownloadStrings.Mode)
        {
        }

        [BackgroundDependencyLoader(true)]
        private void load(OsuGame? game)
        {
            if (game == null) return;
            game.BeatmapBrowserMode.BindValueChanged(change => Current.Value = change.NewValue, true);
            Current.BindValueChanged(change => game.SelectBeatmapBrowserMode(change.NewValue));
        }

        protected override Drawable CreateFilter() => new ModeFilter();

        private partial class ModeFilter : BeatmapSearchFilter
        {
            [BackgroundDependencyLoader(true)]
            private void load(OsuGame? game)
            {
                if (game == null) return;
                foreach (var mode in Enum.GetValues<OmsPlayMode>())
                {
                    if (mode == OmsPlayMode.Mania ? !game.ManiaDownloadsEnabled : !game.BmsDownloadsEnabled)
                        RemoveItem(mode);
                }
            }

            protected override TabItem<OmsPlayMode> CreateTabItem(OmsPlayMode value) => new ModeTab(value);
        }

        private partial class ModeTab : FilterTabItem<OmsPlayMode>
        {
            public ModeTab(OmsPlayMode value) : base(value)
            {
            }

            protected override LocalisableString LabelFor(OmsPlayMode value) => value.DisplayName();
        }
    }
}
