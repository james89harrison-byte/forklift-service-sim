using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Forklift.EditorTools
{
    public static class Verify
    {
        public static void Screenshots()
        {
            Begin("shots");
        }

        public static void Perf()
        {
            Begin("perf");
        }

        static void Begin(string mode)
        {
            try
            {
                Environment.SetEnvironmentVariable("FORKLIFT_RUN", mode);
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
                EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
            }
            catch (Exception ex)
            {
                Debug.LogError("Forklift verify failed to enter play mode: " + ex);
                EditorApplication.Exit(2);
            }
        }
    }
}
