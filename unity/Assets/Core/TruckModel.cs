using System;

namespace Forklift.Core
{
    /// Steering, brakes, drag, and grip for the Lightbody. No air brakes.
    /// Cruise is not computed here. CruiseControl owns the set-speed formula, and
    /// ApplyThrottleInput merges that command with the pedal before Step.
    public sealed class TruckModel
    {
        public readonly VehicleSpec Spec;
        public readonly Powertrain Power = new Powertrain();

        public bool ParkingBrake = true;
        public float Throttle;
        public float BrakePedal;
        public float ServiceBrake;
        public float SteerAngleDegrees;
        public float MotorTorquePerWheel;
        public float BrakeTorquePerWheel;
        public float DragForce;
        public float FrontGripScale;
        public float RearGripScale;
        public float SpeedMps;
        public float SpeedMph;

        public TruckModel(VehicleSpec spec)
        {
            Spec = spec;
            Power.SetupPickup();
            FrontGripScale = spec.FrontGrip;
            RearGripScale = spec.RearGrip;
        }

        public string GearLabel
        {
            get { return Power.GearLabel(); }
        }

        public string EngineState
        {
            get
            {
                if (Power.Cranking)
                    return "CRANKING";
                if (Power.Running)
                    return "RUNNING";
                return "ENGINE OFF";
            }
        }

        /// The larger of the pedal and a cruise command. A command at or below zero leaves the pedal alone.
        public float ApplyThrottleInput(float pedal, float cruiseThrottle)
        {
            pedal = Clamp(pedal, 0f, 1f);
            if (cruiseThrottle <= 0f)
                return pedal;
            return Math.Max(pedal, Clamp(cruiseThrottle, 0f, 1f));
        }

        public void Step(float dt, float throttle, float brakePedal, float steerAxis, bool parkingBrake, float speedMps)
        {
            ParkingBrake = parkingBrake;
            Throttle = Clamp(throttle, 0f, 1f);
            BrakePedal = Clamp(brakePedal, 0f, 1f);
            if (BrakePedal > 0.05f)
                Throttle = 0f;

            Power.Step(dt, Throttle, speedMps, Spec.WheelRadius, Spec.Mass, Spec.MaxSpeed, Spec.MaxReverseSpeed);
            StepSteer(dt, steerAxis, speedMps);
            StepLongitudinal(dt);
            DragForce = DragMagnitude(speedMps);
            float speedNorm = Clamp(Math.Abs(speedMps) / Math.Max(Spec.MaxSpeed, 1f), 0f, 1f);
            float bias = speedNorm * speedNorm;
            FrontGripScale = Lerp(Spec.FrontGrip, Spec.FrontGripFast, bias);
            RearGripScale = Lerp(Spec.RearGrip, Spec.RearGripFast, bias);
            SpeedMps = speedMps;
            SpeedMph = Math.Abs(speedMps) * Units.MpsToMph;
        }

        void StepSteer(float dt, float steerAxis, float speed)
        {
            float speedNorm = Clamp(Math.Abs(speed) / Math.Max(Spec.MaxSpeed, 1f), 0f, 1f);
            float input = Clamp(steerAxis, -1f, 1f);
            float lockDeg = Spec.MaxSteerDegrees * Lerp(1f, Spec.HighSpeedSteerRatio, speedNorm * speedNorm);
            float target = input * lockDeg;
            if (Math.Abs(input) < 0.04f)
            {
                float k = Lerp(6f, 2.4f, speedNorm);
                SteerAngleDegrees = Lerp(SteerAngleDegrees, 0f, 1f - (float)Math.Exp(-k * dt));
                return;
            }
            float openness = Clamp(Math.Abs(SteerAngleDegrees) / Math.Max(lockDeg, 0.05f), 0f, 1f);
            float rate = Spec.SteerSpeed * Lerp(0.45f, 1.1f, openness) * Lerp(1f, 0.42f, speedNorm);
            SteerAngleDegrees = MoveToward(SteerAngleDegrees, target, rate * dt);
        }

        void StepLongitudinal(float dt)
        {
            ServiceBrake = MoveToward(ServiceBrake, BrakePedal, 16f * dt);
            float decel = 0f;
            if (ParkingBrake)
                decel = Spec.ParkDecel;
            decel = Math.Max(decel, ServiceBrake * Spec.ServiceDecel);
            bool braking = decel > 0.04f;
            if (braking || !Power.Running)
                MotorTorquePerWheel = 0f;
            else
                MotorTorquePerWheel = Power.DriveForce * Spec.WheelRadius / Math.Max(Spec.DriveWheels, 1);
            if (braking)
                BrakeTorquePerWheel = Spec.Mass * decel * Spec.WheelRadius / Math.Max(Spec.BrakeWheels, 1);
            else
                BrakeTorquePerWheel = 0f;
        }

        float DragMagnitude(float speed)
        {
            float spd = Math.Abs(speed);
            if (spd < 0.35f)
                return 0f;
            float fade = Clamp((spd - 0.35f) / 0.5f, 0f, 1f);
            float drag = 0.5f * 1.225f * Spec.DragArea * spd * spd + Spec.Crr * Spec.Mass * 9.8f;
            return drag * fade;
        }

        static float Clamp(float v, float a, float b)
        {
            if (v < a) return a;
            if (v > b) return b;
            return v;
        }

        static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        static float MoveToward(float from, float to, float delta)
        {
            if (Math.Abs(to - from) <= delta)
                return to;
            return from + Math.Sign(to - from) * delta;
        }
    }
}
