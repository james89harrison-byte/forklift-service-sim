using System;

namespace Forklift.Core
{
    /// Set-speed throttle from truck.gd _toggle_cruise and _cruise_throttle.
    /// Engages only while the engine is running, a forward gear is selected, the
    /// parking brake is off, and speed is at least 12 mph. The command is
    /// Math.Max(pedal, Clamp((target - speed) * 0.28, 0, 1)).
    public sealed class CruiseControl
    {
        public const float MinMph = 12f;
        public const float MinMps = MinMph / Units.MpsToMph;
        public const float OverspeedMps = 2.8f;
        public const float Gain = 0.28f;

        public bool Engaged;
        public float TargetSpeedMps;

        public void Disengage()
        {
            Engaged = false;
        }

        public bool TryToggle(bool engineRunning, int gear, bool parkingBrake, float speedMps)
        {
            if (Engaged)
            {
                Engaged = false;
                return false;
            }
            if (!CanEngage(engineRunning, gear, parkingBrake, speedMps))
                return false;
            Engaged = true;
            TargetSpeedMps = speedMps;
            return true;
        }

        public static bool CanEngage(bool engineRunning, int gear, bool parkingBrake, float speedMps)
        {
            return engineRunning && gear > 0 && !parkingBrake && speedMps >= MinMps;
        }

        /// Pedal when cruise is off. While it is on, the larger of the pedal and the speed error.
        /// Brake, parking brake, a stopped engine, neutral, reverse, or running more than 2.8 m/s
        /// above the set speed drops cruise and returns the pedal.
        public float Throttle(float pedal, float speedMps, bool engineRunning, int gear, bool parkingBrake, float brake)
        {
            pedal = Clamp01(pedal);
            if (!Engaged)
                return pedal;
            if (brake > 0.05f || parkingBrake || !engineRunning || gear <= 0)
            {
                Engaged = false;
                return pedal;
            }
            float err = TargetSpeedMps - speedMps;
            if (err < -OverspeedMps)
            {
                Engaged = false;
                return pedal;
            }
            return Math.Max(pedal, Clamp01(err * Gain));
        }

        static float Clamp01(float v)
        {
            if (v < 0f)
                return 0f;
            if (v > 1f)
                return 1f;
            return v;
        }
    }
}
