// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Bms.Beatmaps;
using osu.Game.Rulesets.Bms.Input;
using osu.Game.Rulesets.Bms.Objects;

namespace osu.Game.Rulesets.Bms.Replays
{
    internal static class BmsAutoGenerator
    {
        public static BmsGeneratedAutoplayReplay Generate(BmsBeatmap beatmap)
        {
            var replay = new BmsGeneratedAutoplayReplay();
            var notes = beatmap.HitObjects.OfType<BmsHitObject>().ToArray();
            var points = new (double Time, BmsAction Action, bool Pressed)[notes.Length * 2];
            var nextStarts = new Dictionary<(int Lane, bool Scratch), double>();

            // Work backwards to find the next press on each lane, keeping the original order for ties.
            for (int i = notes.Length - 1; i >= 0; i--)
            {
                var note = notes[i];
                var lane = (note.LaneIndex, note.IsScratch);
                var action = BmsActionExtensions.GetLaneAction(beatmap.BmsInfo.Keymode, note.LaneIndex, note.IsScratch);
                double nextStart = nextStarts.GetValueOrDefault(lane, double.PositiveInfinity);
                points[2 * i] = (note.StartTime, action, true);
                points[2 * i + 1] = (releaseTime(note, nextStart), action, false);
                nextStarts[lane] = note.StartTime;
            }

            var actions = new List<BmsAction>();
            double? time = null;

            foreach (var point in points.OrderBy(point => point.Time))
            {
                if (time.HasValue && time.Value != point.Time)
                    replay.Frames.Add(new BmsReplayFrame(time.Value, actions));

                time = point.Time;
                if (point.Pressed)
                    actions.Add(point.Action);
                else
                    actions.Remove(point.Action);
            }

            if (time.HasValue)
                replay.Frames.Add(new BmsReplayFrame(time.Value, actions));

            return replay;
        }

        private static double releaseTime(BmsHitObject note, double nextStart)
        {
            if (note is BmsHoldNote { Duration: > 0 } hold)
                return hold.EndTime;

            double delay = note is BmsHoldNote ? 1 : 20;
            return note.StartTime + (nextStart > note.StartTime + delay ? delay : (nextStart - note.StartTime) * 0.9);
        }
    }
}
