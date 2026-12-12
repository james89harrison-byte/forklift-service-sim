using UnityEngine;

namespace Forklift.Game
{
    /// Raycast id on a part hotspot or a fastener. Names stay Part_, Bolt_, and Hotspot_.
    public sealed class RepairPick : MonoBehaviour
    {
        public string PartId = "";
        public string FastenerId = "";
    }
}
