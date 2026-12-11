using System;

namespace Forklift.Core
{
    /// Engine, torque converter, and gearbox. Pickup preset only.
    /// DriveForce is the total push at the tires in newtons, positive toward the nose.
    public sealed class Powertrain
    {
        public float[] ForwardRatios = new float[0];
        public float ReverseRatio = 2.3f;
        public float FinalDrive = 3.7f;
        public float IdleRpm = 680f;
        public float RedlineRpm = 4400f;
        public float ShiftUpRpm = 2500f;
        public float ShiftDownRpm = 1150f;
        public float PeakTorque = 300f;
        public float MaxPowerW = 110000f;
        public float[] CurveRpm = new float[0];
        public float[] CurveMul = new float[0];
        public float FuelCapacity = 76f;
        public float FuelLiters = 76f;
        public float EngineBrakeNm = 70f;
        public float CreepForce = 900f;
        public float LaunchAccel = 2.3f;
        public float ReverseAccel = 1.5f;

        public int Gear = 1;
        public bool Auto = true;
        public bool Running;
        public bool Cranking;
        public float Rpm;
        public float DriveForce;
        public bool ShiftDenied;

        float _crank;
        float _inGear = 2f;
        float _speed;
        float _radius = 0.4f;
        float _deny;

        const float Tau = 6.28318530718f;

        public void SetupPickup()
        {
            ForwardRatios = new[] { 2.84f, 1.55f, 1.00f, 0.70f };
            ReverseRatio = 2.32f;
            FinalDrive = 3.73f;
            IdleRpm = 680f;
            RedlineRpm = 4400f;
            ShiftUpRpm = 2550f;
            ShiftDownRpm = 1150f;
            PeakTorque = 305f;
            MaxPowerW = 108000f;
            CurveRpm = new[] { 600f, 1200f, 1800f, 2500f, 3200f, 3800f, 4400f };
            CurveMul = new[] { 0.42f, 0.70f, 0.88f, 1.0f, 0.97f, 0.84f, 0.48f };
            FuelCapacity = 76f;
            FuelLiters = 76f;
            EngineBrakeNm = 75f;
            CreepForce = 980f;
            LaunchAccel = 2.35f;
            ReverseAccel = 1.55f;
            Gear = 1;
            Auto = true;
            Running = false;
            Cranking = false;
            Rpm = 0f;
            DriveForce = 0f;
            _inGear = 2f;
        }

        public int ForwardGearCount()
        {
            return ForwardRatios.Length;
        }

        public string GearLabel()
        {
            if (Gear < 0)
                return "R";
            if (Gear == 0)
                return "N";
            if (Auto)
                return "D" + Gear.ToString();
            return Gear.ToString();
        }

        public void RequestIgnition()
        {
            if (Cranking)
                return;
            if (Running)
            {
                Running = false;
                return;
            }
            if (FuelLiters <= 0.05f)
                return;
            Cranking = true;
            _crank = 0.55f;
            Rpm = 80f;
        }

        public void ToggleAuto()
        {
            Auto = !Auto;
            _inGear = 0f;
        }

        public void SelectNeutral()
        {
            SetGear(0);
        }

        public void AutoRange(int dir)
        {
            if (dir > 0)
            {
                if (Gear < 0)
                {
                    if (Math.Abs(_speed) > 1.6f)
                    {
                        DenyShift();
                        return;
                    }
                    SetGear(0);
                }
                else if (Gear == 0)
                {
                    EngageDrive();
                }
            }
            else if (Gear > 0)
            {
                SetGear(0);
            }
            else if (Gear == 0)
            {
                if (Math.Abs(_speed) > 1.6f)
                {
                    DenyShift();
                    return;
                }
                SetGear(-1);
            }
        }

