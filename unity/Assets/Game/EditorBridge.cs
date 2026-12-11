using System;
using System.Reflection;
using UnityEngine;

namespace Forklift.Game
{
    /// Calls editor APIs without a compile reference, so Forklift.Game stays a player assembly.
    public static class EditorBridge
    {
        public static int DrawCalls()
        {
            return Stat("drawCalls");
        }

        public static int Triangles()
        {
            return Stat("triangles");
        }

        static int Stat(string name)
        {
            Type stats = Type.GetType("UnityEditor.UnityStats, UnityEditor");
            if (stats == null)
                return 0;
            PropertyInfo property = stats.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (property == null)
                return 0;
            object value = property.GetValue(null, null);
            return value is int ? (int)value : 0;
        }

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
