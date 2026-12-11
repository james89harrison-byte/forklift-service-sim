using System.IO;
using UnityEditor;
using UnityEngine;

namespace Forklift.EditorTools
{
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        static ProjectBootstrap()
        {
            EditorApplication.delayCall += Ensure;
        }

        static void Ensure()
        {
            if (Application.isBatchMode)
                return;
            const string baked = "Assets/Resources/Baked";
            bool missing = !Directory.Exists(baked) || Directory.GetFiles(baked, "*.prefab", SearchOption.TopDirectoryOnly).Length == 0;
            if (!missing)
                return;
            EditorUtility.DisplayProgressBar("Forklift", "Baking art (first open, a few minutes)", 0.5f);
            try
            {
                GlbBake.BakeAll();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.Refresh();
        }
    }
}
