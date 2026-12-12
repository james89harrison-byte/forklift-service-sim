namespace Forklift.Core
{
    /// What F does. Exit is allowed from any camera under ExitSpeedMps.
    /// One press latches so it cannot exit and enter again.
    public sealed class Boarding
    {
        public const float ExitSpeedMps = 2.0f;
        public const string SlowHint = "Slow down to get out";
        public const float FootLift = 0.05f;

        public bool Held;
        public string Hint = "";

        public string Decide(bool seated, float speedMps, bool atCrane = false, string camera = "")
        {
            if (Held)
                return "held";
            if (atCrane && !seated)
                return "hook";
            if (seated)
            {
                if (Abs(speedMps) >= ExitSpeedMps)
                    return "too_fast";
                return "exit";
            }
            return "enter";
        }

        public void Commit(string action)
        {
            if (action == "enter" || action == "exit")
            {
                Held = true;
                Hint = "";
            }
            else if (action == "too_fast")
            {
                Hint = SlowHint;
            }
        }

        public void ReleaseF()
        {
            Held = false;
        }

        /// Push a point that sits inside the body out to the driver side (-X).
        public static Float3 BesideDoor(Float3 localPoint, Float3 boxCenter, Float3 boxHalf, float radius, float margin)
        {
            float clearance = radius + margin;
            float minX = boxCenter.X - boxHalf.X - clearance;
            float maxX = boxCenter.X + boxHalf.X + clearance;
            float minZ = boxCenter.Z - boxHalf.Z - clearance;
            float maxZ = boxCenter.Z + boxHalf.Z + clearance;
            Float3 point = localPoint;
            bool insideX = point.X > minX && point.X < maxX;
            bool insideZ = point.Z > minZ && point.Z < maxZ;
            if (insideX && insideZ)
                point.X = minX;
            return point;
        }

        public static Float3 FeetOnGround(Float3 point, float groundY)
        {
            point.Y = groundY + FootLift;
            return point;
        }

        static float Abs(float v)
        {
            return v < 0f ? -v : v;
        }
    }
}
