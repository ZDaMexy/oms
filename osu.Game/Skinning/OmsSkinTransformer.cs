// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Linq;
using osu.Framework.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Screens.Footer;
using osu.Game.Screens.RankingV2.Argon;
using osuTK;

namespace osu.Game.Skinning
{
    /// <summary>
    /// Shared OMS transformer shell for global skinnable container layers.
    /// </summary>
    public class OmsSkinTransformer : SkinTransformer
    {
        public OmsSkinTransformer(ISkin skin)
            : base(skin)
        {
        }

        public override Drawable? GetDrawableComponent(ISkinComponentLookup lookup)
        {
            if (lookup is not GlobalSkinnableContainerLookup containerLookup)
                return base.GetDrawableComponent(lookup);

            Drawable? skinnedComponent = base.GetDrawableComponent(lookup);

            if (skinnedComponent != null)
                return skinnedComponent;

            return containerLookup.Lookup switch
            {
                GlobalSkinnableContainers.MainHUDComponents when containerLookup.Ruleset == null => createShellContainer(),
                GlobalSkinnableContainers.SongSelect when containerLookup.Ruleset == null => createShellContainer(),
                GlobalSkinnableContainers.ResultsV2 when containerLookup.Ruleset == null => CreateResultsLayout(),
                GlobalSkinnableContainers.Results when containerLookup.Ruleset == null => createShellContainer(),
                GlobalSkinnableContainers.Playfield => createShellContainer(),
                _ => null,
            };
        }

        internal static DefaultSkinComponentsContainer CreateResultsLayout()
        {
            return new DefaultSkinComponentsContainer(container =>
            {
                var beatmapInfoWedge = container.OfType<ArgonBeatmapInfoPanel>().FirstOrDefault();
                var userInfoWedge = container.OfType<ArgonPlayerInfoPanel>().FirstOrDefault();
                var totalScoreWedge = container.OfType<ArgonTotalScorePanel>().FirstOrDefault();
                var statisticsGrid = container.OfType<ArgonScoreStatisticsGrid>().FirstOrDefault();
                var scoreRankDisplay = container.OfType<ArgonScoreRankDisplay>().FirstOrDefault();

                var leftWedgeBasePosition = new Vector2(-ShearedButton.CORNER_RADIUS);
                static Vector2 leftWedgeOffset(float y) => new Vector2(-y * OsuGame.SHEAR.X, y);

                beatmapInfoWedge?.Position = leftWedgeBasePosition;
                userInfoWedge?.Position = leftWedgeBasePosition + leftWedgeOffset(161);
                totalScoreWedge?.Position = leftWedgeBasePosition + leftWedgeOffset(233);
                statisticsGrid?.Position = new Vector2(20, 354);

                scoreRankDisplay?.Anchor = Anchor.CentreRight;
                scoreRankDisplay?.Origin = Anchor.CentreRight;
                scoreRankDisplay?.Position = new Vector2(0, -ScreenFooter.HEIGHT / 2f);

                foreach (var d in container.OfType<ISerialisableDrawable>())
                    d.UsesFixedAnchor = true;
            })
            {
                new ArgonScoreRankDisplay(),
                new ArgonBeatmapInfoPanel(),
                new ArgonPlayerInfoPanel(),
                new ArgonTotalScorePanel(),
                new ArgonScoreStatisticsGrid(),
                new ArgonResultsFooter(),
            };
        }

        private static DefaultSkinComponentsContainer createShellContainer()
            => new DefaultSkinComponentsContainer(static _ =>
            {
            });
    }
}
