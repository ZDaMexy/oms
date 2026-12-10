// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using osu.Game.Replays;

namespace osu.Game.Rulesets.Bms.Replays
{
    /// <summary>
    /// Adds the duration of recorded scratch holds to each deck's idle rotation.
    /// The cursor can travel either way without depending on which frames the player drew.
    /// </summary>
    internal sealed class BmsReplayTurntableMotion(Replay replay)
    {
        private int index = -1;
        private double leftHeld;
        private double rightHeld;

        public double At(int group, double time)
        {
            var frames = replay.Frames;
            while (index + 1 < frames.Count && frames[index + 1].Time <= time)
            {
                if (index >= 0)
                    accumulate((BmsReplayFrame)frames[index], frames[index + 1].Time - frames[index].Time);
                index++;
            }

            while (index >= 0 && frames[index].Time > time)
            {
                if (index > 0)
                    accumulate((BmsReplayFrame)frames[index - 1], frames[index - 1].Time - frames[index].Time);
                index--;
            }

            double held = group == 0 ? leftHeld : rightHeld;
            if (index >= 0 && ((BmsReplayFrame)frames[index]).HoldsScratch(group))
                held += time - frames[index].Time;

            return (time + held) / 1000;
        }

        private void accumulate(BmsReplayFrame frame, double duration)
        {
            if (frame.HoldsScratch(0))
                leftHeld += duration;
            if (frame.HoldsScratch(1))
                rightHeld += duration;
        }
    }
}
