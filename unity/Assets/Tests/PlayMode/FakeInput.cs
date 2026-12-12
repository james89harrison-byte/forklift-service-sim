using System.Collections.Generic;
using Forklift.Game;
using UnityEngine;

namespace Forklift.Tests
{
    public sealed class FakeInput : GameInput.IInputSource
    {
        public readonly HashSet<GameInput.Action> HeldActions = new HashSet<GameInput.Action>();
        public readonly HashSet<GameInput.Action> PressedActions = new HashSet<GameInput.Action>();
        public Vector2 Mouse;
        public Vector2 Pointer = new Vector2(960f, 540f);

        public void Hold(GameInput.Action action)
        {
            HeldActions.Add(action);
        }

        public void Press(GameInput.Action action)
        {
            HeldActions.Add(action);
            PressedActions.Add(action);
        }

        public void ClearPressed()
        {
            PressedActions.Clear();
        }

        public void Release(GameInput.Action action)
        {
            HeldActions.Remove(action);
            PressedActions.Remove(action);
        }

        public void Clear()
        {
            HeldActions.Clear();
            PressedActions.Clear();
        }

        public bool Held(GameInput.Action action)
        {
            return HeldActions.Contains(action);
        }

        public bool Pressed(GameInput.Action action)
        {
            return PressedActions.Contains(action);
        }

        public float Axis(GameInput.Axis axis)
        {
            if (axis == GameInput.Axis.MoveZ)
                return (Held(GameInput.Action.MoveForward) ? 1f : 0f) - (Held(GameInput.Action.MoveBack) ? 1f : 0f);
            if (axis == GameInput.Axis.MoveX)
                return (Held(GameInput.Action.MoveRight) ? 1f : 0f) - (Held(GameInput.Action.MoveLeft) ? 1f : 0f);
            return (Held(GameInput.Action.SteerLeft) ? 1f : 0f) - (Held(GameInput.Action.SteerRight) ? 1f : 0f);
        }

        public Vector2 MouseDelta
        {
            get { return Mouse; }
        }

        public Vector2 MousePosition
        {
            get { return Pointer; }
        }
    }
}
