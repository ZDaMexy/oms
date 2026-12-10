// Copyright (c) OMS contributors. Licensed under the MIT Licence.

namespace osu.Game.Rulesets.Bms.Input
{
    /// <summary>A skin platter's phase in chart time. Raw input and replay judgements remain independent.</summary>
    internal struct BmsTurntableMotion
    {
        private double anchorTime;
        private double anchorTurns;
        private Drive drive;

        public readonly double At(double time)
        {
            double elapsedSeconds = (time - anchorTime) / 1000;
            return drive switch
            {
                Drive.Axis => anchorTurns,
                Drive.Digital => anchorTurns + 2 * elapsedSeconds,
                _ => anchorTurns + elapsedSeconds,
            };
        }

        public void SetInput(double time, bool digital, bool axis) => setDrive(time, axis ? Drive.Axis : digital ? Drive.Digital : Drive.Idle);

        public void MoveAxis(double time, double turns)
        {
            setDrive(time, Drive.Axis);
            anchorTurns += turns;
        }

        private void setDrive(double time, Drive next)
        {
            if (next == drive)
                return;

            anchorTurns = At(time);
            anchorTime = time;
            drive = next;
        }

        private enum Drive
        {
            Idle,
            Digital,
            Axis,
        }
    }
}
