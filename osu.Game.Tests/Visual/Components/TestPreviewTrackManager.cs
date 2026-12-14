// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using osu.Framework.Audio;
using osu.Framework.Audio.Track;
using osu.Framework.Graphics;
using osu.Game.Audio;
using osu.Game.Beatmaps;

namespace osu.Game.Tests.Visual.Components
{
    internal partial class TestPreviewTrackManager : PreviewTrackManager
    {
        public static Drawable WithVirtualAudio(Drawable content)
        {
            var manager = new TestPreviewTrackManager(new AudioAdjustments());
            return new DependencyProvidingContainer
            {
                RelativeSizeAxes = Axes.Both,
                CachedDependencies = [(typeof(PreviewTrackManager), manager)],
                Children = [manager, content],
            };
        }

        public bool AllowUpdate = true;

        public new PreviewTrack CurrentTrack => base.CurrentTrack;

        public TestPreviewTrackManager(IAdjustableAudioComponent mainTrackAdjustments)
            : base(mainTrackAdjustments)
        {
        }

        protected override TrackManagerPreviewTrack CreatePreviewTrack(IBeatmapSetInfo beatmapSetInfo, ITrackStore trackStore) => new TestPreviewTrack(beatmapSetInfo, trackStore);

        public override bool UpdateSubTree()
        {
            if (!AllowUpdate)
                return true;

            return base.UpdateSubTree();
        }

        public partial class TestPreviewTrack : TrackManagerPreviewTrack
        {
            private readonly ITrackStore trackManager;

            public new Track Track => base.Track;

            public TestPreviewTrack(IBeatmapSetInfo beatmapSetInfo, ITrackStore trackManager)
                : base(beatmapSetInfo, trackManager)
            {
                this.trackManager = trackManager;
            }

            protected override Track GetTrack() => trackManager.GetVirtual(3000);
        }
    }
}
