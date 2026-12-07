using System;

namespace EchoRun.Gameplay
{
    /// <summary>
    /// Where a back-and-forth platform is at a given time, as 0 (start) .. 1 (end).
    /// One cycle = wait at start, travel to end, wait at end, travel back. Travel is eased
    /// (smoothstep) so riders are not jerked at the ends. Pure function of time: every device
    /// that uses the same clock computes the same position (needed for co-op).
    /// </summary>
    public static class PlatformPath
    {
        public static double CycleLength(float travelTime, float waitTime)
        {
            return 2.0 * (Math.Max(0.01f, travelTime) + Math.Max(0f, waitTime));
        }

        /// <summary>Position along the path, 0..1, at <paramref name="time"/> seconds.</summary>
        public static float Evaluate(double time, float travelTime, float waitTime, float phaseOffset = 0f)
        {
            float travel = Math.Max(0.01f, travelTime);
            float wait = Math.Max(0f, waitTime);
            double cycle = CycleLength(travel, wait);

            // Phase offset is a fraction of the cycle so platforms can be staggered.
            double t = (time + phaseOffset * cycle) % cycle;
            if (t < 0) t += cycle;

            if (t < wait) return 0f;                       // waiting at start
            t -= wait;
            if (t < travel) return Smooth((float)(t / travel)); // going out
            t -= travel;
            if (t < wait) return 1f;                       // waiting at end
            t -= wait;
            return 1f - Smooth((float)(t / travel));       // coming back
        }

        private static float Smooth(float x)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;
            return x * x * (3f - 2f * x);
        }
    }
}
