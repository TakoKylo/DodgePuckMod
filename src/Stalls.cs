using System;
using System.Diagnostics;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Says in a server's log when it has stood still, which nobody can tell from it otherwise, and whether it was busy
    /// then. If it wasn't, the machine it runs on was.
    /// </summary>
    internal static class Stalls
    {
        private const float Long = 0.5f, LookEvery = 1f;

        /// <summary>Runs while this mod works.</summary>
        public static readonly Stopwatch Ours = new Stopwatch();

        private static double last, lookedAt;
        private static TimeSpan worked, ours;
        private static int collections;

        public static void Tick()
        {
            double now = Time.realtimeSinceStartupAsDouble, stood = now - last;
            if (last > 0 && stood > Long)
                Log.Warn($"the server stood still for {stood:F1} s. In the last {now - lookedAt:F1} s it had the processor for {(Worked() - worked).TotalSeconds:F1} s, "
                    + $"this mod for {(Ours.Elapsed - ours).TotalSeconds:F2} s, and there were {GC.CollectionCount(0) - collections} garbage collections");
            last = now;
            if (stood <= Long && now - lookedAt < LookEvery) return;
            (lookedAt, worked, ours, collections) = (now, Worked(), Ours.Elapsed, GC.CollectionCount(0));
        }

        private static TimeSpan Worked()
        {
            using var me = Process.GetCurrentProcess();
            return me.TotalProcessorTime;
        }
    }
}
