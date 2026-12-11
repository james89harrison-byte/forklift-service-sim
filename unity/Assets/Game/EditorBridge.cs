using System;
using System.Reflection;
using UnityEngine;

namespace Forklift.Game
{
    /// Calls EditorApplication without a compile reference, so Forklift.Game stays a player assembly.
    public static class EditorBridge
    {
        public static void ExitPlay(int code)
        {
            Type editor = Type.GetType("UnityEditor.EditorApplication, UnityEditor");
            if (editor == null)
            {
                Application.Quit(code);
                return;
            }
            if (Application.isBatchMode)
            {
                MethodInfo exit = editor.GetMethod("Exit", new[] { typeof(int) });
                if (exit != null)
                    exit.Invoke(null, new object[] { code });
                return;
            }
            PropertyInfo playing = editor.GetProperty("isPlaying");
            if (playing != null)
                playing.SetValue(null, false, null);
        }
    }
}