        public void ManualShift(int dir)
        {
            int count = ForwardRatios.Length + 2;
            int[] seq = new int[count];
            seq[0] = -1;
            seq[1] = 0;
            for (int i = 0; i < ForwardRatios.Length; i++)
                seq[i + 2] = i + 1;
            int idx = IndexOf(seq, Gear);
            if (idx < 0)
                idx = 1;
            int nxt = seq[ClampInt(idx + dir, 0, seq.Length - 1)];
            if (nxt == Gear)
                return;
            if (WouldOverrev(nxt) || (nxt < 0 && Math.Abs(_speed) > 1.6f) || (Gear < 0 && nxt > 0 && Math.Abs(_speed) > 1.6f))
            {
                DenyShift();
                return;
            }
            SetGear(nxt);
        }

        public void Step(float delta, float throttle, float speed, float radius, float mass, float maxSpeed, float maxReverse)
        {
            _speed = speed;
            _radius = Math.Max(radius, 0.05f);
            _deny = Math.Max(_deny - delta, 0f);
            ShiftDenied = _deny > 0f;
            throttle = Clamp(throttle, 0f, 1f);
            if (FuelLiters <= 0f && (Running || Cranking))
            {
                Running = false;
                Cranking = false;
            }
            if (Cranking)
            {
                _crank -= delta;
                Rpm = Lerp(80f, IdleRpm, Clamp(1f - _crank / 0.55f, 0f, 1f));
                DriveForce = 0f;
                if (_crank <= 0f)
                {
                    Cranking = false;
                    Running = true;
                    Rpm = IdleRpm;
                }
                return;
            }
            if (!Running)
            {
                Rpm = MoveToward(Rpm, 0f, 1100f * delta);
                DriveForce = 0f;
                return;
            }
            if (Auto && Gear > 1 && Math.Abs(speed) < 0.45f)
                SetGear(1);
            float kin = Kinematic(Gear);
            float target = IdleRpm;
            if (Gear == 0)
            {
                target = Lerp(IdleRpm, RedlineRpm * 0.88f, throttle);
            }
            else
            {
                float slip = 0f;
                if (throttle > 0.08f)
                {
                    float stall = RedlineRpm < 3200f ? 1500f : 2000f;
                    slip = stall * throttle * Clamp(1f - kin / (stall * 1.7f), 0f, 1f);
                }
                target = throttle < 0.05f ? IdleRpm : Math.Max(IdleRpm, kin + slip);
                if (throttle < 0.05f)
                    target = Math.Max(IdleRpm, kin);
            }
            Rpm = MoveToward(Rpm, target, (1500f + throttle * 2000f) * delta);
            Rpm = Clamp(Rpm, 0f, RedlineRpm + 50f);
            AutoShift(throttle);
            DriveForce = Force(throttle, speed, mass, maxSpeed, maxReverse);
            _inGear += delta;
        }

        public float TorqueMultiplier(float atRpm)
        {
            if (CurveRpm.Length == 0)
                return 0f;
            if (atRpm <= CurveRpm[0])
                return CurveMul[0];
            for (int i = 1; i < CurveRpm.Length; i++)
            {
                if (atRpm <= CurveRpm[i])
                {
                    float span = CurveRpm[i] - CurveRpm[i - 1];
                    float t = span <= 0.001f ? 0f : (atRpm - CurveRpm[i - 1]) / span;
                    return Lerp(CurveMul[i - 1], CurveMul[i], t);
                }
            }
            return CurveMul[CurveMul.Length - 1];
        }

        void AutoShift(float throttle)
        {
            if (!Auto || Gear <= 0 || _inGear < 0.85f)
                return;
            float kin = Kinematic(Gear);
            float upAt = Lerp(ShiftUpRpm * 0.7f, ShiftUpRpm, throttle);
            if (throttle > 0.9f && kin < ShiftDownRpm && Gear > 1)
            {
                SetGear(Gear - 1);
                return;
            }
            if (kin >= upAt && Gear < ForwardRatios.Length && Math.Abs(_speed) > 3f)
            {
                SetGear(Gear + 1);
                return;
            }
            if (Gear > 1 && kin <= ShiftDownRpm)
                SetGear(Gear - 1);
        }

