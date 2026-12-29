using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// STARTER STUB. Implement the three-tier look-ahead AI here.
    /// AI cars must use CarPhysics and the same input channel as the player; no teleporting.
    /// </summary>
    public static class AiController
    {
        /// <summary>STARTER STUB: per-sample speed envelope for one AI profile. Not implemented.</summary>
        public static float[] BuildSpeedLimits(Track track, AiProfile profile)
        {
            // TODO(R9): derive a corner speed limit from curvature, grip and steering.
            return new float[track.Count];
        }

        /// <summary>STARTER STUB: produce one tick of driver input. Not implemented.</summary>
        public static CarInput Compute(Car car, RaceSim sim, AiProfile profile, float[] limits)
        {
            // TODO(R9): look-ahead target, lane keeping, avoidance, braking horizon, nitro.
            return CarInput.Neutral;
        }
    }
}
