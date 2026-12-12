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
            if (!GlbBake.MissingAny())
                return;
            EditorUtility.DisplayProgressBar("Forklift", "Baking art (first open, a few minutes)", 0.5f);
            try
            {
                GlbBake.BakeMissing();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.Refresh();
        }
    }
}
