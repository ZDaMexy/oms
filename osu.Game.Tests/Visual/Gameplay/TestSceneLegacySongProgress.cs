// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Framework.Audio.Track;
using osu.Framework.Graphics;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osuTK;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Gameplay
{
    public partial class TestSceneLegacySongProgress : OsuManualInputManagerTestScene
    {
        [Test]
        public void TestSeekOnlyInReplay()
        {
            LegacySongProgress progress = null!;
            double? seek = null;

            AddStep("create progress", () => Child = new GameplayClockContainer(new TrackVirtual(10000), false, false)
            {
                RelativeSizeAxes = Axes.Both,
                Child = progress = new LegacySongProgress
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Objects = [new Note { StartTime = 1000 }, new Note { StartTime = 9000 }],
                    OnSeek = value => seek = value
                }
            });

            AddStep("point to six o'clock", () => InputManager.MoveMouseTo(progress.ScreenSpaceDrawQuad.Centre + new Vector2(0, 10)));
            AddStep("click during gameplay", () => InputManager.Click(MouseButton.Left));
            AddAssert("normal play cannot seek", () => seek == null);
            AddStep("enable replay controls", () => progress.Interactive.Value = true);
            AddStep("click halfway through", () => InputManager.Click(MouseButton.Left));
            AddUntilStep("seek halfway between notes", () => seek, () => Is.EqualTo(5000).Within(1));
        }
    }
}
