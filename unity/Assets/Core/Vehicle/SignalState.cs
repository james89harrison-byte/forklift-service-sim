namespace Forklift.Core
{
    /// Left, right, and hazard lamps. Blink period matches truck.gd _step_blink (0.45 s).
    public sealed class SignalState
    {
        public const float BlinkSeconds = 0.45f;

        public bool Left;
        public bool Right;
        public bool Hazards;
        public bool BlinkOn;

        float _timer;

        public bool LeftLamp
        {
            get { return BlinkOn && (Left || Hazards); }
        }

        public bool RightLamp
        {
            get { return BlinkOn && (Right || Hazards); }
        }

        public void PressLeft()
        {
            Hazards = false;
            Left = !Left;
            if (Left)
                Right = false;
        }

        public void PressRight()
        {
            Hazards = false;
            Right = !Right;
            if (Right)
                Left = false;
        }

        public void PressHazards()
        {
            Hazards = !Hazards;
            if (Hazards)
            {
                Left = false;
                Right = false;
            }
        }

        public void Step(float dt)
        {
            if (dt < 0f)
                dt = 0f;
            _timer += dt;
            if (_timer < BlinkSeconds)
                return;
            _timer = 0f;
            BlinkOn = !BlinkOn;
        }
    }
}
