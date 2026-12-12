using UnityEditor;

namespace Forklift.EditorTools
{
    public static class ArtMenu
    {
        [MenuItem("Forklift/Bake Art")]
        public static void BakeArt()
        {
            GlbBake.BakeAll();
        }
    }
}