        float Force(float throttle, float speed, float mass, float maxSpeed, float maxReverse)
        {
            if (Gear == 0)
                return 0f;
            if (!Auto && throttle < 0.06f && Math.Abs(speed) < 0.85f)
                return 0f;
            float ratio = Ratio(Gear);
            float kin = Kinematic(Gear);
            bool braking = false;
            float tq;
            if (throttle < 0.05f && kin > IdleRpm + 140f)
            {
                tq = -EngineBrakeNm * Clamp((kin - IdleRpm) / 650f, 0f, 1f);
                braking = true;
            }
            else
            {
                tq = EngineTorque(Rpm, throttle);
            }
            float converter = 1f;
            if (!braking && throttle > 0.12f && kin + 40f < Rpm)
                converter = Clamp(Rpm / Math.Max(kin, 240f), 1f, 1.42f);
            float signed = tq * ratio * 0.86f * converter / _radius;
            if (Gear < 0)
                signed = -signed;
            if (!braking && Auto && Gear > 0 && throttle < 0.12f && speed > -0.3f && speed < 1.6f)
                signed = Math.Max(signed, CreepForce * (1f - Clamp(speed / 1.6f, 0f, 1f)));
            if (!braking && Auto && Gear < 0 && throttle < 0.12f && speed < 0.3f && speed > -1.3f)
                signed = Math.Min(signed, -CreepForce * 0.65f * (1f - Clamp(-speed / 1.3f, 0f, 1f)));
            float brakeCap = mass * ReverseAccel;
            if (braking)
                brakeCap = mass * 0.55f;
            signed = Clamp(signed, -brakeCap, mass * LaunchAccel);
            if (Gear > 0 && speed > maxSpeed)
                signed = Math.Min(signed, 0f);
            if (Gear < 0 && speed < -maxReverse)
                signed = Math.Max(signed, 0f);
            if (Gear > 0 && speed < -1.6f)
                signed = 0f;
            if (Gear < 0 && speed > 1.6f)
                signed = 0f;
            return signed;
        }

        float EngineTorque(float atRpm, float throttle)
        {
            float tq = PeakTorque * TorqueMultiplier(atRpm) * throttle;
            float omega = Math.Max(atRpm, 250f) * Tau / 60f;
            if (tq * omega > MaxPowerW)
                tq = MaxPowerW / omega;
            if (atRpm >= RedlineRpm)
                return 0f;
            if (atRpm > RedlineRpm - 220f)
                tq *= (RedlineRpm - atRpm) / 220f;
            return Math.Max(tq, 0f);
        }

        void EngageDrive()
        {
            for (int g = 1; g <= ForwardRatios.Length; g++)
            {
                if (!WouldOverrev(g))
                {
                    SetGear(g);
                    return;
                }
            }
            DenyShift();
        }

        bool WouldOverrev(int g)
        {
            if (g == 0)
                return false;
            return Kinematic(g) > RedlineRpm * 1.02f;
        }

        float Kinematic(int g)
        {
            if (g == 0)
                return 0f;
            return Math.Abs(_speed) / _radius * Ratio(g) * 60f / Tau;
        }

        float Ratio(int g)
        {
            if (g > 0 && g <= ForwardRatios.Length)
                return ForwardRatios[g - 1] * FinalDrive;
            if (g < 0)
                return ReverseRatio * FinalDrive;
            return 0f;
        }

        void SetGear(int g)
        {
            Gear = g;
            _inGear = 0f;
            if (Running && g != 0)
                Rpm = Clamp(Math.Max(IdleRpm, Kinematic(g)), IdleRpm, RedlineRpm);
        }

        void DenyShift()
        {
            _deny = 0.35f;
            ShiftDenied = true;
        }

        static int IndexOf(int[] seq, int gear)
        {
            for (int i = 0; i < seq.Length; i++)
            {
                if (seq[i] == gear)
                    return i;
            }
            return -1;
        }

        static int ClampInt(int v, int a, int b)
        {
            if (v < a) return a;
            if (v > b) return b;
            return v;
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
