// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using System;
using System.Diagnostics;

namespace osu.Game.Rulesets.Bms.Tests
{
    internal static class InputPerformance
    {
        public static (long Allocated, double ElapsedMilliseconds) Measure(int iterations, Action<int> step)
        {
            // A background sweep can charge unused space in the setup thread's allocation context
            // even to an empty loop. Retire it before timing, then count every byte of the workload.
            GC.Collect(0);
            long start = Stopwatch.GetTimestamp();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < iterations; i++)
                step(i);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            return (allocated, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
}
