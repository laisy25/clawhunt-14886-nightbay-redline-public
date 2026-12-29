using System;

namespace NightbayRedline.Core
{
    /// <summary>
    /// STARTER STUB. Implement the deterministic 60 Hz car model here.
    ///
    /// Required behaviour is described in task/TASK.zh-CN.md (R5, R6) and checked by
    /// acceptance/core-tests. This file intentionally contains no solved physics.
    /// </summary>
    public static class CarPhysics
    {
        public const float FixedDt = 1f / 60f;

        /// <summary>STARTER STUB: speed-sensitive steering envelope. Not implemented.</summary>
        public static float MaxSteerAt(float speed)
        {
            // TODO(R5): interpolate a smaller steering angle as speed rises.
            return 0f;
        }

        /// <summary>STARTER STUB: advance one car by one fixed tick. Not implemented.</summary>
        public static void Step(Car car, CarInput input, float surfaceGrip, float surfaceSpeed, float dt)
        {
            // TODO(R5/R6): throttle, brake, reverse, speed-sensitive steering, lateral
            // grip/slip, handbrake drift, surface friction, nitro drain/boost, drift charge.
        }
    }
}
