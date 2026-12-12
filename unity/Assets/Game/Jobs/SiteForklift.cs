using UnityEngine;

namespace Forklift.Game
{
    /// Greybox stand-in. A real forklift model is a later art task.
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
