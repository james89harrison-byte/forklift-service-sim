using UnityEngine;

namespace Forklift.Game
{
    /// Customer forklift on the SITE pad. The collider stays on this object; the mesh is a child.
    public sealed class SiteForklift : MonoBehaviour
    {
        public string JobId = "";

        public void Configure(string jobId)
        {
            JobId = jobId == null ? "" : jobId;
        }

        public void Clear()
        {
            JobId = "";
        }
    }
}
