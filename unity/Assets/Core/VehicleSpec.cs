namespace Forklift.Core
{
    /// Pickup numbers from truck.gd _apply_preset, with Unity WheelCollider starting values.
    public sealed class VehicleSpec
    {
        public float Mass;
        public float LinearDamping;
        public float AngularDamping;
        public Float3 CenterOfMass;
        public float MaxSpeed;
        public float MaxReverseSpeed;
        public float MaxSteerDegrees;
        public float SteerSpeed;
        public float HighSpeedSteerRatio;
        public float DragArea;
        public float Crr;
        public float ParkDecel;
        public float ServiceDecel;
        public float FrontGrip;
        public float FrontGripFast;
        public float RearGrip;
        public float RearGripFast;
        public float EnterDistance;
        public int DriveWheels;
        public int BrakeWheels;
        public float WheelRadius;
        public float SuspensionDistance;
        public float SuspensionSpring;
        public float SuspensionDamper;
        public float SuspensionTarget;
        public float WheelMass;
        public float ForwardStiffness;
        public float SidewaysStiffness;

        public static VehicleSpec Lightbody()
        {
            return new VehicleSpec
            {
                Mass = 2300f,
                LinearDamping = 0.02f,
                AngularDamping = 0.12f,
                CenterOfMass = new Float3(0f, 0.4f, 0.06f),
                MaxSpeed = 34.5f,
                MaxReverseSpeed = 5.4f,
                MaxSteerDegrees = 34f,
                SteerSpeed = 78f,
                HighSpeedSteerRatio = 0.34f,
                DragArea = 0.95f,
                Crr = 0.018f,
                ParkDecel = 8.0f,
                ServiceDecel = 4.15f,
                FrontGrip = 1.16f,
                FrontGripFast = 0.62f,
                RearGrip = 1.28f,
                RearGripFast = 1.08f,
                EnterDistance = 2.2f,
                DriveWheels = 2,
                BrakeWheels = 4,
                WheelRadius = 0.357f,
                SuspensionDistance = 0.12f,
                SuspensionSpring = 51000f,
                SuspensionDamper = 4300f,
                SuspensionTarget = 0.5f,
                WheelMass = 25f,
                ForwardStiffness = 2.0f,
                SidewaysStiffness = 2.2f,
            };
        }
    }
}
