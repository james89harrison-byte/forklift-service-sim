using UnityEngine;

namespace Forklift.Game
{
    /// Legacy Input Manager, in one place. PlayMode tests replace Source.
    public static class GameInput
    {
        public enum Action
        {
            MoveForward,
            MoveBack,
            MoveLeft,
            MoveRight,
            Run,
            Jump,
            Fps,
            FreeMouse,
            Interact,
            Repair,
            EnterExit,
            Throttle,
            Brake,
            SteerLeft,
            SteerRight,
            ParkingBrake,
            Horn,
            Engine,
            AutoManual,
            Neutral,
            RangeUp,
            RangeDown,
            Camera,
            Headlights,
            MouseClick,
            MouseRight,
            Digit1,
            Digit2,
            Digit3,
            Digit4,
            Digit5,
            Digit6,
            Digit7,
            Digit8,
            Digit9,
            Office,
            Store,
            Save,
            Load,
            BuyLot,
            Cancel,
            SignalLeft,
            SignalRight,
            Hazards,
            Cruise,
            Mirrors,
        }

        public enum Axis
        {
            MoveX,
            MoveZ,
            Steer,
        }

        public interface IInputSource
        {
            bool Held(Action action);
            bool Pressed(Action action);
            float Axis(Axis axis);
            Vector2 MouseDelta { get; }
            Vector2 MousePosition { get; }
        }

        public static IInputSource Source = new LegacyInput();

        public static void Use(IInputSource source)
        {
            Source = source != null ? source : new LegacyInput();
        }

        public static void Reset()
        {
            Source = new LegacyInput();
        }

        public static bool Held(Action action)
        {
            return Source.Held(action);
        }

        public static bool Pressed(Action action)
        {
            return Source.Pressed(action);
        }

        public static float AxisValue(Axis axis)
        {
            return Source.Axis(axis);
        }

        public static Vector2 MouseDelta
        {
            get { return Source.MouseDelta; }
        }

        public static Vector2 MousePosition
        {
            get { return Source.MousePosition; }
        }

        sealed class LegacyInput : IInputSource
        {
            public bool Held(Action action)
            {
                if (action == Action.MouseClick)
                    return Input.GetMouseButton(0);
                if (action == Action.MouseRight)
                    return Input.GetMouseButton(1);
                return Input.GetKey(Key(action));
            }

            public bool Pressed(Action action)
            {
                if (action == Action.MouseClick)
                    return Input.GetMouseButtonDown(0);
                if (action == Action.MouseRight)
                    return Input.GetMouseButtonDown(1);
                return Input.GetKeyDown(Key(action));
            }

            public float Axis(GameInput.Axis axis)
            {
                if (axis == GameInput.Axis.MoveX)
                    return (Held(Action.MoveRight) ? 1f : 0f) - (Held(Action.MoveLeft) ? 1f : 0f);
                if (axis == GameInput.Axis.MoveZ)
                    return (Held(Action.MoveForward) ? 1f : 0f) - (Held(Action.MoveBack) ? 1f : 0f);
                return (Held(Action.SteerLeft) ? 1f : 0f) - (Held(Action.SteerRight) ? 1f : 0f);
            }

            public Vector2 MouseDelta
            {
                get { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")); }
            }

            public Vector2 MousePosition
            {
                get { return Input.mousePosition; }
            }

            static KeyCode Key(Action action)
            {
                switch (action)
                {
                    case Action.MoveForward:
                    case Action.Throttle:
                        return KeyCode.W;
                    case Action.MoveBack:
                    case Action.Brake:
                        return KeyCode.S;
                    case Action.MoveLeft:
                    case Action.SteerLeft:
                        return KeyCode.A;
                    case Action.MoveRight:
                    case Action.SteerRight:
                        return KeyCode.D;
                    case Action.Run:
                        return KeyCode.LeftShift;
                    case Action.Jump:
                    case Action.ParkingBrake:
                        return KeyCode.Space;
                    case Action.Fps:
                        return KeyCode.F3;
                    case Action.FreeMouse:
                        return KeyCode.Escape;
                    case Action.Interact:
                        return KeyCode.E;
                    case Action.Repair:
                        return KeyCode.R;
                    case Action.EnterExit:
                        return KeyCode.F;
                    case Action.Horn:
                        return KeyCode.H;
                    case Action.Engine:
                        return KeyCode.I;
                    case Action.AutoManual:
                        return KeyCode.M;
                    case Action.Neutral:
                        return KeyCode.K;
                    case Action.RangeUp:
                        return KeyCode.PageUp;
                    case Action.RangeDown:
                        return KeyCode.PageDown;
                    case Action.Camera:
                        return KeyCode.C;
                    case Action.Headlights:
                        return KeyCode.L;
                    case Action.Digit1:
                        return KeyCode.Alpha1;
                    case Action.Digit2:
                        return KeyCode.Alpha2;
                    case Action.Digit3:
                        return KeyCode.Alpha3;
                    case Action.Digit4:
                        return KeyCode.Alpha4;
                    case Action.Digit5:
                        return KeyCode.Alpha5;
                    case Action.Digit6:
                        return KeyCode.Alpha6;
                    case Action.Digit7:
                        return KeyCode.Alpha7;
                    case Action.Digit8:
                        return KeyCode.Alpha8;
                    case Action.Digit9:
                        return KeyCode.Alpha9;
                    case Action.Office:
                        return KeyCode.Tab;
                    case Action.Store:
                        return KeyCode.N;
                    case Action.Save:
                        return KeyCode.Y;
                    case Action.Load:
                        return KeyCode.U;
                    case Action.BuyLot:
                    case Action.Hazards:
                        return KeyCode.B;
                    case Action.Cancel:
                        return KeyCode.Escape;
                    case Action.SignalLeft:
                        return KeyCode.LeftBracket;
                    case Action.SignalRight:
                        return KeyCode.RightBracket;
                    case Action.Cruise:
                        return KeyCode.V;
                    case Action.Mirrors:
                        return KeyCode.F2;
                    default:
                        return KeyCode.None;
                }
            }
        }
    }
}
